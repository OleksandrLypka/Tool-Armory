using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace ToolArmory
{
    /// <summary>
    /// Extracts Windows Shell thumbnails (Explorer previews) for SolidWorks files (.SLDPRT, .SLDDRW, .SLDASM)
    /// without requiring SolidWorks to be running.
    /// </summary>
    public static class SolidWorksThumbnailHelper
    {
        private static readonly object CacheLock = new();
        private static readonly Dictionary<string, (DateTime WriteTimeUtc, int SizePx, BitmapSource Image)> Cache = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, BitmapSource> IconCache = new(StringComparer.OrdinalIgnoreCase);

        private const uint SHGFI_ICON = 0x000000100;
        private const uint SHGFI_SMALLICON = 0x000000001;
        private const uint SHGFI_USEFILEATTRIBUTES = 0x000000010;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static BitmapSource GetFileIcon(string filePathOrExt)
        {
            if (string.IsNullOrWhiteSpace(filePathOrExt)) return null;
            string ext = Path.GetExtension(filePathOrExt);
            if (string.IsNullOrWhiteSpace(ext)) ext = filePathOrExt;

            lock (CacheLock)
            {
                if (IconCache.TryGetValue(ext, out var cached))
                    return cached;
            }

            try
            {
                var shinfo = new SHFILEINFO();
                uint flags = SHGFI_ICON | SHGFI_SMALLICON | SHGFI_USEFILEATTRIBUTES;
                IntPtr res = SHGetFileInfo("dummy" + ext, FILE_ATTRIBUTE_NORMAL, ref shinfo, (uint)Marshal.SizeOf(shinfo), flags);
                if (res != IntPtr.Zero && shinfo.hIcon != IntPtr.Zero)
                {
                    try
                    {
                        var src = Imaging.CreateBitmapSourceFromHIcon(shinfo.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                        src.Freeze();
                        lock (CacheLock)
                        {
                            IconCache[ext] = src;
                        }
                        return src;
                    }
                    finally
                    {
                        DestroyIcon(shinfo.hIcon);
                    }
                }
            }
            catch { }
            return null;
        }

        [Flags]
        private enum SIIGBF
        {
            SIIGBF_RESIZETOFIT = 0x00,
            SIIGBF_BIGGERSIZEOK = 0x01,
            SIIGBF_MEMORYONLY = 0x02,
            SIIGBF_ICONONLY = 0x04,
            SIIGBF_THUMBNAILONLY = 0x08,
            SIIGBF_INCACHEONLY = 0x10
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE
        {
            public int cx;
            public int cy;
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
        private interface IShellItemImageFactory
        {
            [PreserveSig]
            int GetImage(SIZE size, SIIGBF flags, out IntPtr phbm);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName(
            string pszPath,
            IntPtr pbc,
            ref Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory ppv);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(IntPtr hObject);

        public static BitmapSource GetThumbnail(string filePath, int sizePx = 128)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return null;

            DateTime writeTime;
            try
            {
                writeTime = File.GetLastWriteTimeUtc(filePath);
            }
            catch
            {
                return null;
            }

            string cacheKey = $"{filePath}|{sizePx}";
            lock (CacheLock)
            {
                if (Cache.TryGetValue(cacheKey, out var cached) && cached.WriteTimeUtc == writeTime && cached.SizePx == sizePx)
                    return cached.Image;
            }

            BitmapSource bmp = null;
            if (filePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                bmp = PdfPrintHelper.RenderPageToBitmap(filePath, 0, (uint)sizePx);

            if (bmp == null)
                bmp = ExtractShellThumbnail(filePath, sizePx, SIIGBF.SIIGBF_THUMBNAILONLY | SIIGBF_BIGGERSIZEOK_FIX());
            if (bmp == null)
                bmp = ExtractShellThumbnail(filePath, sizePx, SIIGBF.SIIGBF_RESIZETOFIT | SIIGBF.SIIGBF_BIGGERSIZEOK);

            if (bmp != null)
            {
                lock (CacheLock)
                {
                    if (Cache.Count > 500)
                        Cache.Clear();
                    Cache[cacheKey] = (writeTime, sizePx, bmp);
                }
            }

            return bmp;
        }

        private static SIIGBF SIIGBF_BIGGERSIZEOK_FIX() => SIIGBF.SIIGBF_BIGGERSIZEOK;

        private static BitmapSource ExtractShellThumbnail(string filePath, int sizePx, SIIGBF flags)
        {
            IntPtr hBitmap = IntPtr.Zero;
            try
            {
                Guid iid = new("bcc18b79-ba16-442f-80c4-8a59c30c463b");
                int hr = SHCreateItemFromParsingName(filePath, IntPtr.Zero, ref iid, out IShellItemImageFactory factory);
                if (hr != 0 || factory == null)
                    return null;

                var sz = new SIZE { cx = sizePx, cy = sizePx };
                hr = factory.GetImage(sz, flags, out hBitmap);
                if (hr != 0 || hBitmap == IntPtr.Zero)
                    return null;

                var src = Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap,
                    IntPtr.Zero,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                src.Freeze();
                return src;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (hBitmap != IntPtr.Zero)
                    DeleteObject(hBitmap);
            }
        }
    }
}
