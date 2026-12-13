using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class KFactorCalculatorWindow : Window
    {
        public Action<double, double, double> OnApplyToCabinet { get; set; }
        private bool _isInitialized = false;
        private double _zoom = 1.0;
        private Point _panOffset = new Point(0, 0);
        private bool _isDragging = false;
        private Point _lastDragPoint;

        public KFactorCalculatorWindow(double initialThickness = -1, double initialKFactor = -1, double initialRadius = -1, Action<double, double, double> onApply = null)
        {
            InitializeComponent();
            Title = Loc.T("win.kfactor.title");

            OnApplyToCabinet = onApply;
            if (OnApplyToCabinet != null)
            {
                ApplyToCabinetBorder.Visibility = Visibility.Visible;
            }

            var saved = SettingsStore.Load();
            double tInit = initialThickness > 0 ? initialThickness : saved.KFactorThicknessMm;
            double kInit = initialKFactor > 0 ? initialKFactor : saved.KFactorValue;
            double rInit = initialRadius > 0 ? initialRadius : saved.KFactorRadiusMm;

            ReloadMaterials(saved.KFactorMaterialIndex);
            ThicknessTBox.Text = tInit.ToString("0.##", CultureInfo.InvariantCulture);
            KFactorBox.Text = kInit.ToString("0.###", CultureInfo.InvariantCulture);
            RadiusRBox.Text = rInit.ToString("0.#", CultureInfo.InvariantCulture);
            BendAngleBox.Text = saved.KFactorAngleDeg.ToString("0.#", CultureInfo.InvariantCulture);

            ReloadDieCombo(saved.KFactorLastDieId);

            _isInitialized = true;
            CanvasContainer.SizeChanged += (s, e) => UpdateAll();
            ToolingStore.LibraryChanged += OnExternalToolingChanged;
            Closing += (_, _) =>
            {
                ToolingStore.LibraryChanged -= OnExternalToolingChanged;
                SaveRememberedState();
            };
            UpdateAll();
        }

        private void OnExternalToolingChanged()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                string currentId = (FactoryDieCombo.SelectedItem as FactoryDieInfo)?.Id;
                ReloadDieCombo(currentId);
                UpdateAll();
            }));
        }

        private void SaveRememberedState()
        {
            SettingsStore.Update(s =>
            {
                s.KFactorMaterialIndex = Math.Max(0, MaterialCombo.SelectedIndex);
                s.KFactorThicknessMm = Math.Max(0.1, ParseDouble(ThicknessTBox.Text, 0.8));
                s.KFactorRadiusMm = Math.Max(0.1, ParseDouble(RadiusRBox.Text, 1.7));
                s.KFactorAngleDeg = Math.Clamp(ParseDouble(BendAngleBox.Text, 90.0), 15.0, 175.0);
                s.KFactorValue = Math.Clamp(ParseDouble(KFactorBox.Text, 0.38), 0.10, 0.60);
                s.KFactorLastDieId = (FactoryDieCombo.SelectedItem as FactoryDieInfo)?.Id ?? "";
            });
        }

        private void ReloadDieCombo(string selectId = null)
        {
            bool prevInit = _isInitialized;
            _isInitialized = false;
            try
            {
                var dies = ToolingStore.Load().Dies;
                FactoryDieCombo.ItemsSource = null;
                FactoryDieCombo.ItemsSource = dies;
                if (dies.Count > 0)
                {
                    var match = !string.IsNullOrWhiteSpace(selectId)
                        ? dies.Find(d => d.Id == selectId) ?? dies[0]
                        : dies[0];
                    FactoryDieCombo.SelectedItem = match;
                    DieModelNameBox.Text = match.ModelName ?? "";
                    DieVBox.Text = match.V.ToString("0.##", CultureInfo.InvariantCulture);
                    MinFlangeBox.Text = match.Bmin.ToString("0.##", CultureInfo.InvariantCulture);
                }
                FactoryTableTextBox.Text = KFactorCalculation.GenerateFactoryChartTableText();
            }
            finally
            {
                _isInitialized = prevInit;
            }
        }

        private void Canvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            double factor = e.Delta > 0 ? 1.15 : 0.85;
            _zoom = Math.Clamp(_zoom * factor, 0.25, 8.0);
            UpdateAll();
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
                UpdateAll();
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

        private void FitBendView_Click(object sender, RoutedEventArgs e)
        {
            _zoom = 1.0;
            _panOffset = new Point(0, 0);
            UpdateAll();
        }

        private static double ParseDouble(string text, double fallback)
        {
            if (string.IsNullOrWhiteSpace(text)) return fallback;
            if (double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var v))
                return v;
            return fallback;
        }

        private void FactoryDie_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized || FactoryDieCombo == null) return;
            if (FactoryDieCombo.SelectedItem is FactoryDieInfo die)
            {
                bool prev = _isInitialized;
                _isInitialized = false;
                try
                {
                    DieModelNameBox.Text = die.ModelName ?? "";
                    DieVBox.Text = die.V.ToString("0.##", CultureInfo.InvariantCulture);
                    MinFlangeBox.Text = die.Bmin.ToString("0.##", CultureInfo.InvariantCulture);
                    RadiusRBox.Text = die.Ri.ToString("0.##", CultureInfo.InvariantCulture);
                }
                finally
                {
                    _isInitialized = prev;
                }
            }
            UpdateAll();
        }

        private void AddDieToLibrary_Click(object sender, RoutedEventArgs e)
        {
            double v = Math.Max(2.0, ParseDouble(DieVBox.Text, 12.0));
            double ri = Math.Max(0.1, ParseDouble(RadiusRBox.Text, Math.Round(v * 0.16, 1)));
            double bmin = Math.Max(1.0, ParseDouble(MinFlangeBox.Text, Math.Round(v * 0.7, 1)));
            string model = DieModelNameBox?.Text?.Trim() ?? "";

            var lib = ToolingStore.Load();
            var newDie = new FactoryDieInfo
            {
                Id = Guid.NewGuid().ToString("N"),
                V = v,
                Ri = ri,
                Bmin = bmin,
                ModelName = model,
                DieAngleDeg = 85,
                DieHeightMm = Math.Max(55, v + 25),
                DieWidthMm = Math.Max(55, v + 25)
            };
            lib.Dies.Add(newDie);
            lib.Dies.Sort((a, b) => a.V.CompareTo(b.V));
            ToolingStore.Save(lib);
            ReloadDieCombo(newDie.Id);
            UpdateAll();
            StatusText.Text = Loc.T("cs.x1451", $"{v:0.#}");
        }

        private void UpdateSelectedDie_Click(object sender, RoutedEventArgs e)
        {
            if (FactoryDieCombo.SelectedItem is not FactoryDieInfo selected)
            {
                AddDieToLibrary_Click(sender, e);
                return;
            }

            var lib = ToolingStore.Load();
            var target = lib.Dies.Find(d => d.Id == selected.Id);
            if (target == null) return;

            target.V = Math.Max(2.0, ParseDouble(DieVBox.Text, target.V));
            target.Ri = Math.Max(0.1, ParseDouble(RadiusRBox.Text, target.Ri));
            target.Bmin = Math.Max(1.0, ParseDouble(MinFlangeBox.Text, target.Bmin));
            target.ModelName = DieModelNameBox?.Text?.Trim() ?? "";
            lib.Dies.Sort((a, b) => a.V.CompareTo(b.V));
            ToolingStore.Save(lib);
            ReloadDieCombo(target.Id);
            UpdateAll();
            StatusText.Text = Loc.T("cs.x1487", $"{target.V:0.#}");
        }

        private void DeleteSelectedDie_Click(object sender, RoutedEventArgs e)
        {
            if (FactoryDieCombo.SelectedItem is not FactoryDieInfo selected) return;
            var res = MessageBox.Show(this, Loc.T("cs.x0391", selected.DisplayName), Title, MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res != MessageBoxResult.Yes) return;

            var lib = ToolingStore.Load();
            lib.Dies.RemoveAll(d => d.Id == selected.Id);
            ToolingStore.Save(lib);
            ReloadDieCombo();
            UpdateAll();
            StatusText.Text = Loc.T("cs.x1496", $"{selected.V:0.#}");
        }

        private void ResetDiesToDefault_Click(object sender, RoutedEventArgs e)
        {
            var res = MessageBox.Show(this, Loc.T("cs.x0423"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res != MessageBoxResult.Yes) return;

            var lib = ToolingStore.Load();
            lib.Dies = ToolingStore.CreateFactoryDefaults().Dies;
            ToolingStore.Save(lib);
            ReloadDieCombo();
            UpdateAll();
            StatusText.Text = Loc.T("cs.x1392");
        }

        private void ApplyDieFromTable_Click(object sender, RoutedEventArgs e)
        {
            double t = ParseDouble(ThicknessTBox.Text, 0.8);
            var die = KFactorCalculation.GetBestFactoryDie(t);
            var match = ToolingStore.Load().Dies.Find(d => d.Id == die.Id || Math.Abs(d.V - die.V) < 0.1);
            if (match != null)
            {
                FactoryDieCombo.SelectedItem = match;
            }
            ModeTabControl.SelectedIndex = 0;
            UpdateAll();
            StatusText.Text = Loc.T("cs.x1445", $"{die.V:0.#}", $"{t:0.##}");
        }

        private void InputChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isInitialized) return;
            UpdateAll();
        }

        private void TestInputChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isInitialized) return;
            UpdateTestCalculations();
        }

        private void ReloadMaterials(int selectIndex = 0)
        {
            var mats = EditableCatalogStore.GetItems(EditableCatalogStore.KFactorMaterials);
            MaterialCombo.ItemsSource = mats;
            if (mats.Count > 0)
                MaterialCombo.SelectedIndex = Math.Clamp(selectIndex, 0, mats.Count - 1);
        }

        private void EditMaterialCatalog_Click(object sender, RoutedEventArgs e)
        {
            if (CatalogEditorDialog.Edit(EditableCatalogStore.KFactorMaterials, this))
            {
                bool prev = _isInitialized;
                _isInitialized = false;
                ReloadMaterials(MaterialCombo.SelectedIndex);
                _isInitialized = prev;
                UpdateAll();
            }
        }

        private void Material_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            if (MaterialCombo.SelectedItem is CatalogEntry entry && entry.Value1 >= 0.1 && entry.Value1 <= 0.6)
            {
                KFactorBox.Text = entry.Value1.ToString("0.###", CultureInfo.InvariantCulture);
            }
            UpdateAll();
        }

        private void ModeTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            if (ModeTabControl.SelectedIndex == 1)
            {
                UpdateTestCalculations();
            }
        }

        private void QuickThickness_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string tag)
            {
                ThicknessTBox.Text = tag;
                AutoKFactor_Click(sender, e);
            }
        }

        private void AutoKFactor_Click(object sender, RoutedEventArgs e)
        {
            if (MaterialCombo.SelectedItem is CatalogEntry entry && entry.Value1 >= 0.1 && entry.Value1 <= 0.6)
            {
                KFactorBox.Text = entry.Value1.ToString("0.###", CultureInfo.InvariantCulture);
                UpdateAll();
                return;
            }
            var mat = GetSelectedMaterial();
            double t = ParseDouble(ThicknessTBox.Text, 0.8);
            double r = ParseDouble(RadiusRBox.Text, 1.0);

            double k = KFactorCalculation.GetRecommendedKFactor(mat, t, r);
            KFactorBox.Text = k.ToString("0.###", CultureInfo.InvariantCulture);
            UpdateAll();
        }

        private SheetMaterialType GetSelectedMaterial() => MaterialCombo.SelectedIndex switch
        {
            0 => SheetMaterialType.MildSteel,
            1 => SheetMaterialType.Galvanized,
            2 => SheetMaterialType.StainlessSteel,
            3 => SheetMaterialType.Aluminum,
            4 => SheetMaterialType.CopperBrass,
            _ => SheetMaterialType.Custom
        };

        private KFactorCalculation ReadCalculation()
        {
            var calc = new KFactorCalculation();

            calc.Material = GetSelectedMaterial();
            calc.SheetThicknessT = Math.Max(0.1, ParseDouble(ThicknessTBox.Text, 0.8));
            calc.InsideRadiusR = Math.Max(0.1, ParseDouble(RadiusRBox.Text, 1.0));
            calc.BendAngleDeg = Math.Clamp(ParseDouble(BendAngleBox.Text, 90.0), 15.0, 175.0);
            calc.KFactor = Math.Clamp(ParseDouble(KFactorBox.Text, 0.38), 0.10, 0.60);

            calc.DieV = Math.Max(1.0, ParseDouble(DieVBox?.Text, 10.0));
            calc.MinFlangeBmin = Math.Max(1.0, ParseDouble(MinFlangeBox?.Text, 7.0));
            calc.PunchRadiusRp = Math.Max(0.1, ParseDouble(PunchRadiusBox?.Text, 0.8));

            calc.Flange1 = Math.Max(1.0, ParseDouble(Flange1Box.Text, 50.0));
            calc.Flange2 = Math.Max(1.0, ParseDouble(Flange2Box.Text, 50.0));

            calc.TensileStrengthMpa = KFactorCalculation.GetTensileStrength(calc.Material);
            return calc;
        }

        private void UpdateAll()
        {
            if (!_isInitialized) return;

            var calc = ReadCalculation();

            // KPIs
            KpiBdText.Text = Loc.T("cs.x0249", $"{calc.BendDeductionMm:0.##}");
            KpiBaText.Text = Loc.T("cs.x0249", $"{calc.BendAllowanceMm:0.##}");
            KpiKFactorText.Text = $"{calc.KFactor:0.###}";
            KpiNeutralDistText.Text = Loc.T("cs.x0224", $"{calc.NeutralAxisDistanceMm:0.###}");
            KpiOssbText.Text = Loc.T("cs.x0249", $"{calc.OutsideSetbackMm:0.##}");

            // Blank calculations
            Blank1BendText.Text = Loc.T("cs.x1224", $"{calc.Flange1:0.#}", $"{calc.Flange2:0.#}", $"{calc.BlankLengthMm:0.##}");
            double hemHeight = 15.0;
            double doorBlankExt = 2.0 * hemHeight - 2.0 * calc.BendDeductionMm;
            BlankDoorHemText.Text = Loc.T("cs.x1220", $"{hemHeight:0}", $"{doorBlankExt:0.##}");

            // Tooling guidance
            DieVInfoText.Text = Loc.T("cs.x1275", $"{calc.RecommendedDieV:0}", $"{calc.SheetThicknessT:0.##}");
            NaturalRadiusInfoText.Text = Loc.T("cs.x1329", $"{calc.NaturalInsideRadiusR:0.#}");
            MinFlangeInfoText.Text = Loc.T("cs.x1282", $"{calc.MinimumFlangeMm:0.#}");
            TonnageInfoText.Text = Loc.T("cs.x1258", $"{calc.BendingTonnagePerMeter:0.#}", KFactorCalculation.GetMaterialName(calc.Material));

            // Subtitle
            DiagramSubTitle.Text = Loc.T("cs.x0025", $"{calc.BendAngleDeg:0}", $"{calc.SheetThicknessT:0.##}", $"{calc.KFactor:0.###}");

            // Generate full report & bending chart
            var sb = new StringBuilder();
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x0034"));
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x1274", KFactorCalculation.GetMaterialName(calc.Material)));
            sb.AppendLine(Loc.T("cs.x1368", $"{calc.SheetThicknessT:0.##}"));
            sb.AppendLine(Loc.T("cs.x1199", $"{calc.InsideRadiusR:0.#}", $"{calc.RadiusToThicknessRatio:0.##}"));
            sb.AppendLine(Loc.T("cs.x1263", $"{calc.BendAngleDeg:0}", $"{180.0 - calc.BendAngleDeg:0}"));
            sb.AppendLine(Loc.T("cs.x1175", $"{calc.KFactor:0.###}"));
            sb.AppendLine(Loc.T("cs.x1209", $"{calc.NeutralAxisDistanceMm:0.###}"));
            sb.AppendLine(Loc.T("cs.x1327", $"{calc.BendAllowanceMm:0.###}"));
            sb.AppendLine(Loc.T("cs.x1256", $"{calc.BendDeductionMm:0.###}"));
            sb.AppendLine(Loc.T("cs.x1211", $"{calc.OutsideSetbackMm:0.###}"));
            sb.AppendLine(Loc.T("cs.x1227", $"{calc.BlankLengthMm:0.##}", $"{calc.Flange1:0.#}", $"{calc.Flange2:0.#}"));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1393"));
            sb.AppendLine(Loc.T("cs.x1334", $"{calc.RecommendedDieV:0}"));
            sb.AppendLine(Loc.T("cs.x1281", $"{calc.MinimumFlangeMm:0.#}"));
            sb.AppendLine(Loc.T("cs.x1298", $"{calc.BendingTonnagePerMeter:0.#}"));
            sb.AppendLine();
            sb.AppendLine(KFactorCalculation.GenerateBendingChartText(calc.Material, calc.InsideRadiusR, calc.BendAngleDeg));

            ResultsTextBox.Text = sb.ToString();

            // Redraw 2D diagram
            DrawBendDiagram(calc);
        }

        private void UpdateTestCalculations()
        {
            double l0 = ParseDouble(TestFlatLengthBox.Text, 100.0);
            double leg1 = ParseDouble(MeasuredLeg1Box.Text, 50.0);
            double leg2 = ParseDouble(MeasuredLeg2Box.Text, 51.6);
            double t = ParseDouble(ThicknessTBox.Text, 0.8);
            double r = ParseDouble(RadiusRBox.Text, 1.0);
            double angle = ParseDouble(BendAngleBox.Text, 90.0);

            var (k, bd, ba) = KFactorCalculation.ReverseCalculateFromTest(l0, leg1, leg2, t, r, angle);

            TestResultKText.Text = Loc.T("cs.x1374", $"{k:0.####}");
            TestResultBdText.Text = Loc.T("cs.x1373", $"{bd:0.##}");
            TestResultBaText.Text = Loc.T("cs.x1375", $"{ba:0.##}");
        }

        private void ApplyTestKFactor_Click(object sender, RoutedEventArgs e)
        {
            double l0 = ParseDouble(TestFlatLengthBox.Text, 100.0);
            double leg1 = ParseDouble(MeasuredLeg1Box.Text, 50.0);
            double leg2 = ParseDouble(MeasuredLeg2Box.Text, 51.6);
            double t = ParseDouble(ThicknessTBox.Text, 0.8);
            double r = ParseDouble(RadiusRBox.Text, 1.0);
            double angle = ParseDouble(BendAngleBox.Text, 90.0);

            var (k, _, _) = KFactorCalculation.ReverseCalculateFromTest(l0, leg1, leg2, t, r, angle);

            KFactorBox.Text = k.ToString("0.###", CultureInfo.InvariantCulture);
            ModeTabControl.SelectedIndex = 0; // switch to standard tab
            UpdateAll();
            StatusText.Text = Loc.T("cs.x1442", $"{k:0.###}");
        }

        private void ApplyToCabinet_Click(object sender, RoutedEventArgs e)
        {
            var calc = ReadCalculation();
            OnApplyToCabinet?.Invoke(calc.KFactor, calc.SheetThicknessT, calc.InsideRadiusR);
            Close();
        }

        private void DrawBendDiagram(KFactorCalculation calc)
        {
            BendCanvas.Children.Clear();

            double cw = CanvasContainer.ActualWidth;
            double ch = CanvasContainer.ActualHeight;
            if (cw < 80 || ch < 80) return;

            // Physical parameters in millimeters
            double tMm = Math.Max(0.4, calc.SheetThicknessT);
            double riMm = Math.Max(0.5, calc.InsideRadiusR);
            double roMm = riMm + tMm;
            double rpMm = Math.Max(0.4, calc.PunchRadiusRp);
            double vDie = Math.Max(6.0, calc.DieV);
            double bMin = Math.Max(4.0, calc.MinFlangeBmin);
            double kFactor = Math.Clamp(calc.KFactor, 0.1, 0.6);

            // Bend half angle in radians (45 degrees for 90 deg bend)
            double halfAngleDeg = Math.Clamp(calc.BendAngleDeg / 2.0, 15.0, 85.0);
            double gamma = halfAngleDeg * Math.PI / 180.0;
            double sinG = Math.Sin(gamma);
            double cosG = Math.Cos(gamma);

            // Outside arc center in mm:
            // The outside surface passes through the shoulders (-V/2, 0) and (+V/2, 0)
            double ycMm = (vDie / (2.0 * Math.Tan(gamma))) - (roMm / sinG);

            // Flange extension length in mm
            double flangeLenMm = Math.Max(25.0, Math.Max(1.4 * bMin, 1.2 * vDie));

            // Coordinates in millimeters (origin at center between die shoulders, Y pointing DOWN):
            // 1. Die geometry in mm:
            double halfV = vDie / 2.0;
            double grooveDepthMm = Math.Max(6.0, halfV / Math.Tan(42.5 * Math.PI / 180.0));
            double dieBottomMm = grooveDepthMm + Math.Max(15.0, 0.35 * vDie);
            double dieHalfWidthMm = halfV + bMin;

            // 2. Sheet metal in mm:
            // Outside points:
            double xEndLOut = -halfV - flangeLenMm * sinG;
            double yEndLOut = 0 - flangeLenMm * cosG;

            double xEndROut = +halfV + flangeLenMm * sinG;
            double yEndROut = 0 - flangeLenMm * cosG;

            double xTanLOut = -roMm * sinG;
            double yTanLOut = ycMm + roMm * cosG;

            double xTanROut = +roMm * sinG;
            double yTanROut = ycMm + roMm * cosG;

            // Inside points (offset inward by T):
            double xEndLIn = xEndLOut + tMm * cosG;
            double yEndLIn = yEndLOut - tMm * sinG;

            double xEndRIn = xEndROut - tMm * cosG;
            double yEndRIn = yEndROut - tMm * sinG;

            double xTanLIn = -riMm * sinG;
            double yTanLIn = ycMm + riMm * cosG;

            double xTanRIn = +riMm * sinG;
            double yTanRIn = ycMm + riMm * cosG;

            // 3. Punch in mm:
            // Punch tip contacts the inside apex of the sheet at (0, ycMm + riMm)
            double yPunchTipCenter = ycMm + riMm - rpMm;
            double punchW = Math.Max(24.0, 0.7 * vDie);
            double punchTopYMm = Math.Min(yEndLIn, yEndRIn) - 15.0;
            double punchShoulderYMm = yPunchTipCenter - Math.Max(15.0, 0.35 * vDie);
            double halfPunchW = punchW / 2.0;

            // 4. Bounding box in mm
            double minXMm = Math.Min(-dieHalfWidthMm, xEndLOut) - 15.0;
            double maxXMm = Math.Max(+dieHalfWidthMm, xEndROut) + 15.0;
            double minYMm = punchTopYMm - 15.0;
            double maxYMm = dieBottomMm + 15.0;

            double sceneWMm = maxXMm - minXMm;
            double sceneHMm = maxYMm - minYMm;

            // Compute auto-scaling to fit window perfectly!
            double baseScale = Math.Min((cw - 40) / sceneWMm, (ch - 40) / sceneHMm);
            if (baseScale <= 0) baseScale = 2.0;
            double scale = baseScale * _zoom;

            // Screen transformation functions
            double ToScrX(double mmX) => cw / 2.0 + (mmX - (minXMm + maxXMm) / 2.0) * scale + _panOffset.X;
            double ToScrY(double mmY) => ch / 2.0 + (mmY - (minYMm + maxYMm) / 2.0) * scale + _panOffset.Y;

            // DRAWING 1: LOWER V-DIE MATRIX (Tool Blue #DBEAFE with #2563EB border)
            var diePoly = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(ToScrX(-dieHalfWidthMm), ToScrY(0)),
                    new Point(ToScrX(-halfV), ToScrY(0)),
                    new Point(ToScrX(0), ToScrY(grooveDepthMm)),
                    new Point(ToScrX(+halfV), ToScrY(0)),
                    new Point(ToScrX(+dieHalfWidthMm), ToScrY(0)),
                    new Point(ToScrX(+dieHalfWidthMm), ToScrY(dieBottomMm)),
                    new Point(ToScrX(-dieHalfWidthMm), ToScrY(dieBottomMm))
                },
                Fill = new SolidColorBrush(Color.FromRgb(0xDB, 0xEA, 0xFE)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB)),
                StrokeThickness = 1.5
            };
            BendCanvas.Children.Add(diePoly);

            // Matrix badge
            var dieBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xEE, 0x25, 0x63, 0xEB)),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(6, 2, 6, 2),
                Child = new TextBlock
                {
                    Text = Loc.T("cs.x0667", $"{calc.DieV:0}", $"{calc.MinFlangeBmin:0}"),
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White
                }
            };
            Canvas.SetLeft(dieBadge, ToScrX(0) - 75);
            Canvas.SetTop(dieBadge, ToScrY(grooveDepthMm) + 12);
            BendCanvas.Children.Add(dieBadge);

            // DRAWING 2: BENT SHEET METAL (Symmetric V with inner and outer arcs)
            var sheetGeom = new StreamGeometry();
            using (var ctx = sheetGeom.Open())
            {
                // Start at left outer end
                ctx.BeginFigure(new Point(ToScrX(xEndLOut), ToScrY(yEndLOut)), true, true);
                // Down left outside line to tangent
                ctx.LineTo(new Point(ToScrX(xTanLOut), ToScrY(yTanLOut)), true, false);
                // Outside arc around (0, ycMm) with radius roMm down through bottom apex to right tangent
                // In WPF coordinates (Y downwards), going from left (135 deg) through apex (90 deg) to right (45 deg)
                // is decreasing angle -> SweepDirection.Counterclockwise!
                double roPx = roMm * scale;
                ctx.ArcTo(new Point(ToScrX(xTanROut), ToScrY(yTanROut)), new Size(roPx, roPx), 0, false, SweepDirection.Counterclockwise, true, false);
                // Up right outside line to right outer end
                ctx.LineTo(new Point(ToScrX(xEndROut), ToScrY(yEndROut)), true, false);
                // Across right flange thickness to inside end
                ctx.LineTo(new Point(ToScrX(xEndRIn), ToScrY(yEndRIn)), true, false);
                // Down right inside line to right inside tangent
                ctx.LineTo(new Point(ToScrX(xTanRIn), ToScrY(yTanRIn)), true, false);
                // Inside arc around (0, ycMm) with radius riMm through inside apex to left inside tangent
                // In WPF coordinates, going from right (45 deg) through apex (90 deg) to left (135 deg)
                // is increasing angle -> SweepDirection.Clockwise!
                double riPx = riMm * scale;
                ctx.ArcTo(new Point(ToScrX(xTanLIn), ToScrY(yTanLIn)), new Size(riPx, riPx), 0, false, SweepDirection.Clockwise, true, false);
                // Up left inside line to left inside end
                ctx.LineTo(new Point(ToScrX(xEndLIn), ToScrY(yEndLIn)), true, false);
            }

            var sheetPath = new System.Windows.Shapes.Path
            {
                Data = sheetGeom,
                Fill = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)), // Metal steel grey
                Stroke = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                StrokeThickness = 1.8
            };
            BendCanvas.Children.Add(sheetPath);

            // DRAWING 3: NEUTRAL AXIS (Red dashed line at radius Ri + K*T)
            double rNeuMm = riMm + kFactor * tMm;
            double rNeuPx = rNeuMm * scale;
            double xEndLNeu = xEndLOut + (1.0 - kFactor) * tMm * cosG;
            double yEndLNeu = yEndLOut - (1.0 - kFactor) * tMm * sinG;
            double xTanLNeu = -rNeuMm * sinG;
            double yTanLNeu = ycMm + rNeuMm * cosG;

            double xEndRNeu = xEndROut - (1.0 - kFactor) * tMm * cosG;
            double yEndRNeu = yEndROut - (1.0 - kFactor) * tMm * sinG;
            double xTanRNeu = +rNeuMm * sinG;
            double yTanRNeu = ycMm + rNeuMm * cosG;

            var neuGeom = new StreamGeometry();
            using (var ctx = neuGeom.Open())
            {
                ctx.BeginFigure(new Point(ToScrX(xEndLNeu), ToScrY(yEndLNeu)), false, false);
                ctx.LineTo(new Point(ToScrX(xTanLNeu), ToScrY(yTanLNeu)), true, false);
                ctx.ArcTo(new Point(ToScrX(xTanRNeu), ToScrY(yTanRNeu)), new Size(rNeuPx, rNeuPx), 0, false, SweepDirection.Counterclockwise, true, false);
                ctx.LineTo(new Point(ToScrX(xEndRNeu), ToScrY(yEndRNeu)), true, false);
            }

            var neuPath = new System.Windows.Shapes.Path
            {
                Data = neuGeom,
                Stroke = new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44)), // Red
                StrokeThickness = 2.0,
                StrokeDashArray = new DoubleCollection { 4, 2 }
            };
            BendCanvas.Children.Add(neuPath);

            // DRAWING 4: UPPER PUNCH (Tool Yellow #FEF08A with #CA8A04 border)
            // Symmetrical punch with tip Rp contacting (0, ycMm + riMm)
            double gammaP = 42.0 * Math.PI / 180.0; // 84 deg punch angle (clears 90 deg bend easily)
            double sinGP = Math.Sin(gammaP);
            double cosGP = Math.Cos(gammaP);
            double xTanLPunch = -rpMm * sinGP;
            double yTanLPunch = yPunchTipCenter + rpMm * cosGP;
            double xTanRPunch = +rpMm * sinGP;
            double yTanRPunch = yPunchTipCenter + rpMm * cosGP;

            var punchGeom = new StreamGeometry();
            using (var ctx = punchGeom.Open())
            {
                ctx.BeginFigure(new Point(ToScrX(-halfPunchW), ToScrY(punchTopYMm)), true, true);
                ctx.LineTo(new Point(ToScrX(+halfPunchW), ToScrY(punchTopYMm)), true, false);
                ctx.LineTo(new Point(ToScrX(+halfPunchW), ToScrY(punchShoulderYMm)), true, false);
                ctx.LineTo(new Point(ToScrX(xTanRPunch), ToScrY(yTanRPunch)), true, false);
                // Punch tip rounded arc down to (0, ycMm + riMm) and up to left tangent
                double rpPx = rpMm * scale;
                ctx.ArcTo(new Point(ToScrX(xTanLPunch), ToScrY(yTanLPunch)), new Size(rpPx, rpPx), 0, false, SweepDirection.Clockwise, true, false);
                ctx.LineTo(new Point(ToScrX(-halfPunchW), ToScrY(punchShoulderYMm)), true, false);
            }

            var punchPath = new System.Windows.Shapes.Path
            {
                Data = punchGeom,
                Fill = new SolidColorBrush(Color.FromRgb(0xFE, 0xF0, 0x8A)),
                Stroke = new SolidColorBrush(Color.FromRgb(0xCA, 0x8A, 0x04)),
                StrokeThickness = 1.5
            };
            BendCanvas.Children.Add(punchPath);

            // Punch badge
            var punchBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xEE, 0xCA, 0x8A, 0x04)),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(6, 2, 6, 2),
                Child = new TextBlock
                {
                    Text = Loc.T("cs.x0875", $"{calc.PunchRadiusRp:0.#}"),
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White
                }
            };
            Canvas.SetLeft(punchBadge, ToScrX(0) - 55);
            Canvas.SetTop(punchBadge, ToScrY(punchTopYMm) + 8);
            BendCanvas.Children.Add(punchBadge);

            // DRAWING 5: DIMENSION CALLOUTS
            // 1. Die opening V dimension line
            DrawDimLine(ToScrX(-halfV), ToScrY(-8), ToScrX(+halfV), ToScrY(-8), Loc.T("cs.x0201", $"{calc.DieV:0}"));

            // 2. Landing shelf B_min dimension line
            DrawDimLine(ToScrX(-dieHalfWidthMm), ToScrY(-8), ToScrX(-halfV), ToScrY(-8), $"B_min = {calc.MinFlangeBmin:0}");

            // 3. Inside radius Ri callout with leader line pointing to the curved sheet surface
            double calloutAngle = 30.0 * Math.PI / 180.0;
            double targetPtX = ToScrX(riMm * Math.Sin(calloutAngle));
            double targetPtY = ToScrY(ycMm + riMm * Math.Cos(calloutAngle));
            double leaderEndX = targetPtX + 35;
            double leaderEndY = targetPtY - 20;

            var leaderLine = new Line
            {
                X1 = targetPtX,
                Y1 = targetPtY,
                X2 = leaderEndX,
                Y2 = leaderEndY,
                Stroke = new SolidColorBrush(Color.FromRgb(0x02, 0x84, 0xC7)),
                StrokeThickness = 1.2
            };
            BendCanvas.Children.Add(leaderLine);

            var dotPt = new Ellipse
            {
                Width = 5,
                Height = 5,
                Fill = new SolidColorBrush(Color.FromRgb(0x02, 0x84, 0xC7))
            };
            Canvas.SetLeft(dotPt, targetPtX - 2.5);
            Canvas.SetTop(dotPt, targetPtY - 2.5);
            BendCanvas.Children.Add(dotPt);

            var riLbl = new TextBlock
            {
                Text = Loc.T("cs.x0190", $"{calc.InsideRadiusR:0.#}"),
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x02, 0x84, 0xC7)),
                Background = new SolidColorBrush(Color.FromArgb(0xEE, 0xFF, 0xFF, 0xFF))
            };
            Canvas.SetLeft(riLbl, leaderEndX + 4);
            Canvas.SetTop(riLbl, leaderEndY - 8);
            BendCanvas.Children.Add(riLbl);

            // 4. Sheet thickness callout at right flange
            DrawDimLine(ToScrX(xEndROut), ToScrY(yEndROut), ToScrX(xEndRIn), ToScrY(yEndRIn), Loc.T("cs.x0200", $"{tMm:0.#}"));

            // 5. Neutral line badge
            var neuLabel = new TextBlock
            {
                Text = Loc.T("cs.x0716", $"{calc.KFactor:0.###}"),
                FontSize = 9,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26)),
                Background = new SolidColorBrush(Color.FromArgb(0xEE, 0xFF, 0xFF, 0xFF))
            };
            Canvas.SetLeft(neuLabel, ToScrX(xEndRNeu) + 6);
            Canvas.SetTop(neuLabel, ToScrY(yEndRNeu) - 10);
            BendCanvas.Children.Add(neuLabel);

            // 5. Formula banner at top
            var formulaBox = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xEE, 0xF1, 0xF5, 0xF9)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 4, 6, 4)
            };
            var formulaText = new TextBlock
            {
                Text = Loc.T("cs.x0126", $"{calc.BendAllowanceMm:0.##}", $"{calc.BendDeductionMm:0.##}"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B))
            };
            formulaBox.Child = formulaText;
            Canvas.SetLeft(formulaBox, 15);
            Canvas.SetTop(formulaBox, 10);
            BendCanvas.Children.Add(formulaBox);
        }

        private void DrawDimLine(double x1, double y1, double x2, double y2, string text, bool isVertical = false)
        {
            var line = new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                StrokeThickness = 1.0
            };
            BendCanvas.Children.Add(line);

            if (isVertical)
            {
                BendCanvas.Children.Add(new Line { X1 = x1 - 3, Y1 = y1, X2 = x1 + 3, Y2 = y1, Stroke = line.Stroke, StrokeThickness = 1 });
                BendCanvas.Children.Add(new Line { X1 = x2 - 3, Y1 = y2, X2 = x2 + 3, Y2 = y2, Stroke = line.Stroke, StrokeThickness = 1 });
            }
            else
            {
                BendCanvas.Children.Add(new Line { X1 = x1, Y1 = y1 - 3, X2 = x1, Y2 = y1 + 3, Stroke = line.Stroke, StrokeThickness = 1 });
                BendCanvas.Children.Add(new Line { X1 = x2, Y1 = y2 - 3, X2 = x2, Y2 = y2 + 3, Stroke = line.Stroke, StrokeThickness = 1 });
            }

            var lbl = new TextBlock
            {
                Text = text,
                FontSize = 9,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                Background = new SolidColorBrush(Color.FromArgb(0xEE, 0xFF, 0xFF, 0xFF))
            };
            if (isVertical)
            {
                Canvas.SetLeft(lbl, x1 + 4);
                Canvas.SetTop(lbl, (y1 + y2) / 2.0 - 7);
            }
            else
            {
                Canvas.SetLeft(lbl, (x1 + x2) / 2.0 - 22);
                Canvas.SetTop(lbl, y1 - 14);
            }
            BendCanvas.Children.Add(lbl);
        }

        private void CopyResults_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(ResultsTextBox.Text);
                StatusText.Text = Loc.T("cs.x1452");
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.T("cs.x0804", ex.Message), Loc.T("swmacro.status.error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CopyChartBtn_Click(object sender, RoutedEventArgs e)
        {
            var calc = ReadCalculation();
            string chart = KFactorCalculation.GenerateBendingChartText(calc.Material, calc.InsideRadiusR, calc.BendAngleDeg);
            try
            {
                Clipboard.SetText(chart);
                StatusText.Text = Loc.T("cs.x1455");
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.T("cs.x0804", ex.Message), Loc.T("swmacro.status.error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CopyChart_Click(object sender, RoutedEventArgs e)
        {
            CopyChartBtn_Click(sender, e);
        }

        private void ExportTxt_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = Loc.T("cs.x0986"),
                FileName = Loc.T("cs.x0982", ThicknessTBox.Text)
            };

            if (dlg.ShowDialog(this) == true)
            {
                try
                {
                    File.WriteAllText(dlg.FileName, ResultsTextBox.Text, Encoding.UTF8);
                    StatusText.Text = Loc.T("cs.x1446", System.IO.Path.GetFileName(dlg.FileName));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(Loc.T("cs.x0809", ex.Message), Loc.T("swmacro.status.error"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
