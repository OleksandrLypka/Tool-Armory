using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;

namespace ToolArmory
{
    /// <summary>Configuration parameters for industrial control cabinet (Шафа управління / ШУ).</summary>
    public class ControlCabinetConfig
    {
        // Enclosure outer dimensions
        public double CabinetW { get; set; } = 600;
        public double CabinetH { get; set; } = 800;
        public double CabinetDepth { get; set; } = 250;
        public double FlangeWidth { get; set; } = 25;      // Perimeter frame flange (mm)
        public double DoorClearance { get; set; } = 2.0;   // Gap between door and frame (mm)

        // Sheet metal thickness and bending (K-factor)
        public double DoorThicknessMm { get; set; } = 0.8; // User setting: 0.8 mm (or 1.0, 1.2, 1.5)
        public double BodyThicknessMm { get; set; } = 1.2; // Body/frame thickness: 1.2 mm
        public double KFactor { get; set; } = 0.38;        // Bending K-factor
        public double InsideBendRadiusMm { get; set; } = 1.0;
        public double DoorFlangeHeightMm { get; set; } = 15.0; // 4-side door hem/flange

        // Door hinges & locks
        public bool HingesOnLeft { get; set; } = true;
        public int LockCount { get; set; } = 2;            // 1 or 2 locks
        public double LockEdgeOffsetMm { get; set; } = 25; // Distance from opening edge
        public double LockVerticalOffsetMm { get; set; } = 100; // Distance from top/bottom for 2 locks

        // Instrument cutouts (square 91x91 mm with corner holes)
        public bool HasInstruments { get; set; } = true;
        public int InstrumentCount { get; set; } = 4;      // 4 cutouts like in user photo
        public double CutoutW { get; set; } = 91.0;        // Width (mm)
        public double CutoutH { get; set; } = 91.0;        // Height (mm)
        public double InstrumentGapX { get; set; } = 40.0; // Gap between cutouts (mm)
        public double InstrumentTopMargin { get; set; } = 70.0; // Distance from top edge (mm)
        public bool CornerMountingHoles { get; set; } = true;
        public double CornerHoleDiameter { get; set; } = 3.5; // Corner stud/screw hole dia (mm)
        public double CornerHoleOffset { get; set; } = 7.0;   // Offset from cutout edge (mm)

        // Pushbutton & Indicator lamp holes (dia 22.5 mm with 3.5x24.3 mm anti-rotation notch)
        public bool HasPushbuttons { get; set; } = true;
        public int ButtonCount { get; set; } = 9;          // 9 buttons like in user photo
        public double ButtonDiameter { get; set; } = 22.5; // Hole diameter (mm)
        public double NotchWidth { get; set; } = 3.5;      // Key notch width (mm)
        public double NotchTotalHeight { get; set; } = 24.3; // Overall height from bottom to notch top (mm)
        public double ButtonVerticalDistance { get; set; } = 241.0; // Distance from top reference (mm)
        public double ButtonSpacingX { get; set; } = 45.0; // Center-to-center spacing (mm)
        public bool AutoCenterButtons { get; set; } = true;

        // Batch count
        public int BatchCount { get; set; } = 1;
        public string LinkedItemName { get; set; } = "";

