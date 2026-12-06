using System;
using System.Collections.Generic;
using System.IO;
using System.Printing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Data.Pdf;
using Windows.Storage;
using Windows.Storage.Streams;

namespace ToolArmory
{
    /// <summary>
    /// Renders PDF pages via Windows.Data.Pdf (built into Windows 10/11) for thumbnails,
    /// full-screen preview, and silent batch printing to any Windows printer.
    /// </summary>
    public static class PdfPrintHelper
    {
        public static BitmapSource RenderPageToBitmap(string pdfPath, uint pageIndex = 0, uint targetMaxPx = 256)
        {
            if (string.IsNullOrWhiteSpace(pdfPath) || !File.Exists(pdfPath))
                return null;

            try
            {
                return Task.Run(async () =>
                {
                    StorageFile file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(pdfPath));
                    PdfDocument doc = await PdfDocument.LoadFromFileAsync(file);
                    if (doc == null || pageIndex >= doc.PageCount)
                        return null;

                    using PdfPage page = doc.GetPage(pageIndex);
                    double w = page.Size.Width;
                    double h = page.Size.Height;
                    if (w <= 0 || h <= 0) return null;

                    double scale = targetMaxPx / Math.Max(w, h);
                    uint destW = Math.Max(1, (uint)Math.Round(w * scale));
                    uint destH = Math.Max(1, (uint)Math.Round(h * scale));

                    using var stream = new InMemoryRandomAccessStream();
                    var opts = new PdfPageRenderOptions
                    {
                        DestinationWidth = destW,
                        DestinationHeight = destH
                    };
                    await page.RenderToStreamAsync(stream, opts);
                    stream.Seek(0);

                    using var netStream = stream.AsStreamForRead();
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = netStream;
                    bmp.EndInit();
                    bmp.Freeze();
                    return (BitmapSource)bmp;
                }).GetAwaiter().GetResult();
            }
            catch
            {
                return null;
            }
        }

        public static void PrintPdf(
            string pdfPath,
            string printerName,
            string paperSize,
            string orientation,
            bool scaleToFit,
            int copies,
            string paperSource = "Auto")
        {
            if (!File.Exists(pdfPath))
                throw new FileNotFoundException("PDF файл не знайдено.", pdfPath);
            if (string.IsNullOrWhiteSpace(printerName))
                throw new InvalidOperationException("Не вказано принтер для друку PDF.");

            // Render all pages first (WinRT async -> frozen BitmapSources)
            var pageImages = RenderAllPagesForPrint(pdfPath, dpi: 250);
            if (pageImages.Count == 0)
                throw new InvalidOperationException("PDF файл не містить сторінок або не вдалося його відкрити.");

            Exception threadEx = null;
            var sta = new Thread(() =>
            {
                try
                {
                    PrintImagesOnSta(pageImages, Path.GetFileName(pdfPath), printerName, paperSize, orientation, scaleToFit, copies, paperSource);
                }
                catch (Exception ex)
                {
                    threadEx = ex;
                }
            });
            sta.SetApartmentState(ApartmentState.STA);
            sta.Start();
            sta.Join();

            if (threadEx != null)
                throw new InvalidOperationException("Помилка друку PDF: " + threadEx.Message, threadEx);
        }

