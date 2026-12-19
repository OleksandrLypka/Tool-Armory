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
    public partial class WeldingCalculatorWindow : Window
    {
        private bool _isInitialized = false;
        private double _zoom = 1.0;
        private Point _panOffset = new Point(0, 0);
        private bool _isDragging = false;
        private Point _lastDragPoint;

        public WeldingCalculatorWindow()
        {
            InitializeComponent();
            Title = Loc.T("win.weld.title");
            _isInitialized = true;
            CanvasContainer.SizeChanged += (s, e) => UpdateAll();
            UpdateAll();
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

        private void FitWeldingView_Click(object sender, RoutedEventArgs e)
        {
            _zoom = 1.0;
            _panOffset = new Point(0, 0);
            UpdateAll();
        }

        private bool _syncingLength;

        private void PartLengthMmBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isInitialized || _syncingLength) return;
            if (double.TryParse(PartLengthMmBox.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double mm) && mm > 0)
            {
                _syncingLength = true;
                LengthBox.Text = (mm / 1000.0).ToString("0.###", CultureInfo.InvariantCulture);
                _syncingLength = false;
                UpdateAll();
            }
        }

        private void LengthBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isInitialized || _syncingLength) return;
            if (double.TryParse(LengthBox.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double m) && m > 0)
            {
                _syncingLength = true;
                PartLengthMmBox.Text = Math.Round(m * 1000.0, 1).ToString("0.#", CultureInfo.InvariantCulture);
                _syncingLength = false;
                UpdateAll();
            }
        }

        private void ParamChanged(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            UpdateAll();
        }

        private void PresetStitch_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string tag) return;
            var parts = tag.Split('|');
            if (parts.Length != 2) return;

            _isInitialized = false;
            StitchModeCheck.IsChecked = true;
            StitchLBox.Text = parts[0];
            StitchEBox.Text = parts[1];
            _isInitialized = true;
            UpdateAll();
        }

        private bool _updatingProfile;
        private double _perim1Mm;
        private double _perim2Mm;

        private void Profile1Combo_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
            HandleProfileSelection(Profile1Combo, Profile1ParamsPanel, Profile1PresetCombo, P1Dim1Label, P1Dim2Panel, P1Dim2Label, P1Dim3Panel, P1Dim3Label, P1Dim1Box, P1Dim2Box, P1Dim3Box, isPart1: true);

        private void Profile2Combo_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
            HandleProfileSelection(Profile2Combo, Profile2ParamsPanel, Profile2PresetCombo, P2Dim1Label, P2Dim2Panel, P2Dim2Label, P2Dim3Panel, P2Dim3Label, P2Dim1Box, P2Dim2Box, P2Dim3Box, isPart1: false);

        private void Profile1PresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitialized && !_updatingProfile)
                ApplyProfilePreset(Profile1Combo, Profile1PresetCombo, P1Dim1Box, P1Dim2Box, P1Dim3Box, isPart1: true);
        }

        private void Profile2PresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitialized && !_updatingProfile)
                ApplyProfilePreset(Profile2Combo, Profile2PresetCombo, P2Dim1Box, P2Dim2Box, P2Dim3Box, isPart1: false);
        }

        private void Profile1Dim_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isInitialized && !_updatingProfile)
                ApplyProfileDimensions(Profile1Combo, P1Dim1Box, P1Dim2Box, P1Dim3Box, isPart1: true);
        }

        private void Profile2Dim_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isInitialized && !_updatingProfile)
                ApplyProfileDimensions(Profile2Combo, P2Dim1Box, P2Dim2Box, P2Dim3Box, isPart1: false);
        }

        private void HandleProfileSelection(
            ComboBox profCombo, StackPanel paramsPanel, ComboBox presetCombo,
            TextBlock d1Lbl, StackPanel d2Panel, TextBlock d2Lbl, StackPanel d3Panel, TextBlock d3Lbl,
            TextBox d1Box, TextBox d2Box, TextBox d3Box, bool isPart1)
        {
            if (!_isInitialized) return;
            int idx = profCombo.SelectedIndex;
            paramsPanel.Visibility = idx == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (idx == 0)
            {
                if (isPart1) _perim1Mm = 0; else _perim2Mm = 0;
                SyncAutoSeamLength();
                return;
            }

            _updatingProfile = true;
            try
            {
                presetCombo.Items.Clear();
                switch (idx)
                {
                    case 1:
                        d1Lbl.Text = Loc.T("cs.x0312");
                        d2Panel.Visibility = Visibility.Collapsed;
                        d3Panel.Visibility = Visibility.Visible;
                        d3Lbl.Text = Loc.T("cs.x0969");
                        foreach (var p in new[] { "Ø32 × 2.5", "Ø48 × 3.0", "Ø60 × 3.5", "Ø76 × 4.0", "Ø108 × 4.5" }) presetCombo.Items.Add(p);
                        presetCombo.SelectedIndex = 1;
                        break;
                    case 2:
                        d1Lbl.Text = Loc.T("cs.x0124");
                        d2Panel.Visibility = Visibility.Visible; d2Lbl.Text = Loc.T("cs.x0125");
                        d3Panel.Visibility = Visibility.Visible; d3Lbl.Text = Loc.T("cs.x0969");
                        foreach (var p in new[] { "40 × 40 × 2.0", "60 × 40 × 3.0", "80 × 80 × 4.0", "100 × 60 × 4.0", "120 × 80 × 5.0" }) presetCombo.Items.Add(p);
                        presetCombo.SelectedIndex = 1;
                        break;
                    case 3:
                        d1Lbl.Text = Loc.T("ui.x170");
                        d2Panel.Visibility = Visibility.Visible; d2Lbl.Text = Loc.T("cs.x0125");
                        d3Panel.Visibility = Visibility.Visible; d3Lbl.Text = Loc.T("cs.x0800");
                        foreach (var p in new[] { Loc.T("cs.x0453"), Loc.T("cs.x0454"), Loc.T("cs.x0455"), Loc.T("cs.x0456"), Loc.T("cs.x0457"), Loc.T("cs.x0458") }) presetCombo.Items.Add(p);
                        presetCombo.SelectedIndex = 2;
                        break;
                    case 4:
                        d1Lbl.Text = Loc.T("ui.x170");
                        d2Panel.Visibility = Visibility.Visible; d2Lbl.Text = Loc.T("cs.x0125");
                        d3Panel.Visibility = Visibility.Visible; d3Lbl.Text = Loc.T("cs.x0800");
                        foreach (var p in new[] { Loc.T("cs.x1115"), Loc.T("cs.x1111"), Loc.T("cs.x1112"), Loc.T("cs.x1113"), Loc.T("cs.x1114") }) presetCombo.Items.Add(p);
                        presetCombo.SelectedIndex = 2;
                        break;
                    case 5:
                        d1Lbl.Text = Loc.T("cs.x0124");
                        d2Panel.Visibility = Visibility.Visible; d2Lbl.Text = Loc.T("cs.x0125");
                        d3Panel.Visibility = Visibility.Visible; d3Lbl.Text = Loc.T("cs.x0799");
                        foreach (var p in new[] { "32 × 32 × 3", "40 × 40 × 4", "50 × 50 × 5", "63 × 63 × 6", "75 × 50 × 6" }) presetCombo.Items.Add(p);
                        presetCombo.SelectedIndex = 2;
                        break;
                    case 6:
                        d1Lbl.Text = Loc.T("cs.x0312");
                        d2Panel.Visibility = Visibility.Collapsed;
                        d3Panel.Visibility = Visibility.Collapsed;
                        foreach (var p in new[] { "Ø12", "Ø16", "Ø20", "Ø25", "Ø32" }) presetCombo.Items.Add(p);
                        presetCombo.SelectedIndex = 2;
                        break;
                }
            }
            finally
            {
                _updatingProfile = false;
            }
            ApplyProfilePreset(profCombo, presetCombo, d1Box, d2Box, d3Box, isPart1);
        }

        private void ApplyProfilePreset(ComboBox profCombo, ComboBox presetCombo, TextBox d1Box, TextBox d2Box, TextBox d3Box, bool isPart1)
        {
            if (presetCombo.SelectedItem == null) return;
            string s = presetCombo.SelectedItem.ToString();
            var matches = System.Text.RegularExpressions.Regex.Matches(s.Replace(',', '.'), @"\d+(\.\d+)?");
            int startIdx = s.Contains("(") && matches.Count >= 4 ? 1 : 0;

            _updatingProfile = true;
            try
            {
                if (matches.Count > startIdx) d1Box.Text = matches[startIdx].Value;
                if (profCombo.SelectedIndex == 1 && matches.Count > startIdx + 1)
                    d3Box.Text = matches[startIdx + 1].Value;
                else
                {
                    if (matches.Count > startIdx + 1) d2Box.Text = matches[startIdx + 1].Value;
                    if (matches.Count > startIdx + 2) d3Box.Text = matches[startIdx + 2].Value;
                }
            }
            finally
            {
                _updatingProfile = false;
            }
            ApplyProfileDimensions(profCombo, d1Box, d2Box, d3Box, isPart1);
        }

        private void ApplyProfileDimensions(ComboBox profCombo, TextBox d1Box, TextBox d2Box, TextBox d3Box, bool isPart1)
        {
            int idx = profCombo.SelectedIndex;
            if (idx <= 0) return;

            double.TryParse(d1Box.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double d1);
            double.TryParse(d2Box.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double d2);
            double.TryParse(d3Box.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double d3);

            double perimMm = 0;
            double wallMm = d3 > 0 ? d3 : 3.0;

            switch (idx)
            {
                case 1: perimMm = Math.PI * d1; break;
                case 2: perimMm = 2.0 * (d1 + d2); break;
                case 3: perimMm = Math.Max(0, 2.0 * d1 + 4.0 * d2 - 5.0 * wallMm); break;
                case 4: perimMm = Math.Max(0, 2.0 * d1 + 4.0 * d2 - 6.0 * wallMm); break;
                case 5: perimMm = 2.0 * (d1 + d2); break;
                case 6: perimMm = Math.PI * d1; wallMm = Math.Max(2.0, d1 * 0.5); break;
            }

            if (isPart1) _perim1Mm = perimMm; else _perim2Mm = perimMm;

            _isInitialized = false;
            if (isPart1)
                Plate1Box.Text = wallMm.ToString("0.#", CultureInfo.InvariantCulture);
            else
                Plate2Box.Text = wallMm.ToString("0.#", CultureInfo.InvariantCulture);
            _isInitialized = true;

            SyncAutoSeamLength();
        }

        private void SyncAutoSeamLength()
        {
            double targetPerim = (_perim1Mm > 0 && _perim2Mm > 0)
                ? Math.Min(_perim1Mm, _perim2Mm)
                : Math.Max(_perim1Mm, _perim2Mm);

            if (targetPerim > 0)
            {
                _isInitialized = false;
                _syncingLength = true;
                LengthBox.Text = (targetPerim / 1000.0).ToString("0.###", CultureInfo.InvariantCulture);
                PartLengthMmBox.Text = Math.Round(targetPerim, 1).ToString("0.#", CultureInfo.InvariantCulture);
                _syncingLength = false;
                _isInitialized = true;
            }
            UpdateAll();
        }

        private WeldingConfig ReadConfig()
        {
            var cfg = new WeldingConfig();

            cfg.JointType = JointTypeCombo.SelectedIndex switch
            {
                1 => WeldJointType.CornerJoint,
                2 => WeldJointType.LapJoint,
                3 => WeldJointType.ButtJoint,
                4 => WeldJointType.CruciformJoint,
                5 => WeldJointType.PlugJoint,
                6 => WeldJointType.EdgeJoint,
                _ => WeldJointType.TeeJoint
            };

            cfg.Method = MethodCombo.SelectedIndex switch
            {
                1 => WeldingMethod.Mma,
                2 => WeldingMethod.Tig,
                _ => WeldingMethod.MigMag
            };

            if (double.TryParse(Plate1Box.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var s1) && s1 > 0.3)
                cfg.Plate1Thickness = s1;
            if (double.TryParse(Plate2Box.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var s2) && s2 > 0.3)
                cfg.Plate2Thickness = s2;

            cfg.UseCustomLeg = CustomLegRadio.IsChecked == true;
            if (double.TryParse(CustomLegBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var k) && k > 0.5)
                cfg.WeldLegCustom = k;

            if (double.TryParse(LengthBox.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var l) && l > 0)
                cfg.SeamLengthM = l;
            if (int.TryParse(CountBox.Text, out var cnt) && cnt > 0)
                cfg.SeamsCount = cnt;
            cfg.UseStitchMode = StitchModeCheck.IsChecked == true;
            cfg.IsOutdoorEnvironment = OutdoorCheck.IsChecked == true;
            if (double.TryParse(StitchLBox.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var sl) && sl > 0)
                cfg.StitchLMm = sl;
            if (double.TryParse(StitchEBox.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var se) && se >= cfg.StitchLMm)
                cfg.StitchEMm = se;
            if (double.TryParse(GasFlowBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var gf) && gf >= 0)
                cfg.GasFlowRateLMin = gf;

            return cfg;
        }

        private void PresetThickness_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string val)
            {
                Plate1Box.Text = val;
                Plate2Box.Text = val;
                if (!_isInitialized) return;
                UpdateAll();
            }
        }

        private void UpdateAll()
        {
            if (!_isInitialized) return;

            var cfg = ReadConfig();
            var res = cfg.Calculate();

            // When auto-leg is checked, reflect the adaptive recommended leg in custom leg box
            if (AutoLegRadio != null && AutoLegRadio.IsChecked == true && CustomLegBox != null)
            {
                CustomLegBox.Text = res.RecommendedLeg.ToString("0.#", CultureInfo.InvariantCulture);
            }

            // Enable/disable custom leg box
            if (CustomLegBox != null) CustomLegBox.IsEnabled = cfg.UseCustomLeg;

            // Warning and safety status banner
            if (WeldWarningBorder != null && WeldWarningText != null)
            {
                if (res.IsBurnThroughRisk)
                {
                    WeldWarningBorder.Visibility = Visibility.Visible;
                    WeldWarningBorder.Background = ThemeManager.AdaptiveBrush("#FEF2F2", "#450A0A");
                    WeldWarningBorder.BorderBrush = ThemeManager.AdaptiveBrush("#EF4444", "#DC2626");
                    WeldWarningText.Foreground = ThemeManager.AdaptiveBrush("#B91C1C", "#FCA5A5");
                    WeldWarningText.Text = res.WarningMessage;
                }
                else if (!string.IsNullOrWhiteSpace(res.WarningMessage))
                {
                    WeldWarningBorder.Visibility = Visibility.Visible;
                    WeldWarningBorder.Background = ThemeManager.AdaptiveBrush("#F0FDF4", "#052E16");
                    WeldWarningBorder.BorderBrush = ThemeManager.AdaptiveBrush("#86EFAC", "#166534");
                    WeldWarningText.Foreground = ThemeManager.AdaptiveBrush("#166534", "#86EFAC");
                    WeldWarningText.Text = res.WarningMessage;
                }
                else
                {
                    WeldWarningBorder.Visibility = Visibility.Collapsed;
                }
            }

            // Stitch / outdoor tip banner
            if (StitchTipBorder != null && StitchTipText != null)
            {
                StitchTipText.Text = res.StitchTip;
                bool warn = (cfg.UseStitchMode && cfg.IsOutdoorEnvironment) || (cfg.UseStitchMode && res.StitchGapMm > res.MaxAllowedGapMm);
                StitchTipBorder.Background = warn ? ThemeManager.AdaptiveBrush("#FEF3C7", "#451A03") : ThemeManager.AdaptiveBrush("#EFF6FF", "#172554");
                StitchTipBorder.BorderBrush = warn ? ThemeManager.AdaptiveBrush("#F59E0B", "#B45309") : ThemeManager.AdaptiveBrush("#93C5FD", "#1E40AF");
                StitchTipText.Foreground = warn ? ThemeManager.AdaptiveBrush("#92400E", "#FCD34D") : ThemeManager.AdaptiveBrush("#1E3A8A", "#93C5FD");
            }

            // KPI badges
            KpiLegText.Text = Loc.T("cs.x0221", $"{res.ActiveLeg:0.#}");
            KpiThroatText.Text = Loc.T("cs.x0403", $"{res.ThroatThickness:0.##}");
            KpiWireText.Text = Loc.T("cs.x0246", $"{res.ConsumableMassKg:0.000}");
            KpiMetalText.Text = Loc.T("cs.x0687", $"{res.DepositedMetalMassKg:0.000}");

            // Details
            RangeLegText.Text = Loc.T("cs.x1231", $"{res.MinLeg:0.#}", $"{res.MaxLeg:0.#}");
            RecLegText.Text = Loc.T("cs.x1338", $"{res.RecommendedLeg:0.#}");
            AreaText.Text = Loc.T("cs.x1312", $"{res.CrossSectionAreaMm2:0.##}");
            LengthText.Text = cfg.UseStitchMode
                ? Loc.T("cs.x1330", res.StitchNotation, $"{res.TotalLengthM:0.##}", res.TacksCount, $"{res.NominalLengthM:0.##}")
                : Loc.T("cs.x1239", $"{res.TotalLengthM:0.##}", cfg.SeamsCount, $"{cfg.SeamLengthM:0.##}");

            TimeText.Text = Loc.T("cs.x1380", $"{res.WeldingTimeMinutes:0.#}");
            if (cfg.Method == WeldingMethod.Mma)
            {
                GasText.Text = Loc.T("cs.x1255");
            }
            else
            {
                GasText.Text = Loc.T("cs.x1195", $"{cfg.GasFlowRateLMin:0}", $"{res.GasVolumeLiters:0}", $"{res.GasCylindersNeeded:0.00}");
            }

            // Report text
            WeldTextBox.Text = res.GenerateReportText(cfg);

            // Draw 2D Diagram
            DrawJointDiagram(cfg, res);
        }

        private void DrawJointDiagram(WeldingConfig cfg, WeldingResult res)
        {
            WeldingCanvas.Children.Clear();

            double containerW = CanvasContainer.ActualWidth;
            double containerH = CanvasContainer.ActualHeight;
            if (containerW < 50 || containerH < 50) return;

            double s1 = cfg.Plate1Thickness;
            double s2 = cfg.Plate2Thickness;
            double k = res.ActiveLeg;

            var steelBrush = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)); // Sheet steel fill
            var steelStroke = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)); // Border

            var weldBrush = new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B)); // Amber / weld bead
            var weldStroke = new SolidColorBrush(Color.FromRgb(0xB4, 0x53, 0x09));

            switch (cfg.JointType)
            {
                case WeldJointType.TeeJoint:
                    DrawTeeJoint(containerW, containerH, s1, s2, k, cfg, res, steelBrush, steelStroke, weldBrush, weldStroke);
                    break;
                case WeldJointType.CornerJoint:
                    DrawCornerJoint(containerW, containerH, s1, s2, k, cfg, res, steelBrush, steelStroke, weldBrush, weldStroke);
                    break;
                case WeldJointType.LapJoint:
                    DrawLapJoint(containerW, containerH, s1, s2, k, cfg, res, steelBrush, steelStroke, weldBrush, weldStroke);
                    break;
                case WeldJointType.ButtJoint:
                    DrawButtJoint(containerW, containerH, s1, s2, k, cfg, res, steelBrush, steelStroke, weldBrush, weldStroke);
                    break;
                case WeldJointType.CruciformJoint:
                    DrawCruciformJoint(containerW, containerH, s1, s2, k, cfg, res, steelBrush, steelStroke, weldBrush, weldStroke);
                    break;
                case WeldJointType.PlugJoint:
                    DrawPlugJoint(containerW, containerH, s1, s2, k, cfg, res, steelBrush, steelStroke, weldBrush, weldStroke);
                    break;
                case WeldJointType.EdgeJoint:
                    DrawEdgeJoint(containerW, containerH, s1, s2, k, cfg, res, steelBrush, steelStroke, weldBrush, weldStroke);
                    break;
            }
        }

        private void DrawTeeJoint(double cw, double ch, double s1, double s2, double k,
                                  WeldingConfig cfg, WeldingResult res,
                                  Brush sBrush, Brush sStroke, Brush wBrush, Brush wStroke)
        {
            // Physical dimensions in millimeters
            double flangeExt = Math.Max(25.0, 3.5 * k); // extension of plate 2 on both sides past weld
            double plate2W = s1 + 2.0 * k + 2.0 * flangeExt; // total width of horizontal plate
            double plate1H = Math.Max(35.0, Math.Max(4.5 * k, 3.5 * s1)); // height of vertical plate

            // Total scene bounds in mm (including dimension margins)
            double marginMm = 20.0;
            double sceneW = plate2W + marginMm * 2.0;
            double sceneH = plate1H + s2 + marginMm * 2.0;

            // Auto-scale to fit canvas container with current zoom
            double baseScale = Math.Min((cw - 40) / sceneW, (ch - 40) / sceneH);
            if (baseScale <= 0) baseScale = 3.0;
            double scale = baseScale * _zoom;

            // Base position (joint root center at Plate 2 top surface)
            double cx = cw / 2.0 + _panOffset.X;
            double cy = ch / 2.0 + (plate1H * scale / 2.0) - (s2 * scale / 2.0) + _panOffset.Y;

            // 1. Horizontal plate (Plate 2)
            double p2W_px = plate2W * scale;
            double p2H_px = Math.Max(4.0, s2 * scale);
            double p2X = cx - p2W_px / 2.0;
            double p2Y = cy;

            var p2 = new Rectangle
            {
                Width = p2W_px,
                Height = p2H_px,
                Fill = sBrush,
                Stroke = sStroke,
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(p2, p2X);
            Canvas.SetTop(p2, p2Y);
            WeldingCanvas.Children.Add(p2);

            // 2. Vertical plate (Plate 1)
            double p1W_px = Math.Max(4.0, s1 * scale);
            double p1H_px = plate1H * scale;
            double p1X = cx - p1W_px / 2.0;
            double p1Y = cy - p1H_px;

            var p1 = new Rectangle
            {
                Width = p1W_px,
                Height = p1H_px,
                Fill = sBrush,
                Stroke = sStroke,
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(p1, p1X);
            Canvas.SetTop(p1, p1Y);
            WeldingCanvas.Children.Add(p1);

            // 3. Welds: right and left fillet welds with realistic slight convexity
            double kPx = k * scale;
            double rightCornerX = cx + p1W_px / 2.0;
            double leftCornerX = cx - p1W_px / 2.0;

            DrawWeldBead(rightCornerX, cy, kPx, -kPx, wBrush, wStroke);
            DrawWeldBead(leftCornerX, cy, -kPx, -kPx, wBrush, wStroke);

            // 4. Dimension callouts
            // Right weld leg k (horizontal)
            DrawArrowDim(rightCornerX, cy + p2H_px + 14, rightCornerX + kPx, cy + p2H_px + 14, Loc.T("cs.x0221", $"{res.ActiveLeg:0.#}"));

            // Right weld leg k (vertical)
            DrawArrowDim(rightCornerX + kPx + 16, cy, rightCornerX + kPx + 16, cy - kPx, Loc.T("cs.x0221", $"{res.ActiveLeg:0.#}"), true);

            // Throat thickness a = 0.7*k callout (from corner to hypotenuse)
            double aPx = res.ThroatThickness * scale;
            double aAngle = Math.PI / 4.0; // 45 degrees
            double aEndX = rightCornerX + Math.Cos(aAngle) * aPx;
            double aEndY = cy - Math.Sin(aAngle) * aPx;
            var aLine = new Line
            {
                X1 = rightCornerX,
                Y1 = cy,
                X2 = aEndX,
                Y2 = aEndY,
                Stroke = Brushes.Red,
                StrokeThickness = 1.2,
                StrokeDashArray = new DoubleCollection { 2, 2 }
            };
            WeldingCanvas.Children.Add(aLine);

            var aLbl = new TextBlock
            {
                Text = $"a = {res.ThroatThickness:0.##}",
                FontSize = 9,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.Red
            };
            Canvas.SetLeft(aLbl, aEndX + 2);
            Canvas.SetTop(aLbl, aEndY - 12);
            WeldingCanvas.Children.Add(aLbl);

            // Plate 1 thickness S1 (at top)
            DrawArrowDim(p1X, p1Y - 14, p1X + p1W_px, p1Y - 14, Loc.T("cs.x0191", $"{cfg.Plate1Thickness:0.#}"));

            // Plate 2 thickness S2 (at far right)
            double s2DimX = p2X + p2W_px + 12;
            DrawArrowDim(s2DimX, p2Y, s2DimX, p2Y + p2H_px, Loc.T("cs.x0192", $"{cfg.Plate2Thickness:0.#}"), true);
        }

        private void DrawCornerJoint(double cw, double ch, double s1, double s2, double k,
                                     WeldingConfig cfg, WeldingResult res,
                                     Brush sBrush, Brush sStroke, Brush wBrush, Brush wStroke)
        {
            double arm1Len = Math.Max(35.0, Math.Max(4.5 * k, 3.5 * s1));
            double arm2Len = Math.Max(35.0, Math.Max(4.5 * k, 3.5 * s2));

            double sceneW = arm2Len + s1 + 40.0;
            double sceneH = arm1Len + s2 + 40.0;
            double baseScale = Math.Min((cw - 40) / sceneW, (ch - 40) / sceneH);
            if (baseScale <= 0) baseScale = 3.0;
            double scale = baseScale * _zoom;

            double cx = cw / 2.0 - (sceneW * scale / 4.0) + _panOffset.X;
            double cy = ch / 2.0 + (sceneH * scale / 4.0) + _panOffset.Y;

            double s1Px = Math.Max(4.0, s1 * scale);
            double s2Px = Math.Max(4.0, s2 * scale);
            double kPx = k * scale;
            double a1Px = arm1Len * scale;
            double a2Px = arm2Len * scale;

            // Vertical plate (Plate 1)
            double p1X = cx;
            double p1Y = cy - a1Px;
            var p1 = new Rectangle { Width = s1Px, Height = a1Px + s2Px, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(p1, p1X);
            Canvas.SetTop(p1, p1Y);
            WeldingCanvas.Children.Add(p1);

            // Horizontal plate (Plate 2)
            double p2X = cx + s1Px;
            double p2Y = cy;
            var p2 = new Rectangle { Width = a2Px, Height = s2Px, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(p2, p2X);
            Canvas.SetTop(p2, p2Y);
            WeldingCanvas.Children.Add(p2);

            // Inside corner weld
            double cornerX = cx + s1Px;
            double cornerY = cy;
            DrawWeldBead(cornerX, cornerY, kPx, -kPx, wBrush, wStroke);

            // Callouts
            DrawArrowDim(cornerX, cornerY + s2Px + 12, cornerX + kPx, cornerY + s2Px + 12, Loc.T("cs.x0221", $"{res.ActiveLeg:0.#}"));
            DrawArrowDim(cornerX + a2Px + 12, cornerY, cornerX + a2Px + 12, cornerY - kPx, Loc.T("cs.x0221", $"{res.ActiveLeg:0.#}"), true);
            DrawArrowDim(p1X, p1Y - 14, p1X + s1Px, p1Y - 14, Loc.T("cs.x0191", $"{cfg.Plate1Thickness:0.#}"));
            DrawArrowDim(p2X + a2Px + 12, p2Y, p2X + a2Px + 12, p2Y + s2Px, Loc.T("cs.x0192", $"{cfg.Plate2Thickness:0.#}"), true);
        }

        private void DrawLapJoint(double cw, double ch, double s1, double s2, double k,
                                  WeldingConfig cfg, WeldingResult res,
                                  Brush sBrush, Brush sStroke, Brush wBrush, Brush wStroke)
        {
            double overlap = Math.Max(25.0, 3.5 * k);
            double plateLen = Math.Max(50.0, 4.0 * k);

            double sceneW = (plateLen * 2.0 - overlap) + 40.0;
            double sceneH = s1 + s2 + 40.0;
            double baseScale = Math.Min((cw - 40) / sceneW, (ch - 40) / sceneH);
            if (baseScale <= 0) baseScale = 3.0;
            double scale = baseScale * _zoom;

            double cx = cw / 2.0 + _panOffset.X;
            double cy = ch / 2.0 + _panOffset.Y;

            double s1Px = Math.Max(4.0, s1 * scale);
            double s2Px = Math.Max(4.0, s2 * scale);
            double kPx = k * scale;
            double pLenPx = plateLen * scale;
            double ovPx = overlap * scale;

            // Bottom Plate 2
            double p2X = cx - (pLenPx * 2.0 - ovPx) / 2.0;
            double p2Y = cy;
            var p2 = new Rectangle { Width = pLenPx, Height = s2Px, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(p2, p2X);
            Canvas.SetTop(p2, p2Y);
            WeldingCanvas.Children.Add(p2);

            // Top Plate 1
            double p1X = p2X + pLenPx - ovPx;
            double p1Y = cy - s1Px;
            var p1 = new Rectangle { Width = pLenPx, Height = s1Px, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(p1, p1X);
            Canvas.SetTop(p1, p1Y);
            WeldingCanvas.Children.Add(p1);

            // Weld bead at the end of Plate 1 on Plate 2
            DrawWeldBead(p1X, cy, -kPx, -kPx, wBrush, wStroke);

            // Callouts
            DrawArrowDim(p1X - kPx, cy + s2Px + 12, p1X, cy + s2Px + 12, Loc.T("cs.x0221", $"{res.ActiveLeg:0.#}"));
            DrawArrowDim(p1X + pLenPx + 12, p1Y, p1X + pLenPx + 12, p1Y + s1Px, Loc.T("cs.x0191", $"{cfg.Plate1Thickness:0.#}"), true);
            DrawArrowDim(p2X - 12, p2Y, p2X - 12, p2Y + s2Px, Loc.T("cs.x0192", $"{cfg.Plate2Thickness:0.#}"), true);
        }

        private void DrawButtJoint(double cw, double ch, double s1, double s2, double k,
                                   WeldingConfig cfg, WeldingResult res,
                                   Brush sBrush, Brush sStroke, Brush wBrush, Brush wStroke)
        {
            double pLen = Math.Max(40.0, 4.0 * Math.Max(s1, s2));
            double gap = Math.Max(1.0, Math.Min(3.0, Math.Min(s1, s2) * 0.4));
            double sceneW = pLen * 2.0 + gap + 30.0;
            double sceneH = Math.Max(s1, s2) + k * 2.0 + 30.0;
            double baseScale = Math.Min((cw - 40) / sceneW, (ch - 40) / sceneH);
            if (baseScale <= 0) baseScale = 3.0;
            double scale = baseScale * _zoom;

            double cx = cw / 2.0 + _panOffset.X;
            double cy = ch / 2.0 + _panOffset.Y;
            double pLenPx = pLen * scale;
            double gapPx = Math.Max(4.0, gap * scale);
            double s1Px = Math.Max(6.0, s1 * scale);
            double s2Px = Math.Max(6.0, s2 * scale);

            var p1 = new Rectangle { Width = pLenPx, Height = s1Px, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(p1, cx - gapPx / 2.0 - pLenPx);
            Canvas.SetTop(p1, cy - s1Px / 2.0);
            WeldingCanvas.Children.Add(p1);

            var p2 = new Rectangle { Width = pLenPx, Height = s2Px, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(p2, cx + gapPx / 2.0);
            Canvas.SetTop(p2, cy - s2Px / 2.0);
            WeldingCanvas.Children.Add(p2);

            double weldW = gapPx + Math.Max(6.0, k * scale * 0.8);
            double weldH = Math.Max(s1Px, s2Px) + Math.Max(4.0, k * scale * 0.4);
            var weld = new Rectangle { Width = weldW, Height = weldH, RadiusX = weldW * 0.3, RadiusY = 4, Fill = wBrush, Stroke = wStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(weld, cx - weldW / 2.0);
            Canvas.SetTop(weld, cy - weldH / 2.0);
            WeldingCanvas.Children.Add(weld);

            DrawArrowDim(cx - gapPx / 2.0 - pLenPx - 10, cy - s1Px / 2.0, cx - gapPx / 2.0 - pLenPx - 10, cy + s1Px / 2.0, Loc.T("cs.x0191", $"{s1:0.#}"), true);
            DrawArrowDim(cx + gapPx / 2.0 + pLenPx + 10, cy - s2Px / 2.0, cx + gapPx / 2.0 + pLenPx + 10, cy + s2Px / 2.0, Loc.T("cs.x0192", $"{s2:0.#}"), true);
        }

        private void DrawCruciformJoint(double cw, double ch, double s1, double s2, double k,
                                        WeldingConfig cfg, WeldingResult res,
                                        Brush sBrush, Brush sStroke, Brush wBrush, Brush wStroke)
        {
            double flangeExt = Math.Max(25.0, 3.5 * k);
            double plate2W = s1 + 2.0 * k + 2.0 * flangeExt;
            double plate1H = Math.Max(30.0, 3.5 * k);
            double sceneW = plate2W + 40.0;
            double sceneH = plate1H * 2.0 + s2 + 40.0;
            double baseScale = Math.Min((cw - 40) / sceneW, (ch - 40) / sceneH);
            if (baseScale <= 0) baseScale = 3.0;
            double scale = baseScale * _zoom;

            double cx = cw / 2.0 + _panOffset.X;
            double cy = ch / 2.0 + _panOffset.Y;
            double p2W = plate2W * scale;
            double p2H = Math.Max(5.0, s2 * scale);
            double p1W = Math.Max(5.0, s1 * scale);
            double p1H = plate1H * scale;
            double kPx = Math.Max(4.0, k * scale);

            var horiz = new Rectangle { Width = p2W, Height = p2H, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(horiz, cx - p2W / 2.0);
            Canvas.SetTop(horiz, cy - p2H / 2.0);
            WeldingCanvas.Children.Add(horiz);

            var topV = new Rectangle { Width = p1W, Height = p1H, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(topV, cx - p1W / 2.0);
            Canvas.SetTop(topV, cy - p2H / 2.0 - p1H);
            WeldingCanvas.Children.Add(topV);

            var botV = new Rectangle { Width = p1W, Height = p1H, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(botV, cx - p1W / 2.0);
            Canvas.SetTop(botV, cy + p2H / 2.0);
            WeldingCanvas.Children.Add(botV);

            DrawWeldBead(cx - p1W / 2.0, cy - p2H / 2.0, -kPx, -kPx, wBrush, wStroke);
            DrawWeldBead(cx + p1W / 2.0, cy - p2H / 2.0, kPx, -kPx, wBrush, wStroke);
            DrawWeldBead(cx - p1W / 2.0, cy + p2H / 2.0, -kPx, kPx, wBrush, wStroke);
            DrawWeldBead(cx + p1W / 2.0, cy + p2H / 2.0, kPx, kPx, wBrush, wStroke);

            DrawArrowDim(cx + p1W / 2.0, cy - p2H / 2.0 + 10, cx + p1W / 2.0 + kPx, cy - p2H / 2.0 + 10, Loc.T("cs.x0221", $"{k:0.#}"));
        }

        private void DrawPlugJoint(double cw, double ch, double s1, double s2, double k,
                                   WeldingConfig cfg, WeldingResult res,
                                   Brush sBrush, Brush sStroke, Brush wBrush, Brush wStroke)
        {
            double pLen = Math.Max(60.0, 5.0 * Math.Max(s1, s2));
            double slotW = Math.Max(6.0, 2.5 * s1);
            double sceneW = pLen + 40.0;
            double sceneH = s1 + s2 + 40.0;
            double baseScale = Math.Min((cw - 40) / sceneW, (ch - 40) / sceneH);
            if (baseScale <= 0) baseScale = 3.0;
            double scale = baseScale * _zoom;

            double cx = cw / 2.0 + _panOffset.X;
            double cy = ch / 2.0 + _panOffset.Y;
            double pW = pLen * scale;
            double s1Px = Math.Max(6.0, s1 * scale);
            double s2Px = Math.Max(6.0, s2 * scale);
            double slotPx = slotW * scale;
            double sidePx = (pW - slotPx) / 2.0;

            var bot = new Rectangle { Width = pW, Height = s2Px, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(bot, cx - pW / 2.0);
            Canvas.SetTop(bot, cy);
            WeldingCanvas.Children.Add(bot);

            var topL = new Rectangle { Width = sidePx, Height = s1Px, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(topL, cx - pW / 2.0);
            Canvas.SetTop(topL, cy - s1Px);
            WeldingCanvas.Children.Add(topL);

            var topR = new Rectangle { Width = sidePx, Height = s1Px, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(topR, cx + slotPx / 2.0);
            Canvas.SetTop(topR, cy - s1Px);
            WeldingCanvas.Children.Add(topR);

            var plug = new Rectangle { Width = slotPx, Height = s1Px * 0.9, Fill = wBrush, Stroke = wStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(plug, cx - slotPx / 2.0);
            Canvas.SetTop(plug, cy - s1Px * 0.9);
            WeldingCanvas.Children.Add(plug);

            DrawArrowDim(cx - pW / 2.0 - 10, cy - s1Px, cx - pW / 2.0 - 10, cy, Loc.T("cs.x0191", $"{s1:0.#}"), true);
            DrawArrowDim(cx - pW / 2.0 - 10, cy, cx - pW / 2.0 - 10, cy + s2Px, Loc.T("cs.x0192", $"{s2:0.#}"), true);
        }

        private void DrawEdgeJoint(double cw, double ch, double s1, double s2, double k,
                                   WeldingConfig cfg, WeldingResult res,
                                   Brush sBrush, Brush sStroke, Brush wBrush, Brush wStroke)
        {
            double pLen = Math.Max(45.0, 4.0 * Math.Max(s1, s2));
            double sceneW = pLen + 40.0;
            double sceneH = s1 + s2 + k + 40.0;
            double baseScale = Math.Min((cw - 40) / sceneW, (ch - 40) / sceneH);
            if (baseScale <= 0) baseScale = 3.0;
            double scale = baseScale * _zoom;

            double cx = cw / 2.0 + _panOffset.X;
            double cy = ch / 2.0 + _panOffset.Y;
            double pW = pLen * scale;
            double s1Px = Math.Max(6.0, s1 * scale);
            double s2Px = Math.Max(6.0, s2 * scale);

            var p1 = new Rectangle { Width = pW, Height = s1Px, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(p1, cx - pW / 2.0);
            Canvas.SetTop(p1, cy - s1Px);
            WeldingCanvas.Children.Add(p1);

            var p2 = new Rectangle { Width = pW, Height = s2Px, Fill = sBrush, Stroke = sStroke, StrokeThickness = 1.5 };
            Canvas.SetLeft(p2, cx - pW / 2.0);
            Canvas.SetTop(p2, cy);
            WeldingCanvas.Children.Add(p2);

            double beadW = Math.Max(6.0, k * scale * 0.8);
            var edgeWeld = new Rectangle
            {
                Width = beadW,
                Height = s1Px + s2Px,
                RadiusX = beadW * 0.4,
                RadiusY = 4,
                Fill = wBrush,
                Stroke = wStroke,
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(edgeWeld, cx + pW / 2.0 - beadW * 0.3);
            Canvas.SetTop(edgeWeld, cy - s1Px);
            WeldingCanvas.Children.Add(edgeWeld);

            DrawArrowDim(cx - pW / 2.0 - 10, cy - s1Px, cx - pW / 2.0 - 10, cy, Loc.T("cs.x0191", $"{s1:0.#}"), true);
            DrawArrowDim(cx - pW / 2.0 - 10, cy, cx - pW / 2.0 - 10, cy + s2Px, Loc.T("cs.x0192", $"{s2:0.#}"), true);
        }

        private void DrawWeldBead(double x, double y, double dx, double dy, Brush fill, Brush stroke)
        {
            // Fillet weld triangle with subtle, realistic convex reinforcement
            var figure = new PathFigure { StartPoint = new Point(x, y), IsClosed = true };
            figure.Segments.Add(new LineSegment(new Point(x + dx, y), true));

            // Face curve: gentle convex arc towards outside (bulge = 8% of leg)
            double bulge = 0.08 * Math.Abs(dx);
            double midX = x + dx * 0.5 + Math.Sign(dx) * bulge * 0.707;
            double midY = y + dy * 0.5 + Math.Sign(dy) * bulge * 0.707;
            figure.Segments.Add(new QuadraticBezierSegment(new Point(midX, midY), new Point(x, y + dy), true));

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);

            var path = new System.Windows.Shapes.Path
            {
                Data = geometry,
                Fill = fill,
                Stroke = stroke,
                StrokeThickness = 1.5
            };
            WeldingCanvas.Children.Add(path);
        }

        private void DrawArrowDim(double x1, double y1, double x2, double y2, string text, bool isVertical = false)
        {
            var line = new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = new SolidColorBrush(Color.FromRgb(0x02, 0x84, 0xC7)),
                StrokeThickness = 1.2
            };
            WeldingCanvas.Children.Add(line);

            // Ticks
            if (isVertical)
            {
                WeldingCanvas.Children.Add(new Line { X1 = x1 - 3, Y1 = y1, X2 = x1 + 3, Y2 = y1, Stroke = line.Stroke, StrokeThickness = 1 });
                WeldingCanvas.Children.Add(new Line { X1 = x2 - 3, Y1 = y2, X2 = x2 + 3, Y2 = y2, Stroke = line.Stroke, StrokeThickness = 1 });
            }
            else
            {
                WeldingCanvas.Children.Add(new Line { X1 = x1, Y1 = y1 - 3, X2 = x1, Y2 = y1 + 3, Stroke = line.Stroke, StrokeThickness = 1 });
                WeldingCanvas.Children.Add(new Line { X1 = x2, Y1 = y1 - 3, X2 = x2, Y2 = y1 + 3, Stroke = line.Stroke, StrokeThickness = 1 });
            }

            // Label
            var lbl = new TextBlock
            {
                Text = text,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x03, 0x69, 0xA1)),
                Background = new SolidColorBrush(Color.FromArgb(0xEA, 0xFF, 0xFF, 0xFF))
            };
            if (isVertical)
            {
                Canvas.SetLeft(lbl, x1 + 5);
                Canvas.SetTop(lbl, (y1 + y2) / 2.0 - 7);
            }
            else
            {
                Canvas.SetLeft(lbl, (x1 + x2) / 2.0 - 20);
                Canvas.SetTop(lbl, y1 - 15);
            }
            WeldingCanvas.Children.Add(lbl);
        }

        private void CopyWeld_Click(object sender, RoutedEventArgs e)
        {
            var cfg = ReadConfig();
            var res = cfg.Calculate();
            Clipboard.SetText(res.GenerateReportText(cfg));
            WeldStatusText.Text = Loc.T("cs.x1453");
        }

        private void ExportWeldTxt_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var cfg = ReadConfig();
                var res = cfg.Calculate();
                string spec = res.GenerateReportText(cfg);

                var dlg = new SaveFileDialog
                {
                    Filter = Loc.T("filter.txt"),
                    DefaultExt = ".txt",
                    FileName = $"WeldingCalc_k{res.ActiveLeg:0.#}mm.txt"
                };

                if (dlg.ShowDialog(this) == true)
                {
                    File.WriteAllText(dlg.FileName, spec, new UTF8Encoding(true));
                    WeldStatusText.Text = Loc.T("cs.x1447", System.IO.Path.GetFileName(dlg.FileName));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("cs.x0810") + ex.Message, Loc.T("swmacro.status.error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
