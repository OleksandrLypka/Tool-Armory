using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class ControlCabinetWindow : Window
    {
        private readonly List<NicheGroup> _groups;
        private readonly List<NicheDetailRow> _nicheRows;
        private readonly Settings _settings;
        private bool _isInitialized = false;

        public ControlCabinetWindow() : this(null, null, null, -1, null)
        {
        }

        public ControlCabinetWindow(
            List<NicheGroup> groups = null,
            List<NicheDetailRow> nicheRows = null,
            Settings settings = null,
            int initialGroupIndex = -1,
            string initialNicheId = null)
        {
            InitializeComponent();

            _groups = groups ?? new List<NicheGroup>();
            _nicheRows = nicheRows ?? new List<NicheDetailRow>();
            _settings = settings ?? new Settings();

            PopulateProjectLinkCombo(initialGroupIndex, initialNicheId);

            _isInitialized = true;
            CanvasContainer.SizeChanged += (s, e) => UpdateAll();
            UpdateAll();
        }

        private void PopulateProjectLinkCombo(int initialGroupIndex, string initialNicheId)
        {
            ProjectLinkCombo.Items.Clear();
            ProjectLinkCombo.Items.Add("— [Ввести розміри вручну] —");

            int selectIndex = 0;

            if (_groups != null && _groups.Count > 0)
            {
                for (int i = 0; i < _groups.Count; i++)
                {
                    var g = _groups[i];
                    string itemText = $"📦 Група №{i + 1}: {g.BoxW:0} × {g.BoxH:0} × {g.DepthMm:0} мм ({g.Niches.Count} шт.)";
                    ProjectLinkCombo.Items.Add(itemText);

                    if (initialGroupIndex == i)
                    {
                        selectIndex = ProjectLinkCombo.Items.Count - 1;
                    }
                }
            }

            if (_nicheRows != null && _nicheRows.Count > 0)
            {
                for (int i = 0; i < _nicheRows.Count; i++)
                {
                    var r = _nicheRows[i];
                    string itemText = $"🚪 Ніша {r.Id}: {r.Niche} мм ({r.GroupName})";
                    ProjectLinkCombo.Items.Add(itemText);

                    if (!string.IsNullOrEmpty(initialNicheId) && r.Id == initialNicheId)
                    {
                        selectIndex = ProjectLinkCombo.Items.Count - 1;
                    }
                }
            }

            ProjectLinkCombo.SelectedIndex = selectIndex;
            ApplySelectedProjectLink(selectIndex);
        }

        private void ProjectLink_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            ApplySelectedProjectLink(ProjectLinkCombo.SelectedIndex);
            UpdateAll();
        }

        private void ApplySelectedProjectLink(int selectedIndex)
        {
            if (selectedIndex <= 0) return;

            int groupCount = _groups?.Count ?? 0;
            if (selectedIndex <= groupCount)
            {
                int groupIdx = selectedIndex - 1;
                var g = _groups[groupIdx];

                CabinetWBox.Text = g.BoxW.ToString("0", CultureInfo.InvariantCulture);
                CabinetHBox.Text = g.BoxH.ToString("0", CultureInfo.InvariantCulture);
                if (g.DepthMm > 0)
                    CabinetDepthBox.Text = g.DepthMm.ToString("0", CultureInfo.InvariantCulture);

                BatchCountBox.Text = g.Niches.Count.ToString();
            }
            else
            {
                int nicheIdx = selectedIndex - 1 - groupCount;
                if (_nicheRows != null && nicheIdx < _nicheRows.Count)
                {
                    var r = _nicheRows[nicheIdx];
                    if (_groups != null && r.GroupNo > 0 && r.GroupNo <= _groups.Count)
                    {
                        var g = _groups[r.GroupNo - 1];
                        CabinetWBox.Text = g.BoxW.ToString("0", CultureInfo.InvariantCulture);
                        CabinetHBox.Text = g.BoxH.ToString("0", CultureInfo.InvariantCulture);
                        if (g.DepthMm > 0)
                            CabinetDepthBox.Text = g.DepthMm.ToString("0", CultureInfo.InvariantCulture);
                    }
                    BatchCountBox.Text = "1";
                }
            }
        }

        private void ParamChanged(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            UpdateAll();
        }

        private void AutoPositionButtons_Click(object sender, RoutedEventArgs e)
        {
            var cfg = ReadConfig();
            var bom = cfg.Calculate();
            double instBottom = 70.0;
            if (cfg.HasInstruments && bom.InstrumentCutouts.Count > 0)
            {
                instBottom = bom.InstrumentCutouts.Max(c => c.Y + c.H);
            }
            double safeY = Math.Round(instBottom + 60.0);
            ButtonYBox.Text = safeY.ToString("0");
            UpdateAll();
        }

        private void KFactorCalc_Click(object sender, RoutedEventArgs e)
        {
            var cfg = ReadConfig();
            new KFactorCalculatorWindow(cfg.DoorThicknessMm, cfg.KFactor, cfg.InsideBendRadiusMm, (k, t, r) =>
            {
                DoorThicknessBox.Text = t.ToString("0.##", CultureInfo.InvariantCulture);
                KFactorBox.Text = k.ToString("0.###", CultureInfo.InvariantCulture);
                BendRadiusBox.Text = r.ToString("0.#", CultureInfo.InvariantCulture);
                UpdateAll();
            })
            {
                Owner = this
            }.ShowDialog();
        }

        private ControlCabinetConfig ReadConfig()
        {
            var cfg = new ControlCabinetConfig();

            if (double.TryParse(CabinetWBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var w) && w > 150) cfg.CabinetW = w;
            if (double.TryParse(CabinetHBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var h) && h > 150) cfg.CabinetH = h;
            if (double.TryParse(CabinetDepthBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) && d > 40) cfg.CabinetDepth = d;
            if (double.TryParse(FlangeWidthBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var f) && f >= 0) cfg.FlangeWidth = f;
            if (double.TryParse(DoorClearanceBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var dc) && dc >= 0) cfg.DoorClearance = dc;

            // Sheet metal & Bending (K-factor)
            if (double.TryParse(DoorThicknessBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var dt) && dt > 0.3) cfg.DoorThicknessMm = dt;
            if (double.TryParse(BodyThicknessBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var bt) && bt > 0.3) cfg.BodyThicknessMm = bt;
            if (double.TryParse(KFactorBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var kf) && kf > 0.1) cfg.KFactor = kf;
            if (double.TryParse(BendRadiusBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var br) && br >= 0.1) cfg.InsideBendRadiusMm = br;

            // Hinges and locks
            cfg.HingesOnLeft = HingesLeftRadio.IsChecked == true;
            cfg.LockCount = LockCountCombo.SelectedIndex == 0 ? 1 : 2;
            if (double.TryParse(LockEdgeOffsetBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var lo) && lo >= 10) cfg.LockEdgeOffsetMm = lo;
            if (double.TryParse(LockVerticalOffsetBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var lvo) && lvo >= 20) cfg.LockVerticalOffsetMm = lvo;

            // Instruments
            cfg.HasInstruments = HasInstrumentsCheck.IsChecked == true;
            if (int.TryParse(InstrumentCountBox.Text, out var ic) && ic >= 0) cfg.InstrumentCount = ic;
            if (double.TryParse(CutoutWBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var cw) && cw > 20) cfg.CutoutW = cw;
            if (double.TryParse(CutoutHBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var ch) && ch > 20) cfg.CutoutH = ch;
            if (double.TryParse(InstrumentGapXBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var igx) && igx >= 0) cfg.InstrumentGapX = igx;
            if (double.TryParse(InstrumentTopMarginBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var itm) && itm >= 0) cfg.InstrumentTopMargin = itm;
            cfg.CornerMountingHoles = CornerHolesCheck.IsChecked == true;

            // Pushbuttons
            cfg.HasPushbuttons = HasButtonsCheck.IsChecked == true;
            if (int.TryParse(ButtonCountBox.Text, out var bc) && bc >= 0) cfg.ButtonCount = bc;
            if (double.TryParse(ButtonDiaBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var bdia) && bdia > 5) cfg.ButtonDiameter = bdia;
            if (double.TryParse(NotchWBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var nw) && nw > 0) cfg.NotchWidth = nw;
            if (double.TryParse(NotchHBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var nh) && nh > bdia) cfg.NotchTotalHeight = nh;
            if (double.TryParse(ButtonYBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var by) && by >= 0) cfg.ButtonVerticalDistance = by;
            if (double.TryParse(ButtonSpacingBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var bs) && bs >= 10) cfg.ButtonSpacingX = bs;

            // Batch
            if (int.TryParse(BatchCountBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var batch) && batch > 0) cfg.BatchCount = batch;
            else cfg.BatchCount = 1;

            if (ProjectLinkCombo.SelectedIndex > 0 && ProjectLinkCombo.SelectedItem != null)
                cfg.LinkedItemName = ProjectLinkCombo.SelectedItem.ToString();

            return cfg;
        }

        private void UpdateAll()
        {
            if (!_isInitialized) return;

            var cfg = ReadConfig();
            var bom = cfg.Calculate();

            // Quick KPI badges
            KpiDoorText.Text = $"{bom.DoorW:0.#} × {bom.DoorH:0.#} мм";
            KpiWeightText.Text = $"Вага: ~{bom.DoorWeightKg:0.##} кг (двері)";

            KpiHolesText.Text = $"{(cfg.HasInstruments ? cfg.InstrumentCount : 0)} прилад. + {(cfg.HasPushbuttons ? cfg.ButtonCount : 0)} кнопок";
            KpiLocksText.Text = $"{bom.LockPositions.Count} замки, {bom.BatchHingesCount / bom.BatchCount} завіси";

            // Blank & Bending summary
            BlankDoorResultText.Text = $"• Заготовка дверей: {bom.DoorBlankW:0.#} × {bom.DoorBlankH:0.#} мм (лист {cfg.DoorThicknessMm:0.##} мм)";
            BendingCalcText.Text = $"• K-фактор: {cfg.KFactor:0.##} (R = {cfg.InsideBendRadiusMm:0.#} мм) | BA = {bom.DoorBendAllowanceMm:0.##} мм | BD = {bom.DoorBendDeductionMm:0.##} мм";
            TotalWeightResultText.Text = $"• Вага 1 шафи: двері ~{bom.DoorWeightKg:0.#} кг, корпус ~{bom.BodyWeightKg:0.#} кг, разом ~{bom.TotalWeightKg:0.#} кг";

            // Cutouts summary
            CutoutsSummaryText.Text = cfg.HasInstruments && bom.InstrumentCutouts.Count > 0
                ? $"• {bom.InstrumentCutouts.Count} прилади {cfg.CutoutW:0}×{cfg.CutoutH:0} (зазор {cfg.InstrumentGapX:0} мм, Y = {cfg.InstrumentTopMargin:0} мм)"
                : "• Отвори під прилади: вимкнено";

            ButtonsSummaryText.Text = cfg.HasPushbuttons && bom.PushbuttonCutouts.Count > 0
                ? $"• {bom.PushbuttonCutouts.Count} кнопок ⌀{cfg.ButtonDiameter:0.#} з пазом {cfg.NotchWidth:0.#}×{cfg.NotchTotalHeight:0.#} мм (Y = {cfg.ButtonVerticalDistance:0} мм)"
                : "• Отвори під кнопки: вимкнено";

            LocksSummaryText.Text = $"• {bom.LockPositions.Count} замки (відступ {cfg.LockEdgeOffsetMm:0} мм, завіси {(cfg.HingesOnLeft ? "ліворуч" : "праворуч")})";

            DiagramSubTitle.Text = $" ({cfg.CabinetW:0} × {cfg.CabinetH:0} × {cfg.CabinetDepth:0} мм, партія: {bom.BatchCount} шт)";

            // Overflow warnings
            if (bom.InstrumentsOverflow || bom.ButtonsOverflow || bom.ButtonsOverlapInstruments)
            {
                ControlOverflowBorder.Visibility = Visibility.Visible;
                var sbWarn = new StringBuilder();
                if (bom.InstrumentsOverflow) sbWarn.AppendLine(bom.InstrumentsOverflowMessage);
                if (bom.ButtonsOverflow) sbWarn.AppendLine(bom.ButtonsOverflowMessage);
                if (bom.ButtonsOverlapInstruments) sbWarn.AppendLine(bom.ButtonsOverlapMessage);
                ControlOverflowText.Text = sbWarn.ToString().TrimEnd();
            }
            else
            {
                ControlOverflowBorder.Visibility = Visibility.Collapsed;
            }

            // Full spec
            BomTextBox.Text = bom.GenerateSpecificationText(cfg);

            // Redraw 2D diagram
            DrawCabinetDiagram(cfg, bom);
        }

        private void DrawCabinetDiagram(ControlCabinetConfig cfg, ControlCabinetBOM bom)
        {
            CabinetCanvas.Children.Clear();

            double containerW = CanvasContainer.ActualWidth;
            double containerH = CanvasContainer.ActualHeight;
            if (containerW < 50 || containerH < 50) return;

            double marginX = 55;
            double marginY = 55;
            double availW = containerW - marginX * 2;
            double availH = containerH - marginY * 2;

            double scale = Math.Min(availW / cfg.CabinetW, availH / cfg.CabinetH);
            if (scale <= 0) return;

            double originX = marginX + (availW - cfg.CabinetW * scale) / 2.0;
            double originY = marginY + (availH - cfg.CabinetH * scale) / 2.0;

            // 1. Outer Frame Flange
            var outerFlange = new Rectangle
            {
                Width = cfg.CabinetW * scale,
                Height = cfg.CabinetH * scale,
                Fill = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                StrokeThickness = 2.0
            };
            Canvas.SetLeft(outerFlange, originX);
            Canvas.SetTop(outerFlange, originY);
            CabinetCanvas.Children.Add(outerFlange);

            // Mitre lines
            double fwScale = cfg.FlangeWidth * scale;
            AddCornerLine(originX, originY, originX + fwScale, originY + fwScale);
            AddCornerLine(originX + cfg.CabinetW * scale, originY, originX + cfg.CabinetW * scale - fwScale, originY + fwScale);
            AddCornerLine(originX, originY + cfg.CabinetH * scale, originX + fwScale, originY + cfg.CabinetH * scale - fwScale);
            AddCornerLine(originX + cfg.CabinetW * scale, originY + cfg.CabinetH * scale, originX + cfg.CabinetW * scale - fwScale, originY + cfg.CabinetH * scale - fwScale);

            // 2. Inner Frame Opening
            double innerX = originX + fwScale;
            double innerY = originY + fwScale;
            double innerW = bom.InnerFrameW * scale;
            double innerH = bom.InnerFrameH * scale;

            var innerBack = new Rectangle
            {
                Width = innerW,
                Height = innerH,
                Fill = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A)),
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(innerBack, innerX);
            Canvas.SetTop(innerBack, innerY);
            CabinetCanvas.Children.Add(innerBack);

            // 3. Single Door
            double doorX = innerX + cfg.DoorClearance * scale;
            double doorY = innerY + cfg.DoorClearance * scale;
            double doorW = bom.DoorW * scale;
            double doorH = bom.DoorH * scale;

            var doorRect = new Rectangle
            {
                Width = doorW,
                Height = doorH,
                Fill = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(doorRect, doorX);
            Canvas.SetTop(doorRect, doorY);
            CabinetCanvas.Children.Add(doorRect);

            // Door clearance green gap highlight
            AddGapLine(innerX, innerY, innerX + innerW, innerY, cfg.DoorClearance * scale);
            AddGapLine(innerX, innerY + innerH, innerX + innerW, innerY + innerH, cfg.DoorClearance * scale);
            AddGapLine(innerX, innerY, innerX, innerY + innerH, cfg.DoorClearance * scale);
            AddGapLine(innerX + innerW, innerY, innerX + innerW, innerY + innerH, cfg.DoorClearance * scale);

            // 4. Hinges (on left or right edge)
            double hingeX = cfg.HingesOnLeft ? doorX + 4 : doorX + doorW - 12;
            int hingeCount = bom.BatchHingesCount / bom.BatchCount;
            for (int hg = 0; hg < hingeCount; hg++)
            {
                double hgY = doorY + 60 * scale + hg * ((doorH - 120 * scale) / Math.Max(1, hingeCount - 1));
                var hingeRect = new Rectangle
                {
                    Width = 8,
                    Height = 28 * scale,
                    Fill = new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A)),
                    Stroke = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)),
                    StrokeThickness = 1.0,
                    RadiusX = 2,
                    RadiusY = 2
                };
                Canvas.SetLeft(hingeRect, hingeX);
                Canvas.SetTop(hingeRect, hgY - 14 * scale);
                CabinetCanvas.Children.Add(hingeRect);
            }

            // 5. Locks (rendered from bom.LockPositions)
            foreach (var pos in bom.LockPositions)
            {
                AddLockIcon(doorX + pos.X * scale, doorY + pos.Y * scale);
            }

            // Door container with strict boundary clipping so elements NEVER bleed outside the door
            var doorCanvas = new Canvas
            {
                Width = doorW,
                Height = doorH,
                Clip = new RectangleGeometry(new Rect(0, 0, doorW, doorH))
            };
            Canvas.SetLeft(doorCanvas, doorX);
            Canvas.SetTop(doorCanvas, doorY);
            CabinetCanvas.Children.Add(doorCanvas);

            // 6. Instrument Cutouts (91x91 mm with corner holes)
            if (cfg.HasInstruments)
            {
                foreach (var inst in bom.InstrumentCutouts)
                {
                    double ix = inst.X * scale;
                    double iy = inst.Y * scale;
                    double iw = inst.W * scale;
                    double ih = inst.H * scale;

                    // Cutout window
                    var cutout = new Rectangle
                    {
                        Width = iw,
                        Height = ih,
                        Fill = new SolidColorBrush(Color.FromRgb(0xEA, 0xE8, 0xDF)),
                        Stroke = new SolidColorBrush(Color.FromRgb(0x02, 0x84, 0xC7)),
                        StrokeThickness = 1.5,
                        RadiusX = 1,
                        RadiusY = 1
                    };
                    Canvas.SetLeft(cutout, ix);
                    Canvas.SetTop(cutout, iy);
                    doorCanvas.Children.Add(cutout);

                    // LCD Display area inside
                    var lcd = new Rectangle
                    {
                        Width = iw * 0.76,
                        Height = ih * 0.60,
                        Fill = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                        RadiusX = 2,
                        RadiusY = 2
                    };
                    Canvas.SetLeft(lcd, ix + iw * 0.12);
                    Canvas.SetTop(lcd, iy + ih * 0.15);
                    doorCanvas.Children.Add(lcd);

                    // Label "91×91"
                    var lbl = new TextBlock
                    {
                        Text = $"{inst.W:0}×{inst.H:0}",
                        FontSize = Math.Max(7, 8 * scale),
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.White
                    };
                    Canvas.SetLeft(lbl, ix + iw * 0.25);
                    Canvas.SetTop(lbl, iy + ih * 0.35);
                    doorCanvas.Children.Add(lbl);

                    // Corner mounting holes
                    foreach (var ch in inst.CornerHoles)
                    {
                        double r = (cfg.CornerHoleDiameter / 2.0) * scale;
                        var hole = new Ellipse
                        {
                            Width = Math.Max(4, r * 2),
                            Height = Math.Max(4, r * 2),
                            Fill = new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A)),
                            Stroke = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                            StrokeThickness = 0.8
                        };
                        Canvas.SetLeft(hole, ch.X * scale - Math.Max(2, r));
                        Canvas.SetTop(hole, ch.Y * scale - Math.Max(2, r));
                        doorCanvas.Children.Add(hole);
                    }
                }
            }

            // 7. Pushbutton Holes (dia 22.5 mm with anti-rotation notch 3.5x24.3 mm)
            if (cfg.HasPushbuttons)
            {
                foreach (var btn in bom.PushbuttonCutouts)
                {
                    double cx = btn.CenterX * scale;
                    double cy = btn.CenterY * scale;
                    double r = (btn.Diameter / 2.0) * scale;
                    double nw = (btn.NotchWidth / 2.0) * scale;
                    double notchExtra = (btn.NotchTotalHeight - btn.Diameter) * scale;

                    // Combined Geometry: Circle + top notch
                    var circleGeom = new EllipseGeometry(new Point(cx, cy), r, r);
                    var notchGeom = new RectangleGeometry(new Rect(cx - nw, cy - r - notchExtra, nw * 2, notchExtra + 2));
                    var combined = new CombinedGeometry(GeometryCombineMode.Union, circleGeom, notchGeom);

                    var btnPath = new System.Windows.Shapes.Path
                    {
                        Data = combined,
                        Fill = new SolidColorBrush(Color.FromRgb(0xFE, 0xD7, 0xAA)),
                        Stroke = new SolidColorBrush(Color.FromRgb(0xEA, 0x58, 0x0C)),
                        StrokeThickness = 1.2
                    };
                    doorCanvas.Children.Add(btnPath);

                    // Center crosshair tick
                    var ch1 = new Line { X1 = cx - 3, Y1 = cy, X2 = cx + 3, Y2 = cy, Stroke = Brushes.Black, StrokeThickness = 0.8 };
                    var ch2 = new Line { X1 = cx, Y1 = cy - 3, X2 = cx, Y2 = cy + 3, Stroke = Brushes.Black, StrokeThickness = 0.8 };
                    doorCanvas.Children.Add(ch1);
                    doorCanvas.Children.Add(ch2);
                }
            }

            // 8. Dimension callouts
            DrawDimensions(originX, originY, cfg.CabinetW * scale, cfg.CabinetH * scale, cfg, bom, doorX, doorY, scale);
        }

        private void DrawDimensions(double originX, double originY, double w, double h,
                                    ControlCabinetConfig cfg, ControlCabinetBOM bom, double doorX, double doorY, double scale)
        {
            // Top dimension (Cabinet Width)
            double dimY = originY - 24;
            DrawDimensionLine(originX, dimY, originX + w, dimY, $"{cfg.CabinetW:0} мм");

            // Left dimension (Cabinet Height)
            double dimX = originX - 24;
            DrawDimensionLine(dimX, originY, dimX, originY + h, $"{cfg.CabinetH:0} мм", isVertical: true);

            // Left distance to buttons centerline (241 mm) as in user's CAD drawing
            if (cfg.HasPushbuttons && bom.PushbuttonCutouts.Count > 0)
            {
                double btnY = doorY + cfg.ButtonVerticalDistance * scale;
                double sideDimX = Math.Max(10, originX - 44);
                DrawDimensionLine(sideDimX, doorY, sideDimX, btnY, $"{cfg.ButtonVerticalDistance:0}", isVertical: true);

                // Extension dashed tick from door top and button Y to the dimension line
                CabinetCanvas.Children.Add(new Line { X1 = sideDimX, Y1 = doorY, X2 = doorX, Y2 = doorY, Stroke = Brushes.SlateGray, StrokeThickness = 0.6, StrokeDashArray = new DoubleCollection { 2, 2 } });
                CabinetCanvas.Children.Add(new Line { X1 = sideDimX, Y1 = btnY, X2 = doorX + bom.PushbuttonCutouts[0].CenterX * scale, Y2 = btnY, Stroke = Brushes.SlateGray, StrokeThickness = 0.6, StrokeDashArray = new DoubleCollection { 2, 2 } });
            }

            // Top distance to instruments (70 mm) as in user's CAD drawing
            if (cfg.HasInstruments && bom.InstrumentCutouts.Count > 0)
            {
                var firstInst = bom.InstrumentCutouts[0];
                double instX = doorX + firstInst.X * scale;
                double instTop = doorY + cfg.InstrumentTopMargin * scale;
                DrawDimensionLine(instX, doorY - 4, instX, instTop, $"{cfg.InstrumentTopMargin:0}", isVertical: true);

                // Gap between first two instruments (e.g. 40 mm)
                if (bom.InstrumentCutouts.Count > 1 && bom.InstrumentColsCount > 1)
                {
                    var secondInst = bom.InstrumentCutouts[1];
                    double gX1 = doorX + (firstInst.X + firstInst.W) * scale;
                    double gX2 = doorX + secondInst.X * scale;
                    double gY = doorY + (firstInst.Y + firstInst.H / 2.0) * scale;
                    DrawDimensionLine(gX1, gY, gX2, gY, $"{cfg.InstrumentGapX:0}");
                }
            }
        }

        private void DrawDimensionLine(double x1, double y1, double x2, double y2, string text, bool isVertical = false)
        {
            var line = new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                StrokeThickness = 1.0
            };
            CabinetCanvas.Children.Add(line);

            if (isVertical)
            {
                CabinetCanvas.Children.Add(new Line { X1 = x1 - 3, Y1 = y1, X2 = x1 + 3, Y2 = y1, Stroke = line.Stroke, StrokeThickness = 1 });
                CabinetCanvas.Children.Add(new Line { X1 = x2 - 3, Y1 = y2, X2 = x2 + 3, Y2 = y2, Stroke = line.Stroke, StrokeThickness = 1 });
            }
            else
            {
                CabinetCanvas.Children.Add(new Line { X1 = x1, Y1 = y1 - 3, X2 = x1, Y2 = y1 + 3, Stroke = line.Stroke, StrokeThickness = 1 });
                CabinetCanvas.Children.Add(new Line { X1 = x2, Y1 = y2 - 3, X2 = x2, Y2 = y2 + 3, Stroke = line.Stroke, StrokeThickness = 1 });
            }

            var lbl = new TextBlock
            {
                Text = text,
                FontSize = 9,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                Background = new SolidColorBrush(Color.FromArgb(0xE0, 0xFF, 0xFF, 0xFF))
            };
            if (isVertical)
            {
                Canvas.SetLeft(lbl, x1 - 30);
                Canvas.SetTop(lbl, (y1 + y2) / 2.0 - 7);
            }
            else
            {
                Canvas.SetLeft(lbl, (x1 + x2) / 2.0 - 20);
                Canvas.SetTop(lbl, y1 - 15);
            }
            CabinetCanvas.Children.Add(lbl);
        }

        private void AddLockIcon(double cx, double cy)
        {
            double r = 6;
            var circle = new Ellipse
            {
                Width = r * 2,
                Height = r * 2,
                Fill = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                Stroke = new SolidColorBrush(Color.FromRgb(0xF1, 0xF5, 0xF9)),
                StrokeThickness = 1.0
            };
            Canvas.SetLeft(circle, cx - r);
            Canvas.SetTop(circle, cy - r);
            CabinetCanvas.Children.Add(circle);

            var slot = new Line
            {
                X1 = cx,
                Y1 = cy - 3,
                X2 = cx,
                Y2 = cy + 3,
                Stroke = Brushes.White,
                StrokeThickness = 1.2
            };
            CabinetCanvas.Children.Add(slot);
        }

        private void AddGapLine(double x1, double y1, double x2, double y2, double thickness)
        {
            var line = new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = new SolidColorBrush(Color.FromRgb(0x22, 0xC5, 0x5E)),
                StrokeThickness = Math.Max(2.0, thickness)
            };
            CabinetCanvas.Children.Add(line);
        }

        private void AddCornerLine(double x1, double y1, double x2, double y2)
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
            CabinetCanvas.Children.Add(line);
        }

        private void CopyBom_Click(object sender, RoutedEventArgs e)
        {
            var cfg = ReadConfig();
            var bom = cfg.Calculate();
            string spec = bom.GenerateSpecificationText(cfg);
            BomTextBox.Text = spec;
            Clipboard.SetText(spec);
            BomStatusText.Text = "✅ Специфікацію скопійовано в буфер обміну!";
        }

        private void CopyCnc_Click(object sender, RoutedEventArgs e)
        {
            var cfg = ReadConfig();
            var bom = cfg.Calculate();
            string cnc = bom.GenerateCncTable();
            BomTextBox.Text = cnc;
            Clipboard.SetText(cnc);
            BomStatusText.Text = "✅ Таблицю координат ЧПУ скопійовано в буфер обміну!";
        }

        private void ExportTxt_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var cfg = ReadConfig();
                var bom = cfg.Calculate();
                string content = bom.GenerateSpecificationText(cfg) + "\r\n\r\n" + bom.GenerateCncTable();

                var dlg = new SaveFileDialog
                {
                    Filter = "Текстовий файл (*.txt)|*.txt",
                    DefaultExt = ".txt",
                    FileName = $"ControlCabinet_SHU_{cfg.CabinetW:0}x{cfg.CabinetH:0}.txt"
                };

                if (dlg.ShowDialog(this) == true)
                {
                    File.WriteAllText(dlg.FileName, content, new UTF8Encoding(true));
                    BomStatusText.Text = $"✅ Збережено: {System.IO.Path.GetFileName(dlg.FileName)}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Помилка збереження: " + ex.Message, "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
