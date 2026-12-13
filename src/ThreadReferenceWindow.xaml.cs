using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ToolArmory
{
    public partial class ThreadReferenceWindow : Window
    {
        private readonly List<ThreadSpecRow> _allThreads;
        private readonly List<PanelCutoutRow> _allCutouts;
        private bool _isReady = false;

        public ThreadReferenceWindow(int initialTabIndex = -1)
        {
            InitializeComponent();
            _allThreads = ThreadReferenceDatabase.GetAllThreads();
            _allCutouts = ThreadReferenceDatabase.GetPanelCutouts();

            var saved = SettingsStore.Load();
            ThreadSearchBox.Text = saved.ThreadRefLastSearch ?? "";
            int tabIdx = initialTabIndex >= 0 ? initialTabIndex : saved.ThreadRefLastTabIndex;
            RefTabs.SelectedIndex = Math.Clamp(tabIdx, 0, Math.Max(0, RefTabs.Items.Count - 1));

            ReloadHoleBendDies();
            ReloadMetalMaterials();
            _isReady = true;

            ApplyThreadFilter();
            ApplyCutoutFilter();
            UpdateMetalCalc();
            UpdateHoleBend();
            UpdateQuickFits();

            ToolingStore.LibraryChanged += OnToolingChanged;
            Closing += (_, _) =>
            {
                ToolingStore.LibraryChanged -= OnToolingChanged;
                SettingsStore.Update(s =>
                {
                    s.ThreadRefLastTabIndex = Math.Max(0, RefTabs.SelectedIndex);
                    s.ThreadRefLastSearch = ThreadSearchBox.Text ?? "";
                });
            };
        }

        private void OnToolingChanged()
        {
            Dispatcher.BeginInvoke(new Action(ReloadHoleBendDies));
        }

        private void ReloadHoleBendDies()
        {
            var dies = ToolingStore.Load().Dies;
            HoleBendDieCombo.ItemsSource = null;
            HoleBendDieCombo.ItemsSource = dies;
            if (dies.Count > 0)
            {
                var def = dies.FirstOrDefault(d => Math.Abs(d.V - 16) < 1) ?? dies[0];
                HoleBendDieCombo.SelectedItem = def;
            }
        }

        private void RefTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isReady) UpdateHoleBend();
        }

        // ---- TAB 1: THREADS ----

        private void ThreadFilter_Changed(object sender, EventArgs e)
        {
            if (_isReady) ApplyThreadFilter();
        }

        private void ApplyThreadFilter()
        {
            string q = ThreadSearchBox.Text?.Trim() ?? "";
            string grp = ThreadGroupCombo.SelectedIndex > 0 ? (ThreadGroupCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() : null;

            var filtered = _allThreads.Where(r =>
            {
                if (!string.IsNullOrEmpty(grp) && !string.Equals(r.Group, grp, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (string.IsNullOrEmpty(q)) return true;
                return r.Designation.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                       r.TapDrillMm.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                       r.RivetNutHoleMm.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                       r.Standard.Contains(q, StringComparison.OrdinalIgnoreCase);
            }).ToList();

            ThreadsGrid.ItemsSource = filtered;
        }

        private void ThreadsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ThreadsGrid.SelectedItem is not ThreadSpecRow r) return;
            ThreadDetailText.Text =
                Loc.T("cs.x0230", r.Designation, r.Standard, $"{r.MajorDiaMm:0.###}", r.PitchText) +
                Loc.T("cs.x0929", r.TapDrillMm, r.ClearanceMm) +
                Loc.T("cs.x0339", r.RivetNutHoleMm, r.PemHoleMm, r.WrenchS);
        }

        private void CopyThreadRow_Click(object sender, RoutedEventArgs e)
        {
            if (ThreadsGrid.SelectedItem is not ThreadSpecRow r) return;
            Clipboard.SetText(ThreadDetailText.Text);
        }

        // ---- TAB 2: METAL WEIGHT & POWDER COATING AREA ----

        private void ReloadMetalMaterials()
        {
            string prev = (MetalMatCombo.SelectedItem as CatalogEntry)?.Name;
            var items = EditableCatalogStore.GetItems(EditableCatalogStore.MetalMaterials);
            MetalMatCombo.ItemsSource = items;
            if (items.Count > 0)
            {
                var match = !string.IsNullOrEmpty(prev) ? items.FirstOrDefault(x => x.Name == prev) : null;
                MetalMatCombo.SelectedItem = match ?? items[0];
            }
        }

        private void EditMetalMatCatalog_Click(object sender, RoutedEventArgs e)
        {
            if (CatalogEditorDialog.Edit(EditableCatalogStore.MetalMaterials, this))
            {
                bool prev = _isReady;
                _isReady = false;
                ReloadMetalMaterials();
                _isReady = prev;
                UpdateMetalCalc();
            }
        }

        private void MetalCalc_Changed(object sender, EventArgs e)
        {
            if (!_isReady) return;
            UpdateMetalCalc();
        }

        private void UpdateMetalCalc()
        {
            int pIdx = MetalProfileCombo.SelectedIndex;
            // Toggle field labels & visibility
            switch (pIdx)
            {
                case 0: // Sheet W x H x S
                    MetalDimALabel.Text = Loc.T("ui.x683");
                    MetalDimBLabel.Text = Loc.T("ui.x241");
                    MetalDimBRow.Visibility = Visibility.Visible;
                    MetalThickRow.Visibility = Visibility.Visible;
                    MetalLenRow.Visibility = Visibility.Collapsed;
                    PaintBothSidesCheck.Visibility = Visibility.Visible;
                    break;
                case 1: // Square/Rect Tube A x B x S, L
                    MetalDimALabel.Text = Loc.T("cs.x0956");
                    MetalDimBLabel.Text = Loc.T("cs.x0957");
                    MetalDimBRow.Visibility = Visibility.Visible;
                    MetalThickRow.Visibility = Visibility.Visible;
                    MetalLenRow.Visibility = Visibility.Visible;
                    PaintBothSidesCheck.Visibility = Visibility.Collapsed;
                    break;
                case 2: // Round Pipe D x S, L
                    MetalDimALabel.Text = Loc.T("cs.x0547");
                    MetalDimBRow.Visibility = Visibility.Collapsed;
                    MetalThickRow.Visibility = Visibility.Visible;
                    MetalLenRow.Visibility = Visibility.Visible;
                    PaintBothSidesCheck.Visibility = Visibility.Collapsed;
                    break;
                case 3: // Angle A x B x S, L
                    MetalDimALabel.Text = Loc.T("cs.x0797");
                    MetalDimBLabel.Text = Loc.T("cs.x0798");
                    MetalDimBRow.Visibility = Visibility.Visible;
                    MetalThickRow.Visibility = Visibility.Visible;
                    MetalLenRow.Visibility = Visibility.Visible;
                    PaintBothSidesCheck.Visibility = Visibility.Collapsed;
                    break;
                case 4: // Flat Bar A x S, L
                    MetalDimALabel.Text = Loc.T("cs.x1119");
                    MetalDimBRow.Visibility = Visibility.Collapsed;
                    MetalThickRow.Visibility = Visibility.Visible;
                    MetalLenRow.Visibility = Visibility.Visible;
                    PaintBothSidesCheck.Visibility = Visibility.Collapsed;
                    break;
                default: // Round Bar D, L
                    MetalDimALabel.Text = Loc.T("cs.x0493");
                    MetalDimBRow.Visibility = Visibility.Collapsed;
                    MetalThickRow.Visibility = Visibility.Collapsed;
                    MetalLenRow.Visibility = Visibility.Visible;
                    PaintBothSidesCheck.Visibility = Visibility.Collapsed;
                    break;
            }

            double a = Math.Max(0.1, ParseD(MetalDimABox.Text, 100));
            double b = Math.Max(0.1, ParseD(MetalDimBBox.Text, 100));
            double s = Math.Max(0.1, ParseD(MetalThickBox.Text, 1.5));
            double len = Math.Max(1.0, ParseD(MetalLenBox.Text, 1000));
            int qty = Math.Max(1, (int)ParseD(MetalQtyBox.Text, 1));
            double paintRate = Math.Max(0.05, ParseD(PaintRateBox.Text, 0.16));

            double density = 7.85;
            if (MetalMatCombo.SelectedItem is CatalogEntry matItem && matItem.Value1 > 0.1)
                density = matItem.Value1;

            double volCm3 = 0;
            double paintAreaM2 = 0;
            string shapeSummary = "";

            switch (pIdx)
            {
                case 0: // Sheet
                    volCm3 = (a / 10.0) * (b / 10.0) * (s / 10.0);
                    double oneSideM2 = (a * b) / 1_000_000.0;
                    paintAreaM2 = PaintBothSidesCheck.IsChecked == true ? (2.0 * oneSideM2 + 2.0 * (a + b) * s / 1_000_000.0) : oneSideM2;
                    shapeSummary = Loc.T("cs.x0631", $"{a:0.#}", $"{b:0.#}", $"{s:0.##}");
                    break;
                case 1: // Box Tube
                    double inA = Math.Max(0, a - 2 * s);
                    double inB = Math.Max(0, b - 2 * s);
                    double areaMm2 = a * b - inA * inB;
                    volCm3 = (areaMm2 / 100.0) * (len / 10.0);
                    paintAreaM2 = (2.0 * (a + b) * len) / 1_000_000.0;
                    shapeSummary = Loc.T("cs.x1046", $"{a:0.#}", $"{b:0.#}", $"{s:0.#}", $"{len:0}");
                    break;
                case 2: // Round Pipe
                    double rOut = a / 2.0;
                    double rIn = Math.Max(0, rOut - s);
                    double pipeAreaMm2 = Math.PI * (rOut * rOut - rIn * rIn);
                    volCm3 = (pipeAreaMm2 / 100.0) * (len / 10.0);
                    paintAreaM2 = (Math.PI * a * len) / 1_000_000.0;
                    shapeSummary = Loc.T("cs.x1045", $"{a:0.#}", $"{s:0.#}", $"{len:0}");
                    break;
                case 3: // Angle
                    double angAreaMm2 = (a + b - s) * s;
                    volCm3 = (angAreaMm2 / 100.0) * (len / 10.0);
                    paintAreaM2 = (2.0 * (a + b) * len) / 1_000_000.0;
                    shapeSummary = Loc.T("cs.x0618", $"{a:0.#}", $"{b:0.#}", $"{s:0.#}", $"{len:0}");
                    break;
                case 4: // Flat Bar
                    volCm3 = (a * s / 100.0) * (len / 10.0);
                    paintAreaM2 = (2.0 * (a + s) * len) / 1_000_000.0;
                    shapeSummary = Loc.T("cs.x0801", $"{a:0.#}", $"{s:0.#}", $"{len:0}");
                    break;
                default: // Round Bar
                    double barAreaMm2 = Math.PI * (a / 2.0) * (a / 2.0);
                    volCm3 = (barAreaMm2 / 100.0) * (len / 10.0);
                    paintAreaM2 = (Math.PI * a * len) / 1_000_000.0;
                    shapeSummary = Loc.T("cs.x0612", $"{a:0.#}", $"{len:0}");
                    break;
            }

            double mass1Kg = volCm3 * density / 1000.0;
            double massAllKg = mass1Kg * qty;
            double areaAllM2 = paintAreaM2 * qty;
            double paintKg = areaAllM2 * paintRate;

            KpiMetalWeight.Text = qty == 1 ? Loc.T("cs.x0246", $"{mass1Kg:0.##}") : Loc.T("cs.x0232", $"{mass1Kg:0.##}", $"{massAllKg:0.##}");
            KpiPaintArea.Text = Loc.T("cs.x0247", $"{areaAllM2:0.###}");
            KpiPaintKg.Text = Loc.T("cs.x0246", $"{paintKg:0.##}");

            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cs.x0870", shapeSummary));
            sb.AppendLine(Loc.T("cs.x1159", $"{density:0.##}"));
            sb.AppendLine(Loc.T("cs.x0622", qty));
            sb.AppendLine("──────────────────────────────────────────");
            sb.AppendLine(Loc.T("cs.x1271", $"{mass1Kg:0.###}"));
            sb.AppendLine(Loc.T("cs.x1273", qty, $"{massAllKg:0.###}"));
            sb.AppendLine(Loc.T("cs.x1313", $"{paintAreaM2:0.####}"));
            sb.AppendLine(Loc.T("cs.x1242", $"{areaAllM2:0.###}"));
            sb.AppendLine(Loc.T("cs.x1321", $"{paintRate:0.##}", $"{paintKg:0.###}"));
            MetalResultBox.Text = sb.ToString();
        }

        private void CopyMetalResult_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(MetalResultBox.Text))
                Clipboard.SetText(MetalResultBox.Text);
        }

        // ---- TAB 3: CABLE GLANDS & CUTOUTS ----

        private void CutoutFilter_Changed(object sender, TextChangedEventArgs e)
        {
            if (_isReady) ApplyCutoutFilter();
        }

        private void ApplyCutoutFilter()
        {
            string q = CutoutSearchBox.Text?.Trim() ?? "";
            var filtered = string.IsNullOrEmpty(q)
                ? _allCutouts
                : _allCutouts.Where(c =>
                    c.Category.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    c.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    c.CutoutSize.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    c.ExtraInfo.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
            CutoutsGrid.ItemsSource = filtered;
        }

        private void CopyCutoutRow_Click(object sender, RoutedEventArgs e)
        {
            if (CutoutsGrid.SelectedItem is not PanelCutoutRow c) return;
            Clipboard.SetText(Loc.T("cs.x0263", c.Name, c.CutoutSize, c.MinPitchMm, c.ExtraInfo));
        }

        // ---- TAB 4: HOLE TO BEND LINE DISTANCE ----

        private void HoleBendDie_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_isReady) return;
            if (HoleBendDieCombo.SelectedItem is FactoryDieInfo die)
            {
                _isReady = false;
                HbDieVBox.Text = die.V.ToString("0.##", CultureInfo.InvariantCulture);
                HbRadiusBox.Text = die.Ri.ToString("0.##", CultureInfo.InvariantCulture);
                _isReady = true;
            }
            UpdateHoleBend();
        }

        private void HoleBend_Changed(object sender, EventArgs e)
        {
            if (_isReady) UpdateHoleBend();
        }

        private void UpdateHoleBend()
        {
            double s = Math.Max(0.2, ParseD(HbThickBox.Text, 1.5));
            double v = Math.Max(4.0, ParseD(HbDieVBox.Text, 16.0));
            double ri = Math.Max(0.2, ParseD(HbRadiusBox.Text, 2.7));
            double actual = Math.Max(0.0, ParseD(HbActualDistBox.Text, 8.0));
            bool isSlot = HbIsSlotCheck.IsChecked == true;

            // Classic sheet metal rule + V-die shoulder landing rule:
            // Hole edge must stay clear of bend zone (R_i + 2*S..2.5*S) AND die shoulder support (V/2)
            double minHoleRule = Math.Max(ri + 2.0 * s, v / 2.0 + 0.5 * s);
            double safeHoleRule = Math.Max(ri + 2.5 * s, v / 2.0 + 1.5 * s);
            double minSlotRule = Math.Max(ri + 4.0 * s, v / 2.0 + 2.0 * s);

            double requiredMin = isSlot ? minSlotRule : minHoleRule;
            double recommended = isSlot ? minSlotRule + s : safeHoleRule;

            if (actual >= recommended)
            {
                HbVerdictBorder.Background = ThemeManager.AdaptiveBrush("#DCFCE7", "#14532D");
                HbVerdictBorder.BorderBrush = ThemeManager.AdaptiveBrush("#22C55E", "#16A34A");
                HbVerdictText.Foreground = ThemeManager.AdaptiveBrush("#166534", "#86EFAC");
                HbVerdictText.Text = Loc.T("cs.x1441", $"{actual:0.#}", $"{recommended:0.#}");
            }
            else if (actual >= requiredMin)
            {
                HbVerdictBorder.Background = ThemeManager.AdaptiveBrush("#FEF3C7", "#451A03");
                HbVerdictBorder.BorderBrush = ThemeManager.AdaptiveBrush("#F59E0B", "#B45309");
                HbVerdictText.Foreground = ThemeManager.AdaptiveBrush("#92400E", "#FCD34D");
                HbVerdictText.Text = Loc.T("cs.x1434", $"{actual:0.#}", $"{recommended:0.#}");
            }
            else
            {
                double delta = Math.Ceiling((requiredMin - actual) * 10.0) / 10.0;
                HbVerdictBorder.Background = ThemeManager.AdaptiveBrush("#FEE2E2", "#7F1D1D");
                HbVerdictBorder.BorderBrush = ThemeManager.AdaptiveBrush("#EF4444", "#DC2626");
                HbVerdictText.Foreground = ThemeManager.AdaptiveBrush("#991B1B", "#FCA5A5");
                HbVerdictText.Text = Loc.T("cs.x1481", $"{delta:0.#}", $"{requiredMin:0.#}");
            }

            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cs.x0772", $"{s:0.##}", $"{v:0.#}", $"{ri:0.#}"));
            sb.AppendLine(Loc.T("cs.x0878", $"{v / 2.0:0.#}"));
            sb.AppendLine("────────────────────────────────────────────────────");
            sb.AppendLine(Loc.T("cs.x1279", $"{minHoleRule:0.#}", $"{safeHoleRule:0.#}"));
            sb.AppendLine(Loc.T("cs.x1280", $"{minSlotRule:0.#}"));
            sb.AppendLine(Loc.T("cs.x1188", $"{actual:0.#}"));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x0857"));
            sb.AppendLine(Loc.T("cs.x1163"));
            HbResultBox.Text = sb.ToString();
        }

        // ---- TAB 5: QUICK ISO 286 FITS ----

        private void FitNominal_Changed(object sender, TextChangedEventArgs e)
        {
            if (_isReady) UpdateQuickFits();
        }

        private void UpdateQuickFits()
        {
            double d = Math.Clamp(ParseD(FitNominalBox.Text, 25.0), 3.0, 500.0);
            QuickFitsGrid.ItemsSource = ThreadReferenceDatabase.GetQuickFits(d);
        }

        private static double ParseD(string s, double fallback)
            => double.TryParse(s?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : fallback;
    }
}
