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
    public partial class FloorCabinetWindow : Window
    {
        private readonly List<NicheGroup> _groups;
        private readonly List<NicheDetailRow> _nicheRows;
        private readonly Settings _settings;
        private bool _isInitialized = false;

        public FloorCabinetWindow() : this(null, null, null, -1, null)
        {
        }

        public FloorCabinetWindow(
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

            // Populate meter counts (1 to 16)
            for (int i = 1; i <= 16; i++)
            {
                MeterCountCombo.Items.Add($"{i} шт");
            }
            MeterCountCombo.SelectedIndex = 7; // 8 meters by default

            // Populate column options (1 to 5 columns)
            MeterColsCombo.Items.Add("1 колонка (вертикально)");
            MeterColsCombo.Items.Add("2 колонки");
            MeterColsCombo.Items.Add("3 колонки");
            MeterColsCombo.Items.Add("4 колонки");
            MeterColsCombo.Items.Add("5 колонок");
            MeterColsCombo.SelectedIndex = 2; // 3 columns by default

            // Populate Project / Niche link combo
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
                ProjectSummaryBtn.Visibility = Visibility.Visible;
                ProjectLinkCountBadge.Text = $"В проекті: {_groups.Count} груп ({_groups.Sum(g => g.Niches.Count)} ніш)";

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
            else
            {
                ProjectSummaryBtn.Visibility = Visibility.Collapsed;
                ProjectLinkCountBadge.Text = "";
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

                double flange = (g.TrimW - g.BoxW) / 2.0;
                if (flange > 0)
                    FlangeWidthBox.Text = flange.ToString("0", CultureInfo.InvariantCulture);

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

        private void PresetFourZoneShield_Click(object sender, RoutedEventArgs e)
        {
            _isInitialized = false;
            CabinetWBox.Text = "900";
            CabinetHBox.Text = "1300";
            FlangeWidthBox.Text = "0";
            HasTopDoorCheck.IsChecked = true;
            TopDoorHBox.Text = "172";
            HasRiserDoorCheck.IsChecked = true;
            RiserDoorWBox.Text = "200";
            RiserRightRadio.IsChecked = true;
            HasPowerChannelCheck.IsChecked = true;
            PowerChannelWBox.Text = "200";
            _isInitialized = true;
            UpdateAll();
        }

        private void ParamChanged(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            UpdateAll();
        }

        private void MeterCount_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            UpdateAll();
        }

        #region Component Presets

        private void MeterPreset_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized || MeterPresetCombo == null) return;
            int idx = MeterPresetCombo.SelectedIndex;
            switch (idx)
            {
                case 0: // AD11A.1-7-1
                    MeterBodyWBox.Text = "127";
                    MeterBodyHBox.Text = "213";
                    MeterBodyDBox.Text = "62";
                    break;
                case 1: // НІК 2102 / 2104
                    MeterBodyWBox.Text = "120";
                    MeterBodyHBox.Text = "185";
                    MeterBodyDBox.Text = "65";
                    break;
                case 2: // MTX 1A10
                    MeterBodyWBox.Text = "130";
                    MeterBodyHBox.Text = "210";
                    MeterBodyDBox.Text = "70";
                    break;
                case 3: // СЕ 102
                    MeterBodyWBox.Text = "115";
                    MeterBodyHBox.Text = "175";
                    MeterBodyDBox.Text = "60";
                    break;
                case 4: // Власний
                    break;
            }
            UpdateAll();
        }

        private void CutoutPreset_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized || CutoutPresetCombo == null) return;
            int idx = CutoutPresetCombo.SelectedIndex;
            switch (idx)
            {
                case 0: // 90 x 70
                    CutoutWBox.Text = "90";
                    CutoutHBox.Text = "70";
                    break;
                case 1: // 100 x 80
                    CutoutWBox.Text = "100";
                    CutoutHBox.Text = "80";
                    break;
                case 2: // 80 x 60
                    CutoutWBox.Text = "80";
                    CutoutHBox.Text = "60";
                    break;
                case 3: // Власний
                    break;
            }
            UpdateAll();
        }

        private void GlassPreset_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized || GlassPresetCombo == null) return;
            int idx = GlassPresetCombo.SelectedIndex;
            switch (idx)
            {
                case 0: // 130 x 110 (20 mm overlap)
                    GlassWBox.Text = "130";
                    GlassHBox.Text = "110";
                    GlassThicknessBox.Text = "4.0";
                    break;
                case 1: // 120 x 100 (15 mm overlap)
                    GlassWBox.Text = "120";
                    GlassHBox.Text = "100";
                    GlassThicknessBox.Text = "4.0";
                    break;
                case 2: // 140 x 120 (25 mm overlap)
                    GlassWBox.Text = "140";
                    GlassHBox.Text = "120";
                    GlassThicknessBox.Text = "4.0";
                    break;
                case 3: // Власний
                    break;
            }
            UpdateAll();
        }

        private void AutoFitGaps_Click(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            var cfg = ReadConfig();
            var bom = cfg.Calculate();

            var (gapX, gapY, fits) = cfg.CalculateAutoFitGaps(bom.MainDoorW, bom.MainDoorH);

            GridGapXBox.Text = gapX.ToString("0.#", CultureInfo.InvariantCulture);
            GridGapYBox.Text = gapY.ToString("0.#", CultureInfo.InvariantCulture);
            AutoDistributeCheck.IsChecked = false; // set explicit values so user can see and adjust them

            UpdateAll();

            if (!fits)
            {
                MessageBox.Show(
                    $"Увага: навіть з нульовими зазорами отвори ({cfg.MeterColumns} кол. × {cfg.CutoutW:0} мм = {cfg.MeterColumns * cfg.CutoutW:0} мм) " +
                    $"перевищують доступну зону дверей ({bom.GridMaxAllowedW:0} мм).\nЗменшіть кількість колонок або збільшіть габарити шафи.",
                    "Розкладка сітки",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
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

        #endregion

        private static double ParseDouble(string text, double fallback)
        {
            if (string.IsNullOrWhiteSpace(text)) return fallback;
            if (double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var v))
                return v;
            return fallback;
        }

        private CabinetConfig ReadConfig()
        {
            var cfg = new CabinetConfig();

            cfg.CabinetW = ParseDouble(CabinetWBox.Text, cfg.CabinetW);
            cfg.CabinetH = ParseDouble(CabinetHBox.Text, cfg.CabinetH);
            cfg.CabinetDepth = ParseDouble(CabinetDepthBox.Text, cfg.CabinetDepth);
            cfg.FlangeWidth = ParseDouble(FlangeWidthBox.Text, cfg.FlangeWidth);
            cfg.DoorClearance = ParseDouble(DoorClearanceBox.Text, cfg.DoorClearance);

            // Compartments
            cfg.HasTopDoor = HasTopDoorCheck.IsChecked == true;
            cfg.TopDoorH = ParseDouble(TopDoorHBox.Text, cfg.TopDoorH);

            cfg.HasRiserDoor = HasRiserDoorCheck.IsChecked == true;
            cfg.RiserDoorW = ParseDouble(RiserDoorWBox.Text, cfg.RiserDoorW);
            cfg.RiserIsOnRight = RiserRightRadio.IsChecked == true;

            cfg.HasPowerChannelDoor = HasPowerChannelCheck != null && HasPowerChannelCheck.IsChecked == true;
            if (PowerChannelWBox != null)
                cfg.PowerChannelW = ParseDouble(PowerChannelWBox.Text, cfg.PowerChannelW);

            // Sheet metal thickness & K-factor
            cfg.DoorThicknessMm = ParseDouble(DoorThicknessBox.Text, cfg.DoorThicknessMm);
            cfg.BodyThicknessMm = ParseDouble(BodyThicknessBox.Text, cfg.BodyThicknessMm);
            cfg.KFactor = ParseDouble(KFactorBox.Text, cfg.KFactor);
            cfg.InsideBendRadiusMm = ParseDouble(BendRadiusBox.Text, cfg.InsideBendRadiusMm);

            // Meter model & physical body
            if (MeterPresetCombo != null && MeterPresetCombo.SelectedItem is ComboBoxItem cbi)
            {
                string header = cbi.Content?.ToString() ?? "";
                cfg.MeterModelName = header.Contains("(") ? header.Substring(0, header.IndexOf('(')).Trim() : header;
            }
            cfg.MeterBodyW = ParseDouble(MeterBodyWBox.Text, 127.0);
            cfg.MeterBodyH = ParseDouble(MeterBodyHBox.Text, 213.0);
            cfg.MeterBodyDepth = ParseDouble(MeterBodyDBox.Text, 62.0);

            // Cutout
            cfg.CutoutW = ParseDouble(CutoutWBox.Text, 90.0);
            cfg.CutoutH = ParseDouble(CutoutHBox.Text, 70.0);

            // Glass
            cfg.GlassW = ParseDouble(GlassWBox.Text, 130.0);
            cfg.GlassH = ParseDouble(GlassHBox.Text, 110.0);
            cfg.GlassThicknessMm = ParseDouble(GlassThicknessBox.Text, 4.0);

            // Individual door locks ("яка буде")
            // 1. Top door
            if (TopDoorLockTypeCombo != null)
            {
                cfg.TopDoorLockType = TopDoorLockTypeCombo.SelectedIndex switch
                {
                    0 => CabinetLockType.CamTriangle,
                    1 => CabinetLockType.CamKeyed,
                    2 => CabinetLockType.CamSlotted,
                    3 => CabinetLockType.MagneticLatch,
                    4 => CabinetLockType.None,
                    _ => CabinetLockType.CamTriangle
                };
            }
            if (TopDoorLockCountCombo != null)
            {
                cfg.TopDoorLockCount = TopDoorLockCountCombo.SelectedIndex switch
                {
                    0 => 1,
                    1 => 2,
                    2 => 0,
                    _ => 1
                };
            }

            // 2. Main door
            if (MainDoorLockTypeCombo != null)
            {
                cfg.MainDoorLockType = MainDoorLockTypeCombo.SelectedIndex switch
                {
                    0 => CabinetLockType.CamKeyed,
                    1 => CabinetLockType.CamTriangle,
                    2 => CabinetLockType.CamSlotted,
                    _ => CabinetLockType.CamKeyed
                };
            }
            cfg.LockPlacementMode = LockPlacementCombo?.SelectedIndex >= 0 ? LockPlacementCombo.SelectedIndex : 0;
            cfg.MainDoorLockCount = (cfg.LockPlacementMode == 1) ? 2 : 1;
            cfg.LockEdgeOffsetMm = ParseDouble(LockEdgeOffsetBox.Text, 25.0);
            cfg.LockVerticalOffsetMm = ParseDouble(LockVerticalOffsetBox.Text, 150.0);

            // 3. Riser door
            if (RiserDoorLockTypeCombo != null)
            {
                cfg.RiserDoorLockType = RiserDoorLockTypeCombo.SelectedIndex switch
                {
                    0 => CabinetLockType.CamKeyed,
                    1 => CabinetLockType.CamTriangle,
                    2 => CabinetLockType.CamSlotted,
                    3 => CabinetLockType.None,
                    _ => CabinetLockType.CamKeyed
                };
            }
            if (RiserDoorLockCountCombo != null)
            {
                cfg.RiserDoorLockCount = RiserDoorLockCountCombo.SelectedIndex switch
                {
                    0 => 1,
                    1 => 2,
                    2 => 0,
                    _ => 1
                };
            }

            // Meter layout & gaps
            cfg.MeterCount = MeterCountCombo?.SelectedIndex >= 0 ? MeterCountCombo.SelectedIndex + 1 : 8;
            cfg.MeterColumns = MeterColsCombo?.SelectedIndex >= 0 ? MeterColsCombo.SelectedIndex + 1 : 3;
            cfg.FillByColumns = FillOrderCombo != null && FillOrderCombo.SelectedIndex == 1;

            cfg.GridGapX = ParseDouble(GridGapXBox.Text, 40.0);
            cfg.GridGapY = ParseDouble(GridGapYBox.Text, 45.0);
            cfg.AutoDistributeGrid = AutoDistributeCheck.IsChecked == true;

            cfg.MarginTop = ParseDouble(MarginTopBox.Text, 40.0);
            cfg.MarginBottom = ParseDouble(MarginBottomBox.Text, 50.0);
            cfg.MarginSides = ParseDouble(MarginSidesBox.Text, 35.0);

            cfg.TapeMarginMm = ParseDouble(TapeMarginBox.Text, 20.0);
            cfg.TapeRollLengthM = ParseDouble(TapeRollBox.Text, 33.0);

            if (int.TryParse(BatchCountBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var bc) && bc > 0)
                cfg.BatchCount = bc;
            else
                cfg.BatchCount = 1;

            if (ProjectLinkCombo.SelectedIndex > 0 && ProjectLinkCombo.SelectedItem != null)
            {
                cfg.LinkedItemName = ProjectLinkCombo.SelectedItem.ToString();
            }

            return cfg;
        }

        private void UpdateAll()
        {
            if (!_isInitialized) return;

            var cfg = ReadConfig();
            var bom = cfg.Calculate();

            // Visibility of compartment sub-panels
            if (TopDoorPanel != null) TopDoorPanel.Visibility = cfg.HasTopDoor ? Visibility.Visible : Visibility.Collapsed;
            if (RiserDoorPanel != null) RiserDoorPanel.Visibility = cfg.HasRiserDoor ? Visibility.Visible : Visibility.Collapsed;
            if (PowerChannelPanel != null) PowerChannelPanel.Visibility = cfg.HasPowerChannelDoor ? Visibility.Visible : Visibility.Collapsed;

            // Single cabinet KPI badges
            KpiTapeText.Text = $"{bom.TotalTapeM:0.00} пог. м";
            KpiRollsText.Text = $"{bom.TapeRollsNeeded:0} рул. (по {cfg.TapeRollLengthM:0} м)";

            KpiGlassText.Text = $"{cfg.MeterCount} шт";
            KpiGlassAreaText.Text = $"{bom.GlassAreaSqM:0.000} м² ({cfg.GlassW:0}×{cfg.GlassH:0} мм)";

            // Batch KPI
            KpiBatchHeader.Text = $"📦 Разом на партію ({bom.BatchCount} шаф):";
            KpiBatchMetersTotal.Text = $"{bom.BatchMeterCount} точок обліку";
            KpiBatchTapeText.Text = $"• Стрічка: {bom.BatchTotalTapeM:0.00} пог. м ({bom.BatchTapeRollsNeeded:0} рул. по {cfg.TapeRollLengthM:0} м)";
            KpiBatchGlassText.Text = $"• Скло {cfg.GlassW:0}×{cfg.GlassH:0}: {bom.BatchGlassCount} шт ({bom.BatchGlassAreaSqM:0.000} м²)";
            KpiBatchHwText.Text = $"• Фурнітура: {bom.BatchLocksCount} замків, {bom.BatchHingesCount} завіс";
            KpiBatchWeightText.Text = $"• Метал на партію: ~{bom.BatchTotalWeightKg:0.#} кг";

            // Sheet metal flat pattern & weight info
            BlankMainDoorText.Text = $"• Двері обліку (лист {cfg.DoorThicknessMm:0.##} мм): розгортка {bom.MainDoorBlankW:0} × {bom.MainDoorBlankH:0} мм (~{bom.MainDoorWeightKg:0.##} кг)";
            BendingInfoText.Text = $"• K-фактор: {cfg.KFactor:0.##} (R = {cfg.InsideBendRadiusMm:0.#} мм) | BA = {bom.DoorBendAllowanceMm:0.##} мм | BD = {bom.DoorBendDeductionMm:0.##} мм";
            WeightSummaryText.Text = $"• Вага 1 шафи: двері ~{bom.TotalDoorsWeightKg:0.#} кг, корпус ~{bom.BodyWeightKg:0.#} кг, разом ~{bom.TotalEnclosureWeightKg:0.#} кг";

            // Doors results
            TopDoorResultText.Text = cfg.HasTopDoor ? $"• Верхні (автомати): {bom.TopDoorW:0} × {bom.TopDoorH:0} мм" : "• Верхній відсік: вимкнено";
            MainDoorResultText.Text = $"• Облік (лічильники): {bom.MainDoorW:0} × {bom.MainDoorH:0} мм";
            RiserDoorResultText.Text = cfg.HasRiserDoor ? $"• Стоякові (слабкострумка): {bom.RiserW:0} × {bom.RiserH:0} мм" : "• Стояковий відсік: вимкнено";

            // Element dimensions & glass overlap badge
            GlassOverlapBadge.Text = $"Напуск скла на метал: {bom.GlassOverlapX:0.#} мм з боків, {bom.GlassOverlapY:0.#} мм зверху/знизу";
            MeterModelResultText.Text = $"• Лічильник: {cfg.MeterModelName} ({bom.MeterBodyW:0} × {bom.MeterBodyH:0} × {bom.MeterBodyDepth:0} мм)";
            WindowCutoutResultText.Text = $"• Отвір у дверях: {bom.CutoutW:0} × {bom.CutoutH:0} мм";
            GlassResultText.Text = $"• Оглядове скло: {bom.GlassW:0} × {bom.GlassH:0} × {bom.GlassThicknessMm:0.#} мм ({cfg.MeterCount} шт./шафу)";
            OverlapResultText.Text = $"• Напуск скла на метал: по {bom.GlassOverlapX:0.#} мм (Ш) та {bom.GlassOverlapY:0.#} мм (В)";
            GridResultText.Text = $"• Габарит сітки: {bom.GridW:0} × {bom.GridH:0} мм (макс. {bom.GridMaxAllowedW:0} × {bom.GridMaxAllowedH:0})";
            GridGapsResultText.Text = $"• Зазори: {bom.EffectiveGapX:0.#} мм (Г) × {bom.EffectiveGapY:0.#} мм (В) {(cfg.AutoDistributeGrid ? "(авто)" : "(ручний)")}";
            TapePerWindowText.Text = $"• Скотч на 1 скло: {bom.TapePerWindowMm:0} мм (периметр {2 * (bom.GlassW + bom.GlassH):0} + {cfg.TapeMarginMm:0})";

            // Grid size info label
            GridSizeInfoText.Text = $"Сітка: {bom.GridW:0} × {bom.GridH:0} мм (доступно: {bom.GridMaxAllowedW:0} × {bom.GridMaxAllowedH:0} мм)";

            // Per-door lock summaries
            TopDoorLockSummaryText.Text = cfg.HasTopDoor
                ? $"• Верхній відсік: {CabinetConfig.GetLockTypeName(cfg.TopDoorLockType)} ({bom.TopDoorLockPositions.Count} шт)"
                : "• Верхній відсік: вимкнено";
            MainDoorLockSummaryText.Text = $"• Двері обліку: {CabinetConfig.GetLockTypeName(cfg.MainDoorLockType)} ({bom.MainDoorLockPositions.Count} шт)";
            RiserDoorLockSummaryText.Text = cfg.HasRiserDoor
                ? $"• Стояк: {CabinetConfig.GetLockTypeName(cfg.RiserDoorLockType)} ({bom.RiserDoorLockPositions.Count} шт)"
                : "• Стояковий відсік: вимкнено";

            LocksResultText.Text = $"• Всього замків: {bom.LocksCount} шт/шафу (на партію: {bom.BatchLocksCount} шт)";
            HingesResultText.Text = $"• Петлі: {bom.HingesCount} шт/шафу (на партію: {bom.BatchHingesCount} шт)";

            // Grid overflow warning
            if (bom.GridExceedsDoor)
            {
                GridWarningBorder.Visibility = Visibility.Visible;
                GridWarningText.Text = $"⚠️ Сітка віконець ({bom.GridW:0}×{bom.GridH:0} мм) виходить за межі дверцят (+{bom.GridOverflowW:0} мм Ш, +{bom.GridOverflowH:0} мм В)! Натисніть кнопку «⚡ Вписати зазори» або зменшіть колонки.";
            }
            else
            {
                GridWarningBorder.Visibility = Visibility.Collapsed;
            }

            // Collision warning (glass overlap or meter vertical pitch collision)
            if (bom.GlassOverlapCollision || bom.MeterPitchCollision)
            {
                CollisionWarningBorder.Visibility = Visibility.Visible;
                var sbWarn = new StringBuilder();
                if (bom.GlassOverlapCollision) sbWarn.AppendLine(bom.GlassCollisionMessage);
                if (bom.MeterPitchCollision) sbWarn.AppendLine(bom.MeterPitchMessage);
                CollisionWarningText.Text = sbWarn.ToString().TrimEnd();
            }
            else
            {
                CollisionWarningBorder.Visibility = Visibility.Collapsed;
            }

            // Subtitle
            DiagramSubTitle.Text = $" ({cfg.CabinetW:0} × {cfg.CabinetH:0} × {cfg.CabinetDepth:0} мм, партія: {bom.BatchCount} шт)";

            // Full specification
            BomTextBox.Text = bom.GenerateSpecificationText(cfg);

            // Redraw diagram
            DrawCabinetDiagram(cfg, bom);
        }

        private void DrawCabinetDiagram(CabinetConfig cfg, CabinetBOM bom)
        {
            CabinetCanvas.Children.Clear();

            double containerW = CanvasContainer.ActualWidth;
            double containerH = CanvasContainer.ActualHeight;
            if (containerW < 50 || containerH < 50) return;

            // Margins for dimension callouts
            double marginX = 55;
            double marginY = 55;
            double availW = containerW - marginX * 2;
            double availH = containerH - marginY * 2;

            double scale = Math.Min(availW / cfg.CabinetW, availH / cfg.CabinetH);
            if (scale <= 0) return;

            double originX = marginX + (availW - cfg.CabinetW * scale) / 2.0;
            double originY = marginY + (availH - cfg.CabinetH * scale) / 2.0;

            // 1. Draw outer flange (trim)
            var outerFlange = new Rectangle
            {
                Width = cfg.CabinetW * scale,
                Height = cfg.CabinetH * scale,
                Fill = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)), // Metal trim grey
                Stroke = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                StrokeThickness = 2.0
            };
            Canvas.SetLeft(outerFlange, originX);
            Canvas.SetTop(outerFlange, originY);
            CabinetCanvas.Children.Add(outerFlange);

            // 45-degree mitre corner lines for trim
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
                Fill = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)), // Dark frame interior
                Stroke = new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A)),
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(innerBack, innerX);
            Canvas.SetTop(innerBack, innerY);
            CabinetCanvas.Children.Add(innerBack);

            // 3. Doors positioning
            double leftSectionW = cfg.HasRiserDoor ? (bom.InnerFrameW - cfg.RiserDoorW) : bom.InnerFrameW;
            double riserLeft = cfg.RiserIsOnRight ? (innerX + leftSectionW * scale) : innerX;
            double modularLeft = cfg.RiserIsOnRight ? innerX : (innerX + cfg.RiserDoorW * scale);

            // Riser door (full height)
            if (cfg.HasRiserDoor)
            {
                double rDoorX = riserLeft + cfg.DoorClearance * scale;
                double rDoorY = innerY + cfg.DoorClearance * scale;
                double rDoorW = bom.RiserW * scale;
                double rDoorH = bom.RiserH * scale;

                var rDoor = CreateDoorRect(rDoorW, rDoorH);
                Canvas.SetLeft(rDoor, rDoorX);
                Canvas.SetTop(rDoor, rDoorY);
                CabinetCanvas.Children.Add(rDoor);

                // Label
                AddDoorLabel(rDoorX + rDoorW / 2.0, rDoorY + 30 * scale, "Стояк (слабкострумка)");

                // Locks on Riser door (styled per user selection)
                foreach (var pos in bom.RiserDoorLockPositions)
                {
                    AddStyledLockIcon(rDoorX + pos.X * scale, rDoorY + pos.Y * scale, cfg.RiserDoorLockType);
                }
            }

            // Top door (modular / breakers)
            double topDoorH_mm = cfg.HasTopDoor ? cfg.TopDoorH : 0;
            if (cfg.HasTopDoor)
            {
                double tDoorX = modularLeft + cfg.DoorClearance * scale;
                double tDoorY = innerY + cfg.DoorClearance * scale;
                double tDoorW = bom.TopDoorW * scale;
                double tDoorH = bom.TopDoorH * scale;

                var tDoor = CreateDoorRect(tDoorW, tDoorH);
                Canvas.SetLeft(tDoor, tDoorX);
                Canvas.SetTop(tDoor, tDoorY);
                CabinetCanvas.Children.Add(tDoor);

                // Label
                AddDoorLabel(tDoorX + tDoorW / 2.0, tDoorY + tDoorH / 2.0 - 10, "Відсік автоматики");

                // Locks on Top door (styled per user selection)
                foreach (var pos in bom.TopDoorLockPositions)
                {
                    AddStyledLockIcon(tDoorX + pos.X * scale, tDoorY + pos.Y * scale, cfg.TopDoorLockType);
                }
            }

            // Power channel door (Силовий канал, left of MainDoor, below TopDoor)
            double powerOffsetMm = cfg.HasPowerChannelDoor ? cfg.PowerChannelW : 0;
            if (cfg.HasPowerChannelDoor)
            {
                double pDoorX = modularLeft + cfg.DoorClearance * scale;
                double pDoorY = innerY + (topDoorH_mm + cfg.DoorClearance) * scale;
                double pDoorW = bom.PowerChannelW * scale;
                double pDoorH = bom.PowerChannelH * scale;

                var pDoor = CreateDoorRect(pDoorW, pDoorH);
                Canvas.SetLeft(pDoor, pDoorX);
                Canvas.SetTop(pDoor, pDoorY);
                CabinetCanvas.Children.Add(pDoor);

                AddDoorLabel(pDoorX + pDoorW / 2.0, pDoorY + pDoorH / 2.0 - 10, "Силовий\nканал");

                foreach (var pos in bom.PowerChannelLockPositions)
                    AddStyledLockIcon(pDoorX + pos.X * scale, pDoorY + pos.Y * scale, cfg.PowerChannelLockType);
            }

            // Main Metering door (bottom section)
            double mDoorX = modularLeft + (powerOffsetMm + cfg.DoorClearance) * scale;
            double mDoorY = innerY + (topDoorH_mm + cfg.DoorClearance) * scale;
            double mDoorW = bom.MainDoorW * scale;
            double mDoorH = bom.MainDoorH * scale;

            var mDoor = CreateDoorRect(mDoorW, mDoorH);
            Canvas.SetLeft(mDoor, mDoorX);
            Canvas.SetTop(mDoor, mDoorY);
            CabinetCanvas.Children.Add(mDoor);

            // Locks on Main door (styled per user selection)
            foreach (var pos in bom.MainDoorLockPositions)
            {
                AddStyledLockIcon(mDoorX + pos.X * scale, mDoorY + pos.Y * scale, cfg.MainDoorLockType);
            }

            // Highlight Door Gap lines with signature green line from user CAD render
            if (cfg.HasRiserDoor)
            {
                double sepX = cfg.RiserIsOnRight ? (innerX + leftSectionW * scale) : (innerX + cfg.RiserDoorW * scale);
                AddGapLine(sepX, innerY, sepX, innerY + innerH, cfg.DoorClearance * scale);
            }
            if (cfg.HasTopDoor)
            {
                double sepY = innerY + cfg.TopDoorH * scale;
                AddGapLine(modularLeft, sepY, modularLeft + leftSectionW * scale, sepY, cfg.DoorClearance * scale);
            }
            if (cfg.HasPowerChannelDoor)
            {
                double pSepX = modularLeft + cfg.PowerChannelW * scale;
                double pSepTop = innerY + topDoorH_mm * scale;
                AddGapLine(pSepX, pSepTop, pSepX, innerY + innerH, cfg.DoorClearance * scale);
            }

            // 4. Windows, Glass, and Meters on the Main Door with BOUNDARY CLIPPING
            DrawInspectionWindows(mDoorX, mDoorY, mDoorW, mDoorH, cfg, bom, scale);

            // 5. Dimension callouts
            DrawDimensions(originX, originY, cfg.CabinetW * scale, cfg.CabinetH * scale, cfg);
        }

        private void DrawInspectionWindows(double doorX, double doorY, double doorW, double doorH,
                                           CabinetConfig cfg, CabinetBOM bom, double scale)
        {
            int totalMeters = cfg.MeterCount;
            int cols = Math.Max(1, cfg.MeterColumns);
            int rows = (int)Math.Ceiling((double)totalMeters / cols);

            double cutoutW = bom.CutoutW * scale;
            double cutoutH = bom.CutoutH * scale;
            double glassW = bom.GlassW * scale;
            double glassH = bom.GlassH * scale;

            double marginSide = cfg.MarginSides * scale;
            double marginTop = cfg.MarginTop * scale;
            double marginBottom = cfg.MarginBottom * scale;

            double usableW = Math.Max(10, doorW - marginSide * 2);
            double usableH = Math.Max(10, doorH - marginTop - marginBottom);

            double stepX;
            double stepY;

            if (cfg.AutoDistributeGrid)
            {
                stepX = cols > 1 ? (usableW - cutoutW) / (cols - 1) : 0;
                stepY = rows > 1 ? (usableH - cutoutH) / (rows - 1) : 0;
            }
            else
            {
                stepX = (bom.CutoutW + cfg.GridGapX) * scale;
                stepY = (bom.CutoutH + cfg.GridGapY) * scale;
            }

            // Create a dedicated door-clipped canvas so NO window, glass, or meter elements can EVER bleed outside the door!
            var doorCanvas = new Canvas
            {
                Width = doorW,
                Height = doorH,
                Clip = new RectangleGeometry(new Rect(0, 0, doorW, doorH))
            };
            Canvas.SetLeft(doorCanvas, doorX);
            Canvas.SetTop(doorCanvas, doorY);
            CabinetCanvas.Children.Add(doorCanvas);

            // Draw door margin guide rectangle (faint dashed line)
            var marginGuide = new Rectangle
            {
                Width = usableW,
                Height = usableH,
                Stroke = new SolidColorBrush(Color.FromArgb(0x40, 0x94, 0xA3, 0xB8)),
                StrokeThickness = 1.0,
                StrokeDashArray = new DoubleCollection { 2, 2 }
            };
            Canvas.SetLeft(marginGuide, marginSide);
            Canvas.SetTop(marginGuide, marginTop);
            doorCanvas.Children.Add(marginGuide);

            // Total grid width for all columns
            double totalGridW = cols > 1 ? ((cols - 1) * stepX + cutoutW) : cutoutW;
            double totalGridH = rows > 1 ? ((rows - 1) * stepY + cutoutH) : cutoutH;
            double gridStartX = marginSide + Math.Max(0, (usableW - totalGridW) / 2.0);

            // Draw grid bounding box indicator (green dashed if fits, red dashed if exceeds)
            var gridBox = new Rectangle
            {
                Width = totalGridW,
                Height = totalGridH,
                Stroke = bom.GridExceedsDoor
                    ? new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44))
                    : new SolidColorBrush(Color.FromArgb(0x50, 0x10, 0xB9, 0x81)),
                StrokeThickness = 1.2,
                StrokeDashArray = new DoubleCollection { 3, 2 },
                Fill = Brushes.Transparent
            };
            Canvas.SetLeft(gridBox, gridStartX);
            Canvas.SetTop(gridBox, marginTop);
            doorCanvas.Children.Add(gridBox);

            // Calculate meter positions in strict column tracks
            var placedMeters = new List<(int num, double x, double y)>();

            if (cfg.FillByColumns)
            {
                int meterNum = 0;
                for (int c = 0; c < cols; c++)
                {
                    double winX = gridStartX + c * stepX;
                    for (int r = 0; r < rows; r++)
                    {
                        if (meterNum >= totalMeters) break;
                        meterNum++;
                        double winY = marginTop + r * stepY;
                        placedMeters.Add((meterNum, winX, winY));
                    }
                }
            }
            else
            {
                int meterNum = 0;
                for (int r = 0; r < rows; r++)
                {
                    double winY = marginTop + r * stepY;
                    for (int c = 0; c < cols; c++)
                    {
                        if (meterNum >= totalMeters) break;
                        meterNum++;
                        double winX = gridStartX + c * stepX;
                        placedMeters.Add((meterNum, winX, winY));
                    }
                }
            }

            bool showMeterBody = ShowMeterBodyCheck == null || ShowMeterBodyCheck.IsChecked == true;

            foreach (var (mIndex, winX, winY) in placedMeters)
            {
                // 1. Physical meter body ghost contour behind cutout (shows actual meter clearance)
                if (showMeterBody)
                {
                    double meterBodyW = bom.MeterBodyW * scale;
                    double meterBodyH = bom.MeterBodyH * scale;
                    double meterBodyX = winX + (cutoutW - meterBodyW) / 2.0;
                    double meterBodyY = winY + (cutoutH - meterBodyH) / 2.0;

                    var meterOutline = new Rectangle
                    {
                        Width = meterBodyW,
                        Height = meterBodyH,
                        Stroke = new SolidColorBrush(Color.FromArgb(0x45, 0x33, 0x41, 0x55)), // Slate dashed outline
                        StrokeThickness = 1.0,
                        StrokeDashArray = new DoubleCollection { 2, 2 },
                        Fill = new SolidColorBrush(Color.FromArgb(0x06, 0x00, 0x00, 0x00)),
                        RadiusX = 2,
                        RadiusY = 2
                    };
                    Canvas.SetLeft(meterOutline, meterBodyX);
                    Canvas.SetTop(meterOutline, meterBodyY);
                    doorCanvas.Children.Add(meterOutline);
                }

                // 2. Dashed glass contour from inside
                double gX = winX - bom.GlassOverlapX * scale;
                double gY = winY - bom.GlassOverlapY * scale;

                var glassContour = new Rectangle
                {
                    Width = glassW,
                    Height = glassH,
                    Fill = new SolidColorBrush(Color.FromArgb(0x18, 0x02, 0x84, 0xC7)),
                    Stroke = new SolidColorBrush(Color.FromRgb(0x02, 0x84, 0xC7)),
                    StrokeThickness = 1.0,
                    StrokeDashArray = new DoubleCollection { 3, 2 }
                };
                Canvas.SetLeft(glassContour, gX);
                Canvas.SetTop(glassContour, gY);
                doorCanvas.Children.Add(glassContour);

                // 3. Steel window cutout (e.g. 90x70 mm)
                var cutout = new Rectangle
                {
                    Width = cutoutW,
                    Height = cutoutH,
                    Fill = new SolidColorBrush(Color.FromRgb(0xEA, 0xE8, 0xDF)), // Light beige/metal faceplate
                    Stroke = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                    StrokeThickness = 1.5,
                    RadiusX = 2,
                    RadiusY = 2
                };
                Canvas.SetLeft(cutout, winX);
                Canvas.SetTop(cutout, winY);
                doorCanvas.Children.Add(cutout);

                // 4. Internal readout LCD simulation
                var display = new Rectangle
                {
                    Width = cutoutW * 0.75,
                    Height = cutoutH * 0.42,
                    Fill = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                    RadiusX = 1,
                    RadiusY = 1
                };
                Canvas.SetLeft(display, winX + cutoutW * 0.125);
                Canvas.SetTop(display, winY + cutoutH * 0.15);
                doorCanvas.Children.Add(display);

                // 5. Meter number text
                var lbl = new TextBlock
                {
                    Text = $"№{mIndex}",
                    FontSize = Math.Max(7, 9 * scale),
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A)),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Canvas.SetLeft(lbl, winX + cutoutW * 0.33);
                Canvas.SetTop(lbl, winY + cutoutH * 0.65);
                doorCanvas.Children.Add(lbl);
            }
        }

        private Rectangle CreateDoorRect(double w, double h)
        {
            var rect = new Rectangle
            {
                Width = w,
                Height = h,
                Fill = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)), // Steel door finish
                Stroke = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                StrokeThickness = 1.5
            };
            return rect;
        }

        private void AddDoorLabel(double cx, double cy, string text)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 10,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush(Color.FromArgb(0xCC, 0xF8, 0xFA, 0xFC))
            };
            Canvas.SetLeft(tb, cx - 40);
            Canvas.SetTop(tb, cy);
            CabinetCanvas.Children.Add(tb);
        }

        private void AddStyledLockIcon(double cx, double cy, CabinetLockType type)
        {
            if (type == CabinetLockType.None) return;

            if (type == CabinetLockType.MagneticLatch)
            {
                double lw = 12;
                double lh = 8;
                var rect = new Rectangle
                {
                    Width = lw,
                    Height = lh,
                    Fill = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                    Stroke = new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC)),
                    StrokeThickness = 1.0,
                    RadiusX = 2,
                    RadiusY = 2
                };
                Canvas.SetLeft(rect, cx - lw / 2.0);
                Canvas.SetTop(rect, cy - lh / 2.0);
                CabinetCanvas.Children.Add(rect);
                return;
            }

            double r = 6.0;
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

            if (type == CabinetLockType.CamTriangle)
            {
                // Triangle symbol inside circle
                double tr = 3.5;
                var triangle = new Polygon
                {
                    Points = new PointCollection
                    {
                        new Point(cx, cy - tr),
                        new Point(cx - tr * 0.866, cy + tr * 0.5),
                        new Point(cx + tr * 0.866, cy + tr * 0.5)
                    },
                    Fill = Brushes.White
                };
                CabinetCanvas.Children.Add(triangle);
            }
            else if (type == CabinetLockType.CamSlotted)
            {
                // Horizontal slot for flat screwdriver
                var slot = new Line
                {
                    X1 = cx - 3.5,
                    Y1 = cy,
                    X2 = cx + 3.5,
                    Y2 = cy,
                    Stroke = Brushes.White,
                    StrokeThickness = 1.4
                };
                CabinetCanvas.Children.Add(slot);
            }
            else // CamKeyed (default)
            {
                // Key notch (vertical slot)
                var slot = new Line
                {
                    X1 = cx,
                    Y1 = cy - 3.5,
                    X2 = cx,
                    Y2 = cy + 3.5,
                    Stroke = Brushes.White,
                    StrokeThickness = 1.4
                };
                CabinetCanvas.Children.Add(slot);
            }
        }

        private void AddGapLine(double x1, double y1, double x2, double y2, double thickness)
        {
            var line = new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = new SolidColorBrush(Color.FromRgb(0x4A, 0xDE, 0x80)), // Signature bright green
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
                Stroke = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                StrokeThickness = 1.0
            };
            CabinetCanvas.Children.Add(line);
        }

        private void DrawDimensions(double ox, double oy, double w, double h, CabinetConfig cfg)
        {
            var dimBrush = new SolidColorBrush(Color.FromRgb(0x02, 0x84, 0xC7));

            // Top overall width dimension
            double topDimY = oy - 20;
            var topDimLine = new Line { X1 = ox, Y1 = topDimY, X2 = ox + w, Y2 = topDimY, Stroke = dimBrush, StrokeThickness = 1.2 };
            var topTick1 = new Line { X1 = ox, Y1 = topDimY - 4, X2 = ox, Y2 = topDimY + 4, Stroke = dimBrush, StrokeThickness = 1.2 };
            var topTick2 = new Line { X1 = ox + w, Y1 = topDimY - 4, X2 = ox + w, Y2 = topDimY + 4, Stroke = dimBrush, StrokeThickness = 1.2 };

            var topText = new TextBlock
            {
                Text = $"{cfg.CabinetW:0} мм",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = dimBrush
            };
            Canvas.SetLeft(topText, ox + w / 2.0 - 24);
            Canvas.SetTop(topText, topDimY - 16);

            CabinetCanvas.Children.Add(topDimLine);
            CabinetCanvas.Children.Add(topTick1);
            CabinetCanvas.Children.Add(topTick2);
            CabinetCanvas.Children.Add(topText);

            // Left overall height dimension
            double leftDimX = ox - 24;
            var leftDimLine = new Line { X1 = leftDimX, Y1 = oy, X2 = leftDimX, Y2 = oy + h, Stroke = dimBrush, StrokeThickness = 1.2 };
            var leftTick1 = new Line { X1 = leftDimX - 4, Y1 = oy, X2 = leftDimX + 4, Y2 = oy, Stroke = dimBrush, StrokeThickness = 1.2 };
            var leftTick2 = new Line { X1 = leftDimX - 4, Y1 = oy + h, X2 = leftDimX + 4, Y2 = oy + h, Stroke = dimBrush, StrokeThickness = 1.2 };

            var leftText = new TextBlock
            {
                Text = $"{cfg.CabinetH:0} мм",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = dimBrush,
                LayoutTransform = new RotateTransform(-90)
            };
            Canvas.SetLeft(leftText, leftDimX - 16);
            Canvas.SetTop(leftText, oy + h / 2.0 + 20);

            CabinetCanvas.Children.Add(leftDimLine);
            CabinetCanvas.Children.Add(leftTick1);
            CabinetCanvas.Children.Add(leftTick2);
            CabinetCanvas.Children.Add(leftText);
        }

        private void CopyBom_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(BomTextBox.Text);
                BomStatusText.Text = "✅ Специфікацію скопійовано в буфер обміну!";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка буфера обміну: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportTxt_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Текстові файли (*.txt)|*.txt|Усі файли (*.*)|*.*",
                FileName = $"Специфікація_Шафа_Поверхова_{CabinetWBox.Text}x{CabinetHBox.Text}.txt"
            };

            if (dlg.ShowDialog(this) == true)
            {
                try
                {
                    File.WriteAllText(dlg.FileName, BomTextBox.Text, Encoding.UTF8);
                    BomStatusText.Text = $"✅ Збережено у файл: {System.IO.Path.GetFileName(dlg.FileName)}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Помилка збереження файлу: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ProjectSummary_Click(object sender, RoutedEventArgs e)
        {
            if (_groups == null || _groups.Count == 0) return;

            var baseCfg = ReadConfig();
            string summaryReport = CabinetBOM.GenerateProjectSummary(_groups, baseCfg);

            var win = new Window
            {
                Title = "📊 Зведений розрахунок поверхових шаф для всього проекту",
                Width = 900,
                Height = 650,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                Background = new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC))
            };

            var dock = new DockPanel { Margin = new Thickness(14) };

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
            DockPanel.SetDock(btnPanel, Dock.Bottom);

            var copyBtn = new Button
            {
                Content = "📋 Копіювати зведений розрахунок",
                Padding = new Thickness(12, 6, 12, 6),
                Background = new SolidColorBrush(Color.FromRgb(0x02, 0x84, 0xC7)),
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 8, 0),
                Cursor = Cursors.Hand
            };
            copyBtn.Click += (s, ev) =>
            {
                Clipboard.SetText(summaryReport);
                MessageBox.Show("Зведений розрахунок успішно скопійовано!", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            var saveBtn = new Button
            {
                Content = "💾 Зберегти у TXT…",
                Padding = new Thickness(10, 6, 10, 6),
                Cursor = Cursors.Hand
            };
            saveBtn.Click += (s, ev) =>
            {
                var sfd = new SaveFileDialog
                {
                    Filter = "Текстові файли (*.txt)|*.txt",
                    FileName = $"Зведений_розрахунок_шаф_{DateTime.Now:yyyyMMdd_HHmm}.txt"
                };
                if (sfd.ShowDialog(win) == true)
                {
                    File.WriteAllText(sfd.FileName, summaryReport, Encoding.UTF8);
                    MessageBox.Show("Файл успішно збережено!", "Збережено", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            };

            btnPanel.Children.Add(copyBtn);
            btnPanel.Children.Add(saveBtn);

            var tb = new TextBox
            {
                Text = summaryReport,
                IsReadOnly = true,
                AcceptsReturn = true,
                FontFamily = new FontFamily("Consolas, monospace"),
                FontSize = 12,
                Background = new SolidColorBrush(Color.FromRgb(0xF1, 0xF5, 0xF9)),
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                Padding = new Thickness(10),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            dock.Children.Add(btnPanel);
            dock.Children.Add(tb);
            win.Content = dock;
            win.ShowDialog();
        }
    }
}
