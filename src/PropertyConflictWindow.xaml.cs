using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace ToolArmory
{
    public partial class PropertyConflictWindow : Window
    {
        public enum PropertyIssueKind
        {
            Ok = 0,
            CrossScopeConflict = 1,
            CrossScopeDuplicate = 2,
            ValueConflictAcrossFiles = 3,
            EmptyOrBroken = 4
        }

        public class ConflictRow : INotifyPropertyChanged
        {
            private string _chosenValue;
            private string _renameTo = "";

            public string Scope { get; set; }
            public bool IsCustomScope { get; set; }
            public string PropertyName { get; set; }
            public string VariantsSummary { get; set; }
            public string PrimaryValue { get; set; } = "";
            public PropertyIssueKind IssueKind { get; set; }
            public bool ExistsInOtherScope { get; set; }
            public bool IsEmptyOrBroken { get; set; }
            public List<string> Options { get; set; } = new();

            public string ChosenValue
            {
                get => _chosenValue;
                set { if (_chosenValue != value) { _chosenValue = value; OnPropertyChanged(); } }
            }

            public string RenameTo
            {
                get => _renameTo;
                set { if (_renameTo != value) { _renameTo = value; OnPropertyChanged(); } }
            }

            public string IssueBadge => IssueKind switch
            {
                PropertyIssueKind.CrossScopeConflict => Loc.T("propmerge.issue.cross_conflict"),
                PropertyIssueKind.CrossScopeDuplicate => Loc.T("propmerge.issue.cross_dup"),
                PropertyIssueKind.ValueConflictAcrossFiles => Loc.T("propmerge.issue.file_conflict"),
                PropertyIssueKind.EmptyOrBroken => Loc.T("propmerge.issue.empty_broken"),
                _ => Loc.T("propmerge.issue.ok")
            };

            public string IssueBg => IssueKind switch
            {
                PropertyIssueKind.CrossScopeConflict => "#FEE2E2",
                PropertyIssueKind.EmptyOrBroken => "#FEF2F2",
                PropertyIssueKind.CrossScopeDuplicate => "#FEF3C7",
                PropertyIssueKind.ValueConflictAcrossFiles => "#FEF3C7",
                _ => "#EFF6FF"
            };

            public string IssueFg => IssueKind switch
            {
                PropertyIssueKind.CrossScopeConflict => "#B91C1C",
                PropertyIssueKind.EmptyOrBroken => "#B91C1C",
                PropertyIssueKind.CrossScopeDuplicate => "#B45309",
                PropertyIssueKind.ValueConflictAcrossFiles => "#B45309",
                _ => "#1D4ED8"
            };

            public string IssueBorder => IssueKind switch
            {
                PropertyIssueKind.CrossScopeConflict => "#FECACA",
                PropertyIssueKind.EmptyOrBroken => "#FECACA",
                PropertyIssueKind.CrossScopeDuplicate => "#FDE68A",
                PropertyIssueKind.ValueConflictAcrossFiles => "#FDE68A",
                _ => "#BFDBFE"
            };

            public event PropertyChangedEventHandler PropertyChanged;
            private void OnPropertyChanged([CallerMemberName] string name = null) =>
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private readonly IReadOnlyList<MacroQueueItem> _files;
        private readonly bool _launchSw;
        private readonly List<ConflictRow> _allRows = new();
        private readonly ObservableCollection<ConflictRow> _visibleRows = new();
        private readonly string _skipToken;
        private readonly string _deleteToken;
        private readonly string _moveToCfgToken;
        private readonly string _moveToCustToken;

        public PropertyConflictWindow(IReadOnlyList<MacroQueueItem> files, bool launchSw)
        {
            InitializeComponent();
            _files = files ?? Array.Empty<MacroQueueItem>();
            _launchSw = launchSw;
            _skipToken = Loc.T("propmerge.opt.skip");
            _deleteToken = Loc.T("propmerge.opt.delete");
            _moveToCfgToken = Loc.T("propmerge.opt.move_cfg");
            _moveToCustToken = Loc.T("propmerge.opt.move_cust");
            ConflictsGrid.ItemsSource = _visibleRows;
            StatusText.Text = string.Format(Loc.T("propmerge.ready"), _files.Count);
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) RefreshVisibleRows();
        }

        private void RefreshVisibleRows()
        {
            bool showAll = ShowAllPropsCheck.IsChecked == true;
            _visibleRows.Clear();
            foreach (var r in _allRows)
            {
                if (showAll || r.IssueKind != PropertyIssueKind.Ok)
                    _visibleRows.Add(r);
            }
            ApplyButton.IsEnabled = _allRows.Count > 0;
        }

        private static bool IsBrokenExpression(string raw, string resolved)
        {
            if (string.IsNullOrWhiteSpace(raw)) return true;
            bool looksLikeExpr = raw.Contains("$PRP", StringComparison.OrdinalIgnoreCase)
                || raw.Contains("\"SW-", StringComparison.OrdinalIgnoreCase);
            return looksLikeExpr && string.IsNullOrWhiteSpace(resolved);
        }

        private async void Scan_Click(object sender, RoutedEventArgs e)
        {
            if (_files.Count == 0) return;

            ScanButton.IsEnabled = false;
            ApplyButton.IsEnabled = false;
            _allRows.Clear();
            _visibleRows.Clear();
            Progress.Maximum = _files.Count;
            Progress.Value = 0;

            try
            {
                var perFileProps = await Task.Run(() =>
                {
                    var dict = new Dictionary<string, List<ReadPropertyEntry>>(StringComparer.OrdinalIgnoreCase);
                    int i = 0;
                    foreach (var f in _files)
                    {
                        var entries = SolidWorksMacroRunner.ReadPropertiesFromFile(f.FilePath, _launchSw);
                        dict[f.FilePath] = entries;
                        i++;
                        int cur = i;
                        Dispatcher.Invoke(() => Progress.Value = cur);
                    }
                    return dict;
                });

                string customLabel = Loc.T("swmacro.scope.custom");
                string cfgLabel = Loc.T("swmacro.scope.configs");

                // All (IsCustom, Name) pairs found across all scanned files
                var allKeys = perFileProps.Values
                    .SelectMany(list => list)
                    .Select(ent => (IsCustom: ent.Scope == customLabel, Scope: ent.Scope == customLabel ? customLabel : cfgLabel, Name: ent.Name))
                    .GroupBy(k => (k.IsCustom, k.Name.ToLowerInvariant()))
                    .Select(g => g.First())
                    .ToList();

                // Map property name -> scopes where it appears, plus dominant values per scope to detect Custom vs Config conflicts
                var scopeValuesByName = new Dictionary<string, Dictionary<bool, HashSet<string>>>(StringComparer.OrdinalIgnoreCase);
                foreach (var list in perFileProps.Values)
                {
                    foreach (var ent in list)
                    {
                        bool isCust = ent.Scope == customLabel;
                        if (!scopeValuesByName.TryGetValue(ent.Name, out var byScope))
                        {
                            byScope = new Dictionary<bool, HashSet<string>>();
                            scopeValuesByName[ent.Name] = byScope;
                        }
                        if (!byScope.TryGetValue(isCust, out var vals))
                        {
                            vals = new HashSet<string>(StringComparer.Ordinal);
                            byScope[isCust] = vals;
                        }
                        vals.Add(ent.Value ?? "");
                    }
                }

                int issuesCount = 0;
                foreach (var key in allKeys)
                {
                    var valueCounts = new Dictionary<string, int>(StringComparer.Ordinal);
                    int brokenCount = 0;
                    int presentCount = 0;

                    foreach (var f in _files)
                    {
                        var entries = perFileProps[f.FilePath];
                        var matches = entries.Where(ent =>
                            (ent.Scope == customLabel) == key.IsCustom &&
                            string.Equals(ent.Name, key.Name, StringComparison.OrdinalIgnoreCase)).ToList();

                        if (matches.Count == 0)
                        {
                            valueCounts.TryGetValue("", out int c);
                            valueCounts[""] = c + 1;
                            continue;
                        }

                        presentCount++;
                        var first = matches[0];
                        string raw = first.Value ?? "";
                        string res = first.ResolvedValue ?? "";
                        bool broken = IsBrokenExpression(raw, res);
                        if (broken) brokenCount++;

                        string displayKey = broken && !string.IsNullOrWhiteSpace(raw)
                            ? $"{raw} → (empty!)"
                            : raw;
                        valueCounts.TryGetValue(displayKey, out int cnt);
                        valueCounts[displayKey] = cnt + 1;
                    }

                    bool existsInOther = scopeValuesByName.TryGetValue(key.Name, out var scopeMap) && scopeMap.Count > 1;
                    bool crossScopeDiff = false;
                    if (existsInOther)
                    {
                        var customVals = scopeMap.TryGetValue(true, out var cv) ? cv : new HashSet<string>();
                        var cfgVals = scopeMap.TryGetValue(false, out var fv) ? fv : new HashSet<string>();
                        crossScopeDiff = !customVals.SetEquals(cfgVals);
                    }

                    bool multiFileDiff = valueCounts.Count > 1;
                    bool allEmptyOrBroken = presentCount > 0 && brokenCount == presentCount;

                    PropertyIssueKind kind = PropertyIssueKind.Ok;
                    if (crossScopeDiff) kind = PropertyIssueKind.CrossScopeConflict;
                    else if (allEmptyOrBroken || brokenCount > 0) kind = PropertyIssueKind.EmptyOrBroken;
                    else if (multiFileDiff) kind = PropertyIssueKind.ValueConflictAcrossFiles;
                    else if (existsInOther) kind = PropertyIssueKind.CrossScopeDuplicate;

                    if (kind != PropertyIssueKind.Ok) issuesCount++;

                    var ordered = valueCounts.OrderByDescending(kv => kv.Value).ToList();
                    string summary = string.Join("  |  ", ordered.Select(kv =>
                        string.IsNullOrEmpty(kv.Key) ? $"(empty) [{kv.Value}]" : $"\"{kv.Key}\" [{kv.Value}]"));

                    string primaryVal = ordered
                        .Select(kv => kv.Key.Replace(" → (empty!)", ""))
                        .FirstOrDefault(v => !string.IsNullOrEmpty(v)) ?? "";

                    var options = new List<string> { _skipToken, _deleteToken };
                    options.Add(key.IsCustom ? _moveToCfgToken : _moveToCustToken);
                    foreach (var kv in ordered)
                    {
                        string clean = kv.Key.Replace(" → (empty!)", "");
                        if (!string.IsNullOrEmpty(clean) && !options.Contains(clean))
                            options.Add(clean);
                    }

                    string defaultChoice = kind == PropertyIssueKind.ValueConflictAcrossFiles && !string.IsNullOrEmpty(primaryVal)
                        ? primaryVal
                        : _skipToken;

                    _allRows.Add(new ConflictRow
                    {
                        Scope = key.Scope,
                        IsCustomScope = key.IsCustom,
                        PropertyName = key.Name,
                        VariantsSummary = summary,
                        PrimaryValue = primaryVal,
                        IssueKind = kind,
                        ExistsInOtherScope = existsInOther,
                        IsEmptyOrBroken = allEmptyOrBroken || brokenCount > 0,
                        Options = options,
                        ChosenValue = defaultChoice
                    });
                }

                // Sort issues to the top for immediate visibility
                _allRows.Sort((a, b) =>
                {
                    int aPrio = a.IssueKind == PropertyIssueKind.Ok ? 99 : (int)a.IssueKind;
                    int bPrio = b.IssueKind == PropertyIssueKind.Ok ? 99 : (int)b.IssueKind;
                    int cmp = aPrio.CompareTo(bPrio);
                    if (cmp != 0) return cmp;
                    cmp = string.Compare(a.PropertyName, b.PropertyName, StringComparison.OrdinalIgnoreCase);
                    return cmp != 0 ? cmp : b.IsCustomScope.CompareTo(a.IsCustomScope);
                });

                RefreshVisibleRows();
                StatusText.Text = string.Format(Loc.T("propmerge.scan_summary"), _allRows.Count, issuesCount);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ScanButton.IsEnabled = true;
            }
        }

        private void MarkEmptyBrokenDelete_Click(object sender, RoutedEventArgs e)
        {
            int count = 0;
            foreach (var r in _allRows.Where(x => x.IsEmptyOrBroken))
            {
                r.ChosenValue = _deleteToken;
                count++;
            }
            StatusText.Text = string.Format(Loc.T("propmerge.marked_count"), count);
        }

        private void MarkDupKeepConfig_Click(object sender, RoutedEventArgs e)
        {
            int count = 0;
            foreach (var r in _allRows.Where(x => x.ExistsInOtherScope && x.IsCustomScope))
            {
                r.ChosenValue = _deleteToken;
                count++;
            }
            StatusText.Text = string.Format(Loc.T("propmerge.marked_count"), count);
        }

        private void MarkDupKeepCustom_Click(object sender, RoutedEventArgs e)
        {
            int count = 0;
            foreach (var r in _allRows.Where(x => x.ExistsInOtherScope && !x.IsCustomScope))
            {
                r.ChosenValue = _deleteToken;
                count++;
            }
            StatusText.Text = string.Format(Loc.T("propmerge.marked_count"), count);
        }

        private void ResetAllSkip_Click(object sender, RoutedEventArgs e)
        {
            foreach (var r in _allRows)
            {
                r.ChosenValue = _skipToken;
                r.RenameTo = "";
            }
        }

        private async void Apply_Click(object sender, RoutedEventArgs e)
        {
            var rules = new List<PropertyRuleItem>();
            foreach (var c in _allRows)
            {
                var scope = c.IsCustomScope ? PropertyScopeType.CustomOnly : PropertyScopeType.AllConfigurations;
                var otherScope = c.IsCustomScope ? PropertyScopeType.AllConfigurations : PropertyScopeType.CustomOnly;
                string targetName = c.RenameTo?.Trim();
                bool hasRename = !string.IsNullOrWhiteSpace(targetName)
                    && !string.Equals(targetName, c.PropertyName, StringComparison.OrdinalIgnoreCase);

                if (string.Equals(c.ChosenValue, _deleteToken, StringComparison.Ordinal))
                {
                    rules.Add(new PropertyRuleItem
                    {
                        Action = PropertyActionType.Delete,
                        Scope = scope,
                        PropertyName = c.PropertyName
                    });
                    continue;
                }

                if (string.Equals(c.ChosenValue, _moveToCfgToken, StringComparison.Ordinal) ||
                    string.Equals(c.ChosenValue, _moveToCustToken, StringComparison.Ordinal))
                {
                    string finalName = hasRename ? targetName : c.PropertyName;
                    rules.Add(new PropertyRuleItem
                    {
                        Action = PropertyActionType.SetOrAdd,
                        Scope = otherScope,
                        PropertyName = finalName,
                        PropertyValue = c.PrimaryValue ?? ""
                    });
                    rules.Add(new PropertyRuleItem
                    {
                        Action = PropertyActionType.Delete,
                        Scope = scope,
                        PropertyName = c.PropertyName
                    });
                    continue;
                }

                if (hasRename)
                {
                    rules.Add(new PropertyRuleItem
                    {
                        Action = PropertyActionType.Rename,
                        Scope = scope,
                        PropertyName = c.PropertyName,
                        PropertyValue = targetName
                    });
                }

                if (!string.Equals(c.ChosenValue, _skipToken, StringComparison.Ordinal))
                {
                    rules.Add(new PropertyRuleItem
                    {
                        Action = PropertyActionType.SetOrAdd,
                        Scope = scope,
                        PropertyName = hasRename ? targetName : c.PropertyName,
                        PropertyValue = c.ChosenValue ?? ""
                    });
                }
            }

            if (rules.Count == 0)
            {
                Close();
                return;
            }

            ApplyButton.IsEnabled = false;
            ScanButton.IsEnabled = false;
            try
            {
                var dummyMacro = new MacroDefinition
                {
                    Kind = MacroKind.BuiltInProperties,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = true
                };
                var runOpts = new MacroRunOptions
                {
                    LaunchSwIfNotRunning = _launchSw,
                    SaveModifiedDocs = true,
                    CloseOpenedDocs = true
                };

                var res = await Task.Run(() => SolidWorksMacroRunner.RunBatch(
                    dummyMacro,
                    _files,
                    rules,
                    runOpts,
                    onItemUpdated: null,
                    onLog: null,
                    onProgress: (done, total) => Dispatcher.Invoke(() =>
                    {
                        Progress.Maximum = total;
                        Progress.Value = done;
                    }),
                    CancellationToken.None));

                MessageBox.Show(
                    this,
                    string.Format(Loc.T("swmacro.run.summary"), res.Succeeded, res.Skipped, res.Failed),
                    Title,
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ApplyButton.IsEnabled = true;
                ScanButton.IsEnabled = true;
            }
        }
    }
}
