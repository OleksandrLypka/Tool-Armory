using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace ToolArmory
{
    public class PripuskOpItem
    {
        public int Index { get; set; }
        public string Name { get; set; } = "";
        public bool IsChecked { get; set; }
    }

    public partial class TechCalculatorsWindow : Window
    {
        private readonly ObservableCollection<PripuskOpItem> _pripuskOps = new();
        private PripuskResult _lastPripuskRes;
        private bool _lastPripuskTwoSided = true;
        private bool _initialized;

        public TechCalculatorsWindow() : this(-1) { }

        public TechCalculatorsWindow(int initialTabIndex)
        {
            InitializeComponent();
            Title = Loc.T("win.tech.title");
            PripuskOpsList.ItemsSource = _pripuskOps;

            InitPripuskTab();
            InitCastingTab();
            InitForgingTab();
            InitLaborTab();
            InitCostTab();
            InitCountersinkTab();
            InitMeasuredVsNominalTab();
            InitWorkshopTabs();

            _initialized = true;
            var saved = SettingsStore.Load();
            int targetTab = initialTabIndex >= 0 && initialTabIndex < TechTabs.Items.Count
                ? initialTabIndex
                : saved.TechCalcLastTabIndex;
            if (targetTab >= 0 && targetTab < TechTabs.Items.Count)
                TechTabs.SelectedIndex = targetTab;

            Closing += (_, _) => SettingsStore.Update(s => s.TechCalcLastTabIndex = TechTabs.SelectedIndex);

            RecalcCasting();
            RecalcForging();
            RecalcLabor();
            RecalcCost();
            RecalcCountersink();
            RecalcMeasuredVsNominal();
            RecalcCode();
            RecalcBearings();
            RecalcAnchors();
        }

        private static double ParseD(string text, double def)
        {
            if (string.IsNullOrWhiteSpace(text)) return def;
            string s = text.Trim().Replace(',', '.');
            return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : def;
        }

        private static int ParseI(string text, int def)
        {
            return int.TryParse(text?.Trim(), out int v) ? v : def;
        }

        #region Tab 1: Припуск на мехобробку

        private void InitPripuskTab()
        {
            PripuskMaterialCombo.ItemsSource = TechPripuskCalculator.CastingMaterials;
            PripuskMaterialCombo.SelectedIndex = 0;
            RefreshPripuskSubOptions();
        }

        private void PripuskBlank_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized) return;
            RefreshPripuskSubOptions();
        }

        private void PripuskSubType_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized) return;
            RefreshPripuskAccAndSize();
        }

        private void PripuskAcc_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized) return;
            RefreshPripuskOpsList();
        }

        private void PripuskParam_Changed(object sender, SelectionChangedEventArgs e) { }

        private void RefreshPripuskSubOptions()
        {
            int blankIdx = PripuskBlankCombo.SelectedIndex;
            if (blankIdx < 0) blankIdx = 0;

            PripuskMaterialPanel.Visibility = blankIdx == 2 ? Visibility.Visible : Visibility.Collapsed;

            if (blankIdx == 0)
            {
                PripuskSubTypeLabel.Text = "Вид прокату:";
                PripuskSubTypeCombo.ItemsSource = TechPripuskCalculator.RolledSubTypes;
            }
            else if (blankIdx == 1)
            {
                PripuskSubTypeLabel.Text = "Спосіб кування / штампування:";
                PripuskSubTypeCombo.ItemsSource = TechPripuskCalculator.ForgingSubTypes;
            }
            else
            {
                PripuskSubTypeLabel.Text = "Спосіб лиття:";
                PripuskSubTypeCombo.ItemsSource = TechPripuskCalculator.CastingFormTypes;
            }

            PripuskSubTypeCombo.SelectedIndex = 0;
            RefreshPripuskAccAndSize();
        }

        private void RefreshPripuskAccAndSize()
        {
            int blankIdx = Math.Max(0, PripuskBlankCombo.SelectedIndex);
            int subIdx = Math.Max(0, PripuskSubTypeCombo.SelectedIndex);

            if (blankIdx == 0)
            {
                PripuskAccLabel.Text = "Точність прокату:";
                PripuskAccCombo.ItemsSource = subIdx == 0 ? TechPripuskCalculator.RolledSortAcc : TechPripuskCalculator.RolledCrossAcc;
                PripuskSizeRangeLabel.Text = "Діаметр прокату:";
                PripuskSizeRangeCombo.ItemsSource = subIdx == 0 ? TechPripuskCalculator.RolledSortDiam : TechPripuskCalculator.RolledCrossDiam;
            }
            else if (blankIdx == 1)
            {
                PripuskAccLabel.Text = "Обладнання / тип:";
                PripuskAccCombo.ItemsSource = TechPripuskCalculator.ForgingPressTypes;
                PripuskSizeRangeLabel.Text = subIdx == 0 ? "Маса поковки:" : "Розмір, м:";
                PripuskSizeRangeCombo.ItemsSource = subIdx == 0 ? TechPripuskCalculator.ForgingMassRanges : TechPripuskCalculator.ForgingDimRanges;
            }
            else
            {
                PripuskAccLabel.Text = "Клас точності виливка:";
                PripuskAccCombo.ItemsSource = TechPripuskCalculator.CastingAccClasses;
                PripuskSizeRangeLabel.Text = "Розмір виливка:";
                PripuskSizeRangeCombo.ItemsSource = TechPripuskCalculator.CastingSizeRanges;
            }

            PripuskAccCombo.SelectedIndex = 0;
            PripuskSizeRangeCombo.SelectedIndex = 0;
            RefreshPripuskOpsList();
        }

        private void RefreshPripuskOpsList()
        {
            int blankIdx = Math.Max(0, PripuskBlankCombo.SelectedIndex);
            int subIdx = Math.Max(0, PripuskSubTypeCombo.SelectedIndex);
            int accIdx = Math.Max(0, PripuskAccCombo.SelectedIndex);

            string[] ops = blankIdx switch
            {
                0 => TechPripuskCalculator.RolledOps,
                1 => subIdx == 0 ? TechPripuskCalculator.ForgingOps1 : TechPripuskCalculator.ForgingOps2,
                _ => TechPripuskCalculator.GetCastingOps(subIdx, accIdx)
            };

            _pripuskOps.Clear();
            for (int i = 0; i < ops.Length; i++)
            {
                _pripuskOps.Add(new PripuskOpItem
                {
                    Index = i,
                    Name = ops[i],
                    IsChecked = i == 1 || i == 3 // default sensible pair
                });
            }
        }

        private void CalcPripusk_Click(object sender, RoutedEventArgs e)
        {
            var blank = (BlankType)Math.Max(0, PripuskBlankCombo.SelectedIndex);
            int subIdx = Math.Max(0, PripuskSubTypeCombo.SelectedIndex);
            int accIdx = Math.Max(0, PripuskAccCombo.SelectedIndex);
            int matIdx = Math.Max(0, PripuskMaterialCombo.SelectedIndex);
            int sizeIdx = Math.Max(0, PripuskSizeRangeCombo.SelectedIndex);
            bool twoSided = PripuskSideCombo.SelectedIndex == 0;
            int clampIdx = Math.Max(0, PripuskClampCombo.SelectedIndex);

            double len = ParseD(PripuskLengthBox.Text, 120);
            double minDim = ParseD(PripuskMinDimBox.Text, 45);
            double finalTol = ParseD(PripuskFinalTolBox.Text, 25);

            var selectedOps = new List<int>();
            foreach (var op in _pripuskOps)
                if (op.IsChecked) selectedOps.Add(op.Index);

            var res = TechPripuskCalculator.Calculate(
                blank, subIdx, accIdx, matIdx, sizeIdx,
                twoSided, clampIdx, len, minDim, finalTol, selectedOps);

            _lastPripuskRes = res;
            _lastPripuskTwoSided = twoSided;

            PripuskGrid.ItemsSource = res.Rows;
            PripuskSumMaxText.Text = $"Сумарний припуск max: {res.TotalMaxAllowanceUm:0.##} мкм";
            PripuskSumMinText.Text = $"Сумарний припуск min: {res.TotalMinAllowanceUm:0.##} мкм";
            PripuskWarningText.Text = res.Warning;
            DrawPripuskToleranceScheme();
        }

        private void DrawPripuskToleranceScheme()
        {
            if (PripuskSchemeCanvas == null) return;
            PripuskSchemeCanvas.Children.Clear();
            if (_lastPripuskRes == null || _lastPripuskRes.Rows.Count < 2) return;

            var rows = _lastPripuskRes.Rows;
            int n = rows.Count;

            double upperStep = 24;
            double barTop = 60 + n * 3 * upperStep;
            double barH = 72;
            double lowerStep = 28;
            double totalH = barTop + barH + 50 + (n - 1) * 2 * lowerStep;
            double totalW = 820;

            PripuskSchemeCanvas.Width = totalW;
            PripuskSchemeCanvas.Height = Math.Max(520, totalH);

            double baseLineX = 46;
            double firstBandX = 360;
            double usableSpan = totalW - firstBandX - 60;

            // Compute proportional horizontal band positions
            double bandGap = usableSpan / Math.Max(1, n);
            var bandLeft = new double[n];
            var bandRight = new double[n];

            for (int i = 0; i < n; i++)
            {
                double tolW = Math.Clamp(rows[i].Td * 0.045, 16, bandGap * 0.55);
                bandLeft[i] = firstBandX + i * bandGap;
                bandRight[i] = bandLeft[i] + tolW;
            }

            // Cross-section bar
            var barBg = new Rectangle
            {
                Width = bandRight[n - 1] + 40 - baseLineX,
                Height = barH,
                Stroke = Brushes.Black,
                StrokeThickness = 1.4,
                Fill = Brushes.White
            };
            Canvas.SetLeft(barBg, baseLineX);
            Canvas.SetTop(barBg, barTop);
            PripuskSchemeCanvas.Children.Add(barBg);

            // Hatch brush for tolerance zones
            var hatchBrush = new DrawingBrush
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, 8, 8),
                ViewportUnits = BrushMappingMode.Absolute,
                Drawing = new GeometryDrawing
                {
                    Geometry = new LineGeometry(new Point(0, 8), new Point(8, 0)),
                    Pen = new Pen(new SolidColorBrush(Color.FromRgb(51, 65, 85)), 1.0)
                }
            };

            string zPrefix = _lastPripuskTwoSided ? "2z" : "z";

            // Draw tolerance bands & upper dimension lines
            double curY = barTop - 22;
            for (int i = 0; i < n; i++)
            {
                double xl = bandLeft[i];
                double xr = bandRight[i];

                var band = new Rectangle
                {
                    Width = xr - xl,
                    Height = barH,
                    Fill = hatchBrush,
                    Stroke = Brushes.Black,
                    StrokeThickness = 1.2
                };
                Canvas.SetLeft(band, xl);
                Canvas.SetTop(band, barTop);
                PripuskSchemeCanvas.Children.Add(band);

                // Extension lines upward
                DrawExtLine(PripuskSchemeCanvas, xl, barTop, curY - upperStep * 2 - 10);
                DrawExtLine(PripuskSchemeCanvas, xr, barTop, curY - upperStep * 2 - 10);

                string shortName = rows[i].StepName.Length > 22 ? rows[i].StepName.Substring(0, 22) + "…" : rows[i].StepName;

                // δ (tolerance) between xl and xr
                DrawSchemeDim(PripuskSchemeCanvas, xl, xr, curY, $"δ ({shortName}) = {rows[i].Td:0.#} мкм", baseLineX + 10);
                curY -= upperStep;
                // d_min
                DrawSchemeDim(PripuskSchemeCanvas, baseLineX, xl, curY, $"d_min ({shortName}) = {rows[i].DMinRounded:0.##} мм", baseLineX + 10);
                curY -= upperStep;
                // d_max
                DrawSchemeDim(PripuskSchemeCanvas, baseLineX, xr, curY, $"d_max ({shortName}) = {rows[i].DMax:0.##} мм", baseLineX + 10);
                curY -= upperStep;
            }

            // Left datum vertical line
            DrawExtLine(PripuskSchemeCanvas, baseLineX, barTop + barH, 30);

            // Lower allowance dimension lines (between band i-1 and band i)
            double lowY = barTop + barH + 26;
            for (int i = 1; i < n; i++)
            {
                double prevL = bandLeft[i - 1];
                double prevR = bandRight[i - 1];
                double curL = bandLeft[i];
                double curR = bandRight[i];

                DrawExtLine(PripuskSchemeCanvas, prevL, barTop + barH, lowY + lowerStep + 10);
                DrawExtLine(PripuskSchemeCanvas, prevR, barTop + barH, lowY + lowerStep + 10);
                DrawExtLine(PripuskSchemeCanvas, curL, barTop + barH, lowY + lowerStep + 10);
                DrawExtLine(PripuskSchemeCanvas, curR, barTop + barH, lowY + lowerStep + 10);

                DrawSchemeDim(PripuskSchemeCanvas, prevL, curR, lowY, $"{zPrefix}_max ({rows[i].StepName}) = {rows[i].FinalAllowanceMax} мкм", baseLineX + 10);
                lowY += lowerStep;
                DrawSchemeDim(PripuskSchemeCanvas, prevR, curL, lowY, $"{zPrefix}_min ({rows[i].StepName}) = {rows[i].FinalAllowanceMin} мкм", baseLineX + 10);
                lowY += lowerStep;
            }
        }

        private static void DrawExtLine(Canvas c, double x, double y1, double y2)
        {
            c.Children.Add(new Line
            {
                X1 = x, X2 = x, Y1 = y1, Y2 = y2,
                Stroke = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                StrokeThickness = 0.8
            });
        }

        private static void DrawSchemeDim(Canvas c, double x1, double x2, double y, string label, double labelX)
        {
            var brush = Brushes.Black;
            c.Children.Add(new Line { X1 = x1, X2 = x2, Y1 = y, Y2 = y, Stroke = brush, StrokeThickness = 1.0 });
            // Arrowheads
            c.Children.Add(new Polygon { Points = new PointCollection { new(x1, y), new(x1 + 6, y - 3), new(x1 + 6, y + 3) }, Fill = brush });
            c.Children.Add(new Polygon { Points = new PointCollection { new(x2, y), new(x2 - 6, y - 3), new(x2 - 6, y + 3) }, Fill = brush });

            var tb = new TextBlock
            {
                Text = label,
                FontSize = 11,
                FontFamily = new FontFamily("Segoe UI"),
                Foreground = brush,
                Background = Brushes.White,
                Padding = new Thickness(3, 0, 3, 0)
            };
            Canvas.SetLeft(tb, labelX);
            Canvas.SetTop(tb, y - 16);
            c.Children.Add(tb);
        }

        private void SavePripuskSchemePng_Click(object sender, RoutedEventArgs e)
        {
            if (PripuskSchemeCanvas == null || PripuskSchemeCanvas.Children.Count == 0)
            {
                MessageBox.Show(this, "Спочатку натисніть «Розрахувати припуски».", "Схема", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dlg = new SaveFileDialog
            {
                Title = "Зберегти схему полів припусків і допусків",
                Filter = "PNG Image (*.png)|*.png",
                FileName = "Shema_Pripuskiv.png"
            };
            if (dlg.ShowDialog(this) != true) return;

            PripuskSchemeCanvas.Measure(new Size(PripuskSchemeCanvas.Width, PripuskSchemeCanvas.Height));
            PripuskSchemeCanvas.Arrange(new Rect(new Size(PripuskSchemeCanvas.Width, PripuskSchemeCanvas.Height)));

            var rtb = new RenderTargetBitmap((int)PripuskSchemeCanvas.Width, (int)PripuskSchemeCanvas.Height, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(PripuskSchemeCanvas);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using var fs = File.Create(dlg.FileName);
            enc.Save(fs);
            MessageBox.Show(this, "Схему збережено у PNG.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        #endregion

        #region Tab 2: Виливка (ГОСТ 26645-85)

        private void InitCastingTab()
        {
            foreach (var p in TechCastingCalculator.Processes)
                CastProcessCombo.Items.Add(p.Name);
            CastProcessCombo.SelectedIndex = 8; // Піщані форми

            CastAlloyCombo.ItemsSource = TechCastingCalculator.AlloyTypes;
            CastAlloyCombo.SelectedIndex = 1;

            CastAccClassCombo.Items.Add("Авто");
            for (int c = 3; c <= 13; c++) CastAccClassCombo.Items.Add(c.ToString());
            CastAccClassCombo.SelectedIndex = 0;

            CastSurfCombo.Items.Add("Авто");
            for (int s = 1; s <= 10; s++) CastSurfCombo.Items.Add(s.ToString());
            CastSurfCombo.SelectedIndex = 0;

            CastMassClassCombo.Items.Add("Авто");
            for (int m = 3; m <= 13; m++) CastMassClassCombo.Items.Add(m.ToString());
            CastMassClassCombo.SelectedIndex = 0;

            CastRowCombo.Items.Add("Авто");
            for (int r = 1; r <= 6; r++) CastRowCombo.Items.Add(r.ToString());
            CastRowCombo.SelectedIndex = 0;

            CastFinishCombo.ItemsSource = TechCastingCalculator.FinishTypes;
            CastFinishCombo.SelectedIndex = 1;
        }

        private void CastParam_Changed(object sender, EventArgs e)
        {
            if (_initialized) RecalcCasting();
        }

        private void RecalcCasting()
        {
            int procIdx = Math.Max(0, CastProcessCombo.SelectedIndex);
            int alloyIdx = Math.Max(0, CastAlloyCombo.SelectedIndex);
            double maxDim = ParseD(CastMaxDimBox.Text, 350);
            double mass = ParseD(CastMassBox.Text, 12.5);
            double targetDim = ParseD(CastTargetDimBox.Text, 120);

            int? ovAcc = CastAccClassCombo.SelectedIndex > 0 ? CastAccClassCombo.SelectedIndex + 2 : null;
            int? ovSurf = CastSurfCombo.SelectedIndex > 0 ? CastSurfCombo.SelectedIndex : null;
            int? ovMass = CastMassClassCombo.SelectedIndex > 0 ? CastMassClassCombo.SelectedIndex + 2 : null;
            int? ovRow = CastRowCombo.SelectedIndex > 0 ? CastRowCombo.SelectedIndex : null;

            bool isOuter = CastOuterInnerCombo.SelectedIndex == 0;
            bool twoSided = CastSideCombo.SelectedIndex == 0;
            int finishIdx = Math.Max(0, CastFinishCombo.SelectedIndex);

            var res = TechCastingCalculator.Calculate(
                procIdx, alloyIdx, maxDim, mass,
                ovAcc, ovSurf, ovMass, ovRow, null,
                targetDim, isOuter, twoSided, finishIdx);

            CastKpiBlankDim.Text = $"Розмір виливка: {res.BlankDimensionMm:0.#} мм";
            CastKpiAllow.Text = $"Загальний припуск: {res.TotalAllowanceMm:0.#} мм";
            CastKpiTol.Text = $"Допуск: ±{res.DimToleranceMm / 2.0:0.##} мм";
            CastResultBox.Text = res.Summary;
        }

        #endregion

        #region Tab 3: Поковка (ГОСТ 7505-89)

        private void InitForgingTab()
        {
            ForgSteelCombo.ItemsSource = TechForgingCalculator.SteelGroups;
            ForgSteelCombo.SelectedIndex = 0;

            ForgAccCombo.ItemsSource = TechForgingCalculator.AccuracyClasses;
            ForgAccCombo.SelectedIndex = 3; // T4

            ForgCompCombo.ItemsSource = TechForgingCalculator.ComplexityDegrees;
            ForgCompCombo.SelectedIndex = 1; // C2

            ForgRaCombo.ItemsSource = TechForgingCalculator.RoughnessRaOptions;
            ForgRaCombo.SelectedIndex = 1;
        }

        private void ForgParam_Changed(object sender, EventArgs e)
        {
            if (_initialized) RecalcForging();
        }

        private void RecalcForging()
        {
            double mass = ParseD(ForgMassBox.Text, 4.5);
            int steelIdx = Math.Max(0, ForgSteelCombo.SelectedIndex);
            int accIdx = Math.Max(0, ForgAccCombo.SelectedIndex);
            int compIdx = Math.Max(0, ForgCompCombo.SelectedIndex);
            double dim = ParseD(ForgDimBox.Text, 80);
            bool isOuter = ForgOuterInnerCombo.SelectedIndex == 0;
            bool isLenDiam = ForgCharCombo.SelectedIndex == 0;
            int raIdx = Math.Max(0, ForgRaCombo.SelectedIndex);
            bool twoSided = ForgSideCombo.SelectedIndex == 0;

            var res = TechForgingCalculator.Calculate(
                mass, steelIdx, accIdx, compIdx, dim, isOuter, isLenDiam, raIdx, twoSided);

            ForgKpiIndex.Text = $"Індекс: {res.InitialIndex}";
            ForgKpiDim.Text = $"Розмір поковки: {res.ForgingDimMm:0.#} мм";
            ForgKpiDraft.Text = $"Ухили: {res.OuterDraftDeg:0.#}° / {res.InnerDraftDeg:0.#}°";
            ForgResultBox.Text = res.Summary;
        }

        #endregion

        #region Tab 4: Трудомісткість мехобробки

        private void InitLaborTab()
        {
            foreach (var op in TechLaborCalculator.Operations)
                LaborOpCombo.Items.Add(op.Name);
            LaborOpCombo.SelectedIndex = 0;

            LaborGroupCombo.ItemsSource = TechLaborCalculator.MachineGroups;
            LaborGroupCombo.SelectedIndex = 0;
            RefreshLaborMachines();
        }

        private void LaborOp_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized) return;
            int opIdx = Math.Max(0, LaborOpCombo.SelectedIndex);
            int defGroup = TechLaborCalculator.Operations[opIdx].DefaultMachineGroup;
            if (LaborGroupCombo.SelectedIndex != defGroup)
                LaborGroupCombo.SelectedIndex = defGroup;
            RecalcLabor();
        }

        private void LaborGroup_Changed(object sender, SelectionChangedEventArgs e)
        {
            RefreshLaborMachines();
            if (_initialized) RecalcLabor();
        }

        private void RefreshLaborMachines()
        {
            int g = Math.Max(0, LaborGroupCombo.SelectedIndex);
            var machines = TechLaborCalculator.GetMachinesByGroup(g);
            LaborMachineCombo.ItemsSource = machines;
            LaborMachineCombo.DisplayMemberPath = "Name";
            if (machines.Count > 0)
            {
                LaborMachineCombo.SelectedIndex = 0;
                LaborRateBox.Text = machines[0].HourlyRate.ToString("0.##", CultureInfo.InvariantCulture);
            }
        }

        private void LaborMachine_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (LaborMachineCombo.SelectedItem is MachineInfo m)
                LaborRateBox.Text = m.HourlyRate.ToString("0.##", CultureInfo.InvariantCulture);
            if (_initialized) RecalcLabor();
        }

        private void LaborParam_Changed(object sender, TextChangedEventArgs e)
        {
            if (_initialized) RecalcLabor();
        }

        private void RecalcLabor()
        {
            int opIdx = Math.Max(0, LaborOpCombo.SelectedIndex);
            double rate = ParseD(LaborRateBox.Text, 10.0);
            double len = ParseD(LaborLenBox.Text, 100.0);
            double diam = ParseD(LaborDiamBox.Text, 50.0);
            int passes = Math.Max(1, ParseI(LaborPassesBox.Text, 1));
            int batch = Math.Max(1, ParseI(LaborBatchBox.Text, 500));
            int machines = Math.Max(1, ParseI(LaborMachinesCntBox.Text, 1));
            double fund = ParseD(LaborFundBox.Text, 2000.0);

            var res = TechLaborCalculator.Calculate(opIdx, rate, len, diam, passes, batch, machines, fund);

            LaborKpiTime.Text = $"Штучний час: {res.PieceTimeMin:0.##} хв";
            LaborKpiCost.Text = $"Вартість/шт: {res.CostPerPiece:0.##} у.о.";
            LaborKpiKzo.Text = $"Кзо: {res.Kzo:0.###}";
            LaborResultBox.Text = res.Summary;
        }

        #endregion

        #region Tab 5: Вартість (Собівартість)

        private void InitCostTab()
        {
            CostBlankMethod1.ItemsSource = TechCostCalculator.BlankMethods;
            CostBlankMethod2.ItemsSource = TechCostCalculator.BlankMethods;
            CostBlankMethod1.SelectedIndex = 0; // Прокат
            CostBlankMethod2.SelectedIndex = 7; // Штампування
        }

        private void CostParam_Changed(object sender, EventArgs e)
        {
            if (_initialized) RecalcCost();
        }

        private void RecalcCost()
        {
            int batch = Math.Max(1, ParseI(CostBatchBox.Text, 1000));

            var b1 = new BlankCostVariant
            {
                MethodIdx = Math.Max(0, CostBlankMethod1.SelectedIndex),
                BlankMassKg = ParseD(CostBlankMass1.Text, 6.5),
                PartMassKg = ParseD(CostPartMass1.Text, 3.5),
                BasePricePerTon = ParseD(CostBasePrice1.Text, 32000),
                ScrapPricePerTon = ParseD(CostScrapPrice1.Text, 6500),
                ComplexityGroup = ParseI(CostComp1.Text, 1),
                BatchSize = batch
            };
            var b2 = new BlankCostVariant
            {
                MethodIdx = Math.Max(0, CostBlankMethod2.SelectedIndex),
                BlankMassKg = ParseD(CostBlankMass2.Text, 4.2),
                PartMassKg = ParseD(CostPartMass2.Text, 3.5),
                BasePricePerTon = ParseD(CostBasePrice2.Text, 38000),
                ScrapPricePerTon = ParseD(CostScrapPrice2.Text, 6500),
                ComplexityGroup = ParseI(CostComp2.Text, 2),
                BatchSize = batch
            };

            double c1 = TechCostCalculator.CalcBlankCost(b1);
            double c2 = TechCostCalculator.CalcBlankCost(b2);
            double diffB = Math.Round(c1 - c2, 2);
            CostBlankResultText.Text =
                $"• Варіант 1: {c1:0.##} грн/шт | Варіант 2: {c2:0.##} грн/шт\n" +
                $"• Різниця: {Math.Abs(diffB):0.##} грн/шт (вигідніший {(c1 <= c2 ? "Варіант 1" : "Варіант 2")})\n" +
                $"• Річна економія ({batch} шт): {Math.Abs(diffB) * batch:0.##} грн";

            var o1 = new OpCostVariant
            {
                PieceTimeMin = ParseD(CostOpTime1.Text, 8.5),
                HourlyWage = ParseD(CostOpWage1.Text, 140),
                MachineHourCost = ParseD(CostOpMach1.Text, 220),
                ToolingCost = ParseD(CostOpTool1.Text, 5000),
                BatchSize = batch
            };
            var o2 = new OpCostVariant
            {
                PieceTimeMin = ParseD(CostOpTime2.Text, 4.2),
                HourlyWage = ParseD(CostOpWage2.Text, 160),
                MachineHourCost = ParseD(CostOpMach2.Text, 350),
                ToolingCost = ParseD(CostOpTool2.Text, 28000),
                BatchSize = batch
            };

            double op1 = TechCostCalculator.CalcOpCostPerPiece(o1);
            double op2 = TechCostCalculator.CalcOpCostPerPiece(o2);
            double diffO = Math.Round(op1 - op2, 2);
            CostOpResultText.Text =
                $"• Варіант 1: {op1:0.##} грн/шт | Варіант 2: {op2:0.##} грн/шт\n" +
                $"• Різниця: {Math.Abs(diffO):0.##} грн/шт (вигідніший {(op1 <= op2 ? "Варіант 1" : "Варіант 2")})\n" +
                $"• Річний економічний ефект ({batch} шт): {Math.Abs(diffO) * batch:0.##} грн";
        }

        #endregion

        #region Tab 6: Countersink / Counterbore

        private bool _updatingCsPreset;

        private void InitCountersinkTab()
        {
            CsPresetCombo.ItemsSource = TechCountersinkCalculator.Presets;
            CsPresetCombo.SelectedIndex = 4; // M4
        }

        private void CsPreset_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized || _updatingCsPreset) return;
            if (CsPresetCombo.SelectedItem is not ScrewFastenerPreset preset || preset.Name == "Власний розмір") return;

            _updatingCsPreset = true;
            try
            {
                int typeIdx = CsTypeCombo.SelectedIndex;
                CsHoleDiaBox.Text = preset.ThroughHoleMm.ToString("0.##", CultureInfo.InvariantCulture);
                if (typeIdx == 1) // Counterbore
                {
                    CsOuterDiaBox.Text = preset.CounterboreDiaMm.ToString("0.##", CultureInfo.InvariantCulture);
                    CsExtraDepthBox.Text = preset.CounterboreDepthMm.ToString("0.##", CultureInfo.InvariantCulture);
                }
                else
                {
                    CsOuterDiaBox.Text = preset.CountersinkDiaMm.ToString("0.##", CultureInfo.InvariantCulture);
                }
            }
            finally
            {
                _updatingCsPreset = false;
            }
            RecalcCountersink();
        }

        private void CsAngleQuick_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string val)
                CsAngleBox.Text = val;
        }

        private void CsParam_Changed(object sender, EventArgs e)
        {
            if (!_initialized || _updatingCsPreset) return;
            RecalcCountersink();
        }

        private void CsCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!_initialized) return;
            RecalcCountersink();
        }

        private void RecalcCountersink()
        {
            if (CsTypeCombo == null || CsStatusText == null) return;

            var type = (CountersinkType)Math.Clamp(CsTypeCombo.SelectedIndex, 0, 2);
            if (CsAnglePanel != null)
                CsAnglePanel.Visibility = type == CountersinkType.Counterbore ? Visibility.Collapsed : Visibility.Visible;
            if (CsExtraDepthPanel != null)
                CsExtraDepthPanel.Visibility = type == CountersinkType.Countersink ? Visibility.Collapsed : Visibility.Visible;
            if (CsExtraDepthLabel != null)
                CsExtraDepthLabel.Text = type == CountersinkType.Counterbore
                    ? "Глибина цековки H, мм:"
                    : "Додаткове циліндричне заглиблення h₀, мм:";

            double t = ParseD(CsThicknessBox.Text, 4.0);
            double d = ParseD(CsHoleDiaBox.Text, 4.5);
            double D = ParseD(CsOuterDiaBox.Text, 9.0);
            double alpha = ParseD(CsAngleBox.Text, 90.0);
            double h0 = type == CountersinkType.Countersink ? 0.0 : ParseD(CsExtraDepthBox.Text, type == CountersinkType.Counterbore ? 4.4 : 0.0);

            var res = TechCountersinkCalculator.Calculate(type, t, d, D, alpha, h0);
            CsStatusText.Text = res.StatusText;

            if (res.BreaksThrough)
            {
                CsStatusBanner.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
                CsStatusBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(252, 165, 165));
                CsStatusText.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
            }
            else if (res.IsThinWarning)
            {
                CsStatusBanner.Background = new SolidColorBrush(Color.FromRgb(254, 249, 195));
                CsStatusBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(253, 224, 71));
                CsStatusText.Foreground = new SolidColorBrush(Color.FromRgb(133, 77, 14));
            }
            else
            {
                CsStatusBanner.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231));
                CsStatusBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(134, 239, 172));
                CsStatusText.Foreground = new SolidColorBrush(Color.FromRgb(22, 101, 52));
            }

            CsDetailsText.Text =
                $"• Товщина деталі t:         {res.PlateThicknessMm:0.##} мм\n" +
                $"• Наскрізний отвір d:       Ø{res.ThroughHoleMm:0.##} мм\n" +
                $"• Зовнішній діаметр D:      Ø{res.OuterDiameterMm:0.##} мм\n" +
                (type == CountersinkType.Counterbore
                    ? $"• Глибина цековки H:        {res.TotalCutDepthMm:0.###} мм\n"
                    : $"• Глибина конуса (α={res.AngleDeg:0.#}°): {res.ConeDepthMm:0.###} мм\n" +
                      (res.ExtraDepthMm > 0 ? $"• Циліндричне заглибл. h₀:  {res.ExtraDepthMm:0.###} мм\n" : "") +
                      $"• Загальна глибина вибірки: {res.TotalCutDepthMm:0.###} мм\n") +
                $"• Залишок тіла (стінки):    {res.RemainingBodyMm:0.###} мм ({res.RemainingPercent:0.#}%)\n" +
                $"• Позначення ГОСТ 2.318:    {(type == CountersinkType.Counterbore ? $"Ø{res.ThroughHoleMm:0.##}; цек. Ø{res.OuterDiameterMm:0.##} глиб. {res.TotalCutDepthMm:0.#}" : $"Ø{res.ThroughHoleMm:0.##}; зенк. Ø{res.OuterDiameterMm:0.##}×{res.AngleDeg:0.#}°")}\n" +
                $"• Позначення ISO 15786:     {(type == CountersinkType.Counterbore ? $"Ø{res.ThroughHoleMm:0.##} / ⌴ Ø{res.OuterDiameterMm:0.##} ↓{res.TotalCutDepthMm:0.#}" : $"Ø{res.ThroughHoleMm:0.##} / ⌵ Ø{res.OuterDiameterMm:0.##}×{res.AngleDeg:0.#}°")}";

            DrawCountersinkDiagram(res);
        }

        private void DrawCountersinkDiagram(CountersinkResult res)
        {
            if (CsCanvas == null) return;
            CsCanvas.Children.Clear();
            double cw = CsCanvas.ActualWidth;
            double ch = CsCanvas.ActualHeight;
            if (cw < 120 || ch < 120) return;

            double padX = 50;
            double padY = 36;
            double totalWidthMm = Math.Max(res.OuterDiameterMm * 2.2, res.ThroughHoleMm * 3.0);
            double totalHeightMm = Math.Max(res.PlateThicknessMm, res.TotalCutDepthMm) * 1.15;

            double scale = Math.Min((cw - 2 * padX) / totalWidthMm, (ch - 2 * padY) / totalHeightMm);
            if (scale <= 0) return;

            double cx = cw * 0.5;
            double topY = padY;
            double botY = topY + res.PlateThicknessMm * scale;
            double halfPlateW = (totalWidthMm * 0.5) * scale;
            double halfD = (res.OuterDiameterMm * 0.5) * scale;
            double halfHole = (res.ThroughHoleMm * 0.5) * scale;
            double cutY = topY + Math.Min(res.PlateThicknessMm, res.TotalCutDepthMm) * scale;
            double cylEndY = topY + Math.Min(res.PlateThicknessMm, res.ExtraDepthMm) * scale;

            var metalFill = new SolidColorBrush(Color.FromRgb(203, 213, 225));
            var metalStroke = new SolidColorBrush(Color.FromRgb(51, 65, 85));

            void DrawHalfPlate(bool leftSide)
            {
                double sign = leftSide ? -1 : 1;
                var pts = new PointCollection();
                pts.Add(new Point(cx + sign * halfPlateW, topY));
                pts.Add(new Point(cx + sign * halfD, topY));

                if (res.Type == CountersinkType.Counterbore)
                {
                    pts.Add(new Point(cx + sign * halfD, cutY));
                    if (!res.BreaksThrough)
                    {
                        pts.Add(new Point(cx + sign * halfHole, cutY));
                        pts.Add(new Point(cx + sign * halfHole, botY));
                    }
                    else
                    {
                        pts.Add(new Point(cx + sign * halfD, botY));
                    }
                }
                else
                {
                    if (res.ExtraDepthMm > 0)
                        pts.Add(new Point(cx + sign * halfD, cylEndY));

                    if (!res.BreaksThrough)
                    {
                        pts.Add(new Point(cx + sign * halfHole, cutY));
                        pts.Add(new Point(cx + sign * halfHole, botY));
                    }
                    else
                    {
                        double exitHalf = (res.ExitHoleDiameterMm * 0.5) * scale;
                        pts.Add(new Point(cx + sign * exitHalf, botY));
                    }
                }

                pts.Add(new Point(cx + sign * halfPlateW, botY));

                var poly = new Polygon
                {
                    Points = pts,
                    Fill = metalFill,
                    Stroke = metalStroke,
                    StrokeThickness = 1.5
                };
                CsCanvas.Children.Add(poly);
            }

            DrawHalfPlate(true);
            DrawHalfPlate(false);

            // Centerline
            var centerLine = new Line
            {
                X1 = cx, Y1 = topY - 12, X2 = cx, Y2 = botY + 12,
                Stroke = Brushes.Gray, StrokeThickness = 1,
                StrokeDashArray = new DoubleCollection { 6, 3 }
            };
            CsCanvas.Children.Add(centerLine);

            // Plate thickness dimension on left
            double dimX = cx - halfPlateW - 14;
            DrawDimLine(CsCanvas, dimX, topY, dimX, botY, $"t={res.PlateThicknessMm:0.##}", Brushes.DarkSlateGray);

            // Remaining body highlight on right
            if (!res.BreaksThrough)
            {
                double remX = cx + halfHole + 14;
                var remBrush = res.IsThinWarning ? Brushes.DarkOrange : Brushes.ForestGreen;
                DrawDimLine(CsCanvas, remX, cutY, remX, botY, $"Залишок {res.RemainingBodyMm:0.##} мм", remBrush);
            }
        }

        private static void DrawDimLine(Canvas canvas, double x1, double y1, double x2, double y2, string label, Brush brush)
        {
            canvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = brush, StrokeThickness = 1.5 });
            canvas.Children.Add(new Line { X1 = x1 - 4, Y1 = y1, X2 = x1 + 4, Y2 = y1, Stroke = brush, StrokeThickness = 1.5 });
            canvas.Children.Add(new Line { X1 = x2 - 4, Y1 = y2, X2 = x2 + 4, Y2 = y2, Stroke = brush, StrokeThickness = 1.5 });

            var tb = new TextBlock
            {
                Text = label,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = brush,
                Background = new SolidColorBrush(Color.FromArgb(220, 248, 250, 252)),
                Padding = new Thickness(3, 1, 3, 1)
            };
            Canvas.SetLeft(tb, x1 + 6);
            Canvas.SetTop(tb, (y1 + y2) * 0.5 - 9);
            canvas.Children.Add(tb);
        }

        #endregion

        #region Tab 7: Measured VS Should Be

        private void InitMeasuredVsNominalTab()
        {
            PopulateMvnSubModes();
        }

        private void MvnCategory_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized) return;
            PopulateMvnSubModes();
            RecalcMeasuredVsNominal();
        }

        private void PopulateMvnSubModes()
        {
            if (MvnCategoryCombo == null || MvnSubModeCombo == null) return;
            int cat = MvnCategoryCombo.SelectedIndex;
            MvnSubModeCombo.Items.Clear();

            if (cat == 0) // Hole
            {
                MvnSubModeLabel.Text = "Тип отвору:";
                MvnSubModeCombo.Items.Add("Усі (під різьбу, кріплення, свердло)");
                MvnSubModeCombo.Items.Add("Отвір під нарізання різьби");
                MvnSubModeCombo.Items.Add("Вільний отвір під болт (DIN EN 20273)");
            }
            else if (cat == 1) // Thread
            {
                MvnSubModeLabel.Text = "Що виміряно:";
                MvnSubModeCombo.Items.Add("Зовнішній діаметр різьби (болт/вал)");
                MvnSubModeCombo.Items.Add("Внутрішній діаметр отвору під різьбу");
            }
            else // Sheet metal
            {
                MvnSubModeLabel.Text = "Тип прокату / матеріалу:";
                MvnSubModeCombo.Items.Add("Холоднокатана сталь (EN 10131)");
                MvnSubModeCombo.Items.Add("Гарячокатана сталь (EN 10051)");
                MvnSubModeCombo.Items.Add("Нержавійка (EN 10088-2)");
                MvnSubModeCombo.Items.Add("Алюміній");
                MvnSubModeCombo.Items.Add("Оцинкована сталь (+~0.03 мм цинку)");
            }
            MvnSubModeCombo.SelectedIndex = 0;
        }

        private void MvnInput_Changed(object sender, EventArgs e)
        {
            if (!_initialized) return;
            RecalcMeasuredVsNominal();
        }

        private void RecalcMeasuredVsNominal()
        {
            if (MvnCategoryCombo == null || MvnMeasuredBox == null || MvnGrid == null) return;

            double measured = ParseD(MvnMeasuredBox.Text, 0);
            if (measured <= 0)
            {
                MvnGrid.ItemsSource = null;
                MvnBestText.Text = "Введіть коректний виміряний розмір (> 0 мм).";
                return;
            }

            int cat = MvnCategoryCombo.SelectedIndex;
            int sub = Math.Max(0, MvnSubModeCombo.SelectedIndex);

            List<MeasuredMatchRow> rows = cat switch
            {
                0 => TechMeasuredVsNominal.AnalyzeHole(measured, sub),
                1 => TechMeasuredVsNominal.AnalyzeThread(measured, sub == 1),
                _ => TechMeasuredVsNominal.AnalyzeSheetMetal(measured, sub)
            };

            MvnGrid.ItemsSource = rows;
            if (rows.Count > 0)
            {
                var best = rows[0];
                MvnBestText.Text =
                    $"Я наміряв: {measured:0.###} мм\n" +
                    $"Має бути:  {best.ShouldBeText} ({best.StandardName})\n" +
                    $"Різниця:   {best.DeltaText}\n" +
                    $"Висновок:  {best.Verdict}";
            }
            else
            {
                MvnBestText.Text = "Збігів не знайдено.";
            }
        }

        #endregion

        #region Tabs 8-10: Part Code, Bearings, Anchors

        private bool _updatingCodePreset;

        private void InitWorkshopTabs()
        {
            if (CodePresetCombo != null)
            {
                CodePresetCombo.ItemsSource = PartCodeBuilder.Presets;
                CodePresetCombo.SelectedIndex = 0;
            }
        }

        private void CodePreset_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized || _updatingCodePreset) return;
            if (CodePresetCombo.SelectedItem is not PartProcessPreset p) return;
            _updatingCodePreset = true;
            try
            {
                CodeEskdBox.Text = p.EskdClassCode;
                CodeTechBox.Text = p.TechCode;
                CodeTitleBox.Text = p.DefaultTitle;
            }
            finally
            {
                _updatingCodePreset = false;
            }
            RecalcCode();
        }

        private void CodeParam_Changed(object sender, EventArgs e)
        {
            if (!_initialized || _updatingCodePreset) return;
            RecalcCode();
        }

        private void RecalcCode()
        {
            if (CodeResultBox == null || CodeStdCombo == null) return;
            var std = (PartCodeStandard)Math.Clamp(CodeStdCombo.SelectedIndex, 0, 2);
            int seq = ParseI(CodeSeqBox.Text, 1);
            CodeResultBox.Text = PartCodeBuilder.BuildCode(
                std,
                CodeOrgBox.Text,
                CodeEskdBox.Text,
                CodeTechBox.Text,
                seq,
                CodeVarBox.Text,
                CodeMatBox.Text,
                CodeTitleBox.Text);
        }

        private void CodeCopy_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(CodeResultBox?.Text ?? "");
        }

        private void CodeNext_Click(object sender, RoutedEventArgs e)
        {
            string cur = CodeResultBox?.Text ?? "";
            if (!string.IsNullOrWhiteSpace(cur))
            {
                CodeHistoryBox.AppendText(cur + Environment.NewLine);
                CodeHistoryBox.ScrollToEnd();
            }
            int next = ParseI(CodeSeqBox.Text, 1) + 1;
            CodeSeqBox.Text = next.ToString("D3");
        }

        private void BearFilter_Changed(object sender, TextChangedEventArgs e)
        {
            if (!_initialized) return;
            RecalcBearings();
        }

        private void BearShowAll_Click(object sender, RoutedEventArgs e)
        {
            BearCodeBox.Text = "";
            BearBoreBox.Text = "";
            BearOuterBox.Text = "";
            RecalcBearings();
        }

        private void RecalcBearings()
        {
            if (BearGrid == null) return;
            double? d = double.TryParse(BearBoreBox.Text?.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double dv) && dv > 0 ? dv : null;
            double? D = double.TryParse(BearOuterBox.Text?.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double Dv) && Dv > 0 ? Dv : null;
            BearGrid.ItemsSource = BearingCatalog.Search(BearCodeBox.Text, d, D);
        }

        private void AnchorParam_Changed(object sender, EventArgs e)
        {
            if (!_initialized) return;
            RecalcAnchors();
        }

        private void RecalcAnchors()
        {
            if (AnchorGrid == null || AnchorTypeCombo == null) return;
            var type = (AnchorType)Math.Clamp(AnchorTypeCombo.SelectedIndex, 0, 4);
            double plateT = ParseD(AnchorPlateBox.Text, 8.0);
            AnchorGrid.ItemsSource = AnchorCalculator.Calculate(type, plateT);
        }

        #endregion
    }
}
