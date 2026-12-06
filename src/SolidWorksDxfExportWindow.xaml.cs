using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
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
    public partial class SolidWorksDxfExportWindow : Window
    {
        private readonly ObservableCollection<DxfExportItem> _items = new();
        private CancellationTokenSource _cts;
        private bool _isBusy;

        public SolidWorksDxfExportWindow()
        {
            InitializeComponent();
            Title = Loc.T("win.dxf.title");
            PartsGrid.ItemsSource = _items;

            LoadSavedState();
            ApplyFolderGrouping();
            UpdateModeVisibility();
            RefreshMacroPreview();

            Closing += (_, _) => SaveState();
        }

        private void LoadSavedState()
        {
            var s = SettingsStore.Load();
            ModeOpenPartsRadio.IsChecked = s.SwDxfSourceMode == 0;
            ModeAssemblyRadio.IsChecked = s.SwDxfSourceMode == 1;
            ModeSelectedRadio.IsChecked = s.SwDxfSourceMode == 2;
            ModeFolderRadio.IsChecked = s.SwDxfSourceMode == 3;

            AssemblyPathBox.Text = s.SwDxfAssemblyPath ?? "";
            SourceFolderBox.Text = s.SwDxfSourceFolder ?? "";
            IncludeSubfoldersCheck.IsChecked = s.SwDxfIncludeSubfolders;

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            OutputFolderBox.Text = !string.IsNullOrWhiteSpace(s.SwDxfOutputFolder)
                ? s.SwDxfOutputFolder
                : Path.Combine(desktop, "DXF");

            SkipExistingCheck.IsChecked = s.SwDxfSkipExisting;
            SheetMetalOnlyCheck.IsChecked = s.SwDxfSheetMetalOnly;
            LaunchSwCheck.IsChecked = s.SwDxfLaunchIfNotRunning;

            BendLinesCheck.IsChecked = s.SwDxfIncludeBendLines;
            SketchesCheck.IsChecked = s.SwDxfIncludeSketches;
            FormingToolsCheck.IsChecked = s.SwDxfIncludeFormingTools;
            HiddenEdgesCheck.IsChecked = s.SwDxfIncludeHiddenEdges;
            MergeCoplanarCheck.IsChecked = s.SwDxfMergeCoplanarFaces;
            BoundingBoxCheck.IsChecked = s.SwDxfIncludeBoundingBox;

            _items.Clear();
            if (s.SwDxfQueue != null && s.SwDxfQueue.Count > 0)
            {
                int idx = 1;
                foreach (var saved in s.SwDxfQueue)
                {
                    if (string.IsNullOrWhiteSpace(saved.PartPath)) continue;
                    bool exists = File.Exists(saved.PartPath);
                    _items.Add(new DxfExportItem
                    {
                        Index = idx++,
                        IsSelected = saved.IsSelected,
                        PartName = string.IsNullOrWhiteSpace(saved.PartName) ? Path.GetFileNameWithoutExtension(saved.PartPath) : saved.PartName,
                        PartPath = saved.PartPath,
                        DxfPath = saved.DxfPath ?? "",
                        Status = exists ? DxfItemStatus.Pending : DxfItemStatus.Error,
                        StatusText = exists ? "Очікує (збережено)" : "✖ Файл не знайдено"
                    });
                }
                UpdateKpis(_items.Count, 0, 0, 0);
            }
        }

        private void SaveState()
        {
            var opt = ReadOptions();
            var savedQueue = _items
                .Where(x => !string.IsNullOrWhiteSpace(x.PartPath))
                .Select(x => new SavedDxfQueueItem
                {
                    PartPath = x.PartPath,
                    PartName = x.PartName,
                    IsSelected = x.IsSelected,
                    DxfPath = x.DxfPath
                }).ToList();

            SettingsStore.Update(s =>
            {
                s.SwDxfSourceMode = (int)opt.SourceMode;
                s.SwDxfAssemblyPath = opt.AssemblyPath;
                s.SwDxfSourceFolder = opt.FolderPath;
                s.SwDxfIncludeSubfolders = opt.IncludeSubfolders;
                s.SwDxfOutputFolder = opt.OutputFolder;
                s.SwDxfSkipExisting = opt.SkipExistingDxf;
                s.SwDxfSheetMetalOnly = opt.SheetMetalOnly;
                s.SwDxfLaunchIfNotRunning = opt.LaunchIfNotRunning;
                s.SwDxfIncludeBendLines = opt.IncludeBendLines;
                s.SwDxfIncludeSketches = opt.IncludeSketches;
                s.SwDxfIncludeFormingTools = opt.IncludeFormingTools;
                s.SwDxfIncludeHiddenEdges = opt.IncludeHiddenEdges;
                s.SwDxfMergeCoplanarFaces = opt.MergeCoplanarFaces;
                s.SwDxfIncludeBoundingBox = opt.IncludeBoundingBox;
                s.SwDxfQueue = savedQueue;
            });
        }

        private void SourceMode_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            UpdateModeVisibility();
            RefreshMacroPreview();
            SaveState();
        }

        private void OptionChanged(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            RefreshMacroPreview();
            SaveState();
        }

        private void UpdateModeVisibility()
        {
            if (AssemblyOptionsPanel == null || FolderOptionsPanel == null || SelectedHintText == null) return;

            AssemblyOptionsPanel.Visibility = ModeAssemblyRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            SelectedHintText.Visibility = ModeSelectedRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            FolderOptionsPanel.Visibility = ModeFolderRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }

        private DxfExportOptions ReadOptions()
        {
            DxfSourceMode mode = DxfSourceMode.OpenParts;
            if (ModeAssemblyRadio.IsChecked == true) mode = DxfSourceMode.Assembly;
            else if (ModeSelectedRadio.IsChecked == true) mode = DxfSourceMode.SelectedInAssembly;
            else if (ModeFolderRadio.IsChecked == true) mode = DxfSourceMode.Folder;

            return new DxfExportOptions
            {
                SourceMode = mode,
                AssemblyPath = AssemblyPathBox.Text?.Trim() ?? "",
                FolderPath = SourceFolderBox.Text?.Trim() ?? "",
                IncludeSubfolders = IncludeSubfoldersCheck.IsChecked == true,
                OutputFolder = OutputFolderBox.Text?.Trim() ?? "",
                SkipExistingDxf = SkipExistingCheck.IsChecked == true,
                SheetMetalOnly = SheetMetalOnlyCheck.IsChecked == true,
                LaunchIfNotRunning = LaunchSwCheck.IsChecked == true,
                IncludeBendLines = BendLinesCheck.IsChecked == true,
                IncludeSketches = SketchesCheck.IsChecked == true,
                IncludeFormingTools = FormingToolsCheck.IsChecked == true,
                IncludeHiddenEdges = HiddenEdgesCheck.IsChecked == true,
                MergeCoplanarFaces = MergeCoplanarCheck.IsChecked == true,
                IncludeBoundingBox = BoundingBoxCheck.IsChecked == true
            };
        }

        private void RefreshMacroPreview()
        {
            if (MacroCodeBox == null) return;
            MacroCodeBox.Text = SolidWorksDxfMacroGenerator.GenerateVbaMacro(ReadOptions());
        }

        private void BrowseAssembly_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Оберіть файл збірки SolidWorks (.SLDASM)",
                Filter = "SolidWorks Assembly (*.sldasm)|*.sldasm|Усі файли (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) == true)
            {
                AssemblyPathBox.Text = dlg.FileName;
                if (string.IsNullOrWhiteSpace(OutputFolderBox.Text))
                    OutputFolderBox.Text = Path.Combine(Path.GetDirectoryName(dlg.FileName) ?? "", "DXF");
            }
        }

        private void UseActiveAssembly_Click(object sender, RoutedEventArgs e)
        {
            string activePath = SolidWorksDxfExporter.TryGetActiveAssemblyPath();
            if (string.IsNullOrWhiteSpace(activePath))
            {
                MessageBox.Show(this,
                    "Активну збірку в SolidWorks не знайдено (або збірка ще не збережена).",
                    "SolidWorks", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            AssemblyPathBox.Text = activePath;
        }

        private async void BrowseSourceFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog
            {
                Title = "Оберіть папку(и) з деталями (.SLDPRT)",
                Multiselect = true
            };
            if (dlg.ShowDialog(this) != true) return;

            string[] picked = dlg.FolderNames != null && dlg.FolderNames.Length > 0
                ? dlg.FolderNames
                : new[] { dlg.FolderName };

            ModeFolderRadio.IsChecked = true;
            SourceFolderBox.Text = string.Join("; ", picked);
            await ScanPartsAsync();
        }

        private void BrowseSourceFiles_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Оберіть деталі SolidWorks (.SLDPRT)",
                Filter = "SolidWorks Part (*.sldprt)|*.sldprt|Усі файли (*.*)|*.*",
                Multiselect = true
            };
            if (Directory.Exists(SourceFolderBox.Text))
                dlg.InitialDirectory = SourceFolderBox.Text;

            if (dlg.ShowDialog(this) != true) return;

            var options = ReadOptions();
            int added = 0;
            foreach (string file in dlg.FileNames)
            {
                if (_items.Any(x => x.PartPath.Equals(file, StringComparison.OrdinalIgnoreCase)))
                    continue;
                _items.Add(SolidWorksDxfExporter.CreateItem(_items.Count + 1, file, options));
                added++;
            }

            if (ShowThumbnailsCheck.IsChecked == true)
                _ = LoadThumbnailsAsync(_items.ToList());

            UpdateKpis(_items.Count, 0, CountSkipped(_items.ToList()), 0);
            SaveState();
            StatusText.Text = $"Додано файлів: {added}. Усього в списку: {_items.Count}.";
        }

        private void SelectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _items) item.IsSelected = true;
        }

        private void DeselectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _items) item.IsSelected = false;
        }

        private void RemoveRow_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || sender is not System.Windows.Controls.Button btn || btn.DataContext is not DxfExportItem item) return;
            if (!QueueHelper.ConfirmDelete(this, $"Видалити «{item.PartName}» зі списку DXF?")) return;
            _items.Remove(item);
            for (int i = 0; i < _items.Count; i++) _items[i].Index = i + 1;
            PartsGrid.Items.Refresh();
            UpdateKpis(_items.Count, 0, CountSkipped(_items.ToList()), 0);
            SaveState();
            StatusText.Text = $"Видалено «{item.PartName}». Залишилось: {_items.Count}.";
        }

        private void RemoveSelected_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            var selected = PartsGrid.SelectedItems.OfType<DxfExportItem>().ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, "Виділіть рядки у таблиці для видалення.", "Видалення", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (!QueueHelper.ConfirmDelete(this, $"Видалити вибрані деталі ({selected.Count} шт.) зі списку DXF?")) return;
            foreach (var item in selected) _items.Remove(item);
            for (int i = 0; i < _items.Count; i++) _items[i].Index = i + 1;
            PartsGrid.Items.Refresh();
            UpdateKpis(_items.Count, 0, CountSkipped(_items.ToList()), 0);
            SaveState();
            StatusText.Text = $"Видалено вибраних: {selected.Count}. Залишилось: {_items.Count}.";
        }

        private void FindMissing_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            var opt = IncludeSubfoldersCheck.IsChecked == true ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            var options = ReadOptions();

            var folders = _items.Select(x => x.FolderPath)
                .Where(d => !string.IsNullOrWhiteSpace(d) && Directory.Exists(d))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            int added = 0;
            foreach (string folder in folders)
            {
                foreach (string file in Directory.EnumerateFiles(folder, "*.sldprt", opt))
                {
                    if (Path.GetFileName(file).StartsWith("~$", StringComparison.OrdinalIgnoreCase)) continue;
                    if (_items.Any(x => x.PartPath.Equals(file, StringComparison.OrdinalIgnoreCase))) continue;

                    _items.Add(SolidWorksDxfExporter.CreateItem(_items.Count + 1, file, options));
                    added++;
                }
            }

            // Check only items whose DXF is missing on disk
            string outDir = options.OutputFolder;
            int missingDxf = 0;
            foreach (var item in _items)
            {
                string dxf = !string.IsNullOrWhiteSpace(outDir)
                    ? Path.Combine(outDir, item.PartName + ".dxf")
                    : item.DxfPath;
                bool hasDxf = !string.IsNullOrWhiteSpace(dxf) && File.Exists(dxf);
                item.IsSelected = !hasDxf;
                if (!hasDxf) missingDxf++;
            }

            if (ShowThumbnailsCheck.IsChecked == true && added > 0)
                _ = LoadThumbnailsAsync(_items.ToList());

            UpdateKpis(_items.Count, 0, CountSkipped(_items.ToList()), 0);
            SaveState();
            StatusText.Text = $"Додано нових деталей: {added} | Відмічено ✓ без готового DXF: {missingDxf}.";
        }

        private void ClearItems_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || _items.Count == 0) return;
            if (!QueueHelper.ConfirmDelete(this, $"Очистити весь список деталей ({_items.Count} шт.)?")) return;
            _items.Clear();
            UpdateKpis(0, 0, 0, 0);
            SaveState();
            StatusText.Text = "Список деталей очищено.";
        }

        private void SaveQueueFile_Click(object sender, RoutedEventArgs e)
        {
            if (_items.Count == 0)
            {
                MessageBox.Show(this, "Список порожній — нічого зберігати.", "Збереження списку", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title = "Зберегти список деталей DXF у файл",
                Filter = "Список DXF ToolArmory (*.tadxf)|*.tadxf|JSON файл (*.json)|*.json",
                FileName = "DxfQueue.tadxf"
            };
            if (dlg.ShowDialog(this) != true) return;

            var data = _items
                .Where(x => !string.IsNullOrWhiteSpace(x.PartPath))
                .Select(x => new SavedDxfQueueItem
                {
                    PartPath = x.PartPath,
                    PartName = x.PartName,
                    IsSelected = x.IsSelected,
                    DxfPath = x.DxfPath
                }).ToList();

            QueueHelper.SaveQueueToFile(data, dlg.FileName);
            StatusText.Text = $"Список ({data.Count} деталей) збережено: {dlg.FileName}";
        }

        private void LoadQueueFile_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;

            var dlg = new OpenFileDialog
            {
                Title = "Відкрити збережений список деталей DXF",
                Filter = "Список DXF ToolArmory (*.tadxf;*.json)|*.tadxf;*.json|Усі файли (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                var data = QueueHelper.LoadQueueFromFile<SavedDxfQueueItem>(dlg.FileName);
                if (data == null || data.Count == 0)
                {
                    MessageBox.Show(this, "Файл списку порожній або має невірний формат.", "Завантаження списку", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (_items.Count > 0)
                {
                    var res = MessageBox.Show(this,
                        "Замінити поточний список? (Так — замінити, Ні — додати до поточного)",
                        "Завантаження списку",
                        MessageBoxButton.YesNoCancel,
                        MessageBoxImage.Question);
                    if (res == MessageBoxResult.Cancel) return;
                    if (res == MessageBoxResult.Yes) _items.Clear();
                }

                int added = 0;
                foreach (var saved in data)
                {
                    if (string.IsNullOrWhiteSpace(saved.PartPath)) continue;
                    if (_items.Any(x => x.PartPath.Equals(saved.PartPath, StringComparison.OrdinalIgnoreCase))) continue;

                    bool exists = File.Exists(saved.PartPath);
                    _items.Add(new DxfExportItem
                    {
                        Index = _items.Count + 1,
                        IsSelected = saved.IsSelected,
                        PartName = string.IsNullOrWhiteSpace(saved.PartName) ? Path.GetFileNameWithoutExtension(saved.PartPath) : saved.PartName,
                        PartPath = saved.PartPath,
                        DxfPath = saved.DxfPath ?? "",
                        Status = exists ? DxfItemStatus.Pending : DxfItemStatus.Error,
                        StatusText = exists ? "Очікує" : "✖ Файл не знайдено"
                    });
                    added++;
                }

                if (ShowThumbnailsCheck.IsChecked == true)
                    _ = LoadThumbnailsAsync(_items.ToList());
                UpdateKpis(_items.Count, 0, CountSkipped(_items.ToList()), 0);
                SaveState();
                StatusText.Text = $"Завантажено з файлу: {added} деталей. Усього: {_items.Count}.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не вдалося прочитати файл списку:\n" + ex.Message, "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Thumbnail_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Image img || img.DataContext is not DxfExportItem item) return;
            var hiRes = SolidWorksThumbnailHelper.GetThumbnail(item.PartPath, 1024) ?? item.Thumbnail;
            if (hiRes == null)
            {
                MessageBox.Show(this, "Не вдалося отримати зображення для перегляду.", "Перегляд", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            e.Handled = true;
            new ImagePreviewWindow(hiRes, item.PartName, startMaximized: true) { Owner = this }.ShowDialog();
        }

        private void GroupByFolderCheck_Changed(object sender, RoutedEventArgs e)
        {
            ApplyFolderGrouping();
        }

        private void FolderMoveUp_Click(object sender, RoutedEventArgs e) => MoveFolder(sender, -1);
        private void FolderMoveDown_Click(object sender, RoutedEventArgs e) => MoveFolder(sender, +1);

        private void MoveFolder(object sender, int direction)
        {
            if (_isBusy || sender is not System.Windows.Controls.Button btn || btn.Tag is not string folder) return;
            if (QueueHelper.MoveFolderGroup(_items, x => x.FolderPath, (x, i) => x.Index = i, folder, direction))
            {
                PartsGrid.Items.Refresh();
                SaveState();
            }
        }

        private void FolderEnable_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not System.Windows.Controls.Button btn || btn.Tag is not string folder) return;
            QueueHelper.SetFolderEnabled(_items, x => x.FolderPath, (x, v) => x.IsSelected = v, folder, true);
            SaveState();
        }

        private void FolderDisable_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not System.Windows.Controls.Button btn || btn.Tag is not string folder) return;
            QueueHelper.SetFolderEnabled(_items, x => x.FolderPath, (x, v) => x.IsSelected = v, folder, false);
            SaveState();
        }

        private void FolderRemove_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || sender is not System.Windows.Controls.Button btn || btn.Tag is not string folder) return;
            int count = _items.Count(x => string.Equals(x.FolderPath, folder, StringComparison.OrdinalIgnoreCase));
            if (count == 0) return;
            if (!QueueHelper.ConfirmDelete(this, $"Видалити папку «{folder}» ({count} деталей) зі списку?")) return;
            int removed = QueueHelper.RemoveFolder(_items, x => x.FolderPath, (x, i) => x.Index = i, folder);
            if (removed == 0) return;

            PartsGrid.Items.Refresh();
            UpdateKpis(_items.Count, 0, CountSkipped(_items.ToList()), 0);
            SaveState();
            StatusText.Text = $"Видалено папку «{folder}» ({removed} деталей). Залишилось: {_items.Count}.";
        }

        private void ApplyFolderGrouping()
        {
            if (PartsGrid == null) return;
            var view = CollectionViewSource.GetDefaultView(_items);
            if (view == null) return;

            view.GroupDescriptions.Clear();
            if (GroupByFolderCheck?.IsChecked == true)
                view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(DxfExportItem.FolderPath)));
        }

        private void ShowThumbnailsCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (ThumbnailColumn == null) return;
            bool show = ShowThumbnailsCheck.IsChecked == true;
            ThumbnailColumn.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (show)
                _ = LoadThumbnailsAsync(_items.ToList());
        }

        private Task LoadThumbnailsAsync(List<DxfExportItem> items) =>
            QueueHelper.LoadThumbnailsAsync(items, x => x.Thumbnail, x => x.PartPath, (x, bmp) => x.Thumbnail = bmp);

        private void BrowseOutputFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog
            {
                Title = "Оберіть папку для збереження DXF"
            };
            if (dlg.ShowDialog(this) == true)
            {
                OutputFolderBox.Text = dlg.FolderName;
            }
        }

        private void QuickSubfolder_Click(object sender, RoutedEventArgs e)
        {
            string baseDir = "";
            if (ModeFolderRadio.IsChecked == true && Directory.Exists(SourceFolderBox.Text))
                baseDir = SourceFolderBox.Text.Trim();
            else if (ModeAssemblyRadio.IsChecked == true && File.Exists(AssemblyPathBox.Text))
                baseDir = Path.GetDirectoryName(AssemblyPathBox.Text.Trim()) ?? "";

            if (string.IsNullOrWhiteSpace(baseDir))
                baseDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

            OutputFolderBox.Text = Path.Combine(baseDir, "DXF");
        }

        private void OpenOutputFolder_Click(object sender, RoutedEventArgs e)
        {
            string dir = OutputFolderBox.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(dir)) return;
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
        }

        private async void ScanParts_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            await ScanPartsAsync();
        }

        private async Task<bool> ScanPartsAsync()
        {
            var options = ReadOptions();
            SetBusy(true, "Пошук деталей…");
            try
            {
                var found = await Task.Run(() => SolidWorksDxfExporter.CollectParts(options));
                int added = 0;
                foreach (var item in found)
                {
                    bool exists = !string.IsNullOrWhiteSpace(item.PartPath)
                        ? _items.Any(x => x.PartPath.Equals(item.PartPath, StringComparison.OrdinalIgnoreCase))
                        : _items.Any(x => x.PartName.Equals(item.PartName, StringComparison.OrdinalIgnoreCase));
                    if (exists) continue;

                    item.Index = _items.Count + 1;
                    _items.Add(item);
                    added++;
                }

                if (ShowThumbnailsCheck.IsChecked == true)
                    _ = LoadThumbnailsAsync(_items.ToList());

                SaveState();
                var allList = _items.ToList();
                UpdateKpis(allList.Count, 0, CountSkipped(allList), 0);
                StatusText.Text = added > 0
                    ? $"Додано деталей: {added}. Усього в списку: {allList.Count}."
                    : (found.Count > 0 ? $"Усі {found.Count} знайдених деталей вже є в списку." : "Деталей для експорту не знайдено.");
                return _items.Count > 0;
            }
            catch (Exception ex)
            {
                StatusText.Text = "Помилка пошуку: " + ex.Message;
                MessageBox.Show(this, ex.Message, "Помилка пошуку деталей", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private async void Export_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;

            var options = ReadOptions();
            if (string.IsNullOrWhiteSpace(options.OutputFolder))
            {
                MessageBox.Show(this, "Оберіть папку для збереження DXF-файлів.", "Папка збереження", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // If list is empty, scan from source first; otherwise respect user's checkboxes and manually added files
            if (_items.Count == 0)
            {
                bool hasParts = await ScanPartsAsync();
                if (!hasParts || _items.Count == 0) return;
            }

            var list = _items.Where(x => x.IsSelected).ToList();
            if (list.Count == 0)
            {
                MessageBox.Show(this, "Не вибрано жодної деталі (поставте прапорці ✓ навпроти потрібних деталей).", "Експорт DXF", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _cts = new CancellationTokenSource();
            SetBusy(true, "Запуск експорту в DXF…", allowCancel: true);
            ExportProgressBar.Maximum = list.Count;
            ExportProgressBar.Value = 0;

            var progress = new Progress<DxfExportProgress>(p =>
            {
                ExportProgressBar.Value = p.Current;
                if (!string.IsNullOrEmpty(p.Message))
                    StatusText.Text = p.Message;
                if (p.UpdatedItem != null)
                    PartsGrid.Items.Refresh();
            });

            try
            {
                DxfExportSummary summary = await Task.Run(() =>
                    SolidWorksDxfExporter.ExportAll(list, options, progress, _cts.Token));

                PartsGrid.Items.Refresh();
                int skippedTotal = summary.SkippedExists + summary.SkippedNotSheetMetal;
                UpdateKpis(summary.Total, summary.Exported, skippedTotal, summary.Errors);

                StatusText.Text = summary.Cancelled
                    ? $"Експорт зупинено. Експортовано: {summary.Exported} з {summary.Total}."
                    : $"Завершено! Експортовано: {summary.Exported}, пропущено (DXF є): {summary.SkippedExists}, не листовий метал: {summary.SkippedNotSheetMetal}, помилки: {summary.Errors}.";
            }
            catch (Exception ex)
            {
                StatusText.Text = "Помилка експорту: " + ex.Message;
                MessageBox.Show(this, ex.Message, "Помилка експорту DXF", MessageBoxButton.OK, MessageBoxImage.Error);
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
            StatusText.Text = "Зупинка після завершення поточної деталі…";
        }

        private void CopyMacro_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(MacroCodeBox.Text ?? "");
            StatusText.Text = "VBA-код макросу скопійовано в буфер обміну.";
        }

        private void SaveMacro_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = "Зберегти VBA-макрос SolidWorks",
                Filter = "VBA Module (*.bas)|*.bas|Усі файли (*.*)|*.*",
                FileName = "ExportSheetMetalDXF.bas"
            };
            if (dlg.ShowDialog(this) == true)
            {
                File.WriteAllText(dlg.FileName, MacroCodeBox.Text ?? "", System.Text.Encoding.UTF8);
                StatusText.Text = $"Макрос збережено: {dlg.FileName}";
            }
        }

        private void SetBusy(bool busy, string statusMessage, bool allowCancel = false)
        {
            _isBusy = busy;
            ScanBtn.IsEnabled = !busy;
            ExportBtn.IsEnabled = !busy;
            CancelBtn.IsEnabled = busy && allowCancel;
            if (!string.IsNullOrEmpty(statusMessage))
                StatusText.Text = statusMessage;
        }

        private void UpdateKpis(int total, int exported, int skipped, int errors)
        {
            KpiTotalText.Text = $"Знайдено: {total}";
            KpiExportedText.Text = $"Експортовано: {exported}";
            KpiSkippedText.Text = $"Пропущено: {skipped}";
            KpiErrorsText.Text = $"Помилки: {errors}";
        }

        private static int CountSkipped(List<DxfExportItem> items)
        {
            int c = 0;
            foreach (var it in items)
            {
                if (it.Status == DxfItemStatus.SkippedExists || it.Status == DxfItemStatus.SkippedNotSheetMetal)
                    c++;
            }
            return c;
        }
    }
}
