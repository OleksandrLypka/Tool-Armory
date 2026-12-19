using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ToolArmory
{
    /// <summary>
    /// Prints blank or lightly marked sheets (A4..A0 or custom roll size) directly to any Windows printer or roll plotter.
    /// Default corner micro-marks defeat roll-plotter "Remove blank areas" auto-trimming (e.g. HP DesignJet T120).
    /// </summary>
    public partial class BlankSheetPrintWindow : Window
    {
        private readonly string _preferredPrinter;
        private List<PrinterDisplayItem> _printers = new();
        private bool _isInitializing = true;

        private static readonly (string Name, double WMm, double HMm)[] StandardFormats =
        {
            ("A4", 210.0, 297.0),
            ("A3", 297.0, 420.0),
            ("A2", 420.0, 594.0),
            ("A1", 594.0, 841.0),
            ("A0", 841.0, 1189.0)
        };

        public BlankSheetPrintWindow(string preferredPrinter = null)
        {
            _preferredPrinter = preferredPrinter ?? "";
            InitializeComponent();
            LoadState();
        }

        private void LoadState()
        {
            _isInitializing = true;
            var s = SettingsStore.Load();

            PopulatePrinters(
                !string.IsNullOrWhiteSpace(_preferredPrinter) &&
                !_preferredPrinter.Equals(SolidWorksPrintPipeline.PdfExportPrinterName, StringComparison.OrdinalIgnoreCase)
                    ? _preferredPrinter
                    : s.BlankSheetPrinterName);

            FormatCombo.SelectedIndex = Math.Clamp(s.BlankSheetFormatIndex, 0, 5);
            OrientCombo.SelectedIndex = s.BlankSheetLandscape ? 1 : 0;
            ModeCombo.SelectedIndex = Math.Clamp(s.BlankSheetModeIndex, 0, 3);
            CustomWBox.Text = Math.Clamp(s.BlankSheetCustomWMm, 50, 3000).ToString("0.#", CultureInfo.InvariantCulture);
            CustomHBox.Text = Math.Clamp(s.BlankSheetCustomHMm, 50, 3000).ToString("0.#", CultureInfo.InvariantCulture);
            CopiesBox.Text = Math.Clamp(s.BlankSheetCopies, 1, 50).ToString(CultureInfo.InvariantCulture);

            RefreshPaperSources(PrinterCombo.SelectedValue as string, s.BlankSheetPaperSource);

            _isInitializing = false;
            UpdateUiAndPreview();
        }

        private void PopulatePrinters(string targetPrinter)
        {
            _printers = SolidWorksPrintPipeline.GetInstalledPrinterInfos()
                .Where(p => !p.Name.Equals(SolidWorksPrintPipeline.PdfExportPrinterName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            PrinterCombo.ItemsSource = _printers;

            if (!string.IsNullOrWhiteSpace(targetPrinter) &&
                _printers.Any(p => p.Name.Equals(targetPrinter, StringComparison.OrdinalIgnoreCase)))
            {
                PrinterCombo.SelectedValue = _printers.First(p => p.Name.Equals(targetPrinter, StringComparison.OrdinalIgnoreCase)).Name;
                return;
            }

            string defPrinter = SolidWorksPrintPipeline.GetDefaultPrinter();
            if (!string.IsNullOrWhiteSpace(defPrinter) &&
                _printers.Any(p => p.Name.Equals(defPrinter, StringComparison.OrdinalIgnoreCase)))
            {
                PrinterCombo.SelectedValue = _printers.First(p => p.Name.Equals(defPrinter, StringComparison.OrdinalIgnoreCase)).Name;
            }
            else if (_printers.Count > 0)
            {
                PrinterCombo.SelectedIndex = 0;
            }
        }

        private void RefreshPaperSources(string printerName, string desiredSource)
        {
            var sources = PrinterPaperSourceHelper.GetPaperSourceNamesForPrinter(printerName);
            PaperSourceCombo.ItemsSource = sources;
            if (!string.IsNullOrWhiteSpace(desiredSource) &&
                sources.Any(x => x.Equals(desiredSource, StringComparison.OrdinalIgnoreCase)))
            {
                PaperSourceCombo.SelectedItem = sources.First(x => x.Equals(desiredSource, StringComparison.OrdinalIgnoreCase));
            }
            else if (sources.Count > 0)
            {
                PaperSourceCombo.SelectedIndex = 0;
            }
        }

        private void RefreshPrinters_Click(object sender, RoutedEventArgs e)
        {
            string current = PrinterCombo.SelectedValue as string;
            _isInitializing = true;
            PopulatePrinters(current);
            RefreshPaperSources(PrinterCombo.SelectedValue as string, PaperSourceCombo.SelectedItem as string);
            _isInitializing = false;
            UpdateUiAndPreview();
        }

        private void PrinterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            _isInitializing = true;
            RefreshPaperSources(PrinterCombo.SelectedValue as string, PaperSourceCombo.SelectedItem as string);
            _isInitializing = false;
            SaveState();
            UpdateUiAndPreview();
        }

        private void Inputs_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            SaveState();
            UpdateUiAndPreview();
        }

        private void TextInputs_Changed(object sender, TextChangedEventArgs e)
        {
            if (_isInitializing) return;
            SaveState();
            UpdateUiAndPreview();
        }

        private void PreviewCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RedrawPreview();
        }

        private (string Label, double BaseWMm, double BaseHMm, bool Landscape, double EffWMm, double EffHMm) GetCurrentSheetGeometry()
        {
            int fmtIdx = FormatCombo?.SelectedIndex ?? 3;
            bool landscape = (OrientCombo?.SelectedIndex ?? 0) == 1;

            double baseW, baseH;
            string label;
            if (fmtIdx >= 0 && fmtIdx < StandardFormats.Length)
            {
                var f = StandardFormats[fmtIdx];
                label = f.Name;
                baseW = f.WMm;
                baseH = f.HMm;
            }
            else
            {
                label = Loc.T("swp.blank.format.custom_short");
                baseW = ParseDouble(CustomWBox?.Text, 610.0, 50.0, 3000.0);
                baseH = ParseDouble(CustomHBox?.Text, 1000.0, 50.0, 3000.0);
            }

            double effW = landscape ? baseH : baseW;
            double effH = landscape ? baseW : baseH;
            return (label, baseW, baseH, landscape, effW, effH);
        }

        private int GetCopies()
        {
            if (int.TryParse(CopiesBox?.Text?.Trim(), out int c))
                return Math.Clamp(c, 1, 50);
            return 1;
        }

        private static double ParseDouble(string text, double fallback, double min, double max)
        {
            if (string.IsNullOrWhiteSpace(text)) return fallback;
            string norm = text.Trim().Replace(',', '.');
            if (double.TryParse(norm, NumberStyles.Float, CultureInfo.InvariantCulture, out double val) && !double.IsNaN(val) && !double.IsInfinity(val))
                return Math.Clamp(val, min, max);
            return fallback;
        }

        private void SaveState()
        {
            string printer = PrinterCombo?.SelectedValue as string ?? "";
            int fmtIdx = FormatCombo?.SelectedIndex ?? 3;
            bool landscape = (OrientCombo?.SelectedIndex ?? 0) == 1;
            int modeIdx = ModeCombo?.SelectedIndex ?? 0;
            double customW = ParseDouble(CustomWBox?.Text, 610.0, 50.0, 3000.0);
            double customH = ParseDouble(CustomHBox?.Text, 1000.0, 50.0, 3000.0);
            int copies = GetCopies();
            string src = PaperSourceCombo?.SelectedItem as string ?? "Auto";

            SettingsStore.Update(s =>
            {
                s.BlankSheetPrinterName = printer;
                s.BlankSheetFormatIndex = fmtIdx;
                s.BlankSheetLandscape = landscape;
                s.BlankSheetModeIndex = modeIdx;
                s.BlankSheetCustomWMm = customW;
                s.BlankSheetCustomHMm = customH;
                s.BlankSheetCopies = copies;
                s.BlankSheetPaperSource = src;
            });
        }

        private void UpdateUiAndPreview()
        {
            if (CustomSizePanel == null) return;
            int fmtIdx = FormatCombo.SelectedIndex;
            CustomSizePanel.Visibility = fmtIdx == 5 ? Visibility.Visible : Visibility.Collapsed;

            int modeIdx = ModeCombo.SelectedIndex;
            ModeHintText.Text = modeIdx switch
            {
                0 => Loc.T("swp.blank.hint.corners"),
                1 => Loc.T("swp.blank.hint.border"),
                2 => Loc.T("swp.blank.hint.grid"),
                _ => Loc.T("swp.blank.hint.pure")
            };

            var (label, _, _, _, effW, effH) = GetCurrentSheetGeometry();

            // Smart 24" (610 mm) roll-plotter guidance (e.g. HP DesignJet T120)
            const double Roll24Mm = 610.0;
            if (effW <= Roll24Mm && effH <= Roll24Mm)
            {
                // Fits either way; check if rotated would feed less paper along the roll
                if (effW < effH)
                    RollTipText.Text = Loc.T("swp.blank.roll.can_rotate", effW.ToString("0"), effH.ToString("0"));
                else
                    RollTipText.Text = Loc.T("swp.blank.roll.optimal", effW.ToString("0"), effH.ToString("0"));
            }
            else if (effW <= Roll24Mm)
            {
                RollTipText.Text = Loc.T("swp.blank.roll.fits", effW.ToString("0"), effH.ToString("0"));
            }
            else if (effH <= Roll24Mm)
            {
                RollTipText.Text = Loc.T("swp.blank.roll.rotate_needed", effW.ToString("0"), effH.ToString("0"));
            }
            else
            {
                RollTipText.Text = Loc.T("swp.blank.roll.too_wide", effW.ToString("0"), effH.ToString("0"));
            }

            PreviewDimText.Text = $"{label} — {effW:0.#} × {effH:0.#} mm ({GetCopies()}×)";
            RedrawPreview();
        }

        private void RedrawPreview()
        {
            if (PreviewCanvas == null || PreviewCanvas.ActualWidth < 20 || PreviewCanvas.ActualHeight < 20)
                return;

            PreviewCanvas.Children.Clear();
            var (_, _, _, _, effW, effH) = GetCurrentSheetGeometry();
            int modeIdx = ModeCombo?.SelectedIndex ?? 0;

            double cw = PreviewCanvas.ActualWidth;
            double ch = PreviewCanvas.ActualHeight;
            double pad = 20.0;
            double availW = Math.Max(10, cw - pad * 2);
            double availH = Math.Max(10, ch - pad * 2);

            double scale = Math.Min(availW / effW, availH / effH);
            double sheetW = effW * scale;
            double sheetH = effH * scale;
            double ox = (cw - sheetW) / 2.0;
            double oy = (ch - sheetH) / 2.0;

            // Paper drop shadow
            var shadow = new System.Windows.Shapes.Rectangle
            {
                Width = sheetW,
                Height = sheetH,
                Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(45, 15, 23, 42))
            };
            Canvas.SetLeft(shadow, ox + 3);
            Canvas.SetTop(shadow, oy + 3);
            PreviewCanvas.Children.Add(shadow);

            // White paper sheet
            var sheet = new System.Windows.Shapes.Rectangle
            {
                Width = sheetW,
                Height = sheetH,
                Fill = System.Windows.Media.Brushes.White,
                Stroke = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184)),
                StrokeThickness = 1.2
            };
            Canvas.SetLeft(sheet, ox);
            Canvas.SetTop(sheet, oy);
            PreviewCanvas.Children.Add(sheet);

            double inset = Math.Max(4.0, Math.Min(sheetW, sheetH) * 0.035);
            var markBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 116, 139));
            var gridMinorBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(226, 232, 240));
            var gridMajorBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184));

            if (modeIdx == 0)
            {
                // Corner L-marks preview (slightly enlarged on miniature so clearly visible to user)
                double leg = Math.Clamp(Math.Min(sheetW, sheetH) * 0.06, 5.0, 12.0);
                DrawCornerL(ox + inset, oy + inset, leg, leg, markBrush);
                DrawCornerL(ox + sheetW - inset, oy + inset, -leg, leg, markBrush);
                DrawCornerL(ox + inset, oy + sheetH - inset, leg, -leg, markBrush);
                DrawCornerL(ox + sheetW - inset, oy + sheetH - inset, -leg, -leg, markBrush);
            }
            else if (modeIdx == 1)
            {
                // Thin perimeter cut border
                var borderRect = new System.Windows.Shapes.Rectangle
                {
                    Width = Math.Max(2, sheetW - inset * 2),
                    Height = Math.Max(2, sheetH - inset * 2),
                    Stroke = markBrush,
                    StrokeThickness = 1.0
                };
                Canvas.SetLeft(borderRect, ox + inset);
                Canvas.SetTop(borderRect, oy + inset);
                PreviewCanvas.Children.Add(borderRect);
            }
            else if (modeIdx == 2)
            {
                // 10 mm engineering grid preview
                double stepMm = effW > 600 || effH > 600 ? 50.0 : 20.0;
                double innerL = ox + inset;
                double innerT = oy + inset;
                double innerR = ox + sheetW - inset;
                double innerB = oy + sheetH - inset;

                for (double xMm = stepMm; xMm < effW - 10; xMm += stepMm)
                {
                    double x = ox + xMm * scale;
                    if (x <= innerL || x >= innerR) continue;
                    bool major = Math.Abs(xMm % 100.0) < 0.01;
                    PreviewCanvas.Children.Add(new Line
                    {
                        X1 = x, Y1 = innerT, X2 = x, Y2 = innerB,
                        Stroke = major ? gridMajorBrush : gridMinorBrush,
                        StrokeThickness = major ? 0.8 : 0.5
                    });
                }
                for (double yMm = stepMm; yMm < effH - 10; yMm += stepMm)
                {
                    double y = oy + yMm * scale;
                    if (y <= innerT || y >= innerB) continue;
                    bool major = Math.Abs(yMm % 100.0) < 0.01;
                    PreviewCanvas.Children.Add(new Line
                    {
                        X1 = innerL, Y1 = y, X2 = innerR, Y2 = y,
                        Stroke = major ? gridMajorBrush : gridMinorBrush,
                        StrokeThickness = major ? 0.8 : 0.5
                    });
                }

                var borderRect = new System.Windows.Shapes.Rectangle
                {
                    Width = Math.Max(2, innerR - innerL),
                    Height = Math.Max(2, innerB - innerT),
                    Stroke = gridMajorBrush,
                    StrokeThickness = 0.9
                };
                Canvas.SetLeft(borderRect, innerL);
                Canvas.SetTop(borderRect, innerT);
                PreviewCanvas.Children.Add(borderRect);
            }
        }

        private void DrawCornerL(double x, double y, double dx, double dy, System.Windows.Media.Brush brush)
        {
            PreviewCanvas.Children.Add(new Line { X1 = x, Y1 = y, X2 = x + dx, Y2 = y, Stroke = brush, StrokeThickness = 1.4 });
            PreviewCanvas.Children.Add(new Line { X1 = x, Y1 = y, X2 = x, Y2 = y + dy, Stroke = brush, StrokeThickness = 1.4 });
        }

        private async void Print_Click(object sender, RoutedEventArgs e)
        {
            string printerName = PrinterCombo.SelectedValue as string;
            if (string.IsNullOrWhiteSpace(printerName))
            {
                MessageBox.Show(this, Loc.T("swp.blank.err.noprinter"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveState();
            var (label, baseWMm, baseHMm, landscape, effWMm, effHMm) = GetCurrentSheetGeometry();
            int modeIdx = ModeCombo.SelectedIndex;
            int copies = GetCopies();
            string paperSource = PaperSourceCombo.SelectedItem as string ?? "Auto";

            PrintBtn.IsEnabled = false;
            StatusText.Text = Loc.T("swp.blank.status.sending", label, printerName);

            try
            {
                await Task.Run(() => ExecutePrintJob(printerName, label, baseWMm, baseHMm, landscape, modeIdx, copies, paperSource));
                StatusText.Text = Loc.T("swp.blank.status.done", label, effWMm.ToString("0.#"), effHMm.ToString("0.#"), copies, printerName);
            }
            catch (Exception ex)
            {
                StatusText.Text = Loc.T("swp.blank.status.err", ex.Message);
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                PrintBtn.IsEnabled = true;
            }
        }

        private static void ExecutePrintJob(
            string printerName,
            string formatLabel,
            double baseWMm,
            double baseHMm,
            bool landscape,
            int modeIdx,
            int copies,
            string paperSourceName)
        {
            using var pd = new PrintDocument();
            pd.DocumentName = $"ToolArmory Blank {formatLabel} ({(landscape ? "Landscape" : "Portrait")})";
            pd.PrinterSettings.PrinterName = printerName;

            if (!pd.PrinterSettings.IsValid)
                throw new InvalidOperationException(Loc.T("swp.blank.err.invalid_printer", printerName));

            pd.PrinterSettings.Copies = (short)Math.Clamp(copies, 1, 50);
            pd.OriginAtMargins = false;

            // Match native printer PaperSize within 3.5 mm tolerance, otherwise build custom hundredths-of-inch PaperSize
            PaperSize matched = FindMatchingPaperSize(pd.PrinterSettings, baseWMm, baseHMm, out bool matchedSwapped);
            if (matched != null)
            {
                pd.DefaultPageSettings.PaperSize = matched;
                pd.DefaultPageSettings.Landscape = matchedSwapped ? !landscape : landscape;
            }
            else
            {
                int wHundredths = (int)Math.Round(baseWMm / 0.254);
                int hHundredths = (int)Math.Round(baseHMm / 0.254);
                pd.DefaultPageSettings.PaperSize = new PaperSize($"Custom_{formatLabel}", wHundredths, hHundredths);
                pd.DefaultPageSettings.Landscape = landscape;
            }

            if (!string.IsNullOrWhiteSpace(paperSourceName) &&
                !paperSourceName.Equals("Auto", StringComparison.OrdinalIgnoreCase))
            {
                foreach (PaperSource ps in pd.PrinterSettings.PaperSources)
                {
                    if (string.Equals(ps.SourceName?.Trim(), paperSourceName.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        pd.DefaultPageSettings.PaperSource = ps;
                        break;
                    }
                }
            }

            pd.PrintPage += (_, args) =>
            {
                DrawSheetPage(args, modeIdx);
                args.HasMorePages = false;
            };

            pd.Print();
        }

        private static PaperSize FindMatchingPaperSize(PrinterSettings settings, double targetWMm, double targetHMm, out bool swapped)
        {
            swapped = false;
            const double tolMm = 3.5;

            PaperSize bestDirect = null;
            double bestDirectErr = double.MaxValue;
            PaperSize bestSwapped = null;
            double bestSwappedErr = double.MaxValue;

            foreach (PaperSize ps in settings.PaperSizes)
            {
                double wMm = ps.Width * 0.254;
                double hMm = ps.Height * 0.254;

                double errDirect = Math.Abs(wMm - targetWMm) + Math.Abs(hMm - targetHMm);
                if (Math.Abs(wMm - targetWMm) <= tolMm && Math.Abs(hMm - targetHMm) <= tolMm && errDirect < bestDirectErr)
                {
                    bestDirectErr = errDirect;
                    bestDirect = ps;
                }

                double errSwap = Math.Abs(wMm - targetHMm) + Math.Abs(hMm - targetWMm);
                if (Math.Abs(wMm - targetHMm) <= tolMm && Math.Abs(hMm - targetWMm) <= tolMm && errSwap < bestSwappedErr)
                {
                    bestSwappedErr = errSwap;
                    bestSwapped = ps;
                }
            }

            if (bestDirect != null)
            {
                swapped = false;
                return bestDirect;
            }
            if (bestSwapped != null)
            {
                swapped = true;
                return bestSwapped;
            }
            return null;
        }

        private static void DrawSheetPage(PrintPageEventArgs e, int modeIdx)
        {
            if (modeIdx == 3)
                return; // Strictly blank (zero ink)

            var g = e.Graphics;
            if (g == null) return;

            g.PageUnit = GraphicsUnit.Millimeter;

            float pageW = e.PageBounds.Width * 0.254f;
            float pageH = e.PageBounds.Height * 0.254f;
            float hardX = Math.Max(0f, e.PageSettings.HardMarginX * 0.254f);
            float hardY = Math.Max(0f, e.PageSettings.HardMarginY * 0.254f);

            // Place marks safely inside physical printable area so plotter never clips them
            float insetX = Math.Max(6.0f, hardX + 1.5f);
            float insetY = Math.Max(6.0f, hardY + 1.5f);
            float left = insetX;
            float top = insetY;
            float right = Math.Max(left + 10f, pageW - insetX);
            float bottom = Math.Max(top + 10f, pageH - insetY);

            if (modeIdx == 0)
            {
                // Tiny faint corner L-ticks: near-zero ink, virtually invisible, guarantees full sheet feed on HP T120
                using var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(200, 200, 200), 0.25f);
                const float leg = 3.5f;

                // Top-left
                g.DrawLine(pen, left, top, left + leg, top);
                g.DrawLine(pen, left, top, left, top + leg);
                // Top-right
                g.DrawLine(pen, right, top, right - leg, top);
                g.DrawLine(pen, right, top, right, top + leg);
                // Bottom-left
                g.DrawLine(pen, left, bottom, left + leg, bottom);
                g.DrawLine(pen, left, bottom, left, bottom - leg);
                // Bottom-right
                g.DrawLine(pen, right, bottom, right - leg, bottom);
                g.DrawLine(pen, right, bottom, right, bottom - leg);
            }
            else if (modeIdx == 1)
            {
                // Thin perimeter cut border
                using var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(180, 180, 180), 0.25f);
                g.DrawRectangle(pen, left, top, right - left, bottom - top);
            }
            else if (modeIdx == 2)
            {
                // 10x10 mm sketch grid (major lines every 50 mm)
                using var minorPen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(224, 228, 234), 0.15f);
                using var majorPen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(190, 198, 210), 0.25f);

                for (float x = left + 10f; x < right - 0.5f; x += 10f)
                {
                    int idx = (int)Math.Round((x - left) / 10f);
                    g.DrawLine(idx % 5 == 0 ? majorPen : minorPen, x, top, x, bottom);
                }
                for (float y = top + 10f; y < bottom - 0.5f; y += 10f)
                {
                    int idx = (int)Math.Round((y - top) / 10f);
                    g.DrawLine(idx % 5 == 0 ? majorPen : minorPen, left, y, right, y);
                }
                g.DrawRectangle(majorPen, left, top, right - left, bottom - top);
            }
        }
    }
}