        public ControlCabinetBOM Calculate()
        {
            var bom = new ControlCabinetBOM();

            // Inner frame opening
            bom.InnerFrameW = Math.Max(100, CabinetW - 2 * FlangeWidth);
            bom.InnerFrameH = Math.Max(100, CabinetH - 2 * FlangeWidth);

            // Single door dimensions
            bom.DoorW = Math.Max(100, bom.InnerFrameW - 2 * DoorClearance);
            bom.DoorH = Math.Max(100, bom.InnerFrameH - 2 * DoorClearance);

            // Bending & flat pattern calculations
            double r = InsideBendRadiusMm;
            double tDoor = DoorThicknessMm;
            bom.DoorBendAllowanceMm = Math.Round((Math.PI / 2.0) * (r + KFactor * tDoor), 2);
            bom.DoorBendDeductionMm = Math.Round(2.0 * (r + tDoor) - bom.DoorBendAllowanceMm, 2);

            double flangeExt = 2.0 * DoorFlangeHeightMm - 2.0 * bom.DoorBendDeductionMm;
            bom.DoorBlankW = Math.Round(bom.DoorW + flangeExt, 1);
            bom.DoorBlankH = Math.Round(bom.DoorH + flangeExt, 1);
            bom.DoorWeightKg = Math.Round((bom.DoorBlankW * bom.DoorBlankH / 1_000_000.0) * tDoor * 7.85, 2);

            double bodyAreaSqM = (2.0 * (CabinetW * CabinetDepth + CabinetH * CabinetDepth) + CabinetW * CabinetH) / 1_000_000.0;
            bom.BodyWeightKg = Math.Round(bodyAreaSqM * BodyThicknessMm * 7.85, 2);
            bom.TotalWeightKg = Math.Round(bom.DoorWeightKg + bom.BodyWeightKg, 2);

            // Calculate Instrument cutouts (auto-wrap into rows if they exceed door width)
            bom.InstrumentCutouts.Clear();
            if (HasInstruments && InstrumentCount > 0)
            {
                double marginSide = 25.0;
                double usableW = Math.Max(CutoutW, bom.DoorW - 2 * marginSide);
                int maxCols = Math.Max(1, (int)Math.Floor((usableW + InstrumentGapX) / (CutoutW + InstrumentGapX)));
                int cols = Math.Min(InstrumentCount, maxCols);
                int rows = (int)Math.Ceiling((double)InstrumentCount / cols);
                bom.InstrumentColsCount = cols;
                bom.InstrumentRowsCount = rows;

                double actualGridW = cols * CutoutW + (cols - 1) * InstrumentGapX;
                double startX = Math.Max(marginSide, (bom.DoorW - actualGridW) / 2.0);
                double instGapY = 35.0; // vertical gap between rows

                for (int i = 0; i < InstrumentCount; i++)
                {
                    int rRow = i / cols;
                    int cCol = i % cols;
                    double x = startX + cCol * (CutoutW + InstrumentGapX);
                    double y = InstrumentTopMargin + rRow * (CutoutH + instGapY);

                    var cut = new InstrumentCutoutInfo
                    {
                        Index = i + 1,
                        X = Math.Round(x, 1),
                        Y = Math.Round(y, 1),
                        W = CutoutW,
                        H = CutoutH,
                        CenterX = Math.Round(x + CutoutW / 2.0, 1),
                        CenterY = Math.Round(y + CutoutH / 2.0, 1)
                    };

                    if (CornerMountingHoles)
                    {
                        double off = CornerHoleOffset;
                        cut.CornerHoles.Add(new Point(Math.Round(x - off, 1), Math.Round(y - off, 1)));
                        cut.CornerHoles.Add(new Point(Math.Round(x + CutoutW + off, 1), Math.Round(y - off, 1)));
                        cut.CornerHoles.Add(new Point(Math.Round(x - off, 1), Math.Round(y + CutoutH + off, 1)));
                        cut.CornerHoles.Add(new Point(Math.Round(x + CutoutW + off, 1), Math.Round(y + CutoutH + off, 1)));
                    }

                    bom.InstrumentCutouts.Add(cut);
                }

                double totalInstH = rows * CutoutH + (rows - 1) * instGapY;
                double availH = bom.DoorH - InstrumentTopMargin - 30.0;
                int maxFittingRows = Math.Max(1, (int)Math.Floor((availH + instGapY) / (CutoutH + instGapY)));
                int maxFittingInst = maxFittingRows * cols;
                if (InstrumentTopMargin + totalInstH > bom.DoorH - 30)
                {
                    bom.InstrumentsOverflow = true;
                    bom.InstrumentsOverflowMessage = $"⚠️ {InstrumentCount} приладів ({cols} кол. × {rows} ряд.) перевищують габарити дверей по висоті (потрібно {InstrumentTopMargin + totalInstH:0} мм, доступно {bom.DoorH:0} мм)! Максимум поміщається {maxFittingInst} шт. ({maxFittingRows} ряд.).";
                }
            }

            // Calculate Pushbutton cutouts (auto-wrap into rows if they exceed door width)
            bom.PushbuttonCutouts.Clear();
            if (HasPushbuttons && ButtonCount > 0)
            {
                double marginSide = 30.0;
                double usableW = Math.Max(ButtonDiameter, bom.DoorW - 2 * marginSide);
                int maxCols = Math.Max(1, (int)Math.Floor(usableW / ButtonSpacingX) + 1);
                int cols = Math.Min(ButtonCount, maxCols);
                int rows = (int)Math.Ceiling((double)ButtonCount / cols);
                bom.ButtonColsCount = cols;
                bom.ButtonRowsCount = rows;

                double actualGridW = (cols - 1) * ButtonSpacingX;
                double startX = AutoCenterButtons
                    ? Math.Max(marginSide, (bom.DoorW - actualGridW) / 2.0)
                    : marginSide;
                double btnPitchY = 50.0; // standard vertical pitch for buttons

                for (int i = 0; i < ButtonCount; i++)
                {
                    int rRow = i / cols;
                    int cCol = i % cols;
                    double cx = startX + cCol * ButtonSpacingX;
                    double cy = ButtonVerticalDistance + rRow * btnPitchY;

                    bom.PushbuttonCutouts.Add(new PushbuttonCutoutInfo
                    {
                        Index = i + 1,
                        CenterX = Math.Round(cx, 1),
                        CenterY = Math.Round(cy, 1),
                        Diameter = ButtonDiameter,
                        NotchWidth = NotchWidth,
                        NotchTotalHeight = NotchTotalHeight
                    });
                }

                double totalBtnH = (rows - 1) * btnPitchY + ButtonDiameter;
                double availBtnH = bom.DoorH - ButtonVerticalDistance - 20.0;
                int maxFittingBtnRows = Math.Max(0, (int)Math.Floor(availBtnH / btnPitchY) + 1);
                int maxFittingBtns = maxFittingBtnRows * cols;
                if (ButtonVerticalDistance + totalBtnH > bom.DoorH - 20)
                {
                    bom.ButtonsOverflow = true;
                    bom.ButtonsOverflowMessage = $"⚠️ {ButtonCount} кнопок ({cols} кол. × {rows} ряд.) перевищують габарити дверей по висоті (потрібно {ButtonVerticalDistance + totalBtnH:0} мм, доступно {bom.DoorH:0} мм)! Максимум поміщається {maxFittingBtns} шт. ({maxFittingBtnRows} ряд.).";
                }

                // Check overlap with instruments
                if (HasInstruments && bom.InstrumentCutouts.Count > 0)
                {
                    double totalInstH = bom.InstrumentRowsCount * CutoutH + (bom.InstrumentRowsCount - 1) * 35.0;
                    double instBottom = InstrumentTopMargin + totalInstH;
                    if (ButtonVerticalDistance < instBottom + 20.0)
                    {
                        bom.ButtonsOverlapInstruments = true;
                        bom.ButtonsOverlapMessage = $"⚠️ Кнопки (Y = {ButtonVerticalDistance:0} мм) накладаються на прилади (закінчуються на Y = {instBottom:0} мм)! Збільшіть відступ кнопок від верху до {instBottom + 35:0} мм.";
                    }
                }
            }

            // Lock positions
            bom.LockPositions.Clear();
            double lockX = HingesOnLeft ? (bom.DoorW - LockEdgeOffsetMm) : LockEdgeOffsetMm;
            if (LockCount >= 2)
            {
                double y1 = Math.Max(40, LockVerticalOffsetMm);
                double y2 = Math.Min(bom.DoorH - 40, bom.DoorH - LockVerticalOffsetMm);
                bom.LockPositions.Add(new Point(Math.Round(lockX, 1), Math.Round(y1, 1)));
                bom.LockPositions.Add(new Point(Math.Round(lockX, 1), Math.Round(y2, 1)));
            }
            else
            {
                bom.LockPositions.Add(new Point(Math.Round(lockX, 1), Math.Round(bom.DoorH / 2.0, 1)));
            }

            // Batch scaling
            int b = Math.Max(1, BatchCount);
            bom.BatchCount = b;
            bom.BatchDoorsCount = b;
            bom.BatchLocksCount = bom.LockPositions.Count * b;
            bom.BatchHingesCount = (bom.DoorH > 1000 ? 3 : 2) * b;
            bom.BatchTotalWeightKg = Math.Round(bom.TotalWeightKg * b, 1);

            return bom;
        }
    }

