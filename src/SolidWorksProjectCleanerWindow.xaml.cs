using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ToolArmory
{
    public class UnusedSwFileItem : INotifyPropertyChanged
    {
        private bool _isSelected = true;
        public bool IsSelected { get => _isSelected; set { _isSelected = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected))); } }
        public string FileName { get; set; } = "";
        public string FilePath { get; set; } = "";
        public string SizeText { get; set; } = "";
        public string ModifiedText { get; set; } = "";
        public BitmapSource FileIcon => SolidWorksThumbnailHelper.GetFileIcon(FilePath);
        public event PropertyChangedEventHandler PropertyChanged;
    }

    public partial class SolidWorksProjectCleanerWindow : Window
    {
        private readonly ObservableCollection<string> _assemblies = new();
        private readonly ObservableCollection<UnusedSwFileItem> _unused = new();
        private bool _isBusy;

        public SolidWorksProjectCleanerWindow()
        {
            InitializeComponent();
            Title = Loc.T("win.cleaner.title");
            AssembliesList.ItemsSource = _assemblies;
            UnusedGrid.ItemsSource = _unused;
            QueueHelper.TrackSelectionChanges(_unused, nameof(UnusedSwFileItem.IsSelected), UpdateSelectionCount);
            UpdateSelectionCount();
        }

        private void UpdateSelectionCount()
        {
            if (SelectionCountText == null) return;
            int selected = _unused.Count(x => x.IsSelected);
            SelectionCountText.Text = Loc.T("q.selected_only", selected, _unused.Count);
        }

        private void AddAssembly_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("cs.x0731"),
                Filter = Loc.T("cs.x0196"),
                Multiselect = true
            };
            if (dlg.ShowDialog(this) != true) return;
            foreach (string f in dlg.FileNames)
            {
                if (!_assemblies.Contains(f, StringComparer.OrdinalIgnoreCase))
                    _assemblies.Add(f);
            }
            if (string.IsNullOrWhiteSpace(FolderBox.Text) && _assemblies.Count > 0)
                FolderBox.Text = Path.GetDirectoryName(_assemblies[0]) ?? "";
        }

        private void AddActiveAssembly_Click(object sender, RoutedEventArgs e)
        {
            string active = SolidWorksDxfExporter.TryGetActiveAssemblyPath();
            if (string.IsNullOrWhiteSpace(active))
            {
                MessageBox.Show(this, Loc.T("cs.x0324"), "SolidWorks", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (!_assemblies.Contains(active, StringComparer.OrdinalIgnoreCase))
                _assemblies.Add(active);
            if (string.IsNullOrWhiteSpace(FolderBox.Text))
                FolderBox.Text = Path.GetDirectoryName(active) ?? "";
        }

        private void RemoveAssembly_Click(object sender, RoutedEventArgs e)
        {
            if (AssembliesList.SelectedItem is string s)
                _assemblies.Remove(s);
        }

        private void BrowseFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog { Title = Loc.T("cs.x0736") };
            if (Directory.Exists(FolderBox.Text)) dlg.InitialDirectory = FolderBox.Text;
            if (dlg.ShowDialog(this) == true)
                FolderBox.Text = dlg.FolderName;
        }

        private void SelectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var x in _unused) x.IsSelected = true;
        }

        private void DeselectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var x in _unused) x.IsSelected = false;
        }

        private async void Scan_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            string folder = FolderBox.Text?.Trim() ?? "";
            if (_assemblies.Count == 0 || !Directory.Exists(folder))
            {
                MessageBox.Show(this, Loc.T("cs.x0477"), Loc.T("cs.x0769"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            bool sub = SubfoldersCheck.IsChecked == true;
            bool keepDrw = KeepDrawingsCheck.IsChecked == true;
            bool launchSw = LaunchSwCheck.IsChecked == true;
            var asms = _assemblies.ToList();

            _isBusy = true;
            ScanBtn.IsEnabled = CleanBtn.IsEnabled = false;
            StatusText.Text = Loc.T("cs.x0935");

            try
            {
                var found = await Task.Run(() =>
                {
                    var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string asm in asms)
                    {
                        foreach (string p in SolidWorksDxfExporter.CollectAssemblyComponentPaths(asm, launchSw))
                        {
                            used.Add(Path.GetFullPath(p));
                            if (keepDrw)
                                used.Add(Path.GetFullPath(Path.ChangeExtension(p, ".slddrw")));
                        }
                    }

                    var opt = sub ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                    var exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".sldprt", ".sldasm", ".slddrw" };
                    var unusedList = new List<UnusedSwFileItem>();

                    foreach (string file in Directory.EnumerateFiles(folder, "*.*", opt))
                    {
                        string name = Path.GetFileName(file);
                        if (name.StartsWith("~$", StringComparison.OrdinalIgnoreCase)) continue;
                        if (file.Contains("_Unused_Backup", StringComparison.OrdinalIgnoreCase)) continue;
                        if (!exts.Contains(Path.GetExtension(file))) continue;

                        string full = Path.GetFullPath(file);
                        if (used.Contains(full)) continue;

                        var fi = new FileInfo(full);
                        string sz = fi.Length >= 1024 * 1024
                            ? Loc.T("cs.x0241", $"{fi.Length / (1024.0 * 1024.0):0.0}")
                            : Loc.T("cs.x0240", Math.Max(1, fi.Length / 1024));
                        unusedList.Add(new UnusedSwFileItem
                        {
                            FileName = name,
                            FilePath = full,
                            SizeText = sz,
                            ModifiedText = fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm")
                        });
                    }
                    return unusedList;
                });

                _unused.Clear();
                foreach (var item in found) _unused.Add(item);
                StatusText.Text = Loc.T("cs.x0544", _unused.Count);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Loc.T("cs.x0814"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _isBusy = false;
                ScanBtn.IsEnabled = CleanBtn.IsEnabled = true;
            }
        }

        private void Clean_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            var toClean = _unused.Where(x => x.IsSelected).ToList();
            if (toClean.Count == 0) return;

            bool permanent = DeleteRadio.IsChecked == true;
            string folder = FolderBox.Text?.Trim() ?? "";
            string msg = permanent
                ? Loc.T("cs.x0388", toClean.Count)
                : Loc.T("cs.x0777", toClean.Count);

            if (MessageBox.Show(this, msg, Loc.T("cs.x0888"), MessageBoxButton.YesNo, permanent ? MessageBoxImage.Warning : MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            string backupRoot = Path.Combine(folder, "_Unused_Backup");
            int ok = 0;
            foreach (var item in toClean)
            {
                try
                {
                    if (!File.Exists(item.FilePath)) continue;
                    if (permanent)
                    {
                        File.Delete(item.FilePath);
                    }
                    else
                    {
                        string rel = Path.GetRelativePath(folder, item.FilePath);
                        string dest = Path.Combine(backupRoot, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(dest));
                        File.Move(item.FilePath, dest, overwrite: true);
                    }
                    _unused.Remove(item);
                    ok++;
                }
                catch { }
            }

            StatusText.Text = permanent
                ? Loc.T("cs.x0385", ok)
                : Loc.T("cs.x0778", ok);
        }
    }
}
