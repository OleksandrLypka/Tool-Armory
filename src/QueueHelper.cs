using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ToolArmory
{
    /// <summary>
    /// Shared folder-group manipulation, thumbnail lazy-loading, and JSON queue file persistence
    /// used by both SolidWorksPrintWindow and SolidWorksDxfExportWindow.
    /// </summary>
    internal static class QueueHelper
    {
        /// <summary>
        /// Subscribes to collection additions/removals and item PropertyChanged events for a specific selection property,
        /// invoking <paramref name="onChanged"/> whenever the selected count or total item count changes.
        /// </summary>
        public static void TrackSelectionChanges<T>(
            ObservableCollection<T> collection,
            string selectionPropertyName,
            Action onChanged) where T : INotifyPropertyChanged
        {
            if (collection == null || onChanged == null) return;

            var tracked = new HashSet<T>();
            PropertyChangedEventHandler itemHandler = (_, args) =>
            {
                if (string.IsNullOrEmpty(args.PropertyName) ||
                    string.Equals(args.PropertyName, selectionPropertyName, StringComparison.Ordinal))
                {
                    onChanged();
                }
            };

            void Attach(T item)
            {
                if (item != null && tracked.Add(item))
                    item.PropertyChanged += itemHandler;
            }

            void Detach(T item)
            {
                if (item != null && tracked.Remove(item))
                    item.PropertyChanged -= itemHandler;
            }

            foreach (var item in collection)
                Attach(item);

            collection.CollectionChanged += (_, e) =>
            {
                if (e.Action == NotifyCollectionChangedAction.Reset)
                {
                    foreach (var old in tracked.ToList())
                        old.PropertyChanged -= itemHandler;
                    tracked.Clear();
                    foreach (var item in collection)
                        Attach(item);
                }
                else
                {
                    if (e.OldItems != null)
                        foreach (T old in e.OldItems) Detach(old);
                    if (e.NewItems != null)
                        foreach (T added in e.NewItems) Attach(added);
                }
                onChanged();
            };
        }

        public static bool MoveFolderGroup<T>(
            ObservableCollection<T> collection,
            Func<T, string> getFolder,
            Action<T, int> setIndex,
            string folder,
            int direction)
        {
            if (collection == null || string.IsNullOrEmpty(folder)) return false;

            var folders = new List<string>();
            foreach (var item in collection)
            {
                string f = getFolder(item);
                if (!folders.Contains(f, StringComparer.OrdinalIgnoreCase))
                    folders.Add(f);
            }

            int idx = folders.FindIndex(f => string.Equals(f, folder, StringComparison.OrdinalIgnoreCase));
            int newIdx = idx + direction;
            if (idx < 0 || newIdx < 0 || newIdx >= folders.Count) return false;

            (folders[idx], folders[newIdx]) = (folders[newIdx], folders[idx]);

            var reordered = new List<T>(collection.Count);
            foreach (string f in folders)
                reordered.AddRange(collection.Where(x => string.Equals(getFolder(x), f, StringComparison.OrdinalIgnoreCase)));

            collection.Clear();
            for (int i = 0; i < reordered.Count; i++)
            {
                setIndex(reordered[i], i + 1);
                collection.Add(reordered[i]);
            }
            return true;
        }

        public static void SetFolderEnabled<T>(
            IEnumerable<T> items,
            Func<T, string> getFolder,
            Action<T, bool> setEnabled,
            string folder,
            bool enabled)
        {
            foreach (var item in items.Where(x => string.Equals(getFolder(x), folder, StringComparison.OrdinalIgnoreCase)))
                setEnabled(item, enabled);
        }

        public static int RemoveFolder<T>(
            ObservableCollection<T> collection,
            Func<T, string> getFolder,
            Action<T, int> setIndex,
            string folder)
        {
            var toRemove = collection.Where(x => string.Equals(getFolder(x), folder, StringComparison.OrdinalIgnoreCase)).ToList();
            if (toRemove.Count == 0) return 0;

            foreach (var item in toRemove)
                collection.Remove(item);

            for (int i = 0; i < collection.Count; i++)
                setIndex(collection[i], i + 1);

            return toRemove.Count;
        }

        public static async Task LoadThumbnailsAsync<T>(
            IEnumerable<T> items,
            Func<T, BitmapSource> getThumb,
            Func<T, string> getPath,
            Action<T, BitmapSource> setThumb,
            int sizePx = 96)
        {
            foreach (var item in items)
            {
                if (getThumb(item) != null) continue;
                string path = getPath(item);
                if (string.IsNullOrWhiteSpace(path)) continue;

                var bmp = await Task.Run(() => SolidWorksThumbnailHelper.GetThumbnail(path, sizePx));
                if (bmp != null)
                    setThumb(item, bmp);
            }
        }

        public static void SaveQueueToFile<T>(IReadOnlyList<T> data, string filePath)
        {
            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(filePath, json, Encoding.UTF8);
        }

        public static List<T> LoadQueueFromFile<T>(string filePath)
        {
            string json = File.ReadAllText(filePath, Encoding.UTF8);
            return JsonSerializer.Deserialize<List<T>>(json);
        }

        public static bool ConfirmDelete(System.Windows.Window owner, string message)
        {
            return System.Windows.MessageBox.Show(
                owner,
                message,
                Loc.T("common.confirm_del"),
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Question) == System.Windows.MessageBoxResult.Yes;
        }

        /// <summary>
        /// Collapses or expands every folder group row in a grouped DataGrid whose GroupItem template
        /// contains a ToggleButton named "FolderExpandToggle".
        /// </summary>
        public static void SetAllFolderGroupsExpanded(DependencyObject root, bool expanded)
        {
            if (root == null) return;
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is ToggleButton tb && tb.Name == "FolderExpandToggle")
                {
                    tb.IsChecked = expanded;
                }
                else
                {
                    SetAllFolderGroupsExpanded(child, expanded);
                }
            }
        }

        /// <summary>
        /// Splits a user-entered exclude mask ("old; archive, backup") into clean lowercase tokens.
        /// </summary>
        public static string[] ParseExcludeTokens(string mask)
        {
            if (string.IsNullOrWhiteSpace(mask)) return Array.Empty<string>();
            return mask
                .Split(new[] { ';', ',', '|', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Trim().Trim('*'))
                .Where(t => t.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        /// <summary>
        /// Returns true if the full path or file name contains any exclude token (case-insensitive).
        /// </summary>
        public static bool IsExcludedByMask(string fullPath, string[] excludeTokens)
        {
            if (excludeTokens == null || excludeTokens.Length == 0 || string.IsNullOrWhiteSpace(fullPath))
                return false;
            foreach (string token in excludeTokens)
            {
                if (fullPath.Contains(token, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Collects .SLDDRW and/or .PDF files from folders honoring file-type mode, deduplication priority,
        /// temp-file filtering (~$), and user exclude mask.
        /// Modes: 0=All, 1=SLDDRW only, 2=PDF only, 3=Dedup prefer PDF, 4=Dedup prefer SLDDRW.
        /// </summary>
        public static List<string> CollectPrintFiles(
            IEnumerable<string> folders,
            SearchOption searchOption,
            int folderFileMode,
            string excludeMask)
        {
            var tokens = ParseExcludeTokens(excludeMask);
            bool wantSlddrw = folderFileMode != 2;
            bool wantPdf = folderFileMode != 1;

            var slddrwList = new List<string>();
            var pdfList = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var enumOpts = new EnumerationOptions
            {
                RecurseSubdirectories = searchOption == SearchOption.AllDirectories,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint
            };

            foreach (string folder in folders)
            {
                if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) continue;

                if (wantSlddrw)
                {
                    foreach (string f in Directory.EnumerateFiles(folder, "*.slddrw", enumOpts))
                    {
                        if (Path.GetFileName(f).StartsWith("~$", StringComparison.OrdinalIgnoreCase)) continue;
                        if (IsExcludedByMask(f, tokens)) continue;
                        if (seen.Add(f)) slddrwList.Add(f);
                    }
                }

                if (wantPdf)
                {
                    foreach (string f in Directory.EnumerateFiles(folder, "*.pdf", enumOpts))
                    {
                        if (Path.GetFileName(f).StartsWith("~$", StringComparison.OrdinalIgnoreCase)) continue;
                        if (IsExcludedByMask(f, tokens)) continue;
                        if (seen.Add(f)) pdfList.Add(f);
                    }
                }
            }

            if (folderFileMode == 3) // No duplicates — prefer PDF
            {
                var pdfKeys = new HashSet<string>(
                    pdfList.Select(MakeStemKey),
                    StringComparer.OrdinalIgnoreCase);
                var result = new List<string>(pdfList.Count + slddrwList.Count);
                result.AddRange(pdfList);
                foreach (string f in slddrwList)
                {
                    if (!pdfKeys.Contains(MakeStemKey(f)))
                        result.Add(f);
                }
                return result;
            }

            if (folderFileMode == 4) // No duplicates — prefer SLDDRW
            {
                var drwKeys = new HashSet<string>(
                    slddrwList.Select(MakeStemKey),
                    StringComparer.OrdinalIgnoreCase);
                var result = new List<string>(slddrwList.Count + pdfList.Count);
                result.AddRange(slddrwList);
                foreach (string f in pdfList)
                {
                    if (!drwKeys.Contains(MakeStemKey(f)))
                        result.Add(f);
                }
                return result;
            }

            var all = new List<string>(slddrwList.Count + pdfList.Count);
            all.AddRange(slddrwList);
            all.AddRange(pdfList);
            return all;
        }

        private static string MakeStemKey(string fullPath)
        {
            string dir = Path.GetDirectoryName(fullPath) ?? "";
            string stem = Path.GetFileNameWithoutExtension(fullPath) ?? "";
            return dir + "|" + stem;
        }

        /// <summary>
        /// Live queue text search supporting multiple space-separated terms and "-term" exclusion.
        /// </summary>
        public static bool MatchesSearch(string query, params string[] fields)
        {
            if (string.IsNullOrWhiteSpace(query)) return true;
            var terms = query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in terms)
            {
                bool negate = raw.StartsWith("-") && raw.Length > 1;
                string term = negate ? raw.Substring(1) : raw;
                bool matched = false;
                if (fields != null)
                {
                    foreach (string f in fields)
                    {
                        if (!string.IsNullOrEmpty(f) && f.Contains(term, StringComparison.OrdinalIgnoreCase))
                        {
                            matched = true;
                            break;
                        }
                    }
                }
                if (negate && matched) return false;
                if (!negate && !matched) return false;
            }
            return true;
        }
    }
}