        private static List<BitmapSource> RenderAllPagesForPrint(string pdfPath, double dpi)
        {
            return Task.Run(async () =>
            {
                var list = new List<BitmapSource>();
                StorageFile file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(pdfPath));
                PdfDocument doc = await PdfDocument.LoadFromFileAsync(file);
                if (doc == null) return list;

                double scale = dpi / 96.0; // PdfPage.Size is in 96-DPI DIPs
                for (uint i = 0; i < doc.PageCount; i++)
                {
                    using PdfPage page = doc.GetPage(i);
                    uint destW = Math.Max(1, (uint)Math.Round(page.Size.Width * scale));
                    uint destH = Math.Max(1, (uint)Math.Round(page.Size.Height * scale));

                    using var stream = new InMemoryRandomAccessStream();
                    await page.RenderToStreamAsync(stream, new PdfPageRenderOptions
                    {
                        DestinationWidth = destW,
                        DestinationHeight = destH
                    });
                    stream.Seek(0);

                    using var netStream = stream.AsStreamForRead();
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = netStream;
                    bmp.EndInit();
                    bmp.Freeze();
                    list.Add(bmp);
                }
                return list;
            }).GetAwaiter().GetResult();
        }

        private static void PrintImagesOnSta(
            List<BitmapSource> pages,
            string jobName,
            string printerName,
            string paperSize,
            string orientation,
            bool scaleToFit,
            int copies,
            string paperSource)
        {
            using var server = new LocalPrintServer();
            PrintQueue pq = null;
            foreach (var q in server.GetPrintQueues(new[] { EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections }))
            {
                if (string.Equals(q.FullName, printerName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(q.Name, printerName, StringComparison.OrdinalIgnoreCase))
                {
                    pq = q;
                    break;
                }
            }
            if (pq == null)
                throw new InvalidOperationException($"Принтер «{printerName}» не знайдено.");

            using (pq)
            {
                PrintTicket ticket = pq.UserPrintTicket?.Clone() ?? pq.DefaultPrintTicket?.Clone() ?? new PrintTicket();
                ticket.CopyCount = Math.Max(1, copies);

                if (!string.IsNullOrWhiteSpace(paperSource))
                {
                    if (paperSource.Contains("Roll", StringComparison.OrdinalIgnoreCase) ||
                        paperSource.Contains("Рулон", StringComparison.OrdinalIgnoreCase))
                        ticket.InputBin = InputBin.Tractor; // or AutoSelect; Roll plotters also respond to Tractor/AutoSheetFeeder
                    else if (paperSource.Contains("Sheet", StringComparison.OrdinalIgnoreCase) ||
                             paperSource.Contains("Лоток", StringComparison.OrdinalIgnoreCase))
                        ticket.InputBin = InputBin.AutoSheetFeeder;
                }

                PageMediaSizeName? mediaName = MapPaperSize(paperSize);
                if (mediaName.HasValue)
                    ticket.PageMediaSize = new PageMediaSize(mediaName.Value);

                if (!string.IsNullOrWhiteSpace(orientation))
                {
                    if (orientation.StartsWith("Книжк", StringComparison.OrdinalIgnoreCase) ||
                        orientation.Equals("Portrait", StringComparison.OrdinalIgnoreCase))
                        ticket.PageOrientation = PageOrientation.Portrait;
                    else if (orientation.StartsWith("Альбом", StringComparison.OrdinalIgnoreCase) ||
                             orientation.Equals("Landscape", StringComparison.OrdinalIgnoreCase))
                        ticket.PageOrientation = PageOrientation.Landscape;
                }

                var caps = pq.GetPrintCapabilities(ticket);
                double pageW = caps.PageImageableArea?.ExtentWidth ?? 793.7;
                double pageH = caps.PageImageableArea?.ExtentHeight ?? 1122.5;
                double originX = caps.PageImageableArea?.OriginWidth ?? 0;
                double originY = caps.PageImageableArea?.OriginHeight ?? 0;

                // If Auto orientation, match first page aspect ratio if printer supports it
                if ((orientation ?? "").Equals("Auto", StringComparison.OrdinalIgnoreCase) && pages.Count > 0)
                {
                    bool pdfLandscape = pages[0].PixelWidth > pages[0].PixelHeight;
                    bool areaLandscape = pageW > pageH;
                    if (pdfLandscape != areaLandscape)
                    {
                        ticket.PageOrientation = pdfLandscape ? PageOrientation.Landscape : PageOrientation.Portrait;
                        caps = pq.GetPrintCapabilities(ticket);
                        pageW = caps.PageImageableArea?.ExtentWidth ?? pageW;
                        pageH = caps.PageImageableArea?.ExtentHeight ?? pageH;
                        originX = caps.PageImageableArea?.OriginWidth ?? originX;
                        originY = caps.PageImageableArea?.OriginHeight ?? originY;
                    }
                }

                var fixedDoc = new FixedDocument();
                fixedDoc.DocumentPaginator.PageSize = new Size(originX * 2 + pageW, originY * 2 + pageH);

                foreach (var bmp in pages)
                {
                    var fixedPage = new FixedPage
                    {
                        Width = fixedDoc.DocumentPaginator.PageSize.Width,
                        Height = fixedDoc.DocumentPaginator.PageSize.Height
                    };

                    var img = new Image
                    {
                        Source = bmp,
                        Width = pageW,
                        Height = pageH,
                        Stretch = scaleToFit ? Stretch.Uniform : Stretch.None
                    };
                    FixedPage.SetLeft(img, originX);
                    FixedPage.SetTop(img, originY);
                    fixedPage.Children.Add(img);
                    fixedPage.Measure(fixedDoc.DocumentPaginator.PageSize);
                    fixedPage.Arrange(new Rect(fixedDoc.DocumentPaginator.PageSize));
                    fixedPage.UpdateLayout();

                    var pageContent = new PageContent();
                    ((IAddChild)pageContent).AddChild(fixedPage);
                    fixedDoc.Pages.Add(pageContent);
                }

                pq.CurrentJobSettings.Description = jobName;
                var writer = PrintQueue.CreateXpsDocumentWriter(pq);
                writer.Write(fixedDoc, ticket);
            }
        }

        private static PageMediaSizeName? MapPaperSize(string paperSize)
        {
            return (paperSize ?? "").ToUpperInvariant() switch
            {
                "A4" => PageMediaSizeName.ISOA4,
                "A3" => PageMediaSizeName.ISOA3,
                "A2" => PageMediaSizeName.ISOA2,
                "A1" => PageMediaSizeName.ISOA1,
                "A0" => PageMediaSizeName.ISOA0,
                "LETTER" => PageMediaSizeName.NorthAmericaLetter,
                _ => null
            };
        }
    }
}