    public class InstrumentCutoutInfo
    {
        public int Index { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double W { get; set; }
        public double H { get; set; }
        public double CenterX { get; set; }
        public double CenterY { get; set; }
        public List<Point> CornerHoles { get; set; } = new();
    }

    public class PushbuttonCutoutInfo
    {
        public int Index { get; set; }
        public double CenterX { get; set; }
        public double CenterY { get; set; }
        public double Diameter { get; set; }
        public double NotchWidth { get; set; }
        public double NotchTotalHeight { get; set; }
    }

    public class ControlCabinetBOM
    {
        public double InnerFrameW { get; set; }
        public double InnerFrameH { get; set; }
        public double DoorW { get; set; }
        public double DoorH { get; set; }

        public double DoorBendAllowanceMm { get; set; }
        public double DoorBendDeductionMm { get; set; }
        public double DoorBlankW { get; set; }
        public double DoorBlankH { get; set; }
        public double DoorWeightKg { get; set; }
        public double BodyWeightKg { get; set; }
        public double TotalWeightKg { get; set; }

        public List<InstrumentCutoutInfo> InstrumentCutouts { get; set; } = new();
        public List<PushbuttonCutoutInfo> PushbuttonCutouts { get; set; } = new();
        public List<Point> LockPositions { get; set; } = new();

