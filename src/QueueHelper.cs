using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace ToolArmory
{
    /// <summary>
    /// Shared folder-group manipulation, thumbnail lazy-loading, and JSON queue file persistence
    /// used by both SolidWorksPrintWindow and SolidWorksDxfExportWindow.
    /// </summary>
    internal static class QueueHelper
    {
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
                "Підтвердження видалення",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Question) == System.Windows.MessageBoxResult.Yes;
        }
    }
}
