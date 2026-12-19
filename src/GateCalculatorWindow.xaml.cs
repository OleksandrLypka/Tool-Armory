using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ToolArmory
{
    public partial class GateCalculatorWindow : Window
    {
        private bool _initialized;
        private GateConfig _cfg = new();
        private GateCalcResult _res = new();
        private readonly DispatcherTimer _animTimer = new();
        private bool _animRunning;
        private double _animDir = 1.0;
        private double _zoomFactor = 1.0;
        private double _panX = 0.0;
        private double _panY = 0.0;
        private bool _isPanning;
        private Point _panStart;

        public GateCalculatorWindow()
        {
            InitializeComponent();
            Title = Loc.T("win.gate.title");

            ReloadGateProfileCombos(initDefaults: true);

            _animTimer.Interval = TimeSpan.FromMilliseconds(20);
            _animTimer.Tick += AnimTimer_Tick;

            _initialized = true;
            UpdateVisibility();
            Recalculate();
        }

        private void ReloadGateProfileCombos(bool initDefaults)
        {
            var profiles = EditableCatalogStore.GetItems(EditableCatalogStore.GateProfiles)
                .Select(c => new GateProfileSpec { Name = c.Name, W = Math.Max(5, c.Value1), H = Math.Max(2, c.Value2), T = Math.Max(0.5, c.Value3) })
                .ToList();
            var posts = EditableCatalogStore.GetItems(EditableCatalogStore.GatePostProfiles)
                .Select(c => new GateProfileSpec { Name = c.Name, W = Math.Max(5, c.Value1), H = Math.Max(2, c.Value2), T = Math.Max(0.5, c.Value3) })
                .ToList();

            BindSpecCombo(FrameProfileCombo, profiles, initDefaults ? 0 : -1);
            BindSpecCombo(WicketProfileCombo, profiles, initDefaults ? 0 : -1);
            BindSpecCombo(BraceProfileCombo, profiles, initDefaults ? Math.Min(4, Math.Max(0, profiles.Count - 1)) : -1);
            BindSpecCombo(PostProfileCombo, posts, initDefaults ? 0 : -1);
        }

        private static void BindSpecCombo(ComboBox combo, System.Collections.Generic.List<GateProfileSpec> list, int defaultIdx)
        {
            string prev = (combo.SelectedItem as GateProfileSpec)?.Name;
            combo.ItemsSource = list;
            combo.DisplayMemberPath = "Name";
            if (list.Count == 0) return;
            var match = !string.IsNullOrEmpty(prev) ? list.FirstOrDefault(x => x.Name == prev) : null;
            combo.SelectedItem = match ?? list[Math.Clamp(defaultIdx >= 0 ? defaultIdx : 0, 0, list.Count - 1)];
        }

        private void EditGateCatalog_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string key) return;
            if (CatalogEditorDialog.Edit(key, this))
            {
                bool prev = _initialized;
                _initialized = false;
                ReloadGateProfileCombos(initDefaults: false);
                _initialized = prev;
                Recalculate();
            }
        }

        private static double ParseD(string text, double def)
        {
            if (string.IsNullOrWhiteSpace(text)) return def;
            string s = text.Trim().Replace(',', '.');
            return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : def;
        }

        private void Param_Changed(object sender, EventArgs e)
        {
            if (!_initialized) return;
            UpdateVisibility();
            Recalculate();
        }

        private void PostProfile_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized) return;
            if (PostProfileCombo?.SelectedItem is GateProfileSpec post && HingePostWallBox != null)
                HingePostWallBox.Text = post.T.ToString("0.##", CultureInfo.InvariantCulture);
            Recalculate();
        }

        private void Canvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_initialized)
            {
                DrawFrontElevation();
                DrawTopPlan();
            }
        }

        private void HingeCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_initialized)
                RecalcHinges();
        }

        private void CopyHingeText_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(HingeResultBox?.Text ?? "");
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e) => SetZoom(_zoomFactor * 1.2);
        private void ZoomOut_Click(object sender, RoutedEventArgs e) => SetZoom(_zoomFactor / 1.2);
        private void ZoomReset_Click(object sender, RoutedEventArgs e)
        {
            _panX = 0;
            _panY = 0;
            SetZoom(1.0);
        }

        private void Canvas_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is Canvas c)
            {
                _isPanning = true;
                _panStart = e.GetPosition(c);
                c.CaptureMouse();
            }
        }

        private void Canvas_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_isPanning || !(sender is Canvas c)) return;
            var pos = e.GetPosition(c);
            _panX += pos.X - _panStart.X;
            _panY += pos.Y - _panStart.Y;
            _panStart = pos;
            DrawFrontElevation();
            DrawTopPlan();
            RecalcHinges();
        }

        private void Canvas_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_isPanning && sender is Canvas c)
            {
                _isPanning = false;
                c.ReleaseMouseCapture();
            }
        }

        private void Canvas_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            SetZoom(e.Delta > 0 ? _zoomFactor * 1.15 : _zoomFactor / 1.15);
            e.Handled = true;
        }

        private void SetZoom(double z)
        {
            _zoomFactor = Math.Clamp(z, 0.35, 4.0);
            if (ZoomResetBtn != null)
                ZoomResetBtn.Content = Loc.T("cs.x1484", $"{(_zoomFactor * 100):0}");
            DrawFrontElevation();
            DrawTopPlan();
            RecalcHinges();
        }

        private void OpenSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_initialized) return;
            DrawTopPlan();
        }

        private void Animate_Click(object sender, RoutedEventArgs e)
        {
            if (_animRunning)
            {
                _animTimer.Stop();
                _animRunning = false;
                AnimateBtn.Content = Loc.T("ui.x014");
            }
            else
            {
                _animRunning = true;
                AnimateBtn.Content = Loc.T("swmacro.run.stop");
                _animTimer.Start();
            }
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            double val = OpenSlider.Value + _animDir * 1.5;
            if (val >= 100)
            {
                val = 100;
                _animDir = -1.0;
            }
            else if (val <= 0)
            {
                val = 0;
                _animDir = 1.0;
            }
            OpenSlider.Value = val;
        }

        private void UpdateVisibility()
        {
            int st = Math.Max(0, StructureCombo.SelectedIndex);
            bool isSliding = st == 2;
            CenterGapRow.Visibility = st == 0 ? Visibility.Visible : Visibility.Collapsed;
            HingeGapRow.Visibility = isSliding ? Visibility.Collapsed : Visibility.Visible;
            SlidingPanel.Visibility = isSliding ? Visibility.Visible : Visibility.Collapsed;
            HingeSection.Visibility = isSliding ? Visibility.Collapsed : Visibility.Visible;
            WicketPanel.Visibility = HasWicketCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            DualHingeRow.Visibility = HingeModeCombo.SelectedIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Recalculate()
        {
            _cfg = new GateConfig
            {
                StructureType = (GateStructureType)Math.Max(0, StructureCombo.SelectedIndex),
                HingeMode = (GateHingeMode)Math.Max(0, HingeModeCombo.SelectedIndex),
                WallHeightMm = Math.Max(400, ParseD(WallHBox.Text, 2000)),
                GateOpeningWMm = Math.Max(600, ParseD(GateWBox.Text, 3600)),
                TopOffsetMm = Math.Max(0, ParseD(TopOffBox.Text, 20)),
                BottomOffsetMm = Math.Max(0, ParseD(BottomOffBox.Text, 50)),
                HingeGapMm = Math.Max(0, ParseD(HingeGapBox.Text, 30)),
                CenterGapMm = Math.Max(0, ParseD(CenterGapBox.Text, 5)),
                DualHingeOffsetMm = Math.Max(20, ParseD(DualHingeBox.Text, 60)),
                SlidingOverlapMm = Math.Max(0, ParseD(SlidingOverlapBox.Text, 150)),
                CounterweightPct = Math.Clamp(ParseD(CounterweightPctBox.Text, 40), 10, 60),
                SlidingLeft = SlidingDirCombo == null || SlidingDirCombo.SelectedIndex == 0,
                HasWicket = HasWicketCheck.IsChecked == true,
                WicketOpeningWMm = Math.Max(500, ParseD(WicketWBox.Text, 1000)),
                WicketTopOffsetMm = Math.Max(0, ParseD(WicketTopOffBox?.Text, 20)),
                WicketBottomOffsetMm = Math.Max(0, ParseD(WicketBottomOffBox?.Text, 50)),
                WicketHingeGapMm = Math.Max(0, ParseD(WicketHingeGapBox?.Text, 30)),
                WicketHingeOnRight = WicketHingeSideCombo == null || WicketHingeSideCombo.SelectedIndex == 0,
                WicketHingeMode = (GateHingeMode)Math.Max(0, WicketHingeModeCombo?.SelectedIndex ?? 1),
                MidWallWMm = Math.Max(200, ParseD(MidWallWBox?.Text, 550)),
                FrameProfile = FrameProfileCombo.SelectedItem as GateProfileSpec ?? GateCalculator.StandardProfiles[0],
                WicketFrameProfile = WicketProfileCombo?.SelectedItem as GateProfileSpec ?? GateCalculator.StandardProfiles[0],
                PostProfile = PostProfileCombo?.SelectedItem as GateProfileSpec ?? GateCalculator.StandardPostProfiles[0],
                BraceProfile = BraceProfileCombo.SelectedItem as GateProfileSpec ?? GateCalculator.StandardProfiles[4],
                GateSectionsCount = Math.Clamp((int)ParseD(GateSectionsBox?.Text, 1), 1, 4),
                UseDiag1 = UseDiag1Check?.IsChecked == true,
                UseDiag2 = UseDiag2Check?.IsChecked == true,
                UseVerticals = UseVertCheck?.IsChecked == true,
                VerticalCount = Math.Clamp((int)ParseD(VertCountBox?.Text, 4), 1, 50),
                UseHorizontals = UseHorizCheck?.IsChecked == true,
                HorizontalCount = Math.Clamp((int)ParseD(HorizCountBox?.Text, 3), 1, 50),
                ApplyToWicket = ApplyToWicketCheck?.IsChecked == true
            };

            _res = GateCalculator.Calculate(_cfg);

            if (SlidingWarningBorder != null)
            {
                bool conflict = _cfg.StructureType == GateStructureType.Sliding && !_cfg.SlidingLeft && _cfg.HasWicket;
                SlidingWarningBorder.Visibility = conflict ? Visibility.Visible : Visibility.Collapsed;
                if (conflict)
                    SlidingWarningText.Text = Loc.T("cs.x1422");
            }

            KpiFrameM.Text = Loc.T("cs.x0899", $"{_res.FrameTotalM:0.##}");
            KpiBraceM.Text = Loc.T("cs.x0751", $"{_res.BraceTotalM:0.##}");
            KpiWeight.Text = Loc.T("cs.x0345", $"{_res.TotalWeightKg:0.#}");
            if (HingeRecText != null)
                HingeRecText.Text = Loc.T("cs.x1495", _res.HingeRecommendation);
            if (InfillPitchText != null)
                InfillPitchText.Text = Loc.T("cs.x1492", _res.InfillPitchInfo);
            if (CollisionBanner != null && CollisionText != null)
            {
                CollisionText.Text = _res.CollisionMessage;
                CollisionBanner.Background = _res.HasCollision
                    ? new SolidColorBrush(Color.FromRgb(254, 226, 226))
                    : new SolidColorBrush(Color.FromRgb(220, 252, 231));
                CollisionBanner.BorderBrush = _res.HasCollision
                    ? new SolidColorBrush(Color.FromRgb(239, 68, 68))
                    : new SolidColorBrush(Color.FromRgb(134, 239, 172));
                CollisionText.Foreground = _res.HasCollision
                    ? new SolidColorBrush(Color.FromRgb(185, 28, 28))
                    : new SolidColorBrush(Color.FromRgb(22, 101, 52));
            }
            CutListGrid.ItemsSource = _res.CutList;
            SummaryBox.Text = _res.SummaryText;

            DrawFrontElevation();
            DrawTopPlan();
            RecalcHinges();
        }

        private void DrawFrontElevation() =>
            GateCanvasRenderer.RenderFront(FrontCanvas, _cfg, _res, _zoomFactor, _panX, _panY);

        private void DrawTopPlan()
        {
            GateCanvasRenderer.RenderTop(TopCanvas, _cfg, _res, OpenSlider.Value, _zoomFactor, _panX, _panY, out string angleText);
            OpenAngleText.Text = angleText;
        }

        private void CopySwDims_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(_res.SummaryText ?? "");
            MessageBox.Show(this, Loc.T("cs.x1069"), Loc.T("proj.parts.col.done"), MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void RecalcHinges()
        {
            if (HingeUpperHBox == null || HingeResultBox == null || HingeCanvas == null) return;

            var hCfg = new GateHingeAssemblyConfig
            {
                UpperHeightMm = Math.Max(20, ParseD(HingeUpperHBox.Text, 100)),
                UpperDiaMm = Math.Max(10, ParseD(HingeUpperDBox.Text, 30)),
                LowerTotalHeightMm = Math.Max(30, ParseD(HingeLowerHBox.Text, 155)),
                LowerPinHeightMm = Math.Max(10, ParseD(HingePinHBox.Text, 57)),
                PinDiaMm = Math.Max(6, ParseD(HingePinDBox.Text, 21)),
                BallDiaMm = Math.Max(3, ParseD(HingeBallDBox.Text, 10)),
                BallProtrusionMm = Math.Max(1, ParseD(HingeBallProtBox.Text, 4.5)),
                AssemblyGapMm = Math.Max(0, ParseD(HingeGapMmBox.Text, 1)),
                TopOffsetFromLeafTopMm = Math.Max(0, ParseD(HingeTopOffBox.Text, 150)),
                BotOffsetFromLeafBotMm = Math.Max(0, ParseD(HingeBotOffBox.Text, 150)),
                PostWallThicknessMm = Math.Max(1, ParseD(HingePostWallBox.Text, 3)),
                HingesPerLeaf = HingesPerLeafCombo?.SelectedIndex == 1 ? 3 : 2
            };
            hCfg.LowerBaseDiaMm = hCfg.UpperDiaMm;

            var hRes = GateHingeCalculator.Calculate(_cfg, _res, hCfg);
            HingeResultBox.Text = hRes.AlignmentText;

            if (!string.IsNullOrWhiteSpace(hRes.WeldWarning))
            {
                HingeWarnBanner.Visibility = Visibility.Visible;
                HingeWarnText.Text = hRes.WeldWarning;
                if (hRes.BottomHitsGround)
                {
                    HingeWarnBanner.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
                    HingeWarnBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(252, 165, 165));
                    HingeWarnText.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
                }
                else
                {
                    HingeWarnBanner.Background = new SolidColorBrush(Color.FromRgb(254, 249, 195));
                    HingeWarnBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(253, 224, 71));
                    HingeWarnText.Foreground = new SolidColorBrush(Color.FromRgb(133, 77, 14));
                }
            }
            else
            {
                HingeWarnBanner.Visibility = Visibility.Collapsed;
            }

            GateCanvasRenderer.RenderHinges(HingeCanvas, _cfg, _res, hCfg, hRes);
        }
    }
}
