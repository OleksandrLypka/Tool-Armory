using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class DatabasesWindow : Window
    {
        private const string RefKeyPrintPresets = "__print_presets__";
        private const string RefKeySwPresets = "__sw_presets__";

        private sealed class RefNavItem
        {
            public string Key { get; set; } = "";
            public string Title { get; set; } = "";
            public int Count { get; set; }
        }

        private sealed class DieEditRow
        {
            public string Id { get; set; } = Guid.NewGuid().ToString("N");
            public double V { get; set; }
            public double Ri { get; set; }
            public double Bmin { get; set; }
            public double DieAngleDeg { get; set; } = 85;
            public double DieHeightMm { get; set; } = 60;
            public double DieWidthMm { get; set; } = 60;
            public double MaxTonnagePerMeter { get; set; } = 100;
            public string ModelName { get; set; } = "";
            public string TonnageMapText { get; set; } = "";
            public List<ToolPoint2D> CustomProfile { get; set; } = new();

            public static DieEditRow FromModel(FactoryDieInfo d) => new()
            {
                Id = string.IsNullOrWhiteSpace(d.Id) ? Guid.NewGuid().ToString("N") : d.Id,
                V = d.V,
                Ri = d.Ri,
                Bmin = d.Bmin,
                DieAngleDeg = d.DieAngleDeg,
                DieHeightMm = d.DieHeightMm,
                DieWidthMm = d.DieWidthMm,
                MaxTonnagePerMeter = d.MaxTonnagePerMeter,
                ModelName = d.ModelName ?? "",
                TonnageMapText = FormatTonnageMap(d.TonnageByThickness),
                CustomProfile = d.CustomProfile ?? new List<ToolPoint2D>()
            };

            public FactoryDieInfo ToModel() => new()
            {
                Id = string.IsNullOrWhiteSpace(Id) ? Guid.NewGuid().ToString("N") : Id,
                V = Math.Max(4, V),
                Ri = Math.Max(0.2, Ri),
                Bmin = Math.Max(3, Bmin),
                DieAngleDeg = Math.Clamp(DieAngleDeg, 20, 120),
                DieHeightMm = Math.Max(20, DieHeightMm),
                DieWidthMm = Math.Max(20, DieWidthMm),
                MaxTonnagePerMeter = Math.Max(10, MaxTonnagePerMeter),
                ModelName = ModelName ?? "",
                TonnageByThickness = ParseTonnageMap(TonnageMapText),
                CustomProfile = CustomProfile ?? new List<ToolPoint2D>()
            };

            private static string FormatTonnageMap(Dictionary<double, double> map)
            {
                if (map == null || map.Count == 0) return "";
                return string.Join("; ", map.OrderBy(kv => kv.Key)
                    .Select(kv => $"{kv.Key.ToString("0.##", CultureInfo.InvariantCulture)}:{kv.Value.ToString("0.#", CultureInfo.InvariantCulture)}"));
            }

            private static Dictionary<double, double> ParseTonnageMap(string raw)
            {
                var res = new Dictionary<double, double>();
                if (string.IsNullOrWhiteSpace(raw)) return res;
                foreach (var pair in raw.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = pair.Split(':');
                    if (kv.Length != 2) continue;
                    if (double.TryParse(kv[0].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double s) &&
                        double.TryParse(kv[1].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double p) &&
                        s > 0 && p > 0)
                    {
                        res[s] = p;
                    }
                }
                return res;
            }
        }

        private sealed class SwPresetRow
        {
            public PropertyRulePreset Model { get; set; }
            public string Name => Model?.Name ?? "";
            public int RulesCount => Model?.Rules?.Count ?? 0;
            public string Summary => Model?.Rules == null
                ? ""
                : string.Join(", ", Model.Rules.Select(r => $"{r.PropertyName}={r.PropertyValue}"));
        }

        private sealed class HubSnapshot
        {
            public string ActiveRefKey { get; set; } = EditableCatalogStore.PanelCutouts;
            public List<MaterialSpec> Materials { get; set; } = new();
            public List<ProfileSpec> Profiles { get; set; } = new();
            public List<DieEditRow> Dies { get; set; } = new();
            public List<PunchToolInfo> Punches { get; set; } = new();
            public List<PressBrakeInfo> Presses { get; set; } = new();
            public List<CatalogEntry> RefCatalogItems { get; set; } = new();
            public List<PrintPreset> PrintPresets { get; set; } = new();
        }

        private readonly ObservableCollection<MaterialSpec> _materials = new();
        private readonly ObservableCollection<ProfileSpec> _profiles = new();
        private readonly ObservableCollection<DieEditRow> _dies = new();
        private readonly ObservableCollection<PunchToolInfo> _punches = new();
        private readonly ObservableCollection<PressBrakeInfo> _presses = new();
        private readonly ObservableCollection<CatalogEntry> _catItems = new();
        private readonly ObservableCollection<PrintPreset> _printPresets = new();
        private readonly ObservableCollection<SwPresetRow> _swPresets = new();

        private string _activeRefKey = EditableCatalogStore.PanelCutouts;
        private bool _loading;
        private UndoRedoController _undo;

        public static void OpenOrFocus()
        {
            var existing = Application.Current?.Windows.OfType<DatabasesWindow>().FirstOrDefault();
            if (existing != null)
            {
                if (existing.WindowState == WindowState.Minimized)
                    existing.WindowState = WindowState.Normal;
                existing.Show();
                existing.Activate();
                return;
            }
            var win = new DatabasesWindow();
            win.Show();
            win.Activate();
        }

        public DatabasesWindow()
        {
            InitializeComponent();

            // Bind static enum lists once before setting DataGrid ItemsSources
            ProfileRoleCol.ItemsSource = Enum.GetValues(typeof(ProfileRole));
            PunchKindCol.ItemsSource = Enum.GetValues(typeof(PunchShapeKind));

            MaterialsGrid.ItemsSource = _materials;
            ProfilesGrid.ItemsSource = _profiles;
            DiesGrid.ItemsSource = _dies;
            PunchesGrid.ItemsSource = _punches;
            PressesGrid.ItemsSource = _presses;
            CatalogGrid.ItemsSource = _catItems;
            PrintPresetsGrid.ItemsSource = _printPresets;
            SwPresetsGrid.ItemsSource = _swPresets;

            HookCommitUndo(MaterialsGrid);
            HookCommitUndo(ProfilesGrid);
            HookCommitUndo(DiesGrid);
            HookCommitUndo(PunchesGrid);
            HookCommitUndo(PressesGrid);
            HookCommitUndo(CatalogGrid);
            HookCommitUndo(PrintPresetsGrid);

            LoadAllTabs();
            _undo = UndoRedoManager.Attach(this, CaptureSnapshot, RestoreSnapshot);
        }

        private void HookCommitUndo(DataGrid grid)
        {
            grid.CellEditEnding += (_, e) =>
            {
                if (e.EditAction == DataGridEditAction.Commit)
                    Dispatcher.BeginInvoke(new Action(() => _undo?.Record()));
            };
        }

        private void LoadAllTabs()
        {
            _loading = true;
            try
            {
                LoadMaterials();
                LoadProfiles();
                LoadTooling();
                LoadPresetLists();
                ReloadRefNav(_activeRefKey);
                LoadActiveRefPanel();
            }
            finally
            {
                _loading = false;
            }
            ApplySearchFilter();
        }

        private string CaptureSnapshot() => JsonSerializer.Serialize(new HubSnapshot
        {
            ActiveRefKey = _activeRefKey,
            Materials = _materials.Select(m => m.Clone()).ToList(),
            Profiles = _profiles.Select(p => p.Clone()).ToList(),
            Dies = _dies.ToList(),
            Punches = _punches.ToList(),
            Presses = _presses.ToList(),
            RefCatalogItems = _catItems.Select(x => x.Clone()).ToList(),
            PrintPresets = _printPresets.ToList()
        });

        private void RestoreSnapshot(string json)
        {
            var snap = JsonSerializer.Deserialize<HubSnapshot>(json);
            if (snap == null) return;
            _loading = true;
            try
            {
                if (!string.IsNullOrEmpty(snap.ActiveRefKey))
                    _activeRefKey = snap.ActiveRefKey;
                _materials.Clear();
                foreach (var m in snap.Materials ?? new()) _materials.Add(m);
                _profiles.Clear();
                foreach (var p in snap.Profiles ?? new()) _profiles.Add(p);
                _dies.Clear();
                foreach (var d in snap.Dies ?? new()) _dies.Add(d);
                _punches.Clear();
                foreach (var p in snap.Punches ?? new()) _punches.Add(p);
                _presses.Clear();
                foreach (var pr in snap.Presses ?? new()) _presses.Add(pr);
                _catItems.Clear();
                foreach (var x in snap.RefCatalogItems ?? new()) _catItems.Add(x);
                _printPresets.Clear();
                foreach (var pp in snap.PrintPresets ?? new()) _printPresets.Add(pp);
                ReloadRefNav(_activeRefKey);
                UpdateRefPanelVisibility();
            }
            finally
            {
                _loading = false;
            }
            ApplySearchFilter();
        }

        // ── TAB 1: UNIFIED MATERIALS ──

        private void LoadMaterials()
        {
            _materials.Clear();
            foreach (var m in EditableCatalogStore.GetMaterials())
                _materials.Add(m);
        }

        private void MatAdd_Click(object sender, RoutedEventArgs e)
        {
            var m = new MaterialSpec
            {
                Name = Loc.T("cat.new_item"),
                DensityKgM3 = 7850,
                KFactor = 0.38,
                RvCoeff = 0.16,
                DefaultThicknessMm = 1.5,
                FlangeAllowanceMm = 20,
                IsMetal = true
            };
            _materials.Add(m);
            MaterialsGrid.SelectedItem = m;
            MaterialsGrid.ScrollIntoView(m);
            _undo?.Record();
        }

        private void MatUp_Click(object sender, RoutedEventArgs e)
        {
            int idx = MaterialsGrid.SelectedIndex;
            if (idx <= 0) return;
            _materials.Move(idx, idx - 1);
            MaterialsGrid.SelectedIndex = idx - 1;
            _undo?.Record();
        }

        private void MatDown_Click(object sender, RoutedEventArgs e)
        {
            int idx = MaterialsGrid.SelectedIndex;
            if (idx < 0 || idx >= _materials.Count - 1) return;
            _materials.Move(idx, idx + 1);
            MaterialsGrid.SelectedIndex = idx + 1;
            _undo?.Record();
        }

        private void MatDelete_Click(object sender, RoutedEventArgs e)
        {
            if (MaterialsGrid.SelectedItem is not MaterialSpec m) return;
            _materials.Remove(m);
            _undo?.Record();
        }

        private void MatDedupe_Click(object sender, RoutedEventArgs e)
        {
            CommitGrid(MaterialsGrid);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var toRemove = new List<MaterialSpec>();
            foreach (var m in _materials)
            {
                string key = SolidWorksSldmatCleaner.NormalizeFuzzyName(m.Name);
                if (string.IsNullOrEmpty(key) || !seen.Add(key))
                    toRemove.Add(m);
            }
            if (toRemove.Count == 0)
            {
                StatusText.Text = Loc.T("db.status.dedupe_none");
                return;
            }
            foreach (var r in toRemove) _materials.Remove(r);
            _undo?.Record();
            StatusText.Text = Loc.T("db.status.dedupe_done", toRemove.Count);
        }

        private void MatReset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, Loc.T("cat.reset.confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            var defs = EditableCatalogStore.ResetMaterialsToDefaults();
            _materials.Clear();
            foreach (var m in defs) _materials.Add(m);
            _undo?.Record();
            StatusText.Text = Loc.T("cat.reset.done");
        }

        private void MatSave_Click(object sender, RoutedEventArgs e)
        {
            CommitGrid(MaterialsGrid);
            EditableCatalogStore.SaveMaterials(_materials);
            StatusText.Text = Loc.T("db.status.saved_cat", _materials.Count);
        }

        // ── TAB 2: UNIFIED PROFILES ──

        private void LoadProfiles()
        {
            _profiles.Clear();
            foreach (var p in EditableCatalogStore.GetProfiles())
                _profiles.Add(p);
        }

        private void ProfAdd_Click(object sender, RoutedEventArgs e)
        {
            ProfileRole role = ProfileRole.Universal;
            if (ProfileRoleFilterCombo?.SelectedItem is ComboBoxItem cbi &&
                Enum.TryParse<ProfileRole>(cbi.Tag?.ToString(), out var parsed))
            {
                role = parsed;
            }
            var p = new ProfileSpec
            {
                Name = Loc.T("cat.new_item"),
                Role = role,
                WidthMm = 40,
                HeightMm = 40,
                ThicknessMm = 2.0,
                MassPerUnit = 2.4
            };
            _profiles.Add(p);
            ProfilesGrid.SelectedItem = p;
            ProfilesGrid.ScrollIntoView(p);
            _undo?.Record();
        }

        private void ProfUp_Click(object sender, RoutedEventArgs e)
        {
            int idx = ProfilesGrid.SelectedIndex;
            if (idx <= 0) return;
            _profiles.Move(idx, idx - 1);
            ProfilesGrid.SelectedIndex = idx - 1;
            _undo?.Record();
        }

        private void ProfDown_Click(object sender, RoutedEventArgs e)
        {
            int idx = ProfilesGrid.SelectedIndex;
            if (idx < 0 || idx >= _profiles.Count - 1) return;
            _profiles.Move(idx, idx + 1);
            ProfilesGrid.SelectedIndex = idx + 1;
            _undo?.Record();
        }

        private void ProfDelete_Click(object sender, RoutedEventArgs e)
        {
            if (ProfilesGrid.SelectedItem is not ProfileSpec p) return;
            _profiles.Remove(p);
            _undo?.Record();
        }

        private void ProfDedupe_Click(object sender, RoutedEventArgs e)
        {
            CommitGrid(ProfilesGrid);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var toRemove = new List<ProfileSpec>();
            foreach (var p in _profiles)
            {
                string key = $"{p.Role}|{SolidWorksSldmatCleaner.NormalizeFuzzyName(p.Name)}";
                if (string.IsNullOrWhiteSpace(p.Name) || !seen.Add(key))
                    toRemove.Add(p);
            }
            if (toRemove.Count == 0)
            {
                StatusText.Text = Loc.T("db.status.dedupe_none");
                return;
            }
            foreach (var r in toRemove) _profiles.Remove(r);
            _undo?.Record();
            StatusText.Text = Loc.T("db.status.dedupe_done", toRemove.Count);
        }

        private void ProfReset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, Loc.T("cat.reset.confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            var defs = EditableCatalogStore.ResetProfilesToDefaults();
            _profiles.Clear();
            foreach (var p in defs) _profiles.Add(p);
            _undo?.Record();
            StatusText.Text = Loc.T("cat.reset.done");
        }

        private void ProfSave_Click(object sender, RoutedEventArgs e)
        {
            CommitGrid(ProfilesGrid);
            EditableCatalogStore.SaveProfiles(_profiles);
            StatusText.Text = Loc.T("db.status.saved_cat", _profiles.Count);
        }

        private void ProfileRoleFilterCombo_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || !IsLoaded || !ReferenceEquals(e.OriginalSource, ProfileRoleFilterCombo)) return;
            ApplyProfilesFilter();
        }

        // ── TAB 3: PRESS BRAKE TOOLING (DIES, PUNCHES, PRESSES) ──

        private void BendSub_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || DiesPanel == null || PunchesPanel == null || PressesPanel == null) return;
            DiesPanel.Visibility = SubDiesRadio?.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PunchesPanel.Visibility = SubPunchesRadio?.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PressesPanel.Visibility = SubPressesRadio?.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadTooling()
        {
            var lib = ToolingStore.Load();
            _dies.Clear();
            foreach (var d in lib.Dies) _dies.Add(DieEditRow.FromModel(d));

            _punches.Clear();
            foreach (var p in lib.Punches)
            {
                _punches.Add(new PunchToolInfo
                {
                    Id = p.Id,
                    Name = p.Name,
                    Kind = p.Kind,
                    TipRadiusMm = p.TipRadiusMm,
                    TipAngleDeg = p.TipAngleDeg,
                    HeightMm = p.HeightMm,
                    BodyWidthMm = p.BodyWidthMm,
                    NeckDepthMm = p.NeckDepthMm,
                    NeckHeightMm = p.NeckHeightMm,
                    TipOffsetXMm = p.TipOffsetXMm,
                    MaxTonnagePerMeter = p.MaxTonnagePerMeter,
                    CustomProfile = p.CustomProfile ?? new()
                });
            }

            _presses.Clear();
            foreach (var pr in lib.Presses)
            {
                _presses.Add(new PressBrakeInfo
                {
                    Id = pr.Id,
                    Name = pr.Name,
                    ControllerName = pr.ControllerName,
                    MaxForceTons = pr.MaxForceTons,
                    MaxBendLengthMm = pr.MaxBendLengthMm,
                    DaylightMm = pr.DaylightMm,
                    UpperBeamHeightMm = pr.UpperBeamHeightMm,
                    UpperBeamDepthMm = pr.UpperBeamDepthMm
                });
            }
        }

        private void DieAdd_Click(object sender, RoutedEventArgs e)
        {
            var row = new DieEditRow
            {
                V = 16, Ri = 2.7, Bmin = 11, DieAngleDeg = 85,
                DieHeightMm = 60, DieWidthMm = 60, MaxTonnagePerMeter = 100,
                ModelName = Loc.T("cat.new_item")
            };
            _dies.Add(row);
            DiesGrid.SelectedItem = row;
            DiesGrid.ScrollIntoView(row);
            _undo?.Record();
        }

        private void DieDelete_Click(object sender, RoutedEventArgs e)
        {
            if (DiesGrid.SelectedItem is not DieEditRow row) return;
            _dies.Remove(row);
            _undo?.Record();
        }

        private void DiesReset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, Loc.T("cat.reset.confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            var defs = ToolingStore.CreateFactoryDefaults().Dies;
            _dies.Clear();
            foreach (var d in defs) _dies.Add(DieEditRow.FromModel(d));
            ToolingSave_Click(sender, e);
            _undo?.Record();
        }

        private void PunchAdd_Click(object sender, RoutedEventArgs e)
        {
            var p = new PunchToolInfo
            {
                Name = Loc.T("cat.new_item"),
                Kind = PunchShapeKind.Straight,
                TipRadiusMm = 0.8, TipAngleDeg = 85, HeightMm = 105, BodyWidthMm = 26, MaxTonnagePerMeter = 100
            };
            _punches.Add(p);
            PunchesGrid.SelectedItem = p;
            PunchesGrid.ScrollIntoView(p);
            _undo?.Record();
        }

        private void PunchDelete_Click(object sender, RoutedEventArgs e)
        {
            if (PunchesGrid.SelectedItem is not PunchToolInfo p) return;
            _punches.Remove(p);
            _undo?.Record();
        }

        private void PunchesReset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, Loc.T("cat.reset.confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            var defs = ToolingStore.CreateFactoryDefaults().Punches;
            _punches.Clear();
            foreach (var p in defs) _punches.Add(p);
            ToolingSave_Click(sender, e);
            _undo?.Record();
        }

        private void PressAdd_Click(object sender, RoutedEventArgs e)
        {
            var pr = new PressBrakeInfo
            {
                Name = Loc.T("cat.new_item"),
                ControllerName = "CNC",
                MaxForceTons = 160, MaxBendLengthMm = 3000, DaylightMm = 420,
                UpperBeamHeightMm = 150, UpperBeamDepthMm = 100
            };
            _presses.Add(pr);
            PressesGrid.SelectedItem = pr;
            PressesGrid.ScrollIntoView(pr);
            _undo?.Record();
        }

        private void PressDelete_Click(object sender, RoutedEventArgs e)
        {
            if (PressesGrid.SelectedItem is not PressBrakeInfo pr) return;
            _presses.Remove(pr);
            _undo?.Record();
        }

        private void PressesReset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, Loc.T("cat.reset.confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            var defs = ToolingStore.CreateFactoryDefaults().Presses;
            _presses.Clear();
            foreach (var pr in defs) _presses.Add(pr);
            ToolingSave_Click(sender, e);
            _undo?.Record();
        }

        private void ToolingSave_Click(object sender, RoutedEventArgs e)
        {
            CommitGrid(DiesGrid);
            CommitGrid(PunchesGrid);
            CommitGrid(PressesGrid);

            var data = new ToolingLibraryData
            {
                Dies = _dies.Select(d => d.ToModel()).OrderBy(d => d.V).ToList(),
                Punches = _punches.ToList(),
                Presses = _presses.ToList()
            };
            ToolingStore.Save(data);
            StatusText.Text = Loc.T("db.status.saved_tooling", data.Dies.Count, data.Punches.Count, data.Presses.Count);
        }

        // ── TAB 4: SPECIALIZED REFERENCES & PRESETS ──

        private void ReloadRefNav(string selectKey)
        {
            var nav = new List<RefNavItem>
            {
                new() { Key = EditableCatalogStore.PanelCutouts, Title = Loc.T("cat.panel_cutouts"), Count = EditableCatalogStore.GetItems(EditableCatalogStore.PanelCutouts).Count },
                new() { Key = EditableCatalogStore.Bearings, Title = Loc.T("cat.bearings"), Count = EditableCatalogStore.GetItems(EditableCatalogStore.Bearings).Count },
                new() { Key = EditableCatalogStore.LaborOperations, Title = Loc.T("cat.labor_ops"), Count = EditableCatalogStore.GetItems(EditableCatalogStore.LaborOperations).Count },
                new() { Key = RefKeyPrintPresets, Title = Loc.T("db.sec.print_presets"), Count = _printPresets.Count },
                new() { Key = RefKeySwPresets, Title = Loc.T("db.sec.sw_presets"), Count = _swPresets.Count }
            };
            RefListBox.ItemsSource = nav;
            var match = nav.FirstOrDefault(x => x.Key.Equals(selectKey, StringComparison.OrdinalIgnoreCase)) ?? nav[0];
            _activeRefKey = match.Key;
            RefListBox.SelectedItem = match;
        }

        private void UpdateRefPanelVisibility()
        {
            bool isPrint = _activeRefKey == RefKeyPrintPresets;
            bool isSw = _activeRefKey == RefKeySwPresets;
            RefCatalogPanel.Visibility = (!isPrint && !isSw) ? Visibility.Visible : Visibility.Collapsed;
            RefPrintPresetsPanel.Visibility = isPrint ? Visibility.Visible : Visibility.Collapsed;
            RefSwPresetsPanel.Visibility = isSw ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadActiveRefPanel()
        {
            UpdateRefPanelVisibility();
            if (_activeRefKey == RefKeyPrintPresets || _activeRefKey == RefKeySwPresets)
                return;

            if (EditableCatalogStore.Schemas.TryGetValue(_activeRefKey, out var schema))
            {
                ConfigureCol(CatVal1Col, schema.Value1Header);
                ConfigureCol(CatVal2Col, schema.Value2Header);
                ConfigureCol(CatVal3Col, schema.Value3Header);
                ConfigureCol(CatTextCol, schema.TextHeader);
            }

            _catItems.Clear();
            foreach (var it in EditableCatalogStore.GetItems(_activeRefKey))
                _catItems.Add(it);
        }

        private static void ConfigureCol(DataGridColumn col, string header)
        {
            if (string.IsNullOrWhiteSpace(header))
            {
                col.Visibility = Visibility.Collapsed;
            }
            else
            {
                col.Visibility = Visibility.Visible;
                col.Header = header;
            }
        }

        private void RefListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || !ReferenceEquals(e.OriginalSource, RefListBox)) return;
            if (RefListBox.SelectedItem is not RefNavItem item) return;
            _activeRefKey = item.Key;
            LoadActiveRefPanel();
            _undo?.Record();
        }

        private void CatAdd_Click(object sender, RoutedEventArgs e)
        {
            var sample = _catItems.LastOrDefault();
            var entry = new CatalogEntry
            {
                Name = Loc.T("cat.new_item"),
                Value1 = sample?.Value1 ?? 1.0,
                Value2 = sample?.Value2 ?? 0,
                Value3 = sample?.Value3 ?? 0,
                TextValue = sample?.TextValue ?? ""
            };
            _catItems.Add(entry);
            CatalogGrid.SelectedItem = entry;
            CatalogGrid.ScrollIntoView(entry);
            _undo?.Record();
        }

        private void CatUp_Click(object sender, RoutedEventArgs e)
        {
            int idx = CatalogGrid.SelectedIndex;
            if (idx <= 0) return;
            _catItems.Move(idx, idx - 1);
            CatalogGrid.SelectedIndex = idx - 1;
            _undo?.Record();
        }

        private void CatDown_Click(object sender, RoutedEventArgs e)
        {
            int idx = CatalogGrid.SelectedIndex;
            if (idx < 0 || idx >= _catItems.Count - 1) return;
            _catItems.Move(idx, idx + 1);
            CatalogGrid.SelectedIndex = idx + 1;
            _undo?.Record();
        }

        private void CatDelete_Click(object sender, RoutedEventArgs e)
        {
            if (CatalogGrid.SelectedItem is not CatalogEntry entry) return;
            _catItems.Remove(entry);
            _undo?.Record();
        }

        private void CatReset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, Loc.T("cat.reset.confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            var defs = EditableCatalogStore.ResetToDefaults(_activeRefKey);
            _catItems.Clear();
            foreach (var it in defs) _catItems.Add(it);
            _loading = true;
            ReloadRefNav(_activeRefKey);
            _loading = false;
            _undo?.Record();
            StatusText.Text = Loc.T("cat.reset.done");
        }

        private void CatSave_Click(object sender, RoutedEventArgs e)
        {
            CommitGrid(CatalogGrid);
            EditableCatalogStore.SaveItems(_activeRefKey, _catItems);
            _loading = true;
            ReloadRefNav(_activeRefKey);
            _loading = false;
            StatusText.Text = Loc.T("db.status.saved_cat", _catItems.Count);
        }

        private void LoadPresetLists()
        {
            var s = SettingsStore.Load();
            _printPresets.Clear();
            foreach (var p in s.PrintPresets ?? new())
            {
                _printPresets.Add(new PrintPreset
                {
                    Name = p.Name,
                    PrinterName = p.PrinterName,
                    PaperSize = p.PaperSize,
                    PaperSource = p.PaperSource,
                    Orientation = p.Orientation,
                    ScaleToFit = p.ScaleToFit,
                    Copies = p.Copies
                });
            }

            _swPresets.Clear();
            foreach (var sp in SolidWorksMacroStore.GetAllPropertyPresets())
                _swPresets.Add(new SwPresetRow { Model = sp });
        }

        private void PrintPresetAdd_Click(object sender, RoutedEventArgs e)
        {
            var p = new PrintPreset
            {
                Name = Loc.T("cat.new_item"),
                PrinterName = SolidWorksPrintPipeline.GetDefaultPrinter(),
                PaperSize = "A4",
                Orientation = "Auto",
                ScaleToFit = true,
                Copies = 1
            };
            _printPresets.Add(p);
            PrintPresetsGrid.SelectedItem = p;
            _undo?.Record();
        }

        private void PrintPresetDel_Click(object sender, RoutedEventArgs e)
        {
            if (PrintPresetsGrid.SelectedItem is not PrintPreset p) return;
            _printPresets.Remove(p);
            _undo?.Record();
        }

        private void PrintPresetReset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, Loc.T("cat.reset.confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            string defPrinter = SolidWorksPrintPipeline.GetDefaultPrinter();
            _printPresets.Clear();
            _printPresets.Add(new PrintPreset { Name = Loc.T("cs.x0319"), PrinterName = defPrinter, PaperSize = "A4", Orientation = "Auto", ScaleToFit = true, Copies = 1 });
            _printPresets.Add(new PrintPreset { Name = Loc.T("cs.x0318"), PrinterName = defPrinter, PaperSize = "A3", Orientation = "Auto", ScaleToFit = true, Copies = 1 });
            _printPresets.Add(new PrintPreset { Name = Loc.T("cs.x0171"), PrinterName = SolidWorksPrintPipeline.PdfExportPrinterName, PaperSize = "A4", Orientation = "Auto", ScaleToFit = true, Copies = 1 });
            PrintPresetSave_Click(sender, e);
            _undo?.Record();
        }

        private void PrintPresetSave_Click(object sender, RoutedEventArgs e)
        {
            CommitGrid(PrintPresetsGrid);
            SettingsStore.Update(s =>
            {
                s.HasInitializedPrintPresets = true;
                s.PrintPresets = _printPresets.ToList();
            });
            _loading = true;
            ReloadRefNav(_activeRefKey);
            _loading = false;
            StatusText.Text = Loc.T("db.status.saved_presets", _printPresets.Count);
        }

        private void SwPresetDel_Click(object sender, RoutedEventArgs e)
        {
            if (SwPresetsGrid.SelectedItem is not SwPresetRow row) return;
            _swPresets.Remove(row);
            SolidWorksMacroStore.SaveUserPropertyPresets(_swPresets.Select(x => x.Model));
            _loading = true;
            ReloadRefNav(_activeRefKey);
            _loading = false;
            StatusText.Text = Loc.T("db.status.saved_presets", _swPresets.Count);
        }

        private void SwPresetReset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, Loc.T("cat.reset.confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            var defs = SolidWorksMacroStore.ResetPropertyPresetsToDefaults();
            _swPresets.Clear();
            foreach (var sp in defs) _swPresets.Add(new SwPresetRow { Model = sp });
            _loading = true;
            ReloadRefNav(_activeRefKey);
            _loading = false;
            StatusText.Text = Loc.T("cat.reset.done");
        }

        private void OpenMacros_Click(object sender, RoutedEventArgs e)
        {
            var win = new SolidWorksMacroWindow();
            win.Show();
        }

        // ── SEARCH, FOLDER, GLOBAL EXPORT / IMPORT ──

        private void SearchBox_Changed(object sender, TextChangedEventArgs e) => ApplySearchFilter();

        private void ApplyProfilesFilter()
        {
            var view = CollectionViewSource.GetDefaultView(_profiles);
            if (view == null) return;
            string q = SearchBox?.Text?.Trim() ?? "";
            string roleTag = (ProfileRoleFilterCombo?.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "All";
            bool filterRole = !string.Equals(roleTag, "All", StringComparison.OrdinalIgnoreCase);

            if (string.IsNullOrEmpty(q) && !filterRole)
            {
                view.Filter = null;
                return;
            }
            view.Filter = o =>
            {
                if (o is not ProfileSpec p) return false;
                if (filterRole && !p.Role.ToString().Equals(roleTag, StringComparison.OrdinalIgnoreCase))
                    return false;
                return string.IsNullOrEmpty(q) || QueueHelper.MatchesSearch(q, p.Name, p.Role.ToString());
            };
        }

        private void ApplySearchFilter()
        {
            string q = SearchBox?.Text?.Trim() ?? "";

            ApplyProfilesFilter();

            if (string.IsNullOrEmpty(q))
            {
                ClearFilter(_materials);
                ClearFilter(_dies);
                ClearFilter(_punches);
                ClearFilter(_presses);
                ClearFilter(_catItems);
                ClearFilter(_printPresets);
                ClearFilter(_swPresets);
                return;
            }

            SetFilter(_materials, o => o is MaterialSpec m && QueueHelper.MatchesSearch(q, m.Name, m.DensityKgM3.ToString(CultureInfo.InvariantCulture)));
            SetFilter(_dies, o => o is DieEditRow d && QueueHelper.MatchesSearch(q, d.ModelName, d.V.ToString(CultureInfo.InvariantCulture), d.TonnageMapText));
            SetFilter(_punches, o => o is PunchToolInfo p && QueueHelper.MatchesSearch(q, p.Name, p.Kind.ToString(), p.TipRadiusMm.ToString(CultureInfo.InvariantCulture)));
            SetFilter(_presses, o => o is PressBrakeInfo pr && QueueHelper.MatchesSearch(q, pr.Name, pr.ControllerName, pr.MaxForceTons.ToString(CultureInfo.InvariantCulture)));
            SetFilter(_catItems, o => o is CatalogEntry c && QueueHelper.MatchesSearch(q, c.Name, c.TextValue, c.Value1.ToString(CultureInfo.InvariantCulture)));
            SetFilter(_printPresets, o => o is PrintPreset pp && QueueHelper.MatchesSearch(q, pp.Name, pp.PrinterName, pp.PaperSize));
            SetFilter(_swPresets, o => o is SwPresetRow sp && QueueHelper.MatchesSearch(q, sp.Name, sp.Summary));
        }

        private static void ClearFilter<T>(ObservableCollection<T> list)
        {
            var view = CollectionViewSource.GetDefaultView(list);
            if (view != null && view.Filter != null) view.Filter = null;
        }

        private static void SetFilter<T>(ObservableCollection<T> list, Predicate<object> pred)
        {
            var view = CollectionViewSource.GetDefaultView(list);
            if (view != null) view.Filter = pred;
        }

        private static void CommitGrid(DataGrid grid)
        {
            try
            {
                grid.CommitEdit(DataGridEditingUnit.Cell, true);
                grid.CommitEdit(DataGridEditingUnit.Row, true);
            }
            catch { }
        }

        private void OpenFolder_Click(object sender, RoutedEventArgs e)
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ToolArmory");
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
        }

        private void ExportAll_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("db.btn.export_all"),
                Filter = "ToolArmory Backup (*.tabackup.json)|*.tabackup.json|JSON (*.json)|*.json",
                FileName = $"ToolArmory_Backup_{DateTime.Now:yyyy-MM-dd}.tabackup.json"
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                int files = SettingsBundleStore.ExportAll(dlg.FileName);
                StatusText.Text = Loc.T("db.status.exported", files, Path.GetFileName(dlg.FileName));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ImportAll_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("db.btn.import_all"),
                Filter = "ToolArmory Backup (*.tabackup.json)|*.tabackup.json|JSON (*.json)|*.json"
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var (files, _) = SettingsBundleStore.ImportAll(dlg.FileName);
                LoadAllTabs();
                _undo?.Record();
                StatusText.Text = Loc.T("db.status.imported", files);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