        public int InstrumentColsCount { get; set; }
        public int InstrumentRowsCount { get; set; }
        public bool InstrumentsOverflow { get; set; }
        public string InstrumentsOverflowMessage { get; set; } = "";

        public int ButtonColsCount { get; set; }
        public int ButtonRowsCount { get; set; }
        public bool ButtonsOverflow { get; set; }
        public string ButtonsOverflowMessage { get; set; } = "";
        public bool ButtonsOverlapInstruments { get; set; }
        public string ButtonsOverlapMessage { get; set; } = "";

        public int BatchCount { get; set; } = 1;
        public int BatchDoorsCount { get; set; }
        public int BatchLocksCount { get; set; }
        public int BatchHingesCount { get; set; }
        public double BatchTotalWeightKg { get; set; }

        public string GenerateSpecificationText(ControlCabinetConfig cfg)
        {
            var sb = new StringBuilder();
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine(" СПЕЦИФІКАЦІЯ: ШАФА УПРАВЛІННЯ (ШУ / ПАНЕЛЬ АВТОМАТИКИ)");
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            if (!string.IsNullOrWhiteSpace(cfg.LinkedItemName))
            {
                sb.AppendLine($"• Прив'язка до проекту: {cfg.LinkedItemName}");
            }
            sb.AppendLine($"• Габарити шафи (Ш×В×Г): {cfg.CabinetW:0} × {cfg.CabinetH:0} × {cfg.CabinetDepth:0} мм");
            sb.AppendLine($"• Лиштва по периметру: {cfg.FlangeWidth:0} мм");
            sb.AppendLine($"• Світловий отвір каркаса: {InnerFrameW:0} × {InnerFrameH:0} мм");
            sb.AppendLine($"• Кількість однакових шаф у партії: {BatchCount} шт.");
            sb.AppendLine();
            sb.AppendLine("── ЛИСТОВИЙ МЕТАЛ ТА РОЗГОРТКА ДВЕРЕЙ (ЛИСТ 0.8 ММ) ────────────");
            sb.AppendLine($"• Чистове полотно дверей: {DoorW:0.#} × {DoorH:0.#} мм (1 шт.)");
            sb.AppendLine($"• Товщина металу дверей: {cfg.DoorThicknessMm:0.##} мм (корпус: {cfg.BodyThicknessMm:0.##} мм)");
            sb.AppendLine($"• K-фактор згинання: {cfg.KFactor:0.##} | Радіус R: {cfg.InsideBendRadiusMm:0.#} мм");
            sb.AppendLine($"• Припуск на згин (BA): {DoorBendAllowanceMm:0.##} мм | Зменшення згину (BD): {DoorBendDeductionMm:0.##} мм");
            sb.AppendLine($"• Розгортка полотна дверей: {DoorBlankW:0.#} × {DoorBlankH:0.#} мм");
            sb.AppendLine($"• Вага 1 шафи: двері ~{DoorWeightKg:0.##} кг, корпус ~{BodyWeightKg:0.##} кг, разом ~{TotalWeightKg:0.##} кг");
            sb.AppendLine();
            sb.AppendLine("── ОТВОРИ ПІД ПРИЛАДИ (91×91 ММ) ───────────────────────────────");
            if (cfg.HasInstruments && InstrumentCutouts.Count > 0)
            {
                sb.AppendLine($"• Кількість приладів: {InstrumentCutouts.Count} шт. ({InstrumentColsCount} кол. × {InstrumentRowsCount} ряд.)");
                sb.AppendLine($"• Розмір прямокутного отвору: {cfg.CutoutW:0} × {cfg.CutoutH:0} мм");
                sb.AppendLine($"• Зазор між приладами: {cfg.InstrumentGapX:0} мм");
                sb.AppendLine($"• Відступ від верхнього краю дверей: {cfg.InstrumentTopMargin:0} мм");
                if (cfg.CornerMountingHoles)
                {
                    sb.AppendLine($"• Кутові отвори під шпильки: 4 шт × Ø{cfg.CornerHoleDiameter:0.#} мм на кожен прилад (відступ {cfg.CornerHoleOffset:0.#} мм)");
                }
                if (InstrumentsOverflow)
                {
                    sb.AppendLine($"  {InstrumentsOverflowMessage}");
                }
                for (int i = 0; i < InstrumentCutouts.Count; i++)
                {
                    var c = InstrumentCutouts[i];
                    sb.AppendLine($"  - Прилад №{c.Index}: лівий верхній кут X={c.X:0.#} мм, Y={c.Y:0.#} мм (центр X={c.CenterX:0.#}, Y={c.CenterY:0.#})");
                }
            }
            else
            {
                sb.AppendLine("• Отвори під вимірювальні прилади: відсутні");
            }
            sb.AppendLine();
            sb.AppendLine("── ОТВОРИ ПІД КНОПКИ ТА ЛАМПИ (Ø22.5 ММ З ПАЗОМ) ───────────────");
            if (cfg.HasPushbuttons && PushbuttonCutouts.Count > 0)
            {
                sb.AppendLine($"• Кількість отворів керування: {PushbuttonCutouts.Count} шт. ({ButtonColsCount} кол. × {ButtonRowsCount} ряд.)");
                sb.AppendLine($"• Діаметр отвору: Ø{cfg.ButtonDiameter:0.#} мм");
                sb.AppendLine($"• Антиповоротний паз: ширина {cfg.NotchWidth:0.#} мм, висота до вершини {cfg.NotchTotalHeight:0.#} мм");
                sb.AppendLine($"• Крок між центрами кнопок: {cfg.ButtonSpacingX:0} мм");
                sb.AppendLine($"• Відстань осі від верху: {cfg.ButtonVerticalDistance:0} мм");
                if (ButtonsOverflow)
                {
                    sb.AppendLine($"  {ButtonsOverflowMessage}");
                }
                for (int i = 0; i < PushbuttonCutouts.Count; i++)
                {
                    var p = PushbuttonCutouts[i];
                    sb.AppendLine($"  - Кнопка №{p.Index}: центр X={p.CenterX:0.#} мм, Y={p.CenterY:0.#} мм");
                }
            }
            else
            {
                sb.AppendLine("• Отвори під кнопки та лампи: відсутні");
            }
            sb.AppendLine();
            sb.AppendLine("── ЗАМКИ ТА ЗАВІСИ ──────────────────────────────────────────────");
            sb.AppendLine($"• Завіси (петлі): {(cfg.HingesOnLeft ? "ліворуч" : "праворуч")}, {BatchHingesCount / BatchCount} шт.");
            sb.AppendLine($"• Замки: {LockPositions.Count} шт. (відступ від краю {cfg.LockEdgeOffsetMm:0.#} мм)");
            for (int i = 0; i < LockPositions.Count; i++)
            {
                sb.AppendLine($"  - Замок №{i + 1}: X = {LockPositions[i].X:0.#} мм, Y = {LockPositions[i].Y:0.#} мм");
            }

            if (BatchCount > 1)
            {
                sb.AppendLine();
                sb.AppendLine("════════════════════════════════════════════════════════════════");
                sb.AppendLine($" ПАРТІЯ: {BatchCount} ОДНАКОВИХ ШАФ УПРАВЛІННЯ");
                sb.AppendLine("════════════════════════════════════════════════════════════════");
                sb.AppendLine($"• Полотен дверей: {BatchDoorsCount} шт. (розгортка {DoorBlankW:0} × {DoorBlankH:0} мм)");
                sb.AppendLine($"• Всього замків: {BatchLocksCount} шт.");
                sb.AppendLine($"• Всього завіс: {BatchHingesCount} шт.");
                sb.AppendLine($"• Всього отворів під прилади: {InstrumentCutouts.Count * BatchCount} шт.");
                sb.AppendLine($"• Всього отворів під кнопки: {PushbuttonCutouts.Count * BatchCount} шт.");
                sb.AppendLine($"• Загальна вага партії: ~{BatchTotalWeightKg:0.#} кг");
            }
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            return sb.ToString();
        }

