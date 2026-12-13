using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class BendSimulatorWindow : Window
    {
        private readonly ObservableCollection<PartSegmentItem> _segments = new();
        private BendSimulationSummary _lastSummary;
        private int _currentStepIdx = 0;
        private bool _isInitialized = false;
        private UndoRedoController _undo;

        private sealed class BendSimSnapshot
        {
            public double Thickness { get; set; }
            public double BendLength { get; set; }
            public double Tensile { get; set; }
            public List<PartSegmentItem> Segments { get; set; } = new();
        }

        private double _zoom = 1.0;
        private Point _panOffset = new Point(0, 0);
        private bool _isDragging = false;
        private Point _lastDragPoint;

        public BendSimulatorWindow()
        {
            InitializeComponent();
            SegmentsGrid.ItemsSource = _segments;

            var saved = SettingsStore.Load();
            SheetThicknessBox.Text = saved.BendSimThicknessMm.ToString("0.##", CultureInfo.InvariantCulture);
            BendLengthBox.Text = saved.BendSimBendLengthMm.ToString("0.#", CultureInfo.InvariantCulture);
            TensileBox.Text = saved.BendSimTensileMpa.ToString("0.#", CultureInfo.InvariantCulture);

            ReloadToolingCombos(saved.BendSimLastPressId, saved.BendSimLastPunchId, saved.BendSimLastDieId);
            LoadPresetProfile(0);

            _isInitialized = true;
            CanvasContainer.SizeChanged += (_, _) => RenderCurrentStep();
            ToolingStore.LibraryChanged += OnExternalToolingChanged;
            Closing += (_, _) =>
            {
                ToolingStore.LibraryChanged -= OnExternalToolingChanged;
                SaveRememberedState();
            };

            RunSimulation();
            _undo = UndoRedoManager.Attach(this, CaptureSnapshot, RestoreSnapshot);
        }

        private string CaptureSnapshot()
        {
            return JsonSerializer.Serialize(new BendSimSnapshot
            {
                Thickness = ParseD(SheetThicknessBox?.Text, 1.5),
                BendLength = ParseD(BendLengthBox?.Text, 1000),
                Tensile = ParseD(TensileBox?.Text, 400),
                Segments = _segments.Select(s => new PartSegmentItem
                {
                    Index = s.Index,
                    LengthMm = s.LengthMm,
                    BendAngleDeg = s.BendAngleDeg,
                    BendOrder = s.BendOrder
                }).ToList()
            });
        }

        private void RestoreSnapshot(string json)
        {
            var snap = JsonSerializer.Deserialize<BendSimSnapshot>(json);
            if (snap == null) return;
            bool prev = _isInitialized;
            _isInitialized = false;
            try
            {
                SheetThicknessBox.Text = snap.Thickness.ToString("0.##", CultureInfo.InvariantCulture);
                BendLengthBox.Text = snap.BendLength.ToString("0.#", CultureInfo.InvariantCulture);
                TensileBox.Text = snap.Tensile.ToString("0.#", CultureInfo.InvariantCulture);
                _segments.Clear();
                if (snap.Segments != null)
                {
                    foreach (var s in snap.Segments)
                        _segments.Add(s);
                }
            }
            finally
            {
                _isInitialized = prev;
            }
            RunSimulation();
        }

        private void OnExternalToolingChanged()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                string prId = (PressCombo.SelectedItem as PressBrakeInfo)?.Id;
                string puId = (PunchCombo.SelectedItem as PunchToolInfo)?.Id;
                string diId = (DieCombo.SelectedItem as FactoryDieInfo)?.Id;
                ReloadToolingCombos(prId, puId, diId);
                RunSimulation();
            }));
        }

        private void SaveRememberedState()
        {
            SettingsStore.Update(s =>
            {
                s.BendSimLastPressId = (PressCombo.SelectedItem as PressBrakeInfo)?.Id ?? "";
                s.BendSimLastPunchId = (PunchCombo.SelectedItem as PunchToolInfo)?.Id ?? "";
                s.BendSimLastDieId = (DieCombo.SelectedItem as FactoryDieInfo)?.Id ?? "";
                s.BendSimThicknessMm = Math.Max(0.2, ParseD(SheetThicknessBox.Text, 1.5));
                s.BendSimBendLengthMm = Math.Max(10, ParseD(BendLengthBox.Text, 1000));
                s.BendSimTensileMpa = Math.Max(100, ParseD(TensileBox.Text, 400));
            });
        }

        private void ReloadToolingCombos(string pressId = null, string punchId = null, string dieId = null)
        {
            bool prev = _isInitialized;
            _isInitialized = false;
            try
            {
                var lib = ToolingStore.Load();

                PressCombo.ItemsSource = null;
                PressCombo.ItemsSource = lib.Presses;
                if (lib.Presses.Count > 0)
                {
                    var pr = (!string.IsNullOrWhiteSpace(pressId) ? lib.Presses.Find(x => x.Id == pressId) : null) ?? lib.Presses[0];
                    PressCombo.SelectedItem = pr;
                    FillPressFields(pr);
                }

                PunchCombo.ItemsSource = null;
                PunchCombo.ItemsSource = lib.Punches;
                if (lib.Punches.Count > 0)
                {
                    var pu = (!string.IsNullOrWhiteSpace(punchId) ? lib.Punches.Find(x => x.Id == punchId) : null) ?? lib.Punches[0];
                    PunchCombo.SelectedItem = pu;
                    FillPunchFields(pu);
                }

                DieCombo.ItemsSource = null;
                DieCombo.ItemsSource = lib.Dies;
                if (lib.Dies.Count > 0)
                {
                    var di = (!string.IsNullOrWhiteSpace(dieId) ? lib.Dies.Find(x => x.Id == dieId) : null) ?? lib.Dies[0];
                    DieCombo.SelectedItem = di;
                    FillDieFields(di);
                }
            }
            finally
            {
                _isInitialized = prev;
            }
        }

        private void FillPressFields(PressBrakeInfo pr)
        {
            if (pr == null) return;
            PressNameBox.Text = pr.Name ?? "";
            PressForceBox.Text = pr.MaxForceTons.ToString("0.#", CultureInfo.InvariantCulture);
            PressLengthBox.Text = pr.MaxBendLengthMm.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private void FillPunchFields(PunchToolInfo pu)
        {
            if (pu == null) return;
            PunchNameBox.Text = pu.Name ?? "";
            PunchKindCombo.SelectedIndex = (int)pu.Kind;
            PunchHeightBox.Text = pu.HeightMm.ToString("0.#", CultureInfo.InvariantCulture);
            PunchAngleBox.Text = pu.TipAngleDeg.ToString("0.#", CultureInfo.InvariantCulture);
            PunchWidthBox.Text = pu.BodyWidthMm.ToString("0.#", CultureInfo.InvariantCulture);
            PunchRadiusBox.Text = pu.TipRadiusMm.ToString("0.##", CultureInfo.InvariantCulture);
            PunchNeckDepthBox.Text = pu.NeckDepthMm.ToString("0.#", CultureInfo.InvariantCulture);
            PunchNeckHeightBox.Text = pu.NeckHeightMm.ToString("0.#", CultureInfo.InvariantCulture);
            GooseneckFieldsGrid.Visibility = pu.Kind == PunchShapeKind.Gooseneck ? Visibility.Visible : Visibility.Collapsed;
        }

        private void FillDieFields(FactoryDieInfo di)
        {
            if (di == null) return;
            DieVBox.Text = di.V.ToString("0.##", CultureInfo.InvariantCulture);
            DieBminBox.Text = di.Bmin.ToString("0.##", CultureInfo.InvariantCulture);
            DieHeightBox.Text = di.DieHeightMm.ToString("0.#", CultureInfo.InvariantCulture);
            DieWidthBox.Text = di.DieWidthMm.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private void Press_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            if (PressCombo.SelectedItem is PressBrakeInfo pr)
            {
                _isInitialized = false;
                FillPressFields(pr);
                _isInitialized = true;
            }
            RunSimulation();
        }

        private void Punch_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            if (PunchCombo.SelectedItem is PunchToolInfo pu)
            {
                _isInitialized = false;
                FillPunchFields(pu);
                _isInitialized = true;
            }
            RunSimulation();
        }

        private void PunchKind_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (GooseneckFieldsGrid != null)
                GooseneckFieldsGrid.Visibility = PunchKindCombo.SelectedIndex == (int)PunchShapeKind.Gooseneck ? Visibility.Visible : Visibility.Collapsed;
            if (_isInitialized) RunSimulation();
        }

        private void Die_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            if (DieCombo.SelectedItem is FactoryDieInfo di)
            {
                _isInitialized = false;
                FillDieFields(di);
                _isInitialized = true;
            }
            RunSimulation();
        }

        private void Param_Changed(object sender, TextChangedEventArgs e)
        {
            if (_isInitialized) RunSimulation();
        }

        // ---- Persistent Tooling CRUD (Rule 1) ----

        private PressBrakeInfo BuildCurrentPress(string existingId = null) => new()
        {
            Id = existingId ?? Guid.NewGuid().ToString("N"),
            Name = string.IsNullOrWhiteSpace(PressNameBox.Text) ? Loc.T("cs.x0846") : PressNameBox.Text.Trim(),
            MaxForceTons = Math.Max(10, ParseD(PressForceBox.Text, 220)),
            MaxBendLengthMm = Math.Max(200, ParseD(PressLengthBox.Text, 3100))
        };

        private PunchToolInfo BuildCurrentPunch(string existingId = null, List<ToolPoint2D> customProfile = null)
        {
            var sel = PunchCombo.SelectedItem as PunchToolInfo;
            return new PunchToolInfo
            {
                Id = existingId ?? Guid.NewGuid().ToString("N"),
                Name = string.IsNullOrWhiteSpace(PunchNameBox.Text) ? Loc.T("ui.x577") : PunchNameBox.Text.Trim(),
                Kind = (PunchShapeKind)Math.Clamp(PunchKindCombo.SelectedIndex, 0, 3),
                HeightMm = Math.Max(40, ParseD(PunchHeightBox.Text, 105)),
                TipAngleDeg = Math.Clamp(ParseD(PunchAngleBox.Text, 85), 20, 120),
                BodyWidthMm = Math.Max(12, ParseD(PunchWidthBox.Text, 26)),
                TipRadiusMm = Math.Max(0.2, ParseD(PunchRadiusBox.Text, 0.8)),
                NeckDepthMm = Math.Max(0, ParseD(PunchNeckDepthBox.Text, 38)),
                NeckHeightMm = Math.Max(0, ParseD(PunchNeckHeightBox.Text, 55)),
                MaxTonnagePerMeter = sel?.MaxTonnagePerMeter ?? 100,
                CustomProfile = customProfile ?? sel?.CustomProfile?.ToList() ?? new List<ToolPoint2D>()
            };
        }

        private FactoryDieInfo BuildCurrentDie(string existingId = null, List<ToolPoint2D> customProfile = null)
        {
            var sel = DieCombo.SelectedItem as FactoryDieInfo;
            double v = Math.Max(4, ParseD(DieVBox.Text, 16));
            return new FactoryDieInfo
            {
                Id = existingId ?? Guid.NewGuid().ToString("N"),
                V = v,
                Ri = sel != null && Math.Abs(sel.V - v) < 0.2 ? sel.Ri : Math.Round(v * 0.16, 1),
                Bmin = Math.Max(2, ParseD(DieBminBox.Text, Math.Round(v * 0.7, 1))),
                ModelName = sel?.ModelName ?? "",
                DieAngleDeg = sel?.DieAngleDeg ?? 85,
                DieHeightMm = Math.Max(25, ParseD(DieHeightBox.Text, 55)),
                DieWidthMm = Math.Max(v + 14, ParseD(DieWidthBox.Text, 55)),
                MaxTonnagePerMeter = sel?.MaxTonnagePerMeter ?? 100,
                TonnageByThickness = sel?.TonnageByThickness ?? new Dictionary<double, double>(),
                CustomProfile = customProfile ?? sel?.CustomProfile?.ToList() ?? new List<ToolPoint2D>()
            };
        }

        private void AddPress_Click(object sender, RoutedEventArgs e)
        {
            var lib = ToolingStore.Load();
            var pr = BuildCurrentPress();
            lib.Presses.Add(pr);
            ToolingStore.Save(lib);
            ReloadToolingCombos(pr.Id, (PunchCombo.SelectedItem as PunchToolInfo)?.Id, (DieCombo.SelectedItem as FactoryDieInfo)?.Id);
            RunSimulation();
        }

        private void SavePress_Click(object sender, RoutedEventArgs e)
        {
            if (PressCombo.SelectedItem is not PressBrakeInfo sel) { AddPress_Click(sender, e); return; }
            var lib = ToolingStore.Load();
            int idx = lib.Presses.FindIndex(x => x.Id == sel.Id);
            if (idx >= 0) lib.Presses[idx] = BuildCurrentPress(sel.Id);
            ToolingStore.Save(lib);
            ReloadToolingCombos(sel.Id, (PunchCombo.SelectedItem as PunchToolInfo)?.Id, (DieCombo.SelectedItem as FactoryDieInfo)?.Id);
            RunSimulation();
        }

        private void DeletePress_Click(object sender, RoutedEventArgs e)
        {
            if (PressCombo.SelectedItem is not PressBrakeInfo sel) return;
            var lib = ToolingStore.Load();
            if (lib.Presses.Count <= 1) { MessageBox.Show(this, Loc.T("cs.x0669"), Title); return; }
            lib.Presses.RemoveAll(x => x.Id == sel.Id);
            ToolingStore.Save(lib);
            ReloadToolingCombos(null, (PunchCombo.SelectedItem as PunchToolInfo)?.Id, (DieCombo.SelectedItem as FactoryDieInfo)?.Id);
            RunSimulation();
        }

        private void AddPunch_Click(object sender, RoutedEventArgs e)
        {
            var lib = ToolingStore.Load();
            var pu = BuildCurrentPunch();
            lib.Punches.Add(pu);
            ToolingStore.Save(lib);
            ReloadToolingCombos((PressCombo.SelectedItem as PressBrakeInfo)?.Id, pu.Id, (DieCombo.SelectedItem as FactoryDieInfo)?.Id);
            RunSimulation();
        }

        private void SavePunch_Click(object sender, RoutedEventArgs e)
        {
            if (PunchCombo.SelectedItem is not PunchToolInfo sel) { AddPunch_Click(sender, e); return; }
            var lib = ToolingStore.Load();
            int idx = lib.Punches.FindIndex(x => x.Id == sel.Id);
            if (idx >= 0) lib.Punches[idx] = BuildCurrentPunch(sel.Id);
            ToolingStore.Save(lib);
            ReloadToolingCombos((PressCombo.SelectedItem as PressBrakeInfo)?.Id, sel.Id, (DieCombo.SelectedItem as FactoryDieInfo)?.Id);
            RunSimulation();
        }

        private void DeletePunch_Click(object sender, RoutedEventArgs e)
        {
            if (PunchCombo.SelectedItem is not PunchToolInfo sel) return;
            var lib = ToolingStore.Load();
            lib.Punches.RemoveAll(x => x.Id == sel.Id);
            ToolingStore.Save(lib);
            ReloadToolingCombos((PressCombo.SelectedItem as PressBrakeInfo)?.Id, null, (DieCombo.SelectedItem as FactoryDieInfo)?.Id);
            RunSimulation();
        }

        private void AddDie_Click(object sender, RoutedEventArgs e)
        {
            var lib = ToolingStore.Load();
            var di = BuildCurrentDie();
            lib.Dies.Add(di);
            lib.Dies.Sort((a, b) => a.V.CompareTo(b.V));
            ToolingStore.Save(lib);
            ReloadToolingCombos((PressCombo.SelectedItem as PressBrakeInfo)?.Id, (PunchCombo.SelectedItem as PunchToolInfo)?.Id, di.Id);
            RunSimulation();
        }

        private void SaveDie_Click(object sender, RoutedEventArgs e)
        {
            if (DieCombo.SelectedItem is not FactoryDieInfo sel) { AddDie_Click(sender, e); return; }
            var lib = ToolingStore.Load();
            int idx = lib.Dies.FindIndex(x => x.Id == sel.Id);
            if (idx >= 0) lib.Dies[idx] = BuildCurrentDie(sel.Id);
            lib.Dies.Sort((a, b) => a.V.CompareTo(b.V));
            ToolingStore.Save(lib);
            ReloadToolingCombos((PressCombo.SelectedItem as PressBrakeInfo)?.Id, (PunchCombo.SelectedItem as PunchToolInfo)?.Id, sel.Id);
            RunSimulation();
        }

        private void DeleteDie_Click(object sender, RoutedEventArgs e)
        {
            if (DieCombo.SelectedItem is not FactoryDieInfo sel) return;
            var lib = ToolingStore.Load();
            lib.Dies.RemoveAll(x => x.Id == sel.Id);
            ToolingStore.Save(lib);
            ReloadToolingCombos((PressCombo.SelectedItem as PressBrakeInfo)?.Id, (PunchCombo.SelectedItem as PunchToolInfo)?.Id, null);
            RunSimulation();
        }

        private void ImportPunchDxf_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "DXF (*.dxf)|*.dxf" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var doc = SimpleDxfEngine.ReadDxf(dlg.FileName);
                var pts = SimpleDxfEngine.ExtractOrderedProfilePoints(doc);
                if (pts.Count < 3) { MessageBox.Show(this, Loc.T("cs.x0705"), Title); return; }

                // Normalize so the lowest point (punch tip) sits at (0, 0)
                var tip = pts.OrderBy(p => p.Y).First();
                var norm = pts.Select(p => new ToolPoint2D(p.X - tip.X, p.Y - tip.Y)).ToList();
                double h = norm.Max(p => p.Y);
                double w = norm.Max(p => p.X) - norm.Min(p => p.X);

                var lib = ToolingStore.Load();
                var pu = new PunchToolInfo
                {
                    Name = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName),
                    Kind = PunchShapeKind.CustomDxf,
                    HeightMm = Math.Max(40, Math.Round(h, 1)),
                    BodyWidthMm = Math.Max(14, Math.Round(w, 1)),
                    TipAngleDeg = 85,
                    TipRadiusMm = 0.8,
                    CustomProfile = norm
                };
                lib.Punches.Add(pu);
                ToolingStore.Save(lib);
                ReloadToolingCombos((PressCombo.SelectedItem as PressBrakeInfo)?.Id, pu.Id, (DieCombo.SelectedItem as FactoryDieInfo)?.Id);
                RunSimulation();
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Title); }
        }

        private void ImportDieDxf_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "DXF (*.dxf)|*.dxf" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var doc = SimpleDxfEngine.ReadDxf(dlg.FileName);
                var pts = SimpleDxfEngine.ExtractOrderedProfilePoints(doc);
                if (pts.Count < 3) { MessageBox.Show(this, Loc.T("cs.x0704"), Title); return; }

                double midX = (pts.Min(p => p.X) + pts.Max(p => p.X)) / 2.0;
                double maxY = pts.Max(p => p.Y);
                var norm = pts.Select(p => new ToolPoint2D(p.X - midX, p.Y - maxY + 4.0)).ToList();

                var lib = ToolingStore.Load();
                var di = BuildCurrentDie(null, norm);
                di.ModelName = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName);
                lib.Dies.Add(di);
                ToolingStore.Save(lib);
                ReloadToolingCombos((PressCombo.SelectedItem as PressBrakeInfo)?.Id, (PunchCombo.SelectedItem as PunchToolInfo)?.Id, di.Id);
                RunSimulation();
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Title); }
        }

        // ---- Part Profile Presets & DXF Import/Export ----

        private void PresetProfile_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            LoadPresetProfile(PresetProfileCombo.SelectedIndex);
            RunSimulation();
        }

        private void LoadPresetProfile(int presetIdx)
        {
            _segments.Clear();
            switch (presetIdx)
            {
                case 0: // U-channel
                    _segments.Add(new PartSegmentItem { Index = 1, LengthMm = 40, BendAngleDeg = 90, BendOrder = 1 });
                    _segments.Add(new PartSegmentItem { Index = 2, LengthMm = 60, BendAngleDeg = 90, BendOrder = 2 });
                    _segments.Add(new PartSegmentItem { Index = 3, LengthMm = 40, BendAngleDeg = 0, BendOrder = 0 });
                    break;
                case 1: // Deep C-box (classic gooseneck collision test!)
                    _segments.Add(new PartSegmentItem { Index = 1, LengthMm = 25, BendAngleDeg = 90, BendOrder = 1 });
                    _segments.Add(new PartSegmentItem { Index = 2, LengthMm = 55, BendAngleDeg = 90, BendOrder = 2 });
                    _segments.Add(new PartSegmentItem { Index = 3, LengthMm = 60, BendAngleDeg = 90, BendOrder = 3 });
                    _segments.Add(new PartSegmentItem { Index = 4, LengthMm = 55, BendAngleDeg = 90, BendOrder = 4 });
                    _segments.Add(new PartSegmentItem { Index = 5, LengthMm = 25, BendAngleDeg = 0, BendOrder = 0 });
                    break;
                case 2: // Z-profile
                    _segments.Add(new PartSegmentItem { Index = 1, LengthMm = 35, BendAngleDeg = 90, BendOrder = 1 });
                    _segments.Add(new PartSegmentItem { Index = 2, LengthMm = 30, BendAngleDeg = -90, BendOrder = 2 });
                    _segments.Add(new PartSegmentItem { Index = 3, LengthMm = 35, BendAngleDeg = 0, BendOrder = 0 });
                    break;
                case 3: // Cabinet door double return flange
                    _segments.Add(new PartSegmentItem { Index = 1, LengthMm = 15, BendAngleDeg = 90, BendOrder = 1 });
                    _segments.Add(new PartSegmentItem { Index = 2, LengthMm = 22, BendAngleDeg = 90, BendOrder = 2 });
                    _segments.Add(new PartSegmentItem { Index = 3, LengthMm = 400, BendAngleDeg = 90, BendOrder = 3 });
                    _segments.Add(new PartSegmentItem { Index = 4, LengthMm = 22, BendAngleDeg = 90, BendOrder = 4 });
                    _segments.Add(new PartSegmentItem { Index = 5, LengthMm = 15, BendAngleDeg = 0, BendOrder = 0 });
                    break;
                default: // L-bracket
                    _segments.Add(new PartSegmentItem { Index = 1, LengthMm = 50, BendAngleDeg = 90, BendOrder = 1 });
                    _segments.Add(new PartSegmentItem { Index = 2, LengthMm = 50, BendAngleDeg = 0, BendOrder = 0 });
                    break;
            }
            _currentStepIdx = 0;
        }

        private void AddSegment_Click(object sender, RoutedEventArgs e)
        {
            if (_segments.Count > 0)
            {
                var last = _segments[^1];
                if (Math.Abs(last.BendAngleDeg) < 0.1) last.BendAngleDeg = 90;
                if (last.BendOrder <= 0) last.BendOrder = _segments.Count;
            }
            _segments.Add(new PartSegmentItem { Index = _segments.Count + 1, LengthMm = 40, BendAngleDeg = 0, BendOrder = 0 });
            SegmentsGrid.Items.Refresh();
            RunSimulation();
        }

        private void RemoveSegment_Click(object sender, RoutedEventArgs e)
        {
            if (_segments.Count <= 2) return;
            if (SegmentsGrid.SelectedItem is PartSegmentItem sel) _segments.Remove(sel);
            else _segments.RemoveAt(_segments.Count - 1);

            for (int i = 0; i < _segments.Count; i++) _segments[i].Index = i + 1;
            _segments[^1].BendAngleDeg = 0;
            _segments[^1].BendOrder = 0;
            SegmentsGrid.Items.Refresh();
            RunSimulation();
        }

        private void SegmentsGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(RunSimulation));
        }

        private void ImportPartDxf_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "DXF (*.dxf)|*.dxf" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var doc = SimpleDxfEngine.ReadDxf(dlg.FileName);
                var pts = SimpleDxfEngine.ExtractOrderedProfilePoints(doc);
                if (pts.Count < 3) { MessageBox.Show(this, Loc.T("cs.x1051"), Title); return; }

                _segments.Clear();
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    double dx = pts[i + 1].X - pts[i].X;
                    double dy = pts[i + 1].Y - pts[i].Y;
                    double len = Math.Round(double.Hypot(dx, dy), 1);
                    if (len < 0.5) continue;

                    double bendDeg = 0;
                    if (i + 2 < pts.Count)
                    {
                        double dx2 = pts[i + 2].X - pts[i + 1].X;
                        double dy2 = pts[i + 2].Y - pts[i + 1].Y;
                        double a1 = Math.Atan2(dy, dx);
                        double a2 = Math.Atan2(dy2, dx2);
                        double diff = (a2 - a1) * 180.0 / Math.PI;
                        while (diff > 180) diff -= 360;
                        while (diff < -180) diff += 360;
                        bendDeg = Math.Round(diff, 1);
                    }

                    _segments.Add(new PartSegmentItem
                    {
                        Index = _segments.Count + 1,
                        LengthMm = len,
                        BendAngleDeg = bendDeg,
                        BendOrder = bendDeg != 0 ? _segments.Count + 1 : 0
                    });
                }
                if (_segments.Count >= 2)
                {
                    _segments[^1].BendAngleDeg = 0;
                    _segments[^1].BendOrder = 0;
                    _currentStepIdx = 0;
                    RunSimulation();
                }
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Title); }
        }

        private void ExportPartDxf_Click(object sender, RoutedEventArgs e)
        {
            if (_lastSummary == null || _lastSummary.Steps.Count == 0) return;
            var dlg = new SaveFileDialog { Filter = "DXF (*.dxf)|*.dxf", DefaultExt = ".dxf", FileName = "BendProfile.dxf" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var finalStep = _lastSummary.Steps[^1];
                var doc = new DxfDocument();
                doc.AddPolyline(finalStep.PartPolyline, false, "PART", 3);
                SimpleDxfEngine.WriteDxf(dlg.FileName, doc);
                MessageBox.Show(this, Loc.T("cs.x0779", dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Title); }
        }

        // ---- Simulation & Auto Sequence ----

        private void RunSimulation()
        {
            if (!_isInitialized) return;
            _undo?.Record();

            var press = BuildCurrentPress((PressCombo.SelectedItem as PressBrakeInfo)?.Id);
            var punch = BuildCurrentPunch((PunchCombo.SelectedItem as PunchToolInfo)?.Id);
            var die = BuildCurrentDie((DieCombo.SelectedItem as FactoryDieInfo)?.Id);
            double t = Math.Max(0.2, ParseD(SheetThicknessBox.Text, 1.5));
            double bendL = Math.Max(10, ParseD(BendLengthBox.Text, 1000));
            double sigma = Math.Max(100, ParseD(TensileBox.Text, 400));

            _lastSummary = BendSimulatorEngine.Simulate(_segments, t, bendL, sigma, press, punch, die);

            if (_lastSummary.Steps.Count == 0)
            {
                VerdictTitleText.Text = Loc.T("cs.x1435");
                VerdictSubText.Text = Loc.T("cs.x0476");
                ReportBox.Text = "";
                SimCanvas.Children.Clear();
                return;
            }

            _currentStepIdx = Math.Clamp(_currentStepIdx, 0, _lastSummary.Steps.Count - 1);

            if (_lastSummary.CanBendAll)
            {
                VerdictBorder.Background = ThemeManager.AdaptiveBrush("#DCFCE7", "#14532D");
                VerdictBorder.BorderBrush = ThemeManager.AdaptiveBrush("#22C55E", "#16A34A");
                VerdictTitleText.Foreground = ThemeManager.AdaptiveBrush("#166534", "#86EFAC");
                VerdictSubText.Foreground = ThemeManager.AdaptiveBrush("#15803D", "#BBF7D0");
                VerdictTonnageText.Foreground = ThemeManager.AdaptiveBrush("#166534", "#86EFAC");
                VerdictTitleText.Text = Loc.T("cs.x1444", _lastSummary.Steps.Count);
                VerdictSubText.Text = Loc.T("cs.x1068", press.Name, $"{_lastSummary.MaxTotalTonnage:0.#}", $"{press.MaxForceTons:0}");
            }
            else
            {
                var firstFail = _lastSummary.Steps.First(s => !s.CanBend);
                VerdictBorder.Background = ThemeManager.AdaptiveBrush("#FEE2E2", "#7F1D1D");
                VerdictBorder.BorderBrush = ThemeManager.AdaptiveBrush("#EF4444", "#DC2626");
                VerdictTitleText.Foreground = ThemeManager.AdaptiveBrush("#991B1B", "#FCA5A5");
                VerdictSubText.Foreground = ThemeManager.AdaptiveBrush("#B91C1C", "#FECACA");
                VerdictTonnageText.Foreground = ThemeManager.AdaptiveBrush("#991B1B", "#FCA5A5");
                VerdictTitleText.Text = Loc.T("cs.x1480", firstFail.StepNumber);
                VerdictSubText.Text = firstFail.Issues[0];
            }

            double pct = press.MaxForceTons > 0 ? (_lastSummary.MaxTotalTonnage / press.MaxForceTons) * 100.0 : 0;
            VerdictTonnageText.Text = Loc.T("cs.x0663", $"{_lastSummary.MaxTotalTonnage:0.#}", $"{pct:0}");

            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cs.x0847", press.DisplayName));
            sb.AppendLine(Loc.T("cs.x0877", punch.DisplayName, $"{die.V:0.#}", $"{die.Bmin:0.#}"));
            sb.AppendLine(Loc.T("cs.x0635", $"{t:0.##}", $"{bendL:0}", $"{sigma:0}"));
            sb.AppendLine("────────────────────────────────────────────");
            foreach (var st in _lastSummary.Steps)
            {
                string mark = st.CanBend ? "✅ OK" : Loc.T("cs.x1482");
                string flip = st.IsFlipped ? " [Flip]" : "";
                sb.AppendLine(Loc.T("cs.x0604", st.StepNumber, st.BendIndex + 1, $"{st.TargetAngleDeg:0.#}", flip, mark, $"{st.RequiredTotalTonnage:0.#}", $"{st.RequiredTonnagePerMeter:0.#}"));
                foreach (var iss in st.Issues)
                    sb.AppendLine($"   • {iss}");
            }
            ReportBox.Text = sb.ToString();

            RenderCurrentStep();
        }

        private void AutoSequence_Click(object sender, RoutedEventArgs e)
        {
            var press = BuildCurrentPress((PressCombo.SelectedItem as PressBrakeInfo)?.Id);
            var punch = BuildCurrentPunch((PunchCombo.SelectedItem as PunchToolInfo)?.Id);
            var die = BuildCurrentDie((DieCombo.SelectedItem as FactoryDieInfo)?.Id);
            double t = Math.Max(0.2, ParseD(SheetThicknessBox.Text, 1.5));
            double bendL = Math.Max(10, ParseD(BendLengthBox.Text, 1000));
            double sigma = Math.Max(100, ParseD(TensileBox.Text, 400));

            bool found = BendSimulatorEngine.TryAutoFindSequence(_segments.ToList(), t, bendL, sigma, press, punch, die);
            SegmentsGrid.Items.Refresh();
            RunSimulation();
            if (found)
                MessageBox.Show(this, Loc.T("cs.x1448"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            else
                MessageBox.Show(this, Loc.T("cs.x1479"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void PrevStep_Click(object sender, RoutedEventArgs e)
        {
            if (_lastSummary == null || _lastSummary.Steps.Count == 0) return;
            _currentStepIdx = (_currentStepIdx - 1 + _lastSummary.Steps.Count) % _lastSummary.Steps.Count;
            RenderCurrentStep();
        }

        private void NextStep_Click(object sender, RoutedEventArgs e)
        {
            if (_lastSummary == null || _lastSummary.Steps.Count == 0) return;
            _currentStepIdx = (_currentStepIdx + 1) % _lastSummary.Steps.Count;
            RenderCurrentStep();
        }

        private void FitView_Click(object sender, RoutedEventArgs e)
        {
            _zoom = 1.0;
            _panOffset = new Point(0, 0);
            RenderCurrentStep();
        }

        // ---- 2D CAD Viewport Rendering ----

        private void RenderCurrentStep()
        {
            SimCanvas.Children.Clear();
            if (_lastSummary == null || _lastSummary.Steps.Count == 0) return;

            var st = _lastSummary.Steps[Math.Clamp(_currentStepIdx, 0, _lastSummary.Steps.Count - 1)];
            StepIndicatorText.Text = Loc.T("cs.x0605", st.StepNumber, _lastSummary.Steps.Count, st.BendIndex + 1, $"{st.TargetAngleDeg:0.#}");

            double cw = CanvasContainer.ActualWidth;
            double ch = CanvasContainer.ActualHeight;
            if (cw < 80 || ch < 80) return;

            var allPts = new List<ToolPoint2D>();
            allPts.AddRange(st.PartPolyline);
            allPts.AddRange(st.PunchPolygon);
            allPts.AddRange(st.DiePolygon);

            double minX = allPts.Min(p => p.X) - 35;
            double maxX = allPts.Max(p => p.X) + 35;
            double minY = allPts.Min(p => p.Y) - 35;
            double maxY = allPts.Max(p => p.Y) + 45;

            double sceneW = Math.Max(60, maxX - minX);
            double sceneH = Math.Max(60, maxY - minY);

            double baseScale = Math.Min((cw - 40) / sceneW, (ch - 40) / sceneH);
            double scale = baseScale * _zoom;

            double midX = (minX + maxX) / 2.0;
            double midY = (minY + maxY) / 2.0;

            double ToX(double x) => cw / 2.0 + (x - midX) * scale + _panOffset.X;
            double ToY(double y) => ch / 2.0 - (y - midY) * scale + _panOffset.Y; // Y UP in CAD -> Y DOWN on screen

            void DrawPoly(List<ToolPoint2D> poly, Color fill, Color stroke, double thickness = 1.5)
            {
                if (poly == null || poly.Count < 3) return;
                var pg = new Polygon
                {
                    Fill = new SolidColorBrush(fill),
                    Stroke = new SolidColorBrush(stroke),
                    StrokeThickness = thickness
                };
                foreach (var p in poly)
                    pg.Points.Add(new Point(ToX(p.X), ToY(p.Y)));
                SimCanvas.Children.Add(pg);
            }

            // 1. Machine Table & Lower Die
            DrawPoly(st.TablePolygon, Color.FromRgb(0xE2, 0xE8, 0xF0), Color.FromRgb(0x94, 0xA3, 0xB8), 1.2);
            DrawPoly(st.DiePolygon, Color.FromRgb(0xDB, 0xEA, 0xFE), Color.FromRgb(0x25, 0x63, 0xEB), 1.8);

            // 2. Upper Beam & Punch
            DrawPoly(st.UpperBeamPolygon, Color.FromRgb(0xCB, 0xD5, 0xE1), Color.FromRgb(0x47, 0x55, 0x69), 1.4);
            DrawPoly(st.PunchPolygon, Color.FromRgb(0xFE, 0xF0, 0x8A), Color.FromRgb(0xCA, 0x8A, 0x04), 1.8);

            // 3. Bent Sheet Part (thick colored segments: green/dark = OK, red = collision)
            double tPx = Math.Clamp(ParseD(SheetThicknessBox.Text, 1.5) * scale, 2.5, 9.0);
            for (int i = 0; i + 1 < st.PartPolyline.Count; i++)
            {
                var p1 = st.PartPolyline[i];
                var p2 = st.PartPolyline[i + 1];
                bool isCol = st.CollidingSegmentIndices.Contains(i);

                var line = new Line
                {
                    X1 = ToX(p1.X),
                    Y1 = ToY(p1.Y),
                    X2 = ToX(p2.X),
                    Y2 = ToY(p2.Y),
                    Stroke = isCol
                        ? new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26))
                        : new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A)),
                    StrokeThickness = isCol ? tPx + 2.0 : tPx,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                SimCanvas.Children.Add(line);

                // Flange number & length label
                double mx = (ToX(p1.X) + ToX(p2.X)) / 2.0;
                double my = (ToY(p1.Y) + ToY(p2.Y)) / 2.0;
                var lbl = new TextBlock
                {
                    Text = $"#{i + 1} ({_segments[i].LengthMm:0.#})",
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    Foreground = isCol ? Brushes.DarkRed : Brushes.DarkSlateBlue,
                    Background = new SolidColorBrush(Color.FromArgb(0xDD, 0xFF, 0xFF, 0xFF)),
                    Padding = new Thickness(3, 0, 3, 0)
                };
                Canvas.SetLeft(lbl, mx - 20);
                Canvas.SetTop(lbl, my - 16);
                SimCanvas.Children.Add(lbl);
            }

            // Active bend apex marker at (0,0)
            var apexDot = new Ellipse
            {
                Width = 9,
                Height = 9,
                Fill = st.CanBend ? Brushes.LimeGreen : Brushes.Red,
                Stroke = Brushes.White,
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(apexDot, ToX(0) - 4.5);
            Canvas.SetTop(apexDot, ToY(0) - 4.5);
            SimCanvas.Children.Add(apexDot);
        }

        private void Canvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            _zoom = Math.Clamp(_zoom * (e.Delta > 0 ? 1.15 : 0.85), 0.25, 8.0);
            RenderCurrentStep();
        }

        private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed || e.MiddleButton == MouseButtonState.Pressed)
            {
                _isDragging = true;
                _lastDragPoint = e.GetPosition(CanvasContainer);
                CanvasContainer.CaptureMouse();
                CanvasContainer.Cursor = Cursors.SizeAll;
            }
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isDragging)
            {
                var cur = e.GetPosition(CanvasContainer);
                _panOffset.X += cur.X - _lastDragPoint.X;
                _panOffset.Y += cur.Y - _lastDragPoint.Y;
                _lastDragPoint = cur;
                RenderCurrentStep();
            }
        }

        private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                CanvasContainer.ReleaseMouseCapture();
                CanvasContainer.Cursor = Cursors.Hand;
            }
        }

        private static double ParseD(string s, double fallback)
            => double.TryParse(s?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : fallback;
    }
}
