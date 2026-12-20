using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class PrintQueueRelinkWindow : Window
    {
        public sealed class RelinkRow : INotifyPropertyChanged
        {
            private string _newPath = "";
            private string _matchReason = "";
            private bool _manualPick;

            public PrintJobItem SourceItem { get; init; }
            public string OldPath => SourceItem?.FilePath ?? "";
            public BitmapSource FileIcon => SolidWorksThumbnailHelper.GetFileIcon(OldPath);

            public string NewPath
            {
                get => _newPath;
                set
                {
                    if (_newPath == value) return;
                    _newPath = value ?? "";
                    OnChanged();
                    OnChanged(nameof(IsResolved));
                    OnChanged(nameof(NewPathDisplay));
                    OnChanged(nameof(StatusBadge));
                    OnChanged(nameof(RowBackground));
                }
            }

            public string MatchReason
            {
                get => _matchReason;
                set { if (_matchReason != value) { _matchReason = value ?? ""; OnChanged(); } }
            }

            public bool ManualPick
            {
                get => _manualPick;
                set { _manualPick = value; }
            }

            public bool IsResolved => !string.IsNullOrWhiteSpace(NewPath) && File.Exists(NewPath);
            public string NewPathDisplay => IsResolved ? NewPath : Loc.T("swp.relink.not_found");
            public string StatusBadge => IsResolved ? Loc.T("swp.relink.st_found") : Loc.T("swp.relink.st_missing");
            public Brush RowBackground => IsResolved
                ? ThemeManager.AdaptiveBrush("#F0FDF4", "#052E16")
                : ThemeManager.AdaptiveBrush("#FEF3C7", "#422006");

            public event PropertyChangedEventHandler PropertyChanged;
            private void OnChanged([CallerMemberName] string name = null) =>
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private static readonly Regex TrailingDigitsRx = new(@"(\d+)$", RegexOptions.Compiled);

        private readonly List<RelinkRow> _rows;
        private bool _initializing = true;

        /// <summary>Map of SourceItem -> resolved new file path after clicking Apply.</summary>
        public Dictionary<PrintJobItem, string> ResolvedMappings { get; } = new();

        /// <summary>True if the user clicked "Remove Unresolved Missing Items".</summary>
        public bool RemoveUnresolvedRequested { get; private set; }

        public List<PrintJobItem> UnresolvedItems =>
            _rows.Where(r => !r.IsResolved).Select(r => r.SourceItem).ToList();

        public PrintQueueRelinkWindow(IReadOnlyList<PrintJobItem> missingItems, string initialFolderHint = null)
        {
            InitializeComponent();
            _rows = (missingItems ?? Array.Empty<PrintJobItem>())
                .Select(it => new RelinkRow { SourceItem = it })
                .ToList();

            RelinkGrid.ItemsSource = _rows;

            // Pre-fill Find box with the common missing directory path for quick rename recovery
            var dirs = _rows.Select(r => Path.GetDirectoryName(r.OldPath) ?? "")
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (dirs.Count == 1)
                FindTextBox.Text = dirs[0];
            else if (dirs.Count > 1)
                FindTextBox.Text = FindCommonPrefix(dirs);

            if (!string.IsNullOrWhiteSpace(initialFolderHint) && Directory.Exists(initialFolderHint))
                NewFolderBox.Text = initialFolderHint;

            _initializing = false;
            RecomputeMatches();
        }

        private static string FindCommonPrefix(List<string> values)
        {
            if (values.Count == 0) return "";
            string first = values[0];
            int len = first.Length;
            foreach (string s in values.Skip(1))
            {
                len = Math.Min(len, s.Length);
                int i = 0;
                while (i < len && char.ToUpperInvariant(first[i]) == char.ToUpperInvariant(s[i])) i++;
                len = i;
            }
            return first.Substring(0, len).TrimEnd('\\', '/');
        }

        private void BrowseFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog
            {
                Title = Loc.T("swp.relink.browse_title")
            };
            if (Directory.Exists(NewFolderBox.Text?.Trim()))
                dlg.InitialDirectory = NewFolderBox.Text.Trim();
            else
            {
                string parent = Path.GetDirectoryName(FindTextBox.Text?.Trim() ?? "");
                if (!string.IsNullOrWhiteSpace(parent) && Directory.Exists(parent))
                    dlg.InitialDirectory = parent;
            }

            if (dlg.ShowDialog(this) == true)
            {
                NewFolderBox.Text = dlg.FolderName;
                if (string.IsNullOrWhiteSpace(ReplaceTextBox.Text) && !string.IsNullOrWhiteSpace(FindTextBox.Text))
                {
                    // If FindText looks like an old directory path, keep ReplaceText empty so folder search takes over cleanly
                }
                RecomputeMatches();
            }
        }

        private void Inputs_Changed(object sender, RoutedEventArgs e)
        {
            if (_initializing) return;
            RecomputeMatches();
        }

        private void RecomputeMatches()
        {
            string newFolder = NewFolderBox.Text?.Trim() ?? "";
            bool includeSub = SubfoldersCheck.IsChecked == true;
            string findTxt = FindTextBox.Text ?? "";
            string replaceTxt = ReplaceTextBox.Text ?? "";
            bool smartNum = SmartNumberMatchCheck.IsChecked == true;

            // Index candidate files in the selected new folder (if any)
            var folderFilesByName = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            var folderFilesByExtAndNum = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            var allFolderFiles = new List<string>();

            if (!string.IsNullOrWhiteSpace(newFolder) && Directory.Exists(newFolder))
            {
                try
                {
                    var opt = includeSub ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                    foreach (string f in Directory.EnumerateFiles(newFolder, "*.*", opt))
                    {
                        string fn = Path.GetFileName(f);
                        if (fn.StartsWith("~$", StringComparison.Ordinal)) continue;
                        string ext = Path.GetExtension(f).ToLowerInvariant();
                        if (ext != ".slddrw" && ext != ".pdf") continue;

                        allFolderFiles.Add(f);
                        if (!folderFilesByName.TryGetValue(fn, out var byName))
                        {
                            byName = new List<string>();
                            folderFilesByName[fn] = byName;
                        }
                        byName.Add(f);

                        string stem = Path.GetFileNameWithoutExtension(f);
                        var m = TrailingDigitsRx.Match(stem);
                        if (m.Success && int.TryParse(m.Groups[1].Value, out int num))
                        {
                            string key = $"{ext}|{num}";
                            if (!folderFilesByExtAndNum.TryGetValue(key, out var byNum))
                            {
                                byNum = new List<string>();
                                folderFilesByExtAndNum[key] = byNum;
                            }
                            byNum.Add(f);
                        }
                    }
                }
                catch { }
            }

            foreach (var row in _rows)
            {
                if (row.ManualPick && row.IsResolved)
                    continue;

                row.ManualPick = false;
                string oldPath = row.OldPath;
                string oldName = Path.GetFileName(oldPath);
                string oldExt = Path.GetExtension(oldPath).ToLowerInvariant();

                // 0. Check if already exists again on disk
                if (File.Exists(oldPath))
                {
                    row.NewPath = oldPath;
                    row.MatchReason = Loc.T("swp.relink.m_exists");
                    continue;
                }

                // 1. Direct Find -> Replace on full path
                if (!string.IsNullOrEmpty(findTxt))
                {
                    string replacedFull = oldPath.Replace(findTxt, replaceTxt, StringComparison.OrdinalIgnoreCase);
                    if (!string.Equals(replacedFull, oldPath, StringComparison.OrdinalIgnoreCase) && File.Exists(replacedFull))
                    {
                        row.NewPath = replacedFull;
                        row.MatchReason = Loc.T("swp.relink.m_replace");
                        continue;
                    }
                }

                // 2. Exact filename match inside selected new folder
                if (folderFilesByName.TryGetValue(oldName, out var exactList) && exactList.Count > 0)
                {
                    row.NewPath = exactList[0];
                    row.MatchReason = Loc.T("swp.relink.m_folder_exact");
                    continue;
                }

                // 3. Find -> Replace applied to filename inside selected new folder
                if (!string.IsNullOrEmpty(findTxt) && allFolderFiles.Count > 0)
                {
                    string replacedName = oldName.Replace(findTxt, replaceTxt, StringComparison.OrdinalIgnoreCase);
                    if (!string.Equals(replacedName, oldName, StringComparison.OrdinalIgnoreCase) &&
                        folderFilesByName.TryGetValue(replacedName, out var renamedList) && renamedList.Count > 0)
                    {
                        row.NewPath = renamedList[0];
                        row.MatchReason = Loc.T("swp.relink.m_folder_rename");
                        continue;
                    }
                }

                // 4. Smart trailing number + extension match (unambiguous unique candidate in new folder)
                if (smartNum && allFolderFiles.Count > 0)
                {
                    string stem = Path.GetFileNameWithoutExtension(oldPath);
                    var m = TrailingDigitsRx.Match(stem);
                    if (m.Success && int.TryParse(m.Groups[1].Value, out int num))
                    {
                        string key = $"{oldExt}|{num}";
                        if (folderFilesByExtAndNum.TryGetValue(key, out var candidates) && candidates.Count == 1)
                        {
                            row.NewPath = candidates[0];
                            row.MatchReason = Loc.T("swp.relink.m_smart_num");
                            continue;
                        }
                    }
                }

                row.NewPath = "";
                row.MatchReason = "";
            }

            UpdateSummary();
        }

        private void UpdateSummary()
        {
            int found = _rows.Count(r => r.IsResolved);
            int stillMissing = _rows.Count - found;
            SummaryText.Text = string.Format(Loc.T("swp.relink.summary"), found, _rows.Count, stillMissing);
            ApplyBtn.IsEnabled = found > 0;
            RemoveUnresolvedBtn.IsEnabled = stillMissing > 0;
        }

        private void RelinkGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (RelinkGrid.SelectedItem is not RelinkRow row) return;
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("swp.relink.pick_single", Path.GetFileName(row.OldPath)),
                Filter = Loc.T("cs.x0599")
            };
            if (Directory.Exists(NewFolderBox.Text?.Trim()))
                dlg.InitialDirectory = NewFolderBox.Text.Trim();
            if (dlg.ShowDialog(this) == true && File.Exists(dlg.FileName))
            {
                row.ManualPick = true;
                row.NewPath = dlg.FileName;
                row.MatchReason = Loc.T("swp.relink.m_manual");
                UpdateSummary();
            }
        }

        private void Apply_Click(object sender, RoutedEventArgs e)
        {
            ResolvedMappings.Clear();
            foreach (var r in _rows.Where(x => x.IsResolved))
                ResolvedMappings[r.SourceItem] = r.NewPath;
            DialogResult = true;
            Close();
        }

        private void RemoveUnresolved_Click(object sender, RoutedEventArgs e)
        {
            int missing = _rows.Count(r => !r.IsResolved);
            if (missing == 0) return;
            if (MessageBox.Show(this, string.Format(Loc.T("swp.relink.confirm_remove"), missing), Title,
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            ResolvedMappings.Clear();
            foreach (var r in _rows.Where(x => x.IsResolved))
                ResolvedMappings[r.SourceItem] = r.NewPath;
            RemoveUnresolvedRequested = true;
            DialogResult = true;
            Close();
        }
    }
}