        public string GenerateCncTable()
        {
            var sb = new StringBuilder();
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine(" ТАБЛИЦЯ КООРДИНАТ ДЛЯ ЛАЗЕРНОГО РОЗКРОЮ / ПРОБИВАННЯ (ЧПУ)");
            sb.AppendLine(" База відліку (X=0, Y=0): лівий верхній кут чистового полотна дверей");
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine($"Полотно дверей: {DoorW:0.#} × {DoorH:0.#} мм (розгортка {DoorBlankW:0.#} × {DoorBlankH:0.#} мм)");
            sb.AppendLine();
            sb.AppendLine("1. Отвори під вимірювальні прилади 91×91 мм:");
            sb.AppendLine("№  | Тип отвору  | Центр X (мм) | Центр Y (мм) | Розмір (Ш×В)");
            sb.AppendLine("───+─────────────+──────────────+──────────────+─────────────");
            for (int i = 0; i < InstrumentCutouts.Count; i++)
            {
                var c = InstrumentCutouts[i];
                sb.AppendLine($"{c.Index,2} | Прямокутний | {c.CenterX,12:0.#} | {c.CenterY,12:0.#} | {c.W:0} × {c.H:0} мм");
                for (int k = 0; k < c.CornerHoles.Count; k++)
                {
                    sb.AppendLine($"   |  Шпилька #{k+1} | {c.CornerHoles[k].X,12:0.#} | {c.CornerHoles[k].Y,12:0.#} | Ø3.5 мм");
                }
            }
            sb.AppendLine();
            sb.AppendLine("2. Отвори під кнопки/лампи Ø22.5 мм:");
            sb.AppendLine("№  | Тип отвору  | Центр X (мм) | Центр Y (мм) | Параметри");
            sb.AppendLine("───+─────────────+──────────────+──────────────+─────────────");
            for (int i = 0; i < PushbuttonCutouts.Count; i++)
            {
                var p = PushbuttonCutouts[i];
                sb.AppendLine($"{p.Index,2} | Кнопка/лампа | {p.CenterX,12:0.#} | {p.CenterY,12:0.#} | Ø{p.Diameter:0.#} (паз {p.NotchWidth:0.#}×{p.NotchTotalHeight:0.#})");
            }
            sb.AppendLine();
            sb.AppendLine("3. Отвори під замки (стандартні круглі з лисками під кулачок):");
            for (int i = 0; i < LockPositions.Count; i++)
            {
                sb.AppendLine($"Замок №{i+1}: центр X = {LockPositions[i].X:0.#} мм, Y = {LockPositions[i].Y:0.#} мм");
            }
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            return sb.ToString();
        }
    }
}
