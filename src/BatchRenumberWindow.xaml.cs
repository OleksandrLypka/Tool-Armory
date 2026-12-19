using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class BatchRenumberWindow : Window
    {
        private class RenameStep
        {
            public string OldBase { get; set; }
            public string NewBase { get; set; }
        }

        private readonly List<RenumberPreset> _presets = new();

        public BatchRenumberWindow(string initialFolder = null)
        {
            InitializeComponent();
            ReloadPresets();
            if (!string.IsNullOrWhiteSpace(initialFolder) && Directory.Exists(initialFolder))
            {
                FolderBox.Text = initialFolder;
                TryAutoDetectPrefix(silent: true);
            }
        }

        private void ReloadPresets(string selectName = null)
        {
            var data = MacroPresetsStore.Load();
            _presets.Clear();
            _presets.AddRange(data.RenumberPresets);
            RenumPresetCombo.ItemsSource = null;
            RenumPresetCombo.ItemsSource = _presets;
            if (_presets.Count > 0)
            {
                RenumPresetCombo.SelectedItem = !string.IsNullOrWhiteSpace(selectName)
                    ? _presets.FirstOrDefault(p => p.Name.Equals(selectName, StringComparison.OrdinalIgnoreCase)) ?? _presets[0]
                    : _presets[0];
            }
        }

        private RenumberPreset CaptureCurrentPreset(string name) => new()
        {
            Name = name,
            Prefix = PrefixBox.Text ?? "",
            MinNo = MinBox.Text?.Trim() ?? "1",
            MaxNo = MaxBox.Text?.Trim() ?? "50",
            Shift = ShiftBox.Text?.Trim() ?? "1",
            IncludeSubfolders = SubfoldersCheck.IsChecked == true,
            ExtraMaps = ExtraMapsBox.Text ?? ""
        };

        private void ApplyRenumPreset_Click(object sender, RoutedEventArgs e)
        {
            var p = RenumPresetCombo.SelectedItem as RenumberPreset
                ?? _presets.FirstOrDefault(x => x.Name.Equals(RenumPresetCombo.Text?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (p == null) return;
            PrefixBox.Text = p.Prefix ?? "";
            MinBox.Text = p.MinNo ?? "1";
            MaxBox.Text = p.MaxNo ?? "50";
            ShiftBox.Text = p.Shift ?? "1";
            SubfoldersCheck.IsChecked = p.IncludeSubfolders;
            ExtraMapsBox.Text = p.ExtraMaps ?? "";
        }

        private void SaveRenumPreset_Click(object sender, RoutedEventArgs e)
        {
            string name = RenumPresetCombo.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name))
                name = PrefixBox.Text?.Trim().TrimEnd('.');
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(this, Loc.T("swmacro.props.preset.noname"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var item = CaptureCurrentPreset(name);
            MacroPresetsStore.Update(d =>
            {
                d.RenumberPresets.RemoveAll(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                d.RenumberPresets.Add(item);
            });
            ReloadPresets(name);
        }

        private void DeleteRenumPreset_Click(object sender, RoutedEventArgs e)
        {
            string name = (RenumPresetCombo.SelectedItem as RenumberPreset)?.Name ?? RenumPresetCombo.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name)) return;
            MacroPresetsStore.Update(d => d.RenumberPresets.RemoveAll(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
            ReloadPresets();
        }

        private void ExportRenumPresetsJson_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("swmacro.props.json.export"),
                Filter = "ToolArmory Renumber Presets (*.tarenum.json)|*.tarenum.json|JSON (*.json)|*.json",
                DefaultExt = ".tarenum.json",
                FileName = "Renumber_Presets.tarenum.json"
            };
            if (dlg.ShowDialog(this) != true) return;
            var list = _presets.Count > 0 ? _presets : new List<RenumberPreset> { CaptureCurrentPreset("Renumber") };
            MacroPresetsStore.ExportToFile(dlg.FileName, list);
            MessageBox.Show(this, string.Format(Loc.T("swmacro.presets.json.exported"), list.Count, dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ImportRenumPresetsJson_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("swmacro.props.json.import"),
                Filter = "ToolArmory Renumber Presets (*.tarenum.json)|*.tarenum.json|JSON (*.json)|*.json"
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var imported = MacroPresetsStore.ImportPresetsFromFile<RenumberPreset>(dlg.FileName);
                if (imported.Count == 0) return;
                MacroPresetsStore.Update(d =>
                {
                    foreach (var it in imported)
                    {
                        if (string.IsNullOrWhiteSpace(it.Name)) it.Name = string.IsNullOrWhiteSpace(it.Prefix) ? "Preset" : it.Prefix.TrimEnd('.');
                        d.RenumberPresets.RemoveAll(x => x.Name.Equals(it.Name, StringComparison.OrdinalIgnoreCase));
                        d.RenumberPresets.Add(it);
                    }
                });
                ReloadPresets(imported[0].Name);
                ApplyRenumPreset_Click(sender, e);
                MessageBox.Show(this, string.Format(Loc.T("swmacro.presets.json.imported"), imported.Count), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BrowseFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog();
            if (dlg.ShowDialog(this) == true)
            {
                FolderBox.Text = dlg.FolderName;
                TryAutoDetectPrefix(silent: true);
            }
        }

        private void AutoDetectPrefix_Click(object sender, RoutedEventArgs e)
        {
            TryAutoDetectPrefix(silent: false);
        }

        private void TryAutoDetectPrefix(bool silent)
        {
            string folder = FolderBox.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                if (!silent) MessageBox.Show(this, Loc.T("drwcheck.err.folder"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var opt = SubfoldersCheck.IsChecked == true ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            var prtStems = Directory.GetFiles(folder, "*.sldprt", opt)
                .Where(f => !Path.GetFileName(f).StartsWith("~$", StringComparison.Ordinal))
                .Select(f => Path.GetFileNameWithoutExtension(f))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (prtStems.Count == 0)
            {
                if (!silent) StatusText.Text = Loc.T("renum.none_found");
                return;
            }

            // Split each stem into prefix + trailing digits (e.g. "PRJ.A.23.10.2026." + "001")
            var groups = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
            foreach (string s in prtStems)
            {
                int i = s.Length - 1;
                while (i >= 0 && char.IsDigit(s[i])) i--;
                if (i >= 0 && i < s.Length - 1 && int.TryParse(s.Substring(i + 1), out int n))
                {
                    string pref = s.Substring(0, i + 1);
                    if (!groups.TryGetValue(pref, out var list))
                        groups[pref] = list = new List<int>();
                    list.Add(n);
                }
            }

            if (groups.Count > 0)
            {
                var best = groups.OrderByDescending(g => g.Value.Count).First();
                PrefixBox.Text = best.Key;
                int minNonZero = best.Value.Where(v => v > 0).DefaultIfEmpty(1).Min();
                int maxVal = best.Value.Max();
                MinBox.Text = minNonZero.ToString();
                MaxBox.Text = maxVal.ToString();
                ShiftBox.Text = "0";
                StatusText.Text = Loc.T("renum.detected", best.Key, best.Value.Count, minNonZero, maxVal);
            }
        }

        private static string FormatNumberLikeSample(int num, int padWidth)
            => padWidth > 1 ? num.ToString().PadLeft(padWidth, '0') : num.ToString();

        private List<RenameStep> BuildSteps(out string folder, out bool includeSubfolders)
        {
            folder = FolderBox.Text?.Trim() ?? "";
            includeSubfolders = SubfoldersCheck.IsChecked == true;
            var steps = new List<RenameStep>();

            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                throw new InvalidOperationException(Loc.T("drwcheck.err.folder"));

            string oldPrefix = PrefixBox.Text ?? "";
            string newPrefix = string.IsNullOrWhiteSpace(NewPrefixBox?.Text) ? oldPrefix : NewPrefixBox.Text;
            bool prefixChanged = !string.Equals(oldPrefix, newPrefix, StringComparison.Ordinal);
            bool skipAsm = SkipAssembliesCheck?.IsChecked == true;

            if (!int.TryParse(MinBox.Text?.Trim(), out int minNum) ||
                !int.TryParse(MaxBox.Text?.Trim(), out int maxNum) ||
                !int.TryParse(ShiftBox.Text?.Trim(), out int shiftBy))
            {
                throw new InvalidOperationException(Loc.T("renum.err.numbers"));
            }

            var opt = includeSubfolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            string[] exts = { ".SLDPRT", ".SLDASM", ".SLDDRW" };
            var allFiles = Directory.GetFiles(folder, "*.*", opt)
                .Where(f => !Path.GetFileName(f).StartsWith("~$", StringComparison.Ordinal) &&
                            exts.Contains(Path.GetExtension(f).ToUpperInvariant()))
                .ToList();

            var asmStems = new HashSet<string>(
                allFiles.Where(f => Path.GetExtension(f).Equals(".SLDASM", StringComparison.OrdinalIgnoreCase))
                        .Select(f => Path.GetFileNameWithoutExtension(f)),
                StringComparer.OrdinalIgnoreCase);

            var allStems = allFiles.Select(f => Path.GetFileNameWithoutExtension(f))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            // Pure prefix rename mode (Shift == 0 and NewPrefix != OldPrefix): keeps numbering intact (000->000, 001->001...)
            if (shiftBy == 0 && prefixChanged && !string.IsNullOrEmpty(oldPrefix))
            {
                foreach (string stem in allStems.OrderBy(s => s, StringComparer.OrdinalIgnoreCase))
                {
                    if (!stem.StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                    string tail = stem.Substring(oldPrefix.Length);
                    steps.Add(new RenameStep { OldBase = stem, NewBase = newPrefix + tail });
                }
            }
            else if (shiftBy != 0 && maxNum >= minNum)
            {
                // Match actual stems (preserving zero-padding like 001 -> 002) and skip .SLDASM when SkipAssembliesCheck is ON
                var matchedNumeric = new List<(string stem, int num, int pad)>();
                foreach (string stem in allStems)
                {
                    if (skipAsm && asmStems.Contains(stem)) continue;
                    if (!stem.StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                    string tail = stem.Substring(oldPrefix.Length);
                    if (int.TryParse(tail, out int n) && n >= minNum && n <= maxNum)
                    {
                        if (skipAsm && n == 0) continue;
                        matchedNumeric.Add((stem, n, tail.Length));
                    }
                }

                var ordered = shiftBy > 0
                    ? matchedNumeric.OrderByDescending(x => x.num)
                    : matchedNumeric.OrderBy(x => x.num);

                foreach (var item in ordered)
                {
                    int targetNum = item.num + shiftBy;
                    if (targetNum < 0) continue;
                    string targetBase = newPrefix + FormatNumberLikeSample(targetNum, item.pad);
                    if (!string.Equals(item.stem, targetBase, StringComparison.OrdinalIgnoreCase))
                        steps.Add(new RenameStep { OldBase = item.stem, NewBase = targetBase });
                }

                // If prefix also changed, still rename assemblies' prefix while keeping their own number untouched
                if (prefixChanged && !string.IsNullOrEmpty(oldPrefix))
                {
                    foreach (string aStem in asmStems)
                    {
                        if (!aStem.StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                        string tail = aStem.Substring(oldPrefix.Length);
                        steps.Add(new RenameStep { OldBase = aStem, NewBase = newPrefix + tail });
                    }
                }
            }

            string extraRaw = ExtraMapsBox.Text ?? "";
            foreach (string rawLine in extraRaw.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = rawLine.IndexOf('=');
                if (eq <= 0) continue;
                string left = rawLine.Substring(0, eq).Trim();
                string right = rawLine.Substring(eq + 1).Trim();
                if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right)) continue;

                steps.Add(new RenameStep
                {
                    OldBase = oldPrefix + left,
                    NewBase = newPrefix + right
                });
            }

            return steps;
        }

        private void Preview_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var steps = BuildSteps(out string folder, out bool sub);
                var sb = new StringBuilder();
                int foundCount = 0;

                string[] exts = { ".SLDPRT", ".SLDASM", ".SLDDRW" };
                var opt = sub ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                var allFiles = Directory.GetFiles(folder, "*.*", opt);

                foreach (var st in steps)
                {
                    foreach (string ext in exts)
                    {
                        string match = allFiles.FirstOrDefault(f =>
                            string.Equals(Path.GetFileName(f), st.OldBase + ext, StringComparison.OrdinalIgnoreCase));
                        if (match != null)
                        {
                            string target = Path.Combine(Path.GetDirectoryName(match) ?? folder, st.NewBase + ext);
                            sb.AppendLine($"{Path.GetFileName(match)}  ->  {Path.GetFileName(target)}");
                            foundCount++;
                        }
                    }
                }

                LogBox.Text = foundCount > 0 ? sb.ToString() : Loc.T("renum.none_found");

                var gaps = DetectNumberGapsAfterSteps(folder, sub, PrefixBox.Text ?? "", steps);
                if (gaps.Count > 0)
                {
                    string gapList = string.Join(", ", gaps);
                    LogBox.AppendText($"\n⚠ {string.Format(Loc.T("renum.gaps_warn"), gapList)}\n");
                    StatusText.Text = string.Format(Loc.T("renum.preview.status"), foundCount) + "  |  ⚠ " + string.Format(Loc.T("renum.gaps_warn"), gapList);
                }
                else
                {
                    StatusText.Text = string.Format(Loc.T("renum.preview.status"), foundCount);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static List<int> DetectNumberGapsAfterSteps(string folder, bool sub, string prefix, List<RenameStep> steps)
        {
            var opt = sub ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            string[] exts = { ".SLDPRT", ".SLDASM", ".SLDDRW" };
            var virtualStems = new HashSet<string>(
                Directory.GetFiles(folder, "*.*", opt)
                    .Where(f => !Path.GetFileName(f).StartsWith("~$", StringComparison.Ordinal) &&
                                exts.Contains(Path.GetExtension(f).ToUpperInvariant()))
                    .Select(f => Path.GetFileNameWithoutExtension(f)),
                StringComparer.OrdinalIgnoreCase);

            foreach (var st in steps)
            {
                if (virtualStems.Remove(st.OldBase))
                    virtualStems.Add(st.NewBase);
            }

            var nums = new SortedSet<int>();
            foreach (string stem in virtualStems)
            {
                if (!stem.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                string tail = stem.Substring(prefix.Length);
                if (int.TryParse(tail, out int n))
                    nums.Add(n);
            }

            var gaps = new List<int>();
            if (nums.Count < 2) return gaps;

            int min = nums.Min;
            int max = nums.Max;
            for (int n = min; n <= max; n++)
            {
                if (!nums.Contains(n))
                {
                    gaps.Add(n);
                    if (gaps.Count >= 25) break;
                }
            }
            return gaps;
        }

        private async void Compact_Click(object sender, RoutedEventArgs e)
        {
            string folder = FolderBox.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                MessageBox.Show(this, Loc.T("drwcheck.err.folder"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string oldPrefix = PrefixBox.Text ?? "";
            string newPrefix = string.IsNullOrWhiteSpace(NewPrefixBox?.Text) ? oldPrefix : NewPrefixBox.Text;
            bool prefixChanged = !string.Equals(oldPrefix, newPrefix, StringComparison.Ordinal);
            bool skipAsm = SkipAssembliesCheck?.IsChecked == true;
            bool sub = SubfoldersCheck.IsChecked == true;
            if (!int.TryParse(MinBox.Text?.Trim(), out int startNum) || startNum < 1)
                startNum = 1;

            var opt = sub ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            string[] exts = { ".SLDPRT", ".SLDASM", ".SLDDRW" };
            var allFiles = Directory.GetFiles(folder, "*.*", opt)
                .Where(f => !Path.GetFileName(f).StartsWith("~$", StringComparison.Ordinal) &&
                            exts.Contains(Path.GetExtension(f).ToUpperInvariant()))
                .ToList();

            // Never compact/renumber assemblies (.SLDASM) or 000 when SkipAssembliesCheck is checked!
            var asmStems = new HashSet<string>(
                allFiles.Where(f => Path.GetExtension(f).Equals(".SLDASM", StringComparison.OrdinalIgnoreCase))
                        .Select(f => Path.GetFileNameWithoutExtension(f)),
                StringComparer.OrdinalIgnoreCase);

            var existingNums = allFiles
                .Select(f => Path.GetFileNameWithoutExtension(f))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(stem => !(skipAsm && asmStems.Contains(stem)))
                .Select(stem =>
                {
                    if (!stem.StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase)) return (Ok: false, Num: 0, Pad: 1, Stem: stem);
                    string tail = stem.Substring(oldPrefix.Length);
                    return int.TryParse(tail, out int n) ? (Ok: true, Num: n, Pad: tail.Length, Stem: stem) : (Ok: false, Num: 0, Pad: 1, Stem: stem);
                })
                .Where(x => x.Ok && x.Num >= startNum && !(skipAsm && x.Num == 0))
                .OrderBy(x => x.Num)
                .ToList();

            var steps = new List<RenameStep>();
            int nextNum = startNum;
            foreach (var item in existingNums)
            {
                string targetBase = newPrefix + FormatNumberLikeSample(nextNum, item.Pad);
                if (!string.Equals(item.Stem, targetBase, StringComparison.OrdinalIgnoreCase))
                    steps.Add(new RenameStep { OldBase = item.Stem, NewBase = targetBase });
                nextNum++;
            }

            // If prefix changed, also update assembly prefix while keeping assembly number (e.g. .000) intact!
            if (prefixChanged && !string.IsNullOrEmpty(oldPrefix))
            {
                foreach (string aStem in asmStems)
                {
                    if (!aStem.StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                    string tail = aStem.Substring(oldPrefix.Length);
                    steps.Add(new RenameStep { OldBase = aStem, NewBase = newPrefix + tail });
                }
            }

            if (steps.Count == 0)
            {
                MessageBox.Show(this, Loc.T("renum.compact.none"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var preview = string.Join("\n", steps.Select(s => $"{s.OldBase} -> {s.NewBase}"));
            var confirm = MessageBox.Show(
                this,
                string.Format(Loc.T("renum.compact.confirm"), steps.Count) + "\n\n" + preview,
                Title,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            RunButton.IsEnabled = false;
            CompactButton.IsEnabled = false;
            LogBox.Clear();
            try
            {
                int renamed = await Task.Run(() => ExecuteRenumber(steps, folder, sub));
                StatusText.Text = string.Format(Loc.T("renum.done"), renamed);
                MessageBox.Show(this, StatusText.Text, Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                RunButton.IsEnabled = true;
                CompactButton.IsEnabled = true;
            }
        }

        private async void Run_Click(object sender, RoutedEventArgs e)
        {
            List<RenameStep> steps;
            string folder;
            bool includeSub;
            try
            {
                steps = BuildSteps(out folder, out includeSub);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show(this, Loc.T("renum.confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            RunButton.IsEnabled = false;
            LogBox.Clear();

            try
            {
                int renamed = await Task.Run(() => ExecuteRenumber(steps, folder, includeSub));
                StatusText.Text = string.Format(Loc.T("renum.done"), renamed);
                MessageBox.Show(this, StatusText.Text, Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                RunButton.IsEnabled = true;
            }
        }

        private int ExecuteRenumber(List<RenameStep> steps, string folder, bool includeSub)
        {
            object swApp = SolidWorksComHelper.GetOrLaunchSolidWorks(true);
            string[] exts = { ".SLDPRT", ".SLDASM", ".SLDDRW" };
            var opt = includeSub ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            int count = 0;

            var renamedMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var st in steps)
            {
                var currentFiles = Directory.GetFiles(folder, "*.*", opt);
                var refContainers = currentFiles
                    .Where(f =>
                    {
                        string ext = Path.GetExtension(f).ToUpperInvariant();
                        return (ext == ".SLDASM" || ext == ".SLDDRW") &&
                               !Path.GetFileName(f).StartsWith("~$", StringComparison.Ordinal);
                    })
                    .ToList();

                foreach (string ext in exts)
                {
                    string oldFull = currentFiles.FirstOrDefault(f =>
                        string.Equals(Path.GetFileName(f), st.OldBase + ext, StringComparison.OrdinalIgnoreCase));
                    if (oldFull == null) continue;

                    string dir = Path.GetDirectoryName(oldFull) ?? folder;
                    string newFull = Path.Combine(dir, st.NewBase + ext);

                    if (File.Exists(newFull))
                    {
                        Dispatcher.Invoke(() => LogBox.AppendText($"[SKIP] Target exists: {Path.GetFileName(newFull)}\n"));
                        continue;
                    }

                    if (ext == ".SLDPRT" || ext == ".SLDASM")
                    {
                        foreach (string container in refContainers)
                        {
                            try
                            {
                                SolidWorksComHelper.CallBool(swApp, "ReplaceReferencedDocument", container, oldFull, newFull);
                            }
                            catch { }
                        }
                    }

                    File.Move(oldFull, newFull);
                    renamedMap[Path.GetFullPath(oldFull)] = Path.GetFullPath(newFull);
                    count++;
                    Dispatcher.Invoke(() => LogBox.AppendText($"[OK] {Path.GetFileName(oldFull)} -> {Path.GetFileName(newFull)}\n"));
                }
            }

            // Keep saved Print & DXF queues synchronized so renamed files never break saved queues
            if (renamedMap.Count > 0)
            {
                try
                {
                    SettingsStore.Update(s =>
                    {
                        if (s.PrintQueue != null)
                        {
                            foreach (var q in s.PrintQueue)
                            {
                                if (string.IsNullOrWhiteSpace(q.FilePath)) continue;
                                if (renamedMap.TryGetValue(Path.GetFullPath(q.FilePath), out string updated))
                                    q.FilePath = updated;
                            }
                        }
                        if (s.SwDxfQueue != null)
                        {
                            foreach (var q in s.SwDxfQueue)
                            {
                                if (string.IsNullOrWhiteSpace(q.PartPath)) continue;
                                if (renamedMap.TryGetValue(Path.GetFullPath(q.PartPath), out string updated))
                                {
                                    q.PartPath = updated;
                                    q.PartName = Path.GetFileName(updated);
                                }
                            }
                        }
                    });
                }
                catch { }
            }

            return count;
        }
    }
}
