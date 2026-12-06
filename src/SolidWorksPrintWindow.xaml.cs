using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class SolidWorksPrintWindow : Window
    {
        private readonly ObservableCollection<PrintJobItem> _queue = new();
        private readonly List<PrintPreset> _presets = new();
        private CancellationTokenSource _cts;
        private bool _isBusy;

        public List<PrinterDisplayItem> PrinterInfos { get; private set; }
        public List<string> InstalledPrinters => PrinterInfos.Select(p => p.Name).ToList();
        public string[] PaperSizes => SolidWorksPrintPipeline.PaperSizes;
        public string[] PaperSources => SolidWorksPrintPipeline.PaperSources;
        public string[] Orientations => SolidWorksPrintPipeline.Orientations;

        public SolidWorksPrintWindow()
        {
            PrinterInfos = SolidWorksPrintPipeline.GetInstalledPrinterInfos();

            InitializeComponent();
            Title = Loc.T("win.print.title");
            DataContext = this;
            QueueGrid.ItemsSource = _queue;

            PresetPrinterCombo.ItemsSource = PrinterInfos;
            string defPrinter = SolidWorksPrintPipeline.GetDefaultPrinter();
            if (!string.IsNullOrEmpty(defPrinter) && PrinterInfos.Any(p => p.Name == defPrinter))
                PresetPrinterCombo.SelectedValue = defPrinter;
            else if (PrinterInfos.Count > 0)
                PresetPrinterCombo.SelectedIndex = 0;

            PresetPaperCombo.ItemsSource = PaperSizes;
            PresetPaperCombo.SelectedIndex = 0;

            RefreshPresetPaperSources(PresetPrinterCombo.SelectedValue as string, "Auto");

            PresetOrientCombo.ItemsSource = Orientations;
            PresetOrientCombo.SelectedIndex = 0;

            LoadPresets();
            LoadSavedQueue();
            ApplyFolderGrouping();

            Closing += (_, _) => SaveQueue();
        }

        private void LoadPresets()
        {
            var s = SettingsStore.Load();
            _presets.Clear();
            if (s.HasInitializedPrintPresets || (s.PrintPresets != null && s.PrintPresets.Count > 0))
            {
                if (s.PrintPresets != null)
                    _presets.AddRange(s.PrintPresets);
                if (!s.HasInitializedPrintPresets)
                    PersistPresets();
            }
            else
            {
                string defPrinter = SolidWorksPrintPipeline.GetDefaultPrinter();
                _presets.Add(new PrintPreset { Name = "А4 Альбомна (Fit)", PrinterName = defPrinter, PaperSize = "A4", Orientation = "Альбомна", ScaleToFit = true, Copies = 1 });
                _presets.Add(new PrintPreset { Name = "А3 Альбомна (Fit)", PrinterName = defPrinter, PaperSize = "A3", Orientation = "Альбомна", ScaleToFit = true, Copies = 1 });
                _presets.Add(new PrintPreset { Name = "PDF А4 Альбомна", PrinterName = SolidWorksPrintPipeline.PdfExportPrinterName, PaperSize = "A4", Orientation = "Альбомна", ScaleToFit = true, Copies = 1 });
                PersistPresets();
            }
            RefreshPresetCombo(0);
        }

        private void RefreshPresetCombo(int selectIdx)
        {
            PresetCombo.ItemsSource = null;
            PresetCombo.ItemsSource = _presets.Select(p => p.Name).ToList();
            if (_presets.Count > 0)
                PresetCombo.SelectedIndex = Math.Clamp(selectIdx, 0, _presets.Count - 1);
            else
                PresetCombo.SelectedIndex = -1;
        }

        private void PersistPresets()
        {
            SettingsStore.Update(s =>
            {
                s.HasInitializedPrintPresets = true;
                s.PrintPresets = new List<PrintPreset>(_presets);
            });
        }

        private void LoadSavedQueue()
        {
            var s = SettingsStore.Load();
            PdfOutputFolderBox.Text = s.PrintPdfOutputFolder ?? "";
            _queue.Clear();
            if (s.PrintQueue != null && s.PrintQueue.Count > 0)
            {
                int idx = 1;
                foreach (var saved in s.PrintQueue)
                {
                    if (string.IsNullOrWhiteSpace(saved.FilePath)) continue;
                    bool exists = File.Exists(saved.FilePath);
                    _queue.Add(new PrintJobItem
                    {
                        Index = idx++,
                        IsEnabled = saved.IsEnabled,
                        FileName = Path.GetFileName(saved.FilePath),
                        FilePath = saved.FilePath,
                        PresetName = string.IsNullOrWhiteSpace(saved.PresetName) ? "Власний" : saved.PresetName,
                        PrinterName = saved.PrinterName ?? "",
                        PaperSize = string.IsNullOrWhiteSpace(saved.PaperSize) ? "Auto" : saved.PaperSize,
                        PaperSource = string.IsNullOrWhiteSpace(saved.PaperSource) ? "Auto" : saved.PaperSource,
                        Orientation = string.IsNullOrWhiteSpace(saved.Orientation) ? "Auto" : saved.Orientation,
                        ScaleToFit = saved.ScaleToFit,
                        Copies = Math.Max(1, saved.Copies),
                        StatusText = exists ? "Очікує (збережено)" : "✖ Файл не знайдено"
                    });
                }
            }
        }

        private void SaveQueue()
        {
            string pdfDir = PdfOutputFolderBox?.Text?.Trim() ?? "";
            var saved = _queue.Select(q => new SavedPrintQueueItem
            {
                FilePath = q.FilePath,
                IsEnabled = q.IsEnabled,
                PresetName = q.PresetName,
                PrinterName = q.PrinterName,
                PaperSize = q.PaperSize,
                PaperSource = q.PaperSource,
                Orientation = q.Orientation,
                ScaleToFit = q.ScaleToFit,
                Copies = q.Copies
            }).ToList();

            SettingsStore.Update(s =>
            {
                s.PrintPdfOutputFolder = pdfDir;
                s.PrintQueue = saved;
            });
        }

        private void PresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int idx = PresetCombo.SelectedIndex;
            if (idx < 0 || idx >= _presets.Count) return;
            var p = _presets[idx];
            PresetNameBox.Text = p.Name;
            if (!string.IsNullOrWhiteSpace(p.PrinterName) && PrinterInfos.Any(pr => pr.Name.Equals(p.PrinterName, StringComparison.OrdinalIgnoreCase)))
                PresetPrinterCombo.SelectedValue = p.PrinterName;
            PresetPaperCombo.SelectedItem = PaperSizes.Contains(p.PaperSize) ? p.PaperSize : "Auto";
            RefreshPresetPaperSources(PresetPrinterCombo.SelectedValue as string, p.PaperSource);
            PresetOrientCombo.SelectedItem = Orientations.Contains(p.Orientation) ? p.Orientation : "Auto";
            PresetScaleFitCheck.IsChecked = p.ScaleToFit;
            PresetCopiesBox.Text = Math.Max(1, p.Copies).ToString();
        }

        private void PresetPrinterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            string currentSource = PresetPaperSourceCombo.SelectedItem as string ?? "Auto";
            RefreshPresetPaperSources(PresetPrinterCombo.SelectedValue as string, currentSource);
        }

        private void RefreshPrinters_Click(object sender, RoutedEventArgs e)
        {
            string selected = PresetPrinterCombo.SelectedValue as string;
            PrinterInfos = SolidWorksPrintPipeline.GetInstalledPrinterInfos();
            PresetPrinterCombo.ItemsSource = PrinterInfos;
            if (!string.IsNullOrWhiteSpace(selected) && PrinterInfos.Any(p => p.Name.Equals(selected, StringComparison.OrdinalIgnoreCase)))
                PresetPrinterCombo.SelectedValue = selected;
            else if (PrinterInfos.Count > 0)
                PresetPrinterCombo.SelectedIndex = 0;

            QueueGrid.Items.Refresh();
            StatusText.Text = "Статуси принтерів оновлено.";
        }

        private void RefreshPresetPaperSources(string printerName, string preferredSource)
        {
            var sources = PrinterPaperSourceHelper.GetPaperSourceNamesForPrinter(printerName);
            PresetPaperSourceCombo.ItemsSource = sources;
            if (!string.IsNullOrWhiteSpace(preferredSource) && sources.Contains(preferredSource, StringComparer.OrdinalIgnoreCase))
                PresetPaperSourceCombo.SelectedItem = sources.First(s => s.Equals(preferredSource, StringComparison.OrdinalIgnoreCase));
            else
                PresetPaperSourceCombo.SelectedIndex = 0;
        }

        private PrintPreset ReadPresetFromForm()
        {
            string name = PresetNameBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name)) name = "Пресет " + (_presets.Count + 1);
            int copies = int.TryParse(PresetCopiesBox.Text?.Trim(), out int c) ? Math.Max(1, c) : 1;

            return new PrintPreset
            {
                Name = name,
                PrinterName = PresetPrinterCombo.SelectedValue as string ?? "",
                PaperSize = PresetPaperCombo.SelectedItem as string ?? "Auto",
                PaperSource = PresetPaperSourceCombo.SelectedItem as string ?? "Auto",
                Orientation = PresetOrientCombo.SelectedItem as string ?? "Auto",
                ScaleToFit = PresetScaleFitCheck.IsChecked == true,
                Copies = copies
            };
        }

        private void SavePreset_Click(object sender, RoutedEventArgs e)
        {
            var preset = ReadPresetFromForm();
            int existingIdx = _presets.FindIndex(p => p.Name.Equals(preset.Name, StringComparison.OrdinalIgnoreCase));
            if (existingIdx >= 0)
            {
                _presets[existingIdx] = preset;
                RefreshPresetCombo(existingIdx);
            }
            else
            {
                _presets.Add(preset);
                RefreshPresetCombo(_presets.Count - 1);
            }
            PersistPresets();
            StatusText.Text = $"Пресет «{preset.Name}» збережено.";
        }

        private void DeletePreset_Click(object sender, RoutedEventArgs e)
        {
            int idx = PresetCombo.SelectedIndex;
            if (idx < 0 || idx >= _presets.Count) return;
            string name = _presets[idx].Name;
            if (!QueueHelper.ConfirmDelete(this, $"Видалити пресет «{name}»?")) return;
            _presets.RemoveAt(idx);
            RefreshPresetCombo(Math.Max(0, idx - 1));
            if (_presets.Count == 0)
                PresetNameBox.Text = "";
            PersistPresets();
            StatusText.Text = $"Пресет «{name}» видалено.";
        }

        private void UpdateMatchingPreset_Click(object sender, RoutedEventArgs e)
        {
            var preset = ReadPresetFromForm();
            int updated = 0;
            foreach (var item in _queue)
            {
                if (string.Equals(item.PresetName, preset.Name, StringComparison.OrdinalIgnoreCase))
                {
                    item.ApplyPreset(preset);
                    updated++;
                }
            }
            StatusText.Text = updated > 0
                ? $"Оновлено {updated} рядків із пресетом «{preset.Name}»."
                : $"У черзі немає рядків із пресетом «{preset.Name}». Натисніть «Застосувати до виділених» або «Застосувати до всіх».";
        }

        private void ApplyToSelected_Click(object sender, RoutedEventArgs e)
        {
            var preset = ReadPresetFromForm();
            var selected = QueueGrid.SelectedItems.OfType<PrintJobItem>().ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, "Виділіть один або кілька рядків у таблиці черги.", "Виділення", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            foreach (var item in selected)
                item.ApplyPreset(preset);
            StatusText.Text = $"Пресет «{preset.Name}» застосовано до {selected.Count} файлів.";
        }

        private void ApplyToAll_Click(object sender, RoutedEventArgs e)
        {
            var preset = ReadPresetFromForm();
            foreach (var item in _queue)
                item.ApplyPreset(preset);
            StatusText.Text = $"Пресет «{preset.Name}» застосовано до всіх файлів ({_queue.Count}).";
        }

        private void AddFiles_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Оберіть креслення SolidWorks (.SLDDRW) або готові PDF",
                Filter = "Креслення та PDF (*.slddrw;*.pdf)|*.slddrw;*.pdf|SolidWorks Drawing (*.slddrw)|*.slddrw|PDF документи (*.pdf)|*.pdf|Усі файли (*.*)|*.*",
                Multiselect = true
            };
            if (dlg.ShowDialog(this) == true)
                AddPathsToQueue(dlg.FileNames);
        }

        private void AddFolder_Click(object sender, RoutedEventArgs e)
        {
            var s = SettingsStore.Load();
            var dlg = new OpenFolderDialog
            {
                Title = "Оберіть папку(и) з кресленнями (.SLDDRW / .PDF)",
                InitialDirectory = Directory.Exists(s.PrintLastFolder) ? s.PrintLastFolder : "",
                Multiselect = true
            };
            if (dlg.ShowDialog(this) != true) return;

            string[] folders = dlg.FolderNames != null && dlg.FolderNames.Length > 0
                ? dlg.FolderNames
                : new[] { dlg.FolderName };

            if (folders.Length > 0)
                SettingsStore.Update(st => st.PrintLastFolder = folders[0]);

            var opt = IncludeSubfoldersCheck.IsChecked == true ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            bool includePdf = IncludePdfInFolderCheck.IsChecked == true;
            var files = new List<string>();
            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder)) continue;
                files.AddRange(Directory.EnumerateFiles(folder, "*.slddrw", opt)
                    .Where(f => !Path.GetFileName(f).StartsWith("~$", StringComparison.OrdinalIgnoreCase)));
                if (includePdf)
                {
                    files.AddRange(Directory.EnumerateFiles(folder, "*.pdf", opt));
                }
            }
            AddPathsToQueue(files);
        }

        private async void AddFromAssembly_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;

            string asmPath = "";
            string activeAsm = SolidWorksDxfExporter.TryGetActiveAssemblyPath();
            if (!string.IsNullOrWhiteSpace(activeAsm))
            {
                var res = MessageBox.Show(this,
                    $"Знайдено відкриту збірку:\n{activeAsm}\n\nШукати креслення для її деталей? (Ні — обрати інший файл .SLDASM)",
                    "Креслення зі збірки",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);
                if (res == MessageBoxResult.Cancel) return;
                if (res == MessageBoxResult.Yes) asmPath = activeAsm;
            }

            if (string.IsNullOrWhiteSpace(asmPath))
            {
                var s = SettingsStore.Load();
                var dlg = new OpenFileDialog
                {
                    Title = "Оберіть збірку SolidWorks (.SLDASM)",
                    Filter = "SolidWorks Assembly (*.sldasm)|*.sldasm|Усі файли (*.*)|*.*",
                    InitialDirectory = Directory.Exists(s.PrintLastFolder) ? s.PrintLastFolder : ""
                };
                if (dlg.ShowDialog(this) != true) return;
                asmPath = dlg.FileName;
            }

            bool launchSw = LaunchSwCheck.IsChecked == true;
            var extraFolders = new List<string>();
            var settings = SettingsStore.Load();
            if (!string.IsNullOrWhiteSpace(settings.PrintLastFolder))
                extraFolders.Add(settings.PrintLastFolder);

            SetBusy(true, "Пошук креслень (.SLDDRW) для деталей збірки…");
            try
            {
                var found = await Task.Run(() =>
                    SolidWorksPrintPipeline.CollectDrawingsFromAssembly(asmPath, launchSw, extraFolders));
                AddPathsToQueue(found);
                StatusText.Text = $"Зі збірки знайдено креслень: {found.Count}. Усього в черзі: {_queue.Count}.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Пошук зі збірки", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private void AddOpenDrawings_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var preset = ReadPresetFromForm();
                string defPrinter = !string.IsNullOrWhiteSpace(preset.PrinterName)
                    ? preset.PrinterName
                    : SolidWorksPrintPipeline.GetDefaultPrinter();
                var open = SolidWorksPrintPipeline.CollectOpenDrawings(defPrinter);
                if (open.Count == 0)
                {
                    MessageBox.Show(this, "У SolidWorks немає відкритих креслень (.SLDDRW).", "SolidWorks", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                int added = 0;
                foreach (var item in open)
                {
                    if (_queue.Any(q => q.FilePath.Equals(item.FilePath, StringComparison.OrdinalIgnoreCase)))
                        continue;
                    item.Index = _queue.Count + 1;
                    item.ApplyPreset(preset);
                    _queue.Add(item);
                    added++;
                }
                if (ShowThumbnailsCheck.IsChecked == true)
                    _ = LoadThumbnailsAsync(_queue.ToList());
                SaveQueue();
                StatusText.Text = $"Додано відкритих креслень: {added}. Усього в черзі: {_queue.Count}.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "SolidWorks", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void AddPathsToQueue(IEnumerable<string> paths)
        {
            var preset = ReadPresetFromForm();
            int added = 0;
            foreach (string p in paths)
            {
                if (string.IsNullOrWhiteSpace(p) || !File.Exists(p)) continue;
                if (_queue.Any(q => q.FilePath.Equals(p, StringComparison.OrdinalIgnoreCase))) continue;

                var item = new PrintJobItem
                {
                    Index = _queue.Count + 1,
                    FileName = Path.GetFileName(p),
                    FilePath = p
                };
                item.ApplyPreset(preset);
                _queue.Add(item);
                added++;
            }
            if (ShowThumbnailsCheck.IsChecked == true)
                _ = LoadThumbnailsAsync(_queue.ToList());
            SaveQueue();
            StatusText.Text = $"Додано файлів: {added}. Усього в черзі: {_queue.Count}.";
        }

        private void ClearQueue_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || _queue.Count == 0) return;
            if (!QueueHelper.ConfirmDelete(this, $"Очистити всю чергу друку ({_queue.Count} файлів)?")) return;
            _queue.Clear();
            SaveQueue();
            StatusText.Text = "Чергу очищено.";
        }

        private void SaveQueueFile_Click(object sender, RoutedEventArgs e)
        {
            if (_queue.Count == 0)
            {
                MessageBox.Show(this, "Черга порожня — нічого зберігати.", "Збереження черги", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title = "Зберегти чергу друку у файл",
                Filter = "Черга друку ToolArmory (*.taprint)|*.taprint|JSON файл (*.json)|*.json",
                FileName = "PrintQueue.taprint"
            };
            if (dlg.ShowDialog(this) != true) return;

            var data = _queue.Select(q => new SavedPrintQueueItem
            {
                FilePath = q.FilePath,
                IsEnabled = q.IsEnabled,
                PresetName = q.PresetName,
                PrinterName = q.PrinterName,
                PaperSize = q.PaperSize,
                PaperSource = q.PaperSource,
                Orientation = q.Orientation,
                ScaleToFit = q.ScaleToFit,
                Copies = q.Copies
            }).ToList();

            QueueHelper.SaveQueueToFile(data, dlg.FileName);
            StatusText.Text = $"Чергу ({data.Count} файлів) збережено: {dlg.FileName}";
        }

        private void LoadQueueFile_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;

            var dlg = new OpenFileDialog
            {
                Title = "Відкрити збережену чергу друку",
                Filter = "Черга друку ToolArmory (*.taprint;*.json)|*.taprint;*.json|Усі файли (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                var data = QueueHelper.LoadQueueFromFile<SavedPrintQueueItem>(dlg.FileName);
                if (data == null || data.Count == 0)
                {
                    MessageBox.Show(this, "Файл черги порожній або має невірний формат.", "Завантаження черги", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (_queue.Count > 0)
                {
                    var res = MessageBox.Show(this,
                        "Замінити поточну чергу? (Так — замінити, Ні — додати до поточної)",
                        "Завантаження черги",
                        MessageBoxButton.YesNoCancel,
                        MessageBoxImage.Question);
                    if (res == MessageBoxResult.Cancel) return;
                    if (res == MessageBoxResult.Yes) _queue.Clear();
                }

                int added = 0;
                foreach (var saved in data)
                {
                    if (string.IsNullOrWhiteSpace(saved.FilePath)) continue;
                    if (_queue.Any(q => q.FilePath.Equals(saved.FilePath, StringComparison.OrdinalIgnoreCase))) continue;

                    bool exists = File.Exists(saved.FilePath);
                    _queue.Add(new PrintJobItem
                    {
                        Index = _queue.Count + 1,
                        IsEnabled = saved.IsEnabled,
                        FileName = Path.GetFileName(saved.FilePath),
                        FilePath = saved.FilePath,
                        PresetName = string.IsNullOrWhiteSpace(saved.PresetName) ? "Власний" : saved.PresetName,
                        PrinterName = saved.PrinterName ?? "",
                        PaperSize = string.IsNullOrWhiteSpace(saved.PaperSize) ? "Auto" : saved.PaperSize,
                        PaperSource = string.IsNullOrWhiteSpace(saved.PaperSource) ? "Auto" : saved.PaperSource,
                        Orientation = string.IsNullOrWhiteSpace(saved.Orientation) ? "Auto" : saved.Orientation,
                        ScaleToFit = saved.ScaleToFit,
                        Copies = Math.Max(1, saved.Copies),
                        StatusText = exists ? "Очікує" : "✖ Файл не знайдено"
                    });
                    added++;
                }

                if (ShowThumbnailsCheck.IsChecked == true)
                    _ = LoadThumbnailsAsync(_queue.ToList());
                SaveQueue();
                StatusText.Text = $"Завантажено з файлу: {added} креслень. Усього в черзі: {_queue.Count}.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не вдалося прочитати файл черги:\n" + ex.Message, "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Thumbnail_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Image img || img.DataContext is not PrintJobItem item) return;
            var hiRes = SolidWorksThumbnailHelper.GetThumbnail(item.FilePath, 1024) ?? item.Thumbnail;
            if (hiRes == null)
            {
                MessageBox.Show(this, "Не вдалося отримати зображення для перегляду.", "Перегляд", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            e.Handled = true;
            new ImagePreviewWindow(hiRes, item.FileName, startMaximized: true) { Owner = this }.ShowDialog();
        }

        private void BrowsePdfFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog
            {
                Title = "Оберіть папку для збереження PDF"
            };
            if (Directory.Exists(PdfOutputFolderBox.Text))
                dlg.InitialDirectory = PdfOutputFolderBox.Text;
            if (dlg.ShowDialog(this) == true)
            {
                PdfOutputFolderBox.Text = dlg.FolderName;
                SaveQueue();
            }
        }

        private void GroupByFolderCheck_Changed(object sender, RoutedEventArgs e)
        {
            ApplyFolderGrouping();
        }

        private void FolderMoveUp_Click(object sender, RoutedEventArgs e) => MoveFolder(sender, -1);
        private void FolderMoveDown_Click(object sender, RoutedEventArgs e) => MoveFolder(sender, +1);

        private void MoveFolder(object sender, int direction)
        {
            if (_isBusy || sender is not Button btn || btn.Tag is not string folder) return;
            if (QueueHelper.MoveFolderGroup(_queue, q => q.FolderPath, (q, i) => q.Index = i, folder, direction))
            {
                QueueGrid.Items.Refresh();
                SaveQueue();
            }
        }

        private void FolderEnable_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string folder) return;
            QueueHelper.SetFolderEnabled(_queue, q => q.FolderPath, (q, v) => q.IsEnabled = v, folder, true);
            SaveQueue();
        }

        private void FolderDisable_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string folder) return;
            QueueHelper.SetFolderEnabled(_queue, q => q.FolderPath, (q, v) => q.IsEnabled = v, folder, false);
            SaveQueue();
        }

        private void FolderRemove_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || sender is not Button btn || btn.Tag is not string folder) return;
            int count = _queue.Count(q => string.Equals(q.FolderPath, folder, StringComparison.OrdinalIgnoreCase));
            if (count == 0) return;
            if (!QueueHelper.ConfirmDelete(this, $"Видалити папку «{folder}» ({count} файлів) з черги?")) return;
            int removed = QueueHelper.RemoveFolder(_queue, q => q.FolderPath, (q, i) => q.Index = i, folder);
            if (removed == 0) return;

            QueueGrid.Items.Refresh();
            SaveQueue();
            StatusText.Text = $"Видалено папку «{folder}» ({removed} файлів). Залишилось: {_queue.Count}.";
        }

        private void ApplyFolderGrouping()
        {
            if (QueueGrid == null) return;
            var view = CollectionViewSource.GetDefaultView(_queue);
            if (view == null) return;

            view.GroupDescriptions.Clear();
            if (GroupByFolderCheck?.IsChecked == true)
                view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(PrintJobItem.FolderPath)));
        }

        private void ShowThumbnailsCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (ThumbnailColumn == null) return;
            bool show = ShowThumbnailsCheck.IsChecked == true;
            ThumbnailColumn.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (show)
                _ = LoadThumbnailsAsync(_queue.ToList());
        }

        private Task LoadThumbnailsAsync(List<PrintJobItem> items) =>
            QueueHelper.LoadThumbnailsAsync(items, x => x.Thumbnail, x => x.FilePath, (x, bmp) => x.Thumbnail = bmp);

        private void EnableAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _queue) item.IsEnabled = true;
        }

        private void DisableAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _queue) item.IsEnabled = false;
        }

        private void RemoveRow_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || sender is not Button btn || btn.DataContext is not PrintJobItem item) return;
            if (!QueueHelper.ConfirmDelete(this, $"Видалити «{item.FileName}» з черги друку?")) return;
            _queue.Remove(item);
            for (int i = 0; i < _queue.Count; i++) _queue[i].Index = i + 1;
            QueueGrid.Items.Refresh();
            SaveQueue();
            StatusText.Text = $"Видалено «{item.FileName}». Залишилось: {_queue.Count}.";
        }

        private void RemoveSelected_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            var selected = QueueGrid.SelectedItems.OfType<PrintJobItem>().ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, "Виділіть рядки у таблиці для видалення.", "Видалення", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (!QueueHelper.ConfirmDelete(this, $"Видалити вибрані файли ({selected.Count} шт.) з черги друку?")) return;
            foreach (var item in selected) _queue.Remove(item);
            for (int i = 0; i < _queue.Count; i++) _queue[i].Index = i + 1;
            QueueGrid.Items.Refresh();
            SaveQueue();
            StatusText.Text = $"Видалено вибраних: {selected.Count}. Залишилось: {_queue.Count}.";
        }

        private void FindMissing_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            var opt = IncludeSubfoldersCheck.IsChecked == true ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            bool includePdf = IncludePdfInFolderCheck.IsChecked == true;

            var folders = _queue.Select(q => q.FolderPath)
                .Where(d => !string.IsNullOrWhiteSpace(d) && Directory.Exists(d))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var newFiles = new List<string>();
            foreach (string folder in folders)
            {
                newFiles.AddRange(Directory.EnumerateFiles(folder, "*.slddrw", opt)
                    .Where(f => !Path.GetFileName(f).StartsWith("~$", StringComparison.OrdinalIgnoreCase) &&
                                !_queue.Any(q => q.FilePath.Equals(f, StringComparison.OrdinalIgnoreCase))));
                if (includePdf)
                {
                    newFiles.AddRange(Directory.EnumerateFiles(folder, "*.pdf", opt)
                        .Where(f => !_queue.Any(q => q.FilePath.Equals(f, StringComparison.OrdinalIgnoreCase))));
                }
            }

            if (newFiles.Count > 0)
                AddPathsToQueue(newFiles);

            // Also enable only unprinted/skipped/error items if any exist, and report missing-on-disk
            int missingOnDisk = _queue.Count(q => !File.Exists(q.FilePath));
            int notPrinted = 0;
            foreach (var q in _queue)
            {
                bool isDone = q.StatusText.StartsWith("✔");
                if (!isDone)
                {
                    q.IsEnabled = true;
                    notPrinted++;
                }
            }

            StatusText.Text = $"Знайдено нових у папках: {newFiles.Count} | Ненадрукованих/пропущених увімкнено: {notPrinted}" +
                              (missingOnDisk > 0 ? $" | Відсутні на диску: {missingOnDisk}" : "");
        }

        private async void Print_Click(object sender, RoutedEventArgs e)
        {
            await RunPipelineAsync(forcePdf: false);
        }

        private async void ExportAllToPdf_Click(object sender, RoutedEventArgs e)
        {
            await RunPipelineAsync(forcePdf: true);
        }

        private async Task RunPipelineAsync(bool forcePdf)
        {
            if (_isBusy || _queue.Count == 0) return;

            bool launchSw = LaunchSwCheck.IsChecked == true;
            string pdfFolder = PdfOutputFolderBox.Text?.Trim() ?? "";
            SaveQueue();

            List<PrintJobItem> list;
            if (forcePdf)
            {
                list = _queue.Select(q => new PrintJobItem
                {
                    Index = q.Index,
                    IsEnabled = q.IsEnabled,
                    FileName = q.FileName,
                    FilePath = q.FilePath,
                    PresetName = q.PresetName,
                    PrinterName = SolidWorksPrintPipeline.PdfExportPrinterName,
                    PaperSize = q.PaperSize,
                    Orientation = q.Orientation,
                    ScaleToFit = q.ScaleToFit,
                    Copies = q.Copies,
                    InMemoryDoc = q.InMemoryDoc
                }).ToList();
            }
            else
            {
                list = _queue.ToList();
            }

            _cts = new CancellationTokenSource();
            SetBusy(true, forcePdf ? "Запуск експорту в PDF…" : "Запуск конвеєра друку…");
            PrintProgress.Maximum = list.Count;
            PrintProgress.Value = 0;

            var progress = new Progress<PrintProgressInfo>(p =>
            {
                PrintProgress.Value = p.Current;
                StatusText.Text = p.Message;
            });

            try
            {
                var summary = await Task.Run(() =>
                    SolidWorksPrintPipeline.PrintAll(list, launchSw, progress, _cts.Token, pdfFolder));

                if (forcePdf)
                {
                    for (int i = 0; i < _queue.Count && i < list.Count; i++)
                    {
                        _queue[i].StatusText = list[i].StatusText;
                        _queue[i].Details = list[i].Details;
                    }
                }

                StatusText.Text = summary.Cancelled
                    ? $"Зупинено. Виконано: {summary.Printed}."
                    : $"Завершено! Виконано: {summary.Printed}, пропущено: {summary.Skipped}, помилки: {summary.Errors}.";
            }
            catch (Exception ex)
            {
                StatusText.Text = "Помилка друку: " + ex.Message;
                MessageBox.Show(this, ex.Message, "Помилка конвеєрного друку", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                SetBusy(false, null);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            _cts?.Cancel();
            CancelBtn.IsEnabled = false;
            StatusText.Text = "Зупинка після завершення поточного креслення…";
        }

        private void SetBusy(bool busy, string msg)
        {
            _isBusy = busy;
            PrintBtn.IsEnabled = !busy;
            ExportPdfBtn.IsEnabled = !busy;
            CancelBtn.IsEnabled = busy;
            if (!string.IsNullOrEmpty(msg))
                StatusText.Text = msg;
        }
    }
}
