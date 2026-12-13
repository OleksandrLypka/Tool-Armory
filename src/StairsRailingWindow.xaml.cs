using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ToolArmory
{
    public partial class StairsRailingWindow : Window
    {
        private bool _loaded;
        private StairsCalcResult _lastStairs = new();
        private RailingCalcResult _lastRailing = new();

        public StairsRailingWindow()
        {
            InitializeComponent();
            ReloadCatalogs();
            LoadSavedState();
            Loaded += (_, _) =>
            {
                _loaded = true;
                RecalcStairs();
                RecalcRailing();
            };
            StairsCanvasHost.SizeChanged += (_, _) => { if (_loaded) DrawStairs(); };
            RailCanvasHost.SizeChanged += (_, _) => { if (_loaded) DrawRailing(); };
            Closing += (_, _) => SaveState();
        }

        private void LoadSavedState()
        {
            var s = SettingsStore.Load();
            StairsHBox.Text = s.StairsHeightMm.ToString("0.#", CultureInfo.InvariantCulture);
            StairsLBox.Text = s.StairsRunMm.ToString("0.#", CultureInfo.InvariantCulture);
            StairsWBox.Text = s.StairsWidthMm.ToString("0.#", CultureInfo.InvariantCulture);
            StairsNBox.Text = s.StairsStepCount.ToString(CultureInfo.InvariantCulture);
            StairsOverhangBox.Text = s.StairsOverhangMm.ToString("0.#", CultureInfo.InvariantCulture);
            TopFlushCheck.IsChecked = s.StairsTopFlush;
            StringerCntBox.Text = s.StairsStringerCount.ToString(CultureInfo.InvariantCulture);

            RailModeCombo.SelectedIndex = s.RailingSloped ? 1 : 0;
            RailLBox.Text = s.RailingLengthMm.ToString("0.#", CultureInfo.InvariantCulture);
            RailAngleBox.Text = s.RailingAngleDeg.ToString("0.#", CultureInfo.InvariantCulture);
            RailHBox.Text = s.RailingHeightMm.ToString("0.#", CultureInfo.InvariantCulture);
            RailPostStepBox.Text = s.RailingPostStepMm.ToString("0.#", CultureInfo.InvariantCulture);
            RailInfillCombo.SelectedIndex = Math.Clamp(s.RailingInfillMode, 0, 2);
            RailMaxGapBox.Text = s.RailingMaxGapMm.ToString("0.#", CultureInfo.InvariantCulture);
            RailHorizRowsBox.Text = s.RailingHorizRows.ToString(CultureInfo.InvariantCulture);
        }

        private void SaveState()
        {
            SettingsStore.Update(s =>
            {
                s.StairsHeightMm = ParseD(StairsHBox.Text, 2800);
                s.StairsRunMm = ParseD(StairsLBox.Text, 3600);
                s.StairsWidthMm = ParseD(StairsWBox.Text, 1000);
                s.StairsStepCount = Math.Clamp((int)Math.Round(ParseD(StairsNBox.Text, 16)), 2, 80);
                s.StairsOverhangMm = ParseD(StairsOverhangBox.Text, 30);
                s.StairsTopFlush = TopFlushCheck.IsChecked == true;
                s.StairsStringerCount = Math.Clamp((int)Math.Round(ParseD(StringerCntBox.Text, 2)), 1, 5);

                s.RailingSloped = RailModeCombo.SelectedIndex == 1;
                s.RailingLengthMm = ParseD(RailLBox.Text, 3600);
                s.RailingAngleDeg = ParseD(RailAngleBox.Text, 35);
                s.RailingHeightMm = ParseD(RailHBox.Text, 1000);
                s.RailingPostStepMm = ParseD(RailPostStepBox.Text, 1100);
                s.RailingInfillMode = Math.Clamp(RailInfillCombo.SelectedIndex, 0, 2);
                s.RailingMaxGapMm = ParseD(RailMaxGapBox.Text, 110);
                s.RailingHorizRows = Math.Clamp((int)Math.Round(ParseD(RailHorizRowsBox.Text, 3)), 1, 12);
            });
        }

        private void StairsInput_Changed(object sender, RoutedEventArgs e)
        {
            if (!_loaded) return;
            RecalcStairs();
        }

        private void AutoSteps_Click(object sender, RoutedEventArgs e)
        {
            double H = ParseD(StairsHBox.Text, 2800);
            double L = ParseD(StairsLBox.Text, 3600);
            int recN = StairsRailingCalculator.RecommendStepCount(H, L, TopFlushCheck.IsChecked == true);
            StairsNBox.Text = recN.ToString(CultureInfo.InvariantCulture);
            RecalcStairs();
        }

        private void ReloadCatalogs()
        {
            BindCatalog(StringerProfileCombo, EditableCatalogStore.StairsStringers, defaultIndex: 1);
            BindCatalog(TreadMatCombo, EditableCatalogStore.StairsTreads, defaultIndex: 0);
            BindCatalog(RailHandrailCombo, EditableCatalogStore.RailHandrails, defaultIndex: 0);
            BindCatalog(RailPostCombo, EditableCatalogStore.RailPosts, defaultIndex: 0);
        }

        private static void BindCatalog(ComboBox combo, string key, int defaultIndex)
        {
            string prevName = (combo.SelectedItem as CatalogEntry)?.Name;
            var items = EditableCatalogStore.GetItems(key);
            combo.ItemsSource = items;
            if (items.Count > 0)
            {
                var match = !string.IsNullOrEmpty(prevName) ? items.FirstOrDefault(x => x.Name == prevName) : null;
                combo.SelectedItem = match ?? items[Math.Clamp(defaultIndex, 0, items.Count - 1)];
            }
        }

        private void EditCatalog_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string key) return;
            if (CatalogEditorDialog.Edit(key, this))
            {
                bool prev = _loaded;
                _loaded = false;
                ReloadCatalogs();
                _loaded = prev;
                RecalcStairs();
                RecalcRailing();
            }
        }

        private StairsCalcInput ReadStairsInput()
        {
            var str = StringerProfileCombo.SelectedItem as CatalogEntry;
            double strKg = str?.Value1 > 0 ? str.Value1 : 10.6;
            double strH = str?.Value2 > 0 ? str.Value2 : 120;
            string strName = str?.Name ?? "";

            var tr = TreadMatCombo.SelectedItem as CatalogEntry;
            double trKg = tr?.Value1 > 0 ? tr.Value1 : 33;
            string trName = tr?.Name ?? "";

            return new StairsCalcInput
            {
                TotalHeightMm = ParseD(StairsHBox.Text, 2800),
                TotalRunMm = ParseD(StairsLBox.Text, 3600),
                WidthMm = ParseD(StairsWBox.Text, 1000),
                StepCount = Math.Clamp((int)Math.Round(ParseD(StairsNBox.Text, 16)), 2, 80),
                TopStepFlushWithLanding = TopFlushCheck.IsChecked == true,
                OverhangMm = ParseD(StairsOverhangBox.Text, 30),
                StringerCount = Math.Clamp((int)Math.Round(ParseD(StringerCntBox.Text, 2)), 1, 5),
                StringerProfileName = strName,
                StringerKgPerM = strKg,
                StringerHeightMm = strH,
                TreadMaterialName = trName,
                TreadKgPerM2 = trKg
            };
        }

        private void RecalcStairs()
        {
            var inp = ReadStairsInput();
            _lastStairs = StairsRailingCalculator.CalculateStairs(inp);

            StairsVerdictText.Text = Loc.T("cs.x0225", _lastStairs.ComfortVerdict, $"{_lastStairs.BlondelMm:0.#}", $"{_lastStairs.AngleDeg:0.#}");
            if (_lastStairs.ComfortLevel == 0)
            {
                StairsVerdictBorder.Background = ThemeManager.AdaptiveBrush("#F0FDF4", "#052E16");
                StairsVerdictBorder.BorderBrush = ThemeManager.AdaptiveBrush("#86EFAC", "#166534");
                StairsVerdictText.Foreground = ThemeManager.AdaptiveBrush("#166534", "#86EFAC");
            }
            else if (_lastStairs.ComfortLevel == 1)
            {
                StairsVerdictBorder.Background = ThemeManager.AdaptiveBrush("#FFFBEB", "#451A03");
                StairsVerdictBorder.BorderBrush = ThemeManager.AdaptiveBrush("#FCD34D", "#B45309");
                StairsVerdictText.Foreground = ThemeManager.AdaptiveBrush("#92400E", "#FCD34D");
            }
            else
            {
                StairsVerdictBorder.Background = ThemeManager.AdaptiveBrush("#FEF2F2", "#450A0A");
                StairsVerdictBorder.BorderBrush = ThemeManager.AdaptiveBrush("#FCA5A5", "#991B1B");
                StairsVerdictText.Foreground = ThemeManager.AdaptiveBrush("#991B1B", "#FCA5A5");
            }

            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cs.x0887", _lastStairs.Risers, _lastStairs.Treads));
            sb.AppendLine(Loc.T("cs.x0404", $"{_lastStairs.RiseMm:0.1}"));
            sb.AppendLine(Loc.T("cs.x0868", $"{_lastStairs.RunMm:0.1}", $"{_lastStairs.FullTreadDepthMm:0.1}"));
            sb.AppendLine(Loc.T("cs.x0616", $"{_lastStairs.AngleDeg:0.1}", $"{90.0 - _lastStairs.AngleDeg:0.1}"));
            sb.AppendLine(Loc.T("cs.x0338", $"{_lastStairs.BlondelMm:0.1}"));
            sb.AppendLine(Loc.T("cs.x0336", $"{_lastStairs.SafetySumMm:0.1}"));
            sb.AppendLine($"────────────────────────────────────────");
            sb.AppendLine(Loc.T("cs.x0597", inp.StringerCount, $"{_lastStairs.StringerLengthMm:0}", $"{_lastStairs.TotalStringerMeters:0.2}", $"{_lastStairs.StringersWeightKg:0.1}"));
            sb.AppendLine(Loc.T("cs.x0974", _lastStairs.Treads, $"{inp.WidthMm:0}", $"{_lastStairs.FullTreadDepthMm:0}", $"{_lastStairs.TotalTreadAreaM2:0.2}", $"{_lastStairs.TreadsWeightKg:0.1}"));
            sb.Append(Loc.T("cs.x0891", $"{_lastStairs.TotalWeightKg:0.1}"));
            StairsResultText.Text = sb.ToString();

            DrawStairs();
        }

        private void DrawStairs()
        {
            StairsCanvas.Children.Clear();
            double cw = StairsCanvasHost.ActualWidth;
            double ch = StairsCanvasHost.ActualHeight;
            if (cw < 80 || ch < 80) return;

            var inp = ReadStairsInput();
            var r = _lastStairs;
            double H = Math.Max(200, inp.TotalHeightMm);
            double L = Math.Max(300, inp.TotalRunMm);

            double padL = 70, padR = 55, padT = 45, padB = 60;
            double scale = Math.Min((cw - padL - padR) / (L + 350), (ch - padT - padB) / (H + 250));
            double ox = padL;
            double oy = ch - padB;

            double X(double mm) => ox + mm * scale;
            double Y(double mm) => oy - mm * scale;

            // Floor & upper landing
            var floorBrush = BrushHex("#475569");
            StairsCanvas.Children.Add(new Line { X1 = 15, Y1 = Y(0), X2 = cw - 15, Y2 = Y(0), Stroke = floorBrush, StrokeThickness = 1.5 });
            StairsCanvas.Children.Add(new Line { X1 = X(L), Y1 = Y(H), X2 = cw - 15, Y2 = Y(H), Stroke = BrushHex("#94A3B8"), StrokeThickness = 2.5 });
            StairsCanvas.Children.Add(new Line { X1 = X(L), Y1 = Y(H), X2 = X(L), Y2 = Y(0), Stroke = floorBrush, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 4 } });

            // Stringer beam (drawn slightly below nose line)
            double rad = r.AngleDeg * Math.PI / 180.0;
            double beamOffset = Math.Min(inp.StringerHeightMm, 180);
            double nx = Math.Sin(rad) * beamOffset;
            double ny = -Math.Cos(rad) * beamOffset;
            var poly = new Polygon
            {
                Fill = new SolidColorBrush(Color.FromArgb(0x55, 0x38, 0xBD, 0xF8)),
                Stroke = BrushHex("#38BDF8"),
                StrokeThickness = 1.8
            };
            poly.Points.Add(new Point(X(0), Y(0)));
            poly.Points.Add(new Point(X(L), Y(H)));
            poly.Points.Add(new Point(X(L + nx), Y(H + ny)));
            poly.Points.Add(new Point(X(nx), Y(Math.Max(0, ny))));
            StairsCanvas.Children.Add(poly);

            // Steps (risers + treads with overhang)
            var stepBrush = BrushHex("#4ADE80");
            var overBrush = BrushHex("#FACC15");
            for (int i = 0; i < r.Treads; i++)
            {
                double x0 = i * r.RunMm;
                double y0 = i * r.RiseMm;
                double y1 = (i + 1) * r.RiseMm;
                double x1 = (i + 1) * r.RunMm;

                // Riser
                StairsCanvas.Children.Add(new Line { X1 = X(x0), Y1 = Y(y0), X2 = X(x0), Y2 = Y(y1), Stroke = stepBrush, StrokeThickness = 1.6 });
                // Tread (with overhang)
                StairsCanvas.Children.Add(new Line { X1 = X(x0 - inp.OverhangMm), Y1 = Y(y1), X2 = X(x1), Y2 = Y(y1), Stroke = overBrush, StrokeThickness = 2.6 });
            }
            if (inp.TopStepFlushWithLanding)
            {
                // Final riser up to landing
                double xLast = r.Treads * r.RunMm;
                StairsCanvas.Children.Add(new Line { X1 = X(xLast), Y1 = Y(H - r.RiseMm), X2 = X(xLast), Y2 = Y(H), Stroke = stepBrush, StrokeThickness = 1.6 });
            }

            // Dimensions labels
            AddCanvasLabel(StairsCanvas, Loc.T("cs.x0142", $"{L:0}"), X(L / 2) - 35, oy + 14, "#E2E8F0", 12, true);
            AddCanvasLabel(StairsCanvas, Loc.T("cs.x0134", $"{H:0}"), X(L) + 10, Y(H / 2) - 8, "#E2E8F0", 12, true);
            AddCanvasLabel(StairsCanvas, Loc.T("cs.x0315", $"{r.AngleDeg:0.1}", $"{r.StringerLengthMm:0}"), X(L * 0.25), Y(H * 0.35) + 18, "#38BDF8", 11.5, true);
            AddCanvasLabel(StairsCanvas, Loc.T("cs.x0217", $"{r.RiseMm:0.#}", $"{r.RunMm:0.#}", r.Treads), 16, 12, "#4ADE80", 12, true);
        }

        private void SendStairsToRailing_Click(object sender, RoutedEventArgs e)
        {
            var inp = ReadStairsInput();
            RailModeCombo.SelectedIndex = 1; // Sloped
            RailLBox.Text = inp.TotalRunMm.ToString("0.#", CultureInfo.InvariantCulture);
            RailAngleBox.Text = _lastStairs.AngleDeg.ToString("0.1", CultureInfo.InvariantCulture);
            MainTabs.SelectedIndex = 1;
            RecalcRailing();
        }

        private void CopyStairs_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(StairsResultText.Text);
        }

        // ==================== RAILING ====================

        private void RailInput_Changed(object sender, RoutedEventArgs e)
        {
            if (!_loaded) return;
            RecalcRailing();
        }

        private RailingCalcInput ReadRailingInput()
        {
            bool sloped = RailModeCombo.SelectedIndex == 1;
            var infill = (RailingInfillKind)Math.Clamp(RailInfillCombo.SelectedIndex, 0, 2);

            var hr = RailHandrailCombo.SelectedItem as CatalogEntry;
            double hrKg = hr?.Value1 > 0 ? hr.Value1 : 2.0;
            string hrName = hr?.Name ?? "";

            var post = RailPostCombo.SelectedItem as CatalogEntry;
            double postKg = post?.Value1 > 0 ? post.Value1 : 2.4;
            double postW = post?.Value2 > 0 ? post.Value2 : 40;
            string postName = post?.Name ?? "";

            return new RailingCalcInput
            {
                IsSloped = sloped,
                HorizontalLengthMm = ParseD(RailLBox.Text, 3600),
                AngleDeg = ParseD(RailAngleBox.Text, 35),
                HeightMm = ParseD(RailHBox.Text, 1000),
                MaxPostSpacingMm = ParseD(RailPostStepBox.Text, 1100),
                InfillKind = infill,
                MaxBalusterGapMm = ParseD(RailMaxGapBox.Text, 110),
                HorizontalBarCount = Math.Clamp((int)Math.Round(ParseD(RailHorizRowsBox.Text, 3)), 1, 12),
                HandrailName = hrName,
                HandrailKgPerM = hrKg,
                PostName = postName,
                PostWidthMm = postW,
                PostKgPerM = postKg
            };
        }

        private void RecalcRailing()
        {
            var inp = ReadRailingInput();
            RailAngleRow.Visibility = inp.IsSloped ? Visibility.Visible : Visibility.Collapsed;
            BalusterGapRow.Visibility = inp.InfillKind == RailingInfillKind.VerticalBalusters ? Visibility.Visible : Visibility.Collapsed;
            HorizRowsRow.Visibility = inp.InfillKind == RailingInfillKind.HorizontalBars ? Visibility.Visible : Visibility.Collapsed;

            _lastRailing = StairsRailingCalculator.CalculateRailing(inp);

            if (_lastRailing.Warnings.Count > 0)
            {
                RailWarnText.Text = "⚠️ " + string.Join("\n⚠️ ", _lastRailing.Warnings);
                RailWarnBorder.Visibility = Visibility.Visible;
            }
            else
            {
                RailWarnBorder.Visibility = Visibility.Collapsed;
            }

            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cs.x0474", $"{_lastRailing.SlopeLengthMm:0}", $"{inp.HorizontalLengthMm:0}", $"{_lastRailing.CutAngleDeg:0.1}"));
            if (inp.IsSloped)
                sb.AppendLine(Loc.T("cs.x0522", $"{_lastRailing.CutAngleDeg:0.1}", $"{_lastRailing.ComplementaryAngleDeg:0.1}", $"{_lastRailing.RiseMm:0}"));
            sb.AppendLine(Loc.T("cs.x0968", _lastRailing.PostCount, $"{inp.HeightMm:0}", _lastRailing.SpanCount));
            sb.AppendLine(Loc.T("cs.x0608", $"{_lastRailing.PostSpacingHorizMm:0.1}", $"{_lastRailing.PostSpacingSlopeMm:0.1}"));
            sb.AppendLine(Loc.T("cs.x0592", string.Join(", ", _lastRailing.PostPositionsHorizMm.Select(v => v.ToString("0")))));
            sb.AppendLine($"────────────────────────────────────────");
            if (inp.InfillKind == RailingInfillKind.VerticalBalusters)
            {
                sb.AppendLine(Loc.T("cs.x0333", _lastRailing.TotalBalusters, _lastRailing.BalustersPerSpan, $"{_lastRailing.BalusterLengthMm:0}"));
                sb.AppendLine(Loc.T("cs.x1075", $"{_lastRailing.ActualBalusterGapMm:0.1}"));
            }
            else if (inp.InfillKind == RailingInfillKind.HorizontalBars)
            {
                sb.AppendLine(Loc.T("cs.x0906", _lastRailing.HorizontalBarsTotal, $"{_lastRailing.HorizontalBarLengthMm:0}"));
                sb.AppendLine(Loc.T("cs.x0607", $"{_lastRailing.HorizontalBarStepMm:0.1}"));
            }
            else
            {
                sb.AppendLine(Loc.T("cs.x0937", _lastRailing.SpanCount, $"{_lastRailing.PanelWidthMm:0}", $"{_lastRailing.PanelHeightMm:0}"));
                sb.AppendLine(Loc.T("cs.x0785", $"{_lastRailing.TotalPanelAreaM2:0.2}"));
            }
            sb.AppendLine($"────────────────────────────────────────");
            sb.AppendLine(Loc.T("cs.x0670", $"{_lastRailing.HandrailMeters:0.2}", $"{_lastRailing.PostsMeters:0.2}") +
                          (_lastRailing.InfillMeters > 0 ? Loc.T("cs.x0029", $"{_lastRailing.InfillMeters:0.2}") : ""));
            sb.Append(Loc.T("cs.x0757", $"{_lastRailing.EstimatedWeightKg:0.1}"));
            RailResultText.Text = sb.ToString();

            DrawRailing();
        }

        private void DrawRailing()
        {
            RailCanvas.Children.Clear();
            double cw = RailCanvasHost.ActualWidth;
            double ch = RailCanvasHost.ActualHeight;
            if (cw < 80 || ch < 80) return;

            var inp = ReadRailingInput();
            var r = _lastRailing;
            double Lh = Math.Max(300, inp.HorizontalLengthMm);
            double H = Math.Max(500, inp.HeightMm);
            double totalH = H + r.RiseMm;
            double tanA = Math.Tan(r.CutAngleDeg * Math.PI / 180.0);

            double padL = 65, padR = 55, padT = 45, padB = 55;
            double scale = Math.Min((cw - padL - padR) / Lh, (ch - padT - padB) / totalH);
            double ox = padL;
            double oy = ch - padB;

            double X(double mm) => ox + mm * scale;
            double Y(double mm) => oy - mm * scale;

            // Base line (floor / stair pitch)
            RailCanvas.Children.Add(new Line { X1 = X(0), Y1 = Y(0), X2 = X(Lh), Y2 = Y(r.RiseMm), Stroke = BrushHex("#64748B"), StrokeThickness = 2.0 });

            // Top handrail
            RailCanvas.Children.Add(new Line { X1 = X(0), Y1 = Y(H), X2 = X(Lh), Y2 = Y(H + r.RiseMm), Stroke = BrushHex("#FACC15"), StrokeThickness = 4.0 });

            // Infill
            if (inp.InfillKind == RailingInfillKind.VerticalBalusters)
            {
                // Bottom rail at +100mm
                RailCanvas.Children.Add(new Line { X1 = X(0), Y1 = Y(100), X2 = X(Lh), Y2 = Y(100 + r.RiseMm), Stroke = BrushHex("#94A3B8"), StrokeThickness = 2.0 });
                var balBrush = BrushHex("#38BDF8");
                for (int sp = 0; sp < r.SpanCount; sp++)
                {
                    double xStart = sp * r.PostSpacingHorizMm;
                    for (int b = 1; b <= r.BalustersPerSpan; b++)
                    {
                        double bx = xStart + r.PostSpacingHorizMm * b / (r.BalustersPerSpan + 1);
                        double by = bx * tanA;
                        RailCanvas.Children.Add(new Line { X1 = X(bx), Y1 = Y(by + 100), X2 = X(bx), Y2 = Y(by + H - 30), Stroke = balBrush, StrokeThickness = 1.4 });
                    }
                }
            }
            else if (inp.InfillKind == RailingInfillKind.HorizontalBars)
            {
                var barBrush = BrushHex("#38BDF8");
                for (int row = 1; row <= r.HorizontalBarsTotal; row++)
                {
                    double yOff = 100 + row * r.HorizontalBarStepMm;
                    RailCanvas.Children.Add(new Line { X1 = X(0), Y1 = Y(yOff), X2 = X(Lh), Y2 = Y(yOff + r.RiseMm), Stroke = barBrush, StrokeThickness = 1.8 });
                }
            }
            else
            {
                var glassFill = new SolidColorBrush(Color.FromArgb(0x45, 0x38, 0xBD, 0xF8));
                var glassStroke = BrushHex("#7DD3FC");
                for (int sp = 0; sp < r.SpanCount; sp++)
                {
                    double x1 = sp * r.PostSpacingHorizMm + 40;
                    double x2 = (sp + 1) * r.PostSpacingHorizMm - 40;
                    if (x2 <= x1) continue;
                    var p = new Polygon { Fill = glassFill, Stroke = glassStroke, StrokeThickness = 1.4 };
                    p.Points.Add(new Point(X(x1), Y(x1 * tanA + inp.PanelBottomGapMm)));
                    p.Points.Add(new Point(X(x2), Y(x2 * tanA + inp.PanelBottomGapMm)));
                    p.Points.Add(new Point(X(x2), Y(x2 * tanA + H - inp.PanelTopGapMm)));
                    p.Points.Add(new Point(X(x1), Y(x1 * tanA + H - inp.PanelTopGapMm)));
                    RailCanvas.Children.Add(p);
                }
            }

            // Posts on top
            var postBrush = BrushHex("#4ADE80");
            foreach (double px in r.PostPositionsHorizMm)
            {
                double py = px * tanA;
                RailCanvas.Children.Add(new Line { X1 = X(px), Y1 = Y(py), X2 = X(px), Y2 = Y(py + H), Stroke = postBrush, StrokeThickness = 3.5 });
            }

            // Labels
            AddCanvasLabel(RailCanvas, Loc.T("cs.x0134", $"{H:0}"), 10, Y(H * 0.5) - 8, "#4ADE80", 11.5, true);
            AddCanvasLabel(RailCanvas, Loc.T("cs.x0600", $"{r.PostSpacingHorizMm:0.#}", $"{r.SlopeLengthMm:0}"), X(Lh * 0.25), oy + 14, "#E2E8F0", 11.5, true);
            if (inp.IsSloped)
                AddCanvasLabel(RailCanvas, $"α = {r.CutAngleDeg:0.1}°", 14, 12, "#FACC15", 12, true);
        }

        private void CopyRailing_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(RailResultText.Text);
        }

        private static void AddCanvasLabel(Canvas c, string text, double x, double y, string colorHex, double size, bool bold)
        {
            var tb = new TextBlock
            {
                Text = text,
                Foreground = BrushHex(colorHex),
                FontSize = size,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
            };
            Canvas.SetLeft(tb, Math.Max(4, x));
            Canvas.SetTop(tb, Math.Max(4, y));
            c.Children.Add(tb);
        }

        private static double ParseD(string s, double fallback)
        {
            string norm = (s ?? "").Trim().Replace(',', '.');
            return double.TryParse(norm, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v >= 0 ? v : fallback;
        }

        private static SolidColorBrush BrushHex(string hex) =>
            new((Color)ColorConverter.ConvertFromString(hex));
    }
}
