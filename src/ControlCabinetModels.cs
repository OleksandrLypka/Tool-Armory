using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;

namespace ToolArmory
{
    /// <summary>Configuration parameters for industrial control cabinet.</summary>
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
                    bom.InstrumentsOverflowMessage = Loc.T("cs.x1430", InstrumentCount, cols, rows, $"{InstrumentTopMargin + totalInstH:0}", $"{bom.DoorH:0}", maxFittingInst, maxFittingRows);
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
                    bom.ButtonsOverflowMessage = Loc.T("cs.x1429", ButtonCount, cols, rows, $"{ButtonVerticalDistance + totalBtnH:0}", $"{bom.DoorH:0}", maxFittingBtns, maxFittingBtnRows);
                }

                // Check overlap with instruments
                if (HasInstruments && bom.InstrumentCutouts.Count > 0)
                {
                    double totalInstH = bom.InstrumentRowsCount * CutoutH + (bom.InstrumentRowsCount - 1) * 35.0;
                    double instBottom = InstrumentTopMargin + totalInstH;
                    if (ButtonVerticalDistance < instBottom + 20.0)
                    {
                        bom.ButtonsOverlapInstruments = true;
                        bom.ButtonsOverlapMessage = Loc.T("cs.x1432", $"{ButtonVerticalDistance:0}", $"{instBottom:0}", $"{instBottom + 35:0}");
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
            sb.AppendLine(Loc.T("cs.x0039"));
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            if (!string.IsNullOrWhiteSpace(cfg.LinkedItemName))
            {
                sb.AppendLine(Loc.T("cs.x1324", cfg.LinkedItemName));
            }
            sb.AppendLine(Loc.T("cs.x1216", $"{cfg.CabinetW:0}", $"{cfg.CabinetH:0}", $"{cfg.CabinetDepth:0}"));
            sb.AppendLine(Loc.T("cs.x1269", $"{cfg.FlangeWidth:0}"));
            sb.AppendLine(Loc.T("cs.x1351", $"{InnerFrameW:0}", $"{InnerFrameH:0}"));
            sb.AppendLine(Loc.T("cs.x1265", BatchCount));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1398"));
            sb.AppendLine(Loc.T("cs.x1381", $"{DoorW:0.#}", $"{DoorH:0.#}"));
            sb.AppendLine(Loc.T("cs.x1370", $"{cfg.DoorThicknessMm:0.##}", $"{cfg.BodyThicknessMm:0.##}"));
            sb.AppendLine(Loc.T("cs.x1174", $"{cfg.KFactor:0.##}", $"{cfg.InsideBendRadiusMm:0.#}"));
            sb.AppendLine(Loc.T("cs.x1328", $"{DoorBendAllowanceMm:0.##}", $"{DoorBendDeductionMm:0.##}"));
            sb.AppendLine(Loc.T("cs.x1343", $"{DoorBlankW:0.#}", $"{DoorBlankH:0.#}"));
            sb.AppendLine(Loc.T("cs.x1184", $"{DoorWeightKg:0.##}", $"{BodyWeightKg:0.##}", $"{TotalWeightKg:0.##}"));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1402"));
            if (cfg.HasInstruments && InstrumentCutouts.Count > 0)
            {
                sb.AppendLine(Loc.T("cs.x1268", InstrumentCutouts.Count, InstrumentColsCount, InstrumentRowsCount));
                sb.AppendLine(Loc.T("cs.x1345", $"{cfg.CutoutW:0}", $"{cfg.CutoutH:0}"));
                sb.AppendLine(Loc.T("cs.x1244", $"{cfg.InstrumentGapX:0}"));
                sb.AppendLine(Loc.T("cs.x1212", $"{cfg.InstrumentTopMargin:0}"));
                if (cfg.CornerMountingHoles)
                {
                    sb.AppendLine(Loc.T("cs.x1264", $"{cfg.CornerHoleDiameter:0.#}", $"{cfg.CornerHoleOffset:0.#}"));
                }
                if (InstrumentsOverflow)
                {
                    sb.AppendLine($"  {InstrumentsOverflowMessage}");
                }
                for (int i = 0; i < InstrumentCutouts.Count; i++)
                {
                    var c = InstrumentCutouts[i];
                    sb.AppendLine(Loc.T("cs.x0011", c.Index, $"{c.X:0.#}", $"{c.Y:0.#}", $"{c.CenterX:0.#}", $"{c.CenterY:0.#}"));
                }
            }
            else
            {
                sb.AppendLine(Loc.T("cs.x1302"));
            }
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1401"));
            if (cfg.HasPushbuttons && PushbuttonCutouts.Count > 0)
            {
                sb.AppendLine(Loc.T("cs.x1266", PushbuttonCutouts.Count, ButtonColsCount, ButtonRowsCount));
                sb.AppendLine(Loc.T("cs.x1232", $"{cfg.ButtonDiameter:0.#}"));
                sb.AppendLine(Loc.T("cs.x1182", $"{cfg.NotchWidth:0.#}", $"{cfg.NotchTotalHeight:0.#}"));
                sb.AppendLine(Loc.T("cs.x1261", $"{cfg.ButtonSpacingX:0}"));
                sb.AppendLine(Loc.T("cs.x1210", $"{cfg.ButtonVerticalDistance:0}"));
                if (ButtonsOverflow)
                {
                    sb.AppendLine($"  {ButtonsOverflowMessage}");
                }
                for (int i = 0; i < PushbuttonCutouts.Count; i++)
                {
                    var p = PushbuttonCutouts[i];
                    sb.AppendLine(Loc.T("cs.x0010", p.Index, $"{p.CenterX:0.#}", $"{p.CenterY:0.#}"));
                }
            }
            else
            {
                sb.AppendLine(Loc.T("cs.x1303"));
            }
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1397"));
            sb.AppendLine(Loc.T("cs.n.ctrl_hinges", cfg.HingesOnLeft ? Loc.T("cs.n.left") : Loc.T("cs.n.right"), BatchHingesCount / BatchCount));
            sb.AppendLine(Loc.T("cs.x1248", LockPositions.Count, $"{cfg.LockEdgeOffsetMm:0.#}"));
            for (int i = 0; i < LockPositions.Count; i++)
            {
                sb.AppendLine(Loc.T("cs.x0009", i + 1, $"{LockPositions[i].X:0.#}", $"{LockPositions[i].Y:0.#}"));
            }

            if (BatchCount > 1)
            {
                sb.AppendLine();
                sb.AppendLine("════════════════════════════════════════════════════════════════");
                sb.AppendLine(Loc.T("cs.x0035", BatchCount));
                sb.AppendLine("════════════════════════════════════════════════════════════════");
                sb.AppendLine(Loc.T("cs.x1319", BatchDoorsCount, $"{DoorBlankW:0}", $"{DoorBlankH:0}"));
                sb.AppendLine(Loc.T("cs.x1202", BatchLocksCount));
                sb.AppendLine(Loc.T("cs.x1200", BatchHingesCount));
                sb.AppendLine(Loc.T("cs.x1206", InstrumentCutouts.Count * BatchCount));
                sb.AppendLine(Loc.T("cs.x1205", PushbuttonCutouts.Count * BatchCount));
                sb.AppendLine(Loc.T("cs.x1235", $"{BatchTotalWeightKg:0.#}"));
            }
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            return sb.ToString();
        }

        public string GenerateCncTable()
        {
            var sb = new StringBuilder();
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x0040"));
            sb.AppendLine(Loc.T("cs.x0030"));
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x0802", $"{DoorW:0.#}", $"{DoorH:0.#}", $"{DoorBlankW:0.#}", $"{DoorBlankH:0.#}"));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x0057"));
            sb.AppendLine(Loc.T("cs.x1385"));
            sb.AppendLine("───+─────────────+──────────────+──────────────+─────────────");
            for (int i = 0; i < InstrumentCutouts.Count; i++)
            {
                var c = InstrumentCutouts[i];
                sb.AppendLine(Loc.T("cs.x0236", $"{c.Index,2}", $"{c.CenterX,12:0.#}", $"{c.CenterY,12:0.#}", $"{c.W:0}", $"{c.H:0}"));
                for (int k = 0; k < c.CornerHoles.Count; k++)
                {
                    sb.AppendLine(Loc.T("cs.x0008", k+1, $"{c.CornerHoles[k].X,12:0.#}", $"{c.CornerHoles[k].Y,12:0.#}"));
                }
            }
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x0077"));
            sb.AppendLine(Loc.T("cs.x1384"));
            sb.AppendLine("───+─────────────+──────────────+──────────────+─────────────");
            for (int i = 0; i < PushbuttonCutouts.Count; i++)
            {
                var p = PushbuttonCutouts[i];
                sb.AppendLine(Loc.T("cs.x0235", $"{p.Index,2}", $"{p.CenterX,12:0.#}", $"{p.CenterY,12:0.#}", $"{p.Diameter:0.#}", $"{p.NotchWidth:0.#}", $"{p.NotchTotalHeight:0.#}"));
            }
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x0090"));
            for (int i = 0; i < LockPositions.Count; i++)
            {
                sb.AppendLine(Loc.T("cs.x0518", i+1, $"{LockPositions[i].X:0.#}", $"{LockPositions[i].Y:0.#}"));
            }
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            return sb.ToString();
        }
    }
}
