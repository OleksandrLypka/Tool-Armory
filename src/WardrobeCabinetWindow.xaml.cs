using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ToolArmory
{
    public partial class WardrobeCabinetWindow : Window
    {
        private bool _loading;
        private WardrobeCalcResult _lastResult;
        private List<WardrobeCustomSection> _sections = new();
        private int _selectedSectionIndex;
        private UndoRedoController _undo;

        private sealed class WardrobeSnapshot
        {
            public double W { get; set; }
            public double H { get; set; }
            public double D { get; set; }
            public double Plinth { get; set; }
            public double T { get; set; }
            public double DoorT { get; set; }
            public double ShelfT { get; set; }
            public double Flange { get; set; }
            public bool Vent { get; set; }
            public int SelSec { get; set; }
            public List<WardrobeCustomSection> Sections { get; set; } = new();
        }

        // Cached canvas projection transform for mouse hit-testing & dragging
        private double _scale = 1.0;
        private double _originX;
        private double _floorY;
        private double _drawnW;
        private double _drawnH;

        // Active drag state
        private enum DragKind { None, Shelf, Rod, Hook }
        private DragKind _dragKind = DragKind.None;
        private int _dragSecIdx = -1;
        private int _dragItemIdx = -1;

        public WardrobeCabinetWindow()
        {
            InitializeComponent();
            ReloadMaterials();
            LoadPersisted();
            _undo = UndoRedoManager.Attach(this, CaptureSnapshot, RestoreSnapshot);
            CanvasHost.SizeChanged += (_, _) => DrawBlueprint();
            Loaded += (_, _) => Recalculate();
            Closing += (_, _) => SavePersisted();
        }

        private string CaptureSnapshot()
        {
            var p = ReadParams();
            return JsonSerializer.Serialize(new WardrobeSnapshot
            {
                W = p.WidthMm, H = p.HeightMm, D = p.DepthMm, Plinth = p.PlinthMm,
                T = p.ThicknessMm, DoorT = p.DoorThicknessMm, ShelfT = p.ShelfThicknessMm,
                Flange = p.FlangeAllowanceMm, Vent = p.HasVentilation,
                SelSec = _selectedSectionIndex,
                Sections = CloneSections(_sections)
            });
        }

        private void RestoreSnapshot(string json)
        {
            var snap = JsonSerializer.Deserialize<WardrobeSnapshot>(json);
            if (snap == null) return;
            _loading = true;
            try
            {
                WidthBox.Text = snap.W.ToString("0.#", CultureInfo.InvariantCulture);
                HeightBox.Text = snap.H.ToString("0.#", CultureInfo.InvariantCulture);
                DepthBox.Text = snap.D.ToString("0.#", CultureInfo.InvariantCulture);
                PlinthBox.Text = snap.Plinth.ToString("0.#", CultureInfo.InvariantCulture);
                ThickBox.Text = snap.T.ToString("0.##", CultureInfo.InvariantCulture);
                DoorThickBox.Text = snap.DoorT > 0 ? snap.DoorT.ToString("0.##", CultureInfo.InvariantCulture) : "";
                ShelfThickBox.Text = snap.ShelfT > 0 ? snap.ShelfT.ToString("0.##", CultureInfo.InvariantCulture) : "";
                FlangeBox.Text = snap.Flange.ToString("0.#", CultureInfo.InvariantCulture);
                VentCheck.IsChecked = snap.Vent;
                _sections = snap.Sections != null && snap.Sections.Count > 0 ? CloneSections(snap.Sections) : _sections;
                _selectedSectionIndex = Math.Clamp(snap.SelSec, 0, Math.Max(0, _sections.Count - 1));
                RefreshSectionSelectorAndPanel();
            }
            finally
            {
                _loading = false;
            }
            Recalculate(recordUndo: false);
        }

        private void LoadPersisted()
        {
            _loading = true;
            try
            {
                var s = SettingsStore.Load();
                WidthBox.Text = s.WardWidthMm.ToString("0.#", CultureInfo.InvariantCulture);
                HeightBox.Text = s.WardHeightMm.ToString("0.#", CultureInfo.InvariantCulture);
                DepthBox.Text = s.WardDepthMm.ToString("0.#", CultureInfo.InvariantCulture);
                PlinthBox.Text = s.WardPlinthMm.ToString("0.#", CultureInfo.InvariantCulture);
                ThickBox.Text = s.WardThickMm.ToString("0.##", CultureInfo.InvariantCulture);
                DoorThickBox.Text = s.WardDoorThickMm > 0 ? s.WardDoorThickMm.ToString("0.##", CultureInfo.InvariantCulture) : "";
                ShelfThickBox.Text = s.WardShelfThickMm > 0 ? s.WardShelfThickMm.ToString("0.##", CultureInfo.InvariantCulture) : "";
                FlangeBox.Text = s.WardFlangeMm.ToString("0.#", CultureInfo.InvariantCulture);
                MaterialCombo.SelectedIndex = Math.Clamp(s.WardMaterialIndex, 0, Math.Max(0, MaterialCombo.Items.Count - 1));
                VentCheck.IsChecked = s.WardHasVentilation;

                if (s.WardCustomSections != null && s.WardCustomSections.Count > 0)
                {
                    _sections = CloneSections(s.WardCustomSections);
                }
                else
                {
                    // Migrate legacy settings seamlessly
                    var legacy = new WardrobeParams
                    {
                        WidthMm = s.WardWidthMm,
                        HeightMm = s.WardHeightMm,
                        DepthMm = s.WardDepthMm,
                        PlinthMm = s.WardPlinthMm,
                        ThicknessMm = s.WardThickMm,
                        Sections = s.WardSections,
                        LayoutMode = s.WardLayoutMode,
                        HasTopShelf = s.WardHasTopShelf,
                        TopShelfDropMm = s.WardTopShelfDropMm,
                        HasBottomShelf = s.WardHasBottomShelf,
                        BottomShelfLiftMm = s.WardBottomShelfLiftMm,
                        ExtraShelvesCount = s.WardExtraShelves,
                        HasRod = s.WardHasRod,
                        RodDropBelowShelfMm = s.WardRodDropMm,
                        HooksPerSection = s.WardHooksPerSection,
                        HookDropBelowShelfMm = s.WardHookDropMm,
                        HookPlacementMode = s.WardHookPlacement
                    };
                    _sections = WardrobeCalculator.BuildSectionsFromLegacy(legacy);
                }

                if (_sections.Count == 0)
                    _sections = WardrobeCalculator.BuildPreset("locker2").CustomSections;

                _selectedSectionIndex = 0;
                RefreshSectionSelectorAndPanel();
            }
            finally
            {
                _loading = false;
            }
        }

        private void SavePersisted()
        {
            var p = ReadParams();
            int matIdx = MaterialCombo?.SelectedIndex ?? 0;
            SettingsStore.Update(s =>
            {
                s.WardWidthMm = p.WidthMm;
                s.WardHeightMm = p.HeightMm;
                s.WardDepthMm = p.DepthMm;
                s.WardPlinthMm = p.PlinthMm;
                s.WardThickMm = p.ThicknessMm;
                s.WardDoorThickMm = p.DoorThicknessMm;
                s.WardShelfThickMm = p.ShelfThicknessMm;
                s.WardFlangeMm = p.FlangeAllowanceMm;
                s.WardMaterialIndex = matIdx;
                s.WardSections = _sections.Count;
                s.WardHasVentilation = p.HasVentilation;
                s.WardCustomSections = CloneSections(_sections);
            });
        }

        private static List<WardrobeCustomSection> CloneSections(List<WardrobeCustomSection> src)
        {
            var res = new List<WardrobeCustomSection>();
            foreach (var sec in src)
            {
                res.Add(new WardrobeCustomSection
                {
                    WidthMm = sec.WidthMm,
                    HasRod = sec.HasRod,
                    RodHeightFromFloorMm = sec.RodHeightFromFloorMm,
                    Shelves = (sec.Shelves ?? new()).Select(sh => new WardrobeCustomShelf
                    {
                        HeightFromFloorMm = sh.HeightFromFloorMm,
                        ThicknessMm = sh.ThicknessMm
                    }).ToList(),
                    Hooks = (sec.Hooks ?? new()).Select(hk => new WardrobeCustomHook
                    {
                        Wall = hk.Wall,
                        CoordXmm = hk.CoordXmm,
                        HeightFromFloorMm = hk.HeightFromFloorMm
                    }).ToList()
                });
            }
            return res;
        }

        private void Preset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string tag) return;
            var preset = WardrobeCalculator.BuildPreset(tag);
            _loading = true;
            try
            {
                WidthBox.Text = preset.WidthMm.ToString("0.#", CultureInfo.InvariantCulture);
                HeightBox.Text = preset.HeightMm.ToString("0.#", CultureInfo.InvariantCulture);
                DepthBox.Text = preset.DepthMm.ToString("0.#", CultureInfo.InvariantCulture);
                PlinthBox.Text = preset.PlinthMm.ToString("0.#", CultureInfo.InvariantCulture);
                ThickBox.Text = preset.ThicknessMm.ToString("0.##", CultureInfo.InvariantCulture);
                DoorThickBox.Text = preset.DoorThicknessMm > 0 ? preset.DoorThicknessMm.ToString("0.##", CultureInfo.InvariantCulture) : "";
                ShelfThickBox.Text = preset.ShelfThicknessMm > 0 ? preset.ShelfThicknessMm.ToString("0.##", CultureInfo.InvariantCulture) : "";
                FlangeBox.Text = preset.FlangeAllowanceMm.ToString("0.#", CultureInfo.InvariantCulture);
                if (tag == "tool_cab" && MaterialCombo.Items.Count > 0)
                    MaterialCombo.SelectedIndex = 0; // Steel
                VentCheck.IsChecked = preset.HasVentilation;
                _sections = CloneSections(preset.CustomSections);
                _selectedSectionIndex = 0;
                RefreshSectionSelectorAndPanel();
            }
            finally
            {
                _loading = false;
            }
            Recalculate();
        }

        private void ReloadMaterials()
        {
            string prev = (MaterialCombo.SelectedItem as CatalogEntry)?.Name;
            var items = EditableCatalogStore.GetItems(EditableCatalogStore.WardrobeMaterials);
            MaterialCombo.ItemsSource = items;
            if (items.Count > 0)
            {
                var match = !string.IsNullOrEmpty(prev) ? items.FirstOrDefault(x => x.Name == prev) : null;
                MaterialCombo.SelectedItem = match ?? items[0];
            }
        }

        private void EditMaterialCatalog_Click(object sender, RoutedEventArgs e)
        {
            if (CatalogEditorDialog.Edit(EditableCatalogStore.WardrobeMaterials, this))
            {
                _loading = true;
                ReloadMaterials();
                _loading = false;
                Recalculate();
            }
        }

        private void MaterialCombo_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || MaterialCombo?.SelectedItem is not CatalogEntry item) return;
            _loading = true;
            if (item.Value2 > 0) ThickBox.Text = item.Value2.ToString("0.##", CultureInfo.InvariantCulture);
            FlangeBox.Text = item.Value3.ToString("0.#", CultureInfo.InvariantCulture);
            _loading = false;
            Recalculate();
        }

        private void Input_Changed(object sender, RoutedEventArgs e)
        {
            if (!_loading && IsLoaded) Recalculate();
        }

        private void CabinetWidth_Changed(object sender, TextChangedEventArgs e)
        {
            if (_loading || !IsLoaded || _sections.Count == 0) return;
            double newW = Math.Clamp(ParseD(WidthBox?.Text, 800), 250, 4000);
            double sumW = _sections.Sum(s => Math.Max(100, s.WidthMm));
            if (sumW > 0 && Math.Abs(newW - sumW) > 0.5)
            {
                double k = newW / sumW;
                foreach (var sec in _sections)
                    sec.WidthMm = Math.Round(Math.Max(100, sec.WidthMm * k), 1);
                _loading = true;
                RefreshSectionSelectorAndPanel();
                _loading = false;
            }
            Recalculate();
        }

        // ── FREE SECTION & SHELF EDITOR ──

        private WardrobeCustomSection CurrentSection =>
            (_sections.Count > 0 && _selectedSectionIndex >= 0 && _selectedSectionIndex < _sections.Count)
                ? _sections[_selectedSectionIndex]
                : null;

        private void RefreshSectionSelectorAndPanel()
        {
            bool prevLoading = _loading;
            _loading = true;
            try
            {
                if (_sections.Count == 0)
                    _sections.Add(new WardrobeCustomSection { WidthMm = ParseD(WidthBox?.Text, 800) });

                _selectedSectionIndex = Math.Clamp(_selectedSectionIndex, 0, _sections.Count - 1);

                ActiveSectionCombo.Items.Clear();
                for (int i = 0; i < _sections.Count; i++)
                    ActiveSectionCombo.Items.Add(Loc.T("ward.fb.sec_item", i + 1, $"{_sections[i].WidthMm:0}"));
                ActiveSectionCombo.SelectedIndex = _selectedSectionIndex;

                var sec = CurrentSection;
                if (sec != null)
                {
                    SectionWidthBox.Text = sec.WidthMm.ToString("0.#", CultureInfo.InvariantCulture);
                    SectionRodCheck.IsChecked = sec.HasRod;
                    SectionRodYBox.Text = sec.RodHeightFromFloorMm.ToString("0", CultureInfo.InvariantCulture);
                    SecHooksCntBox.Text = Math.Max(1, sec.Hooks.Count > 0 ? sec.Hooks.Count : 3).ToString(CultureInfo.InvariantCulture);
                    if (sec.Hooks.Count > 0)
                        SecHooksYBox.Text = sec.Hooks[0].HeightFromFloorMm.ToString("0", CultureInfo.InvariantCulture);
                    RebuildShelvesListUi(sec);
                }
            }
            finally
            {
                _loading = prevLoading;
            }
        }

        private void RebuildShelvesListUi(WardrobeCustomSection sec)
        {
            if (ShelvesListPanel == null) return;
            ShelvesListPanel.Children.Clear();
            sec.Shelves = (sec.Shelves ?? new()).OrderBy(sh => sh.HeightFromFloorMm).ToList();

            if (sec.Shelves.Count == 0)
            {
                ShelvesListPanel.Children.Add(new TextBlock
                {
                    Text = Loc.T("ward.fb.no_shelves"),
                    FontSize = 11,
                    Foreground = ThemeManager.AdaptiveBrush("#64748B", "#94A3B8"),
                    FontStyle = FontStyles.Italic,
                    Margin = new Thickness(2, 4, 2, 4),
                    TextWrapping = TextWrapping.Wrap
                });
                return;
            }

            double defaultT = ParseD(ShelfThickBox?.Text, 0);
            if (defaultT <= 0) defaultT = ParseD(ThickBox?.Text, 0.8);

            for (int i = 0; i < sec.Shelves.Count; i++)
            {
                int idx = i;
                var shelf = sec.Shelves[i];
                var row = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var numTb = new TextBlock
                {
                    Text = $"#{i + 1}",
                    VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ThemeManager.AdaptiveBrush("#475569", "#94A3B8")
                };
                Grid.SetColumn(numTb, 0);
                row.Children.Add(numTb);

                var yBox = new TextBox
                {
                    Text = shelf.HeightFromFloorMm.ToString("0.#", CultureInfo.InvariantCulture),
                    Padding = new Thickness(4, 2, 4, 2),
                    FontSize = 11,
                    HorizontalContentAlignment = HorizontalAlignment.Center,
                    ToolTip = Loc.T("ward.fb.shelf_y_tip")
                };
                yBox.LostFocus += (_, _) =>
                {
                    double v = ParseD(yBox.Text, shelf.HeightFromFloorMm);
                    if (Math.Abs(v - shelf.HeightFromFloorMm) > 0.05)
                    {
                        shelf.HeightFromFloorMm = Math.Round(v, 1);
                        RefreshSectionSelectorAndPanel();
                        Recalculate();
                    }
                };
                yBox.KeyDown += (_, ke) =>
                {
                    if (ke.Key == Key.Enter)
                    {
                        shelf.HeightFromFloorMm = Math.Round(ParseD(yBox.Text, shelf.HeightFromFloorMm), 1);
                        RefreshSectionSelectorAndPanel();
                        Recalculate();
                    }
                };
                Grid.SetColumn(yBox, 1);
                row.Children.Add(yBox);

                var tBox = new TextBox
                {
                    Text = shelf.ThicknessMm > 0 ? shelf.ThicknessMm.ToString("0.##", CultureInfo.InvariantCulture) : "",
                    Padding = new Thickness(3, 2, 3, 2),
                    FontSize = 11,
                    HorizontalContentAlignment = HorizontalAlignment.Center,
                    ToolTip = Loc.T("ward.fb.shelf_t_tip") + $" (t={defaultT:0.##})"
                };
                tBox.LostFocus += (_, _) =>
                {
                    double tv = ParseD(tBox.Text, 0);
                    if (Math.Abs(tv - shelf.ThicknessMm) > 0.01)
                    {
                        shelf.ThicknessMm = tv > 0 ? tv : 0;
                        Recalculate();
                    }
                };
                Grid.SetColumn(tBox, 3);
                row.Children.Add(tBox);

                var delBtn = new Button
                {
                    Content = "✕",
                    Padding = new Thickness(6, 1, 6, 1),
                    FontSize = 10.5
                };
                delBtn.Click += (_, _) =>
                {
                    if (idx >= 0 && idx < sec.Shelves.Count)
                    {
                        sec.Shelves.RemoveAt(idx);
                        RefreshSectionSelectorAndPanel();
                        Recalculate();
                    }
                };
                Grid.SetColumn(delBtn, 5);
                row.Children.Add(delBtn);

                ShelvesListPanel.Children.Add(row);
            }
        }

        private void ActiveSectionCombo_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || ActiveSectionCombo.SelectedIndex < 0) return;
            _selectedSectionIndex = ActiveSectionCombo.SelectedIndex;
            RefreshSectionSelectorAndPanel();
            DrawBlueprint();
        }

        private void AddSection_Click(object sender, RoutedEventArgs e)
        {
            if (_sections.Count >= 6) return;
            double newSecW = CurrentSection?.WidthMm ?? 450;
            _sections.Add(new WardrobeCustomSection { WidthMm = newSecW });
            _selectedSectionIndex = _sections.Count - 1;
            SyncTotalWidthFromSections();
            RefreshSectionSelectorAndPanel();
            Recalculate();
        }

        private void RemoveSection_Click(object sender, RoutedEventArgs e)
        {
            if (_sections.Count <= 1) return;
            _sections.RemoveAt(_selectedSectionIndex);
            _selectedSectionIndex = Math.Clamp(_selectedSectionIndex, 0, _sections.Count - 1);
            SyncTotalWidthFromSections();
            RefreshSectionSelectorAndPanel();
            Recalculate();
        }

        private void SectionWidthBox_Changed(object sender, TextChangedEventArgs e)
        {
            if (_loading || !IsLoaded || CurrentSection == null) return;
            double w = ParseD(SectionWidthBox.Text, CurrentSection.WidthMm);
            if (w >= 100 && w <= 3000)
            {
                CurrentSection.WidthMm = Math.Round(w, 1);
                SyncTotalWidthFromSections();
                UpdateSectionComboLabelsOnly();
                Recalculate();
            }
        }

        private void SyncTotalWidthFromSections()
        {
            double sum = Math.Round(_sections.Sum(s => Math.Max(100, s.WidthMm)), 1);
            bool prev = _loading;
            _loading = true;
            WidthBox.Text = sum.ToString("0.#", CultureInfo.InvariantCulture);
            _loading = prev;
        }

        private void UpdateSectionComboLabelsOnly()
        {
            bool prev = _loading;
            _loading = true;
            int sel = _selectedSectionIndex;
            ActiveSectionCombo.Items.Clear();
            for (int i = 0; i < _sections.Count; i++)
                ActiveSectionCombo.Items.Add(Loc.T("ward.fb.sec_item", i + 1, $"{_sections[i].WidthMm:0}"));
            ActiveSectionCombo.SelectedIndex = Math.Clamp(sel, 0, Math.Max(0, ActiveSectionCombo.Items.Count - 1));
            _loading = prev;
        }

        private void AddShelf_Click(object sender, RoutedEventArgs e)
        {
            var sec = CurrentSection;
            if (sec == null) return;
            double H = Math.Clamp(ParseD(HeightBox?.Text, 1800), 600, 3000);
            double plinth = Math.Clamp(ParseD(PlinthBox?.Text, 60), 0, H * 0.30);
            double val = ParseD(NewShelfValBox?.Text, 450);
            double shelfT = ParseD(NewShelfThickBox?.Text, 0);
            int refMode = NewShelfRefCombo?.SelectedIndex ?? 0;

            double yFloor;
            if (refMode == 0) // From floor
            {
                yFloor = val;
            }
            else if (refMode == 1) // From top
            {
                yFloor = H - val;
            }
            else // Above last shelf (or plinth)
            {
                double baseY = sec.Shelves.Count > 0 ? sec.Shelves.Max(sh => sh.HeightFromFloorMm) : plinth;
                yFloor = baseY + val;
            }

            yFloor = Math.Clamp(Math.Round(yFloor, 1), plinth + 40, H - 40);
            if (!TryFindFreeShelfY(sec, yFloor, -1, plinth + 40, H - 40, out double safeY))
            {
                MessageBox.Show(this, Loc.T("ward.err.shelf_no_space"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            sec.Shelves.Add(new WardrobeCustomShelf { HeightFromFloorMm = safeY, ThicknessMm = shelfT > 0 ? shelfT : 0 });
            RefreshSectionSelectorAndPanel();
            Recalculate();
        }

        private const double MinShelfGapMm = 30.0;

        private bool TryFindFreeShelfY(WardrobeCustomSection sec, double targetY, int ignoreIdx, double minY, double maxY, out double freeY)
        {
            freeY = Math.Clamp(targetY, minY, maxY);
            bool Collides(double y)
            {
                for (int i = 0; i < sec.Shelves.Count; i++)
                {
                    if (i == ignoreIdx) continue;
                    if (Math.Abs(sec.Shelves[i].HeightFromFloorMm - y) < MinShelfGapMm)
                        return true;
                }
                return false;
            }

            if (!Collides(freeY)) return true;

            double step = Math.Max(10.0, GetSnapStepMm());
            for (double offset = step; offset <= (maxY - minY); offset += step)
            {
                double up = freeY + offset;
                if (up <= maxY && !Collides(up)) { freeY = Math.Round(up, 1); return true; }
                double down = freeY - offset;
                if (down >= minY && !Collides(down)) { freeY = Math.Round(down, 1); return true; }
            }
            return false;
        }

        private void DistributeShelves_Click(object sender, RoutedEventArgs e)
        {
            var sec = CurrentSection;
            if (sec == null) return;
            int count = (int)Math.Clamp(ParseD(EvenShelfCountBox?.Text, 3), 1, 15);
            double H = Math.Clamp(ParseD(HeightBox?.Text, 1800), 600, 3000);
            double plinth = Math.Clamp(ParseD(PlinthBox?.Text, 60), 0, H * 0.30);
            sec.Shelves = WardrobeCalculator.BuildEvenShelves(plinth, H, count);
            RefreshSectionSelectorAndPanel();
            Recalculate();
        }

        private void ClearShelves_Click(object sender, RoutedEventArgs e)
        {
            var sec = CurrentSection;
            if (sec == null) return;
            sec.Shelves.Clear();
            RefreshSectionSelectorAndPanel();
            Recalculate();
        }

        private void SectionRod_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading || !IsLoaded || CurrentSection == null) return;
            CurrentSection.HasRod = SectionRodCheck.IsChecked == true;
            CurrentSection.RodHeightFromFloorMm = ParseD(SectionRodYBox.Text, CurrentSection.RodHeightFromFloorMm);
            Recalculate();
        }

        private void ApplySectionHooks_Click(object sender, RoutedEventArgs e)
        {
            var sec = CurrentSection;
            if (sec == null) return;
            int cnt = (int)Math.Clamp(ParseD(SecHooksCntBox?.Text, 3), 0, 12);
            double yHk = ParseD(SecHooksYBox?.Text, 1500);
            int mode = Math.Clamp(SecHooksWallCombo?.SelectedIndex ?? 0, 0, 2);
            double D = Math.Clamp(ParseD(DepthBox?.Text, 500), 250, 1200);
            double innerW = _lastResult?.Sections.ElementAtOrDefault(_selectedSectionIndex)?.InnerWidthMm ?? Math.Max(150, sec.WidthMm - 4);
            double innerD = Math.Max(150, D - 24);
            sec.Hooks = WardrobeCalculator.BuildDistributedHooks(innerW, innerD, yHk, cnt, mode);
            Recalculate();
        }

        private void ClearSectionHooks_Click(object sender, RoutedEventArgs e)
        {
            var sec = CurrentSection;
            if (sec == null) return;
            sec.Hooks.Clear();
            Recalculate();
        }

        private void AlignHooksRow_Click(object sender, RoutedEventArgs e)
        {
            var sec = CurrentSection;
            if (sec == null || sec.Hooks == null || sec.Hooks.Count == 0) return;

            double H = Math.Clamp(ParseD(HeightBox?.Text, 1800), 600, 3000);
            double plinth = Math.Clamp(ParseD(PlinthBox?.Text, 60), 0, H * 0.30);
            double D = Math.Clamp(ParseD(DepthBox?.Text, 500), 250, 1200);
            double innerW = _lastResult?.Sections.ElementAtOrDefault(_selectedSectionIndex)?.InnerWidthMm ?? Math.Max(150, sec.WidthMm - 4);
            double innerD = Math.Max(150, D - 24);

            // Common row Y: snapped average of existing hooks in this section
            double avgY = sec.Hooks.Average(h => h.HeightFromFloorMm);
            double rowY = Math.Clamp(SnapMm(avgY), plinth + 40, H - 30);

            var backHooks = sec.Hooks.Where(h => string.Equals(h.Wall, "Back", StringComparison.OrdinalIgnoreCase)).OrderBy(h => h.CoordXmm).ToList();
            if (backHooks.Count > 0)
            {
                double margin = Math.Min(120, innerW / (backHooks.Count + 1));
                double usable = Math.Max(0, innerW - 2 * margin);
                for (int i = 0; i < backHooks.Count; i++)
                {
                    backHooks[i].HeightFromFloorMm = rowY;
                    backHooks[i].CoordXmm = backHooks.Count == 1
                        ? Math.Round(innerW * 0.5, 1)
                        : Math.Round(margin + i * (usable / (backHooks.Count - 1)), 1);
                }
            }

            foreach (string sideWall in new[] { "Left", "Right" })
            {
                var sideHooks = sec.Hooks.Where(h => string.Equals(h.Wall, sideWall, StringComparison.OrdinalIgnoreCase)).OrderBy(h => h.CoordXmm).ToList();
                for (int i = 0; i < sideHooks.Count; i++)
                {
                    sideHooks[i].HeightFromFloorMm = rowY;
                    sideHooks[i].CoordXmm = Math.Round((i + 1) * (innerD / (sideHooks.Count + 1)), 1);
                }
            }

            RefreshSectionSelectorAndPanel();
            Recalculate();
        }

        // ── CALCULATION ──

        private WardrobeParams ReadParams()
        {
            double density = (MaterialCombo?.SelectedItem as CatalogEntry)?.Value1 ?? 7850;
            if (density < 100) density = 7850;

            return new WardrobeParams
            {
                WidthMm = ParseD(WidthBox?.Text, 800),
                HeightMm = ParseD(HeightBox?.Text, 1800),
                DepthMm = ParseD(DepthBox?.Text, 500),
                PlinthMm = ParseD(PlinthBox?.Text, 60),
                ThicknessMm = ParseD(ThickBox?.Text, 0.8),
                DoorThicknessMm = ParseD(DoorThickBox?.Text, 0),
                ShelfThicknessMm = ParseD(ShelfThickBox?.Text, 0),
                DensityKgM3 = density,
                FlangeAllowanceMm = ParseD(FlangeBox?.Text, 20),
                HasVentilation = VentCheck?.IsChecked == true,
                CustomSections = _sections
            };
        }

        private void Recalculate(bool recordUndo = true)
        {
            var p = ReadParams();
            var res = WardrobeCalculator.Calculate(p);
            _lastResult = res;

            if (recordUndo && _dragKind == DragKind.None)
                _undo?.Record();

            if (res.Warnings.Count > 0)
            {
                WarningsBorder.Visibility = Visibility.Visible;
                WarningsText.Text = "⚠ " + string.Join("\n⚠ ", res.Warnings);
            }
            else
            {
                WarningsBorder.Visibility = Visibility.Collapsed;
            }

            var sb = new StringBuilder();
            bool asym = res.Sections.Select(s => s.OuterWidthMm).Distinct().Count() > 1;
            string secWText = asym ? string.Join(" / ", res.Sections.Select(s => $"{s.InnerWidthMm:0}")) : $"{res.SectionInnerWidthMm:0.#}";
            string doorWText = asym ? string.Join(" / ", res.Sections.Select(s => $"{s.DoorWidthMm:0}")) : $"{res.DoorWidthMm:0.#}";
            sb.AppendLine(Loc.T("ward.sum.inner", secWText, $"{res.InnerHeightMm:0.#}", $"{res.InnerDepthMm:0.#}"));
            sb.AppendLine(Loc.T("ward.sum.door", res.Sections.Count, doorWText, $"{res.DoorHeightMm:0.#}"));
            sb.AppendLine(Loc.T("ward.rep.totals", $"{res.TotalSheetAreaM2:0.00}", $"{res.PaintAreaM2:0.00}", $"{res.EstimatedWeightKg:0.1}"));
            sb.Append(Loc.T("ward.rep.hw", res.TotalRods, res.TotalHooks, res.TotalHinges, res.TotalLocks, res.TotalShelfPins));
            SummaryMetricsText.Text = sb.ToString();

            BomGrid.ItemsSource = res.Parts;
            CoordsTextBox.Text = WardrobeCalculator.FormatReport(res);

            DrawBlueprint();
        }

        // ── INTERACTIVE 2D BLUEPRINT MOUSE HANDLERS ──

        private double GetSnapStepMm()
        {
            if (Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift)) return 1.0;
            if (SnapStepCombo?.SelectedItem is ComboBoxItem cbi && double.TryParse(cbi.Tag?.ToString(), out double step) && step > 0)
                return step;
            return 10.0;
        }

        private double SnapMm(double mm)
        {
            double step = GetSnapStepMm();
            return Math.Round(mm / step) * step;
        }

        private int HitTestSection(Point pt, out double xMm, out double yMm)
        {
            xMm = (pt.X - _originX) / Math.Max(0.01, _scale);
            yMm = (_floorY - pt.Y) / Math.Max(0.01, _scale);
            if (_lastResult == null) return -1;
            for (int i = 0; i < _lastResult.Sections.Count; i++)
            {
                var sec = _lastResult.Sections[i];
                if (xMm >= sec.OuterLeftX && xMm <= sec.OuterLeftX + sec.OuterWidthMm &&
                    yMm >= _lastResult.Input.PlinthMm && yMm <= _lastResult.Input.HeightMm)
                    return i;
            }
            return -1;
        }

        private void Canvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_lastResult == null) return;
            Point pt = e.GetPosition(BlueprintCanvas);
            int secIdx = HitTestSection(pt, out double xMm, out double yMm);
            if (secIdx < 0 || secIdx >= _sections.Count) return;

            if (secIdx != _selectedSectionIndex)
            {
                _selectedSectionIndex = secIdx;
                RefreshSectionSelectorAndPanel();
            }

            var sec = _sections[secIdx];
            var plan = _lastResult.Sections[secIdx];
            double H = _lastResult.Input.HeightMm;
            double plinth = _lastResult.Input.PlinthMm;
            double snappedY = Math.Clamp(SnapMm(yMm), plinth + 40, H - 40);

            if (ToolAddShelfRadio?.IsChecked == true)
            {
                if (!TryFindFreeShelfY(sec, snappedY, -1, plinth + 40, H - 40, out double freeY))
                    return;
                sec.Shelves.Add(new WardrobeCustomShelf { HeightFromFloorMm = freeY });
                RefreshSectionSelectorAndPanel();
                Recalculate();
                return;
            }

            if (ToolAddHookRadio?.IsChecked == true)
            {
                double xLocal = Math.Clamp(SnapMm(xMm - plan.InnerLeftX), 20, Math.Max(20, plan.InnerWidthMm - 20));
                sec.Hooks.Add(new WardrobeCustomHook { Wall = "Back", CoordXmm = xLocal, HeightFromFloorMm = snappedY });
                RefreshSectionSelectorAndPanel();
                Recalculate();
                return;
            }

            // Move / Select mode: check hit on Shelf, Rod, or Hook within 12 px
            double tolPx = 12.0;
            // 1) Check hooks first (smaller targets)
            for (int i = 0; i < sec.Hooks.Count; i++)
            {
                var hk = sec.Hooks[i];
                double hxPx = hk.Wall == "Left"
                    ? (_originX + plan.InnerLeftX * _scale + 7)
                    : (hk.Wall == "Right" ? (_originX + (plan.InnerLeftX + plan.InnerWidthMm) * _scale - 7) : (_originX + (plan.InnerLeftX + hk.CoordXmm) * _scale));
                double hyPx = _floorY - hk.HeightFromFloorMm * _scale;
                if (double.Hypot(pt.X - hxPx, pt.Y - hyPx) <= tolPx)
                {
                    _dragKind = DragKind.Hook;
                    _dragSecIdx = secIdx;
                    _dragItemIdx = i;
                    CanvasHost.CaptureMouse();
                    return;
                }
            }

            // 2) Check rod
            if (sec.HasRod)
            {
                double ryPx = _floorY - sec.RodHeightFromFloorMm * _scale;
                if (Math.Abs(pt.Y - ryPx) <= tolPx)
                {
                    _dragKind = DragKind.Rod;
                    _dragSecIdx = secIdx;
                    _dragItemIdx = 0;
                    CanvasHost.CaptureMouse();
                    return;
                }
            }

            // 3) Check shelves (closest within tolPx)
            int bestShelf = -1;
            double bestDist = tolPx;
            for (int i = 0; i < sec.Shelves.Count; i++)
            {
                double syPx = _floorY - sec.Shelves[i].HeightFromFloorMm * _scale;
                double d = Math.Abs(pt.Y - syPx);
                if (d <= bestDist)
                {
                    bestDist = d;
                    bestShelf = i;
                }
            }
            if (bestShelf >= 0)
            {
                _dragKind = DragKind.Shelf;
                _dragSecIdx = secIdx;
                _dragItemIdx = bestShelf;
                CanvasHost.CaptureMouse();
                return;
            }

            DrawBlueprint();
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (_dragKind == DragKind.None || _lastResult == null || _dragSecIdx < 0 || _dragSecIdx >= _sections.Count)
                return;

            Point pt = e.GetPosition(BlueprintCanvas);
            double xMm = (pt.X - _originX) / Math.Max(0.01, _scale);
            double yMm = (_floorY - pt.Y) / Math.Max(0.01, _scale);
            double H = _lastResult.Input.HeightMm;
            double plinth = _lastResult.Input.PlinthMm;
            double snappedY = Math.Clamp(SnapMm(yMm), plinth + 40, H - 40);

            var sec = _sections[_dragSecIdx];
            var plan = _lastResult.Sections[_dragSecIdx];

            if (_dragKind == DragKind.Shelf && _dragItemIdx >= 0 && _dragItemIdx < sec.Shelves.Count)
            {
                if (TryFindFreeShelfY(sec, snappedY, _dragItemIdx, plinth + 40, H - 40, out double freeY)
                    && Math.Abs(sec.Shelves[_dragItemIdx].HeightFromFloorMm - freeY) > 0.05)
                {
                    sec.Shelves[_dragItemIdx].HeightFromFloorMm = freeY;
                    Recalculate();
                }
            }
            else if (_dragKind == DragKind.Rod)
            {
                if (Math.Abs(sec.RodHeightFromFloorMm - snappedY) > 0.05)
                {
                    sec.RodHeightFromFloorMm = snappedY;
                    Recalculate();
                }
            }
            else if (_dragKind == DragKind.Hook && _dragItemIdx >= 0 && _dragItemIdx < sec.Hooks.Count)
            {
                var hk = sec.Hooks[_dragItemIdx];
                hk.HeightFromFloorMm = snappedY;
                if (hk.Wall == "Back")
                    hk.CoordXmm = Math.Clamp(SnapMm(xMm - plan.InnerLeftX), 20, Math.Max(20, plan.InnerWidthMm - 20));
                Recalculate();
            }
        }

        private void Canvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_dragKind != DragKind.None)
            {
                _dragKind = DragKind.None;
                _dragSecIdx = -1;
                _dragItemIdx = -1;
                CanvasHost.ReleaseMouseCapture();
                RefreshSectionSelectorAndPanel();
                Recalculate();
            }
        }

        private void Canvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_lastResult == null) return;
            Point pt = e.GetPosition(BlueprintCanvas);
            int secIdx = HitTestSection(pt, out _, out _);
            if (secIdx < 0 || secIdx >= _sections.Count) return;

            var sec = _sections[secIdx];
            var plan = _lastResult.Sections[secIdx];
            double tolPx = 14.0;

            // Delete nearest hook within tolPx
            for (int i = 0; i < sec.Hooks.Count; i++)
            {
                var hk = sec.Hooks[i];
                double hxPx = hk.Wall == "Left"
                    ? (_originX + plan.InnerLeftX * _scale + 7)
                    : (hk.Wall == "Right" ? (_originX + (plan.InnerLeftX + plan.InnerWidthMm) * _scale - 7) : (_originX + (plan.InnerLeftX + hk.CoordXmm) * _scale));
                double hyPx = _floorY - hk.HeightFromFloorMm * _scale;
                if (double.Hypot(pt.X - hxPx, pt.Y - hyPx) <= tolPx)
                {
                    sec.Hooks.RemoveAt(i);
                    _selectedSectionIndex = secIdx;
                    RefreshSectionSelectorAndPanel();
                    Recalculate();
                    return;
                }
            }

            // Delete nearest shelf within tolPx
            int bestShelf = -1;
            double bestDist = tolPx;
            for (int i = 0; i < sec.Shelves.Count; i++)
            {
                double syPx = _floorY - sec.Shelves[i].HeightFromFloorMm * _scale;
                double d = Math.Abs(pt.Y - syPx);
                if (d <= bestDist)
                {
                    bestDist = d;
                    bestShelf = i;
                }
            }
            if (bestShelf >= 0)
            {
                sec.Shelves.RemoveAt(bestShelf);
                _selectedSectionIndex = secIdx;
                RefreshSectionSelectorAndPanel();
                Recalculate();
            }
        }

        // ── 2D BLUEPRINT RENDERING ──

        private void DrawBlueprint()
        {
            if (_lastResult == null || BlueprintCanvas == null || CanvasHost == null) return;
            double cw = CanvasHost.ActualWidth;
            double ch = CanvasHost.ActualHeight;
            if (cw < 120 || ch < 120) return;

            BlueprintCanvas.Children.Clear();
            var r = _lastResult;
            var p = r.Input;

            double W = Math.Clamp(p.WidthMm, 250, 4000);
            double H = Math.Clamp(p.HeightMm, 600, 3000);
            double D = Math.Clamp(p.DepthMm, 250, 1200);
            double plinth = Math.Clamp(p.PlinthMm, 0, H * 0.30);

            double gapMm = Math.Max(180, W * 0.22);
            double totalWorldW = W + gapMm + D;
            double padL = 62, padR = 54, padT = 42, padB = 56;
            double scale = Math.Min((cw - padL - padR) / totalWorldW, (ch - padT - padB) / H);
            scale = Math.Max(0.05, scale);

            double drawnW = totalWorldW * scale;
            double drawnH = H * scale;
            double originX = padL + ((cw - padL - padR) - drawnW) * 0.5;
            double floorY = padT + ((ch - padT - padB) + drawnH) * 0.5;

            _scale = scale;
            _originX = originX;
            _floorY = floorY;
            _drawnW = drawnW;
            _drawnH = drawnH;

            double Fx(double xMm) => originX + xMm * scale;
            double Fy(double yMm) => floorY - yMm * scale;
            double Sx(double zMm) => originX + (W + gapMm + zMm) * scale;

            var bodyFill = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B));
            var innerFill = new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A));
            var activeInnerFill = new SolidColorBrush(Color.FromRgb(0x13, 0x20, 0x38));
            var plinthFill = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55));
            var outlineStroke = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8));
            var activeStroke = new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8));
            var shelfBrush = new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8));
            var thickShelfBrush = new SolidColorBrush(Color.FromRgb(0xC0, 0x84, 0xFC));
            var rodBrush = new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B));
            var hookBrush = new SolidColorBrush(Color.FromRgb(0x34, 0xD3, 0x99));
            var ventBrush = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B));
            var dimBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
            var dimAccent = new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA));
            var bayTextBrush = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8));

            // Floor baseline
            DrawLine(originX - 24, floorY, originX + drawnW + 24, floorY, new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)), 1.2, dashed: true);

            // ── VIEW 1: FRONT ELEVATION (CUTAWAY) ──
            DrawText(Fx(W * 0.5), Fy(H) - 24, Loc.T("ward.view.front"), dimAccent, 11.5, bold: true, centerX: true);
            DrawRect(Fx(0), Fy(H), W * scale, H * scale, bodyFill, outlineStroke, 1.8);
            if (plinth > 0)
                DrawRect(Fx(0), Fy(plinth), W * scale, plinth * scale, plinthFill, outlineStroke, 1.2);

            double defaultShelfT = p.ShelfThicknessMm > 0 ? p.ShelfThicknessMm : p.ThicknessMm;

            for (int i = 0; i < r.Sections.Count; i++)
            {
                var sec = r.Sections[i];
                bool isActive = i == _selectedSectionIndex;
                double x0 = Fx(sec.InnerLeftX);
                double sw = sec.InnerWidthMm * scale;
                double yTop = Fy(H - 12);
                double yBot = Fy(plinth + 12);
                double sh = Math.Max(10, yBot - yTop);

                DrawRect(x0, yTop, sw, sh, isActive ? activeInnerFill : innerFill,
                    isActive ? activeStroke : new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                    isActive ? 1.8 : 1.0);

                // Section badge (#1, #2...)
                DrawText(x0 + 5, yTop + 3, $"#{sec.Index}", isActive ? activeStroke : ventBrush, 10, bold: isActive);

                // Clear compartment heights
                var bayBounds = new List<double> { plinth + p.ThicknessMm };
                bayBounds.AddRange(sec.ShelfHeightsFromFloorMm);
                bayBounds.Add(H - p.ThicknessMm);
                bayBounds.Sort();
                for (int b = 0; b < bayBounds.Count - 1; b++)
                {
                    double bayH = bayBounds[b + 1] - bayBounds[b];
                    if (bayH >= 70)
                    {
                        double midY = Fy((bayBounds[b] + bayBounds[b + 1]) * 0.5);
                        DrawText(x0 + 5, midY - 6, $"{bayH:0}", bayTextBrush, 9.5);
                    }
                }

                // Shelves
                var collisionBrush = new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44));
                foreach (var shelf in sec.Shelves)
                {
                    double sy = Fy(shelf.HeightFromFloorMm);
                    bool customT = Math.Abs(shelf.ThicknessMm - defaultShelfT) > 0.05;
                    var br = shelf.HasCollision ? collisionBrush : (customT ? thickShelfBrush : shelfBrush);
                    DrawLine(x0 + 2, sy, x0 + sw - 2, sy, br, shelf.HasCollision ? 3.5 : (customT ? 3.2 : 2.5));
                    string lbl = customT ? $"{shelf.HeightFromFloorMm:0} (t{shelf.ThicknessMm:0.#})" : $"{shelf.HeightFromFloorMm:0}";
                    DrawText(x0 + sw - 4, sy - 13, lbl, br, 9.5, rightAlign: true);
                }

                // Hanger rod
                if (sec.RodHeightFromFloorMm.HasValue)
                {
                    double ry = Fy(sec.RodHeightFromFloorMm.Value);
                    DrawLine(x0 + 3, ry, x0 + sw - 3, ry, rodBrush, 3.0);
                    double cx = x0 + sw * 0.5;
                    double hw = Math.Min(sw * 0.34, 42);
                    DrawLine(cx, ry, cx, ry + 7, rodBrush, 1.3);
                    DrawLine(cx, ry + 7, cx - hw, ry + 18, rodBrush, 1.2);
                    DrawLine(cx, ry + 7, cx + hw, ry + 18, rodBrush, 1.2);
                    DrawLine(cx - hw, ry + 18, cx + hw, ry + 18, rodBrush, 1.0, dashed: true);
                }

                // Hooks
                foreach (var hk in sec.Hooks)
                {
                    double hy = Fy(hk.HeightFromFloorMm);
                    if (hk.Wall == "Back")
                        DrawHookGlyph(Fx(sec.InnerLeftX + hk.CoordXmm), hy, hookBrush);
                    else if (hk.Wall == "Left")
                        DrawHookGlyph(x0 + 7, hy, hookBrush);
                    else if (hk.Wall == "Right")
                        DrawHookGlyph(x0 + sw - 7, hy, hookBrush);
                }

                // Ventilation slots
                if (p.HasVentilation)
                {
                    double vw = Math.Min(sw * 0.55, 70);
                    double vx = x0 + (sw - vw) * 0.5;
                    for (int k = 0; k < 3; k++)
                    {
                        DrawLine(vx, yTop + 14 + k * 5, vx + vw, yTop + 14 + k * 5, ventBrush, 1.2);
                        DrawLine(vx, yBot - 10 - k * 5, vx + vw, yBot - 10 - k * 5, ventBrush, 1.2);
                    }
                }
            }

            // Front overall & per-section dimensions
            bool showSecDims = r.Sections.Count > 1;
            if (showSecDims)
            {
                foreach (var sec in r.Sections)
                    DrawDimH(Fx(sec.OuterLeftX), Fx(sec.OuterLeftX + sec.OuterWidthMm), floorY + 11, $"{sec.OuterWidthMm:0}", dimAccent);
                DrawDimH(Fx(0), Fx(W), floorY + 30, Loc.T("cs.x0249", $"{W:0}"), dimBrush);
            }
            else
            {
                DrawDimH(Fx(0), Fx(W), floorY + 20, Loc.T("cs.x0249", $"{W:0}"), dimBrush);
            }
            DrawDimV(Fx(0) - 24, Fy(0), Fy(H), Loc.T("cs.x0249", $"{H:0}"), dimBrush);

            // ── VIEW 2: SIDE CROSS-SECTION (of selected section) ──
            var repSec = r.Sections.ElementAtOrDefault(_selectedSectionIndex) ?? r.Sections.FirstOrDefault();
            string sideTitle = repSec != null ? $"{Loc.T("ward.view.side")} (#{repSec.Index})" : Loc.T("ward.view.side");
            DrawText(Sx(D * 0.5), Fy(H) - 24, sideTitle, dimAccent, 11.5, bold: true, centerX: true);
            DrawRect(Sx(0), Fy(H), D * scale, H * scale, bodyFill, outlineStroke, 1.8);
            if (plinth > 0)
                DrawRect(Sx(0), Fy(plinth), D * scale, plinth * scale, plinthFill, outlineStroke, 1.2);

            double sInnerX = Sx(14);
            double sInnerW = Math.Max(10, (D - 34) * scale);
            double sTopY = Fy(H - 12);
            double sBotY = Fy(plinth + 12);
            DrawRect(sInnerX, sTopY, sInnerW, Math.Max(10, sBotY - sTopY), innerFill, new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)), 1.0);

            if (repSec != null)
            {
                foreach (var shelf in repSec.Shelves)
                {
                    double sy = Fy(shelf.HeightFromFloorMm);
                    DrawLine(sInnerX + 2, sy, sInnerX + sInnerW - 6, sy, shelfBrush, 2.4);
                }

                if (repSec.RodHeightFromFloorMm.HasValue)
                {
                    double ry = Fy(repSec.RodHeightFromFloorMm.Value);
                    double rz = Sx(D * 0.5);
                    var ell = new Ellipse { Width = 10, Height = 10, Fill = rodBrush, Stroke = Brushes.White, StrokeThickness = 1 };
                    Canvas.SetLeft(ell, rz - 5);
                    Canvas.SetTop(ell, ry - 5);
                    BlueprintCanvas.Children.Add(ell);
                    DrawText(rz + 8, ry - 7, "Ø25", rodBrush, 9.5);
                }

                var anyHook = repSec.Hooks.FirstOrDefault();
                if (anyHook != null)
                {
                    double hy = Fy(anyHook.HeightFromFloorMm);
                    DrawLine(sInnerX + 2, hy - 5, sInnerX + 2, hy + 5, hookBrush, 2.2);
                    DrawLine(sInnerX + 2, hy, sInnerX + 14, hy, hookBrush, 2.0);
                    DrawLine(sInnerX + 14, hy, sInnerX + 17, hy - 5, hookBrush, 2.0);
                }
            }

            DrawDimH(Sx(0), Sx(D), floorY + 20, Loc.T("cs.x0249", $"{D:0}"), dimBrush);
            if (plinth > 0)
                DrawDimV(Sx(D) + 18, Fy(0), Fy(plinth), $"{plinth:0}", dimBrush);
        }

        private void DrawHookGlyph(double cx, double cy, Brush brush)
        {
            var dot = new Ellipse { Width = 6, Height = 6, Fill = brush };
            Canvas.SetLeft(dot, cx - 3);
            Canvas.SetTop(dot, cy - 3);
            BlueprintCanvas.Children.Add(dot);
            DrawLine(cx, cy + 3, cx, cy + 9, brush, 1.6);
            DrawLine(cx, cy + 9, cx + 4, cy + 6, brush, 1.5);
        }

        private void DrawRect(double x, double y, double w, double h, Brush fill, Brush stroke, double thickness)
        {
            var rect = new Rectangle
            {
                Width = Math.Max(1, w),
                Height = Math.Max(1, h),
                Fill = fill,
                Stroke = stroke,
                StrokeThickness = thickness
            };
            Canvas.SetLeft(rect, x);
            Canvas.SetTop(rect, y);
            BlueprintCanvas.Children.Add(rect);
        }

        private void DrawLine(double x1, double y1, double x2, double y2, Brush stroke, double thickness, bool dashed = false)
        {
            var line = new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = stroke, StrokeThickness = thickness };
            if (dashed) line.StrokeDashArray = new DoubleCollection { 4, 3 };
            BlueprintCanvas.Children.Add(line);
        }

        private void DrawText(double x, double y, string text, Brush fg, double fontSize = 10.5, bool bold = false, bool centerX = false, bool rightAlign = false)
        {
            var tb = new TextBlock
            {
                Text = text,
                Foreground = fg,
                FontSize = fontSize,
                FontFamily = new FontFamily("Consolas"),
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
            };
            tb.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double left = x;
            if (centerX) left = x - tb.DesiredSize.Width * 0.5;
            else if (rightAlign) left = x - tb.DesiredSize.Width;
            Canvas.SetLeft(tb, left);
            Canvas.SetTop(tb, y);
            BlueprintCanvas.Children.Add(tb);
        }

        private void DrawDimH(double x1, double x2, double y, string label, Brush brush)
        {
            DrawLine(x1, y, x2, y, brush, 1.0);
            DrawLine(x1, y - 4, x1, y + 4, brush, 1.0);
            DrawLine(x2, y - 4, x2, y + 4, brush, 1.0);
            DrawText((x1 + x2) * 0.5, y + 4, label, brush, 10.5, bold: true, centerX: true);
        }

        private void DrawDimV(double x, double yBottom, double yTop, string label, Brush brush)
        {
            DrawLine(x, yTop, x, yBottom, brush, 1.0);
            DrawLine(x - 4, yTop, x + 4, yTop, brush, 1.0);
            DrawLine(x - 4, yBottom, x + 4, yBottom, brush, 1.0);
            DrawText(x - 4, (yTop + yBottom) * 0.5 - 7, label, brush, 10, bold: true, rightAlign: true);
        }

        private void CopySpec_Click(object sender, RoutedEventArgs e)
        {
            if (_lastResult == null) return;
            Clipboard.SetText(WardrobeCalculator.FormatReport(_lastResult));
            MessageBox.Show(this, Loc.T("cal.copied"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private static double ParseD(string raw, double fallback)
        {
            if (MathExpressionHelper.TryEvaluateExpression(raw, out double exprVal))
                return exprVal;
            string norm = (raw ?? "").Trim().Replace(',', '.');
            return double.TryParse(norm, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : fallback;
        }
    }
}
