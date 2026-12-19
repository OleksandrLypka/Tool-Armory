using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;

namespace ToolArmory
{
    /// <summary>Lock type for floor distribution cabinet door.</summary>
    public enum CabinetLockType
    {
        CamKeyed,       // Keyed cam lock
        CamTriangle,    // Quarter-turn triangle key lock (8 mm)
        CamSlotted,     // Slotted / coin quarter-turn latch
        MagneticLatch,  // Magnetic push latch
        None            // No lock (free opening / blank panel)
    }

    /// <summary>Configuration parameters for multi-compartment floor electrical/meter enclosure.</summary>
    public class CabinetConfig
    {
        // Overall cabinet dimensions
        public double CabinetW { get; set; } = 950;
        public double CabinetH { get; set; } = 1400;
        public double CabinetDepth { get; set; } = 160;
        public double FlangeWidth { get; set; } = 40; // Outer decorative/mounting trim flange
        public double DoorClearance { get; set; } = 2.5; // Gap between door and frame / adjacent doors

        // Sheet metal thickness & bending (K-factor)
        public double DoorThicknessMm { get; set; } = 0.8;      // Door sheet metal thickness (default 0.8 mm)
        public double BodyThicknessMm { get; set; } = 1.2;      // Frame/body sheet thickness (default 1.2 mm)
        public double KFactor { get; set; } = 0.38;             // Bending K-factor (default 0.38)
        public double InsideBendRadiusMm { get; set; } = 1.0;   // Inside bend radius R (mm)
        public double DoorFlangeHeightMm { get; set; } = 15.0;  // Door flange hem / bend height (mm)

        // Per-door lock settings
        // 1. Upper door (breakers / switchgear)
        public CabinetLockType TopDoorLockType { get; set; } = CabinetLockType.CamTriangle;
        public int TopDoorLockCount { get; set; } = 1;          // 0, 1, 2

        // 2. Metering door (main energy meters)
        public CabinetLockType MainDoorLockType { get; set; } = CabinetLockType.CamKeyed;
        public int MainDoorLockCount { get; set; } = 1;         // 1, 2
        public int LockPlacementMode { get; set; } = 0;         // 0: Center, 1: 2 locks (Top & Bottom), 2: Bottom
        public double LockEdgeOffsetMm { get; set; } = 25.0;    // Offset from opening door edge (mm)
        public double LockVerticalOffsetMm { get; set; } = 150; // Vertical offset from edge (mm)

        // 3. Riser door (low-voltage compartment)
        public CabinetLockType RiserDoorLockType { get; set; } = CabinetLockType.CamKeyed;
        public int RiserDoorLockCount { get; set; } = 1;        // 0, 1, 2

        // Compartments
        public bool HasTopDoor { get; set; } = true;
        public double TopDoorH { get; set; } = 260;

        public bool HasRiserDoor { get; set; } = true;
        public double RiserDoorW { get; set; } = 180;
        public bool RiserIsOnRight { get; set; } = true;

        // 4. Power channel (left vertical compartment below breakers, beside meter)
        public bool HasPowerChannelDoor { get; set; } = false;
        public double PowerChannelW { get; set; } = 200;
        public CabinetLockType PowerChannelLockType { get; set; } = CabinetLockType.CamTriangle;
        public int PowerChannelLockCount { get; set; } = 1;

        // Meter and inspection windows - components dimensions
        public int MeterCount { get; set; } = 8;
        public int MeterColumns { get; set; } = 3;  // Columns in grid (1 to 5)
        public bool FillByColumns { get; set; } = false; // true: top-to-bottom in columns, false: left-to-right in rows

        // Meter body dimensions (physical metering unit)
        public string MeterModelName { get; set; } = "AD11A.1-7-1";
        public double MeterBodyW { get; set; } = 127.0;         // Meter body width (mm)
        public double MeterBodyH { get; set; } = 213.0;         // Meter body height (mm)
        public double MeterBodyDepth { get; set; } = 62.0;      // Meter body depth (mm)

        // Window cutout in sheet metal
        public double CutoutW { get; set; } = 90.0;             // Door window cutout width (mm)
        public double CutoutH { get; set; } = 70.0;             // Door window cutout height (mm)

        // Inspection glass
        public double GlassW { get; set; } = 130.0;             // Glass width (mm)
        public double GlassH { get; set; } = 110.0;             // Glass height (mm)
        public double GlassThicknessMm { get; set; } = 4.0;     // Glass thickness (mm)

        // Grid spacing and margins on the main door
        public double GridGapX { get; set; } = 40;              // Gap between window cutouts horizontally (mm)
        public double GridGapY { get; set; } = 45;              // Gap between window cutout rows vertically (mm)
        public bool AutoDistributeGrid { get; set; } = false;   // Evenly distribute across door
        public double MarginTop { get; set; } = 40;            // Margin from top of main door to first row (mm)
        public double MarginBottom { get; set; } = 50;         // Margin from bottom row to bottom of main door (mm)
        public double MarginSides { get; set; } = 35;          // Side margin from left/right of main door (mm)

        // Project / Batch linkage
        public string LinkedItemName { get; set; } = "";       // e.g. "Group #1 (7 niches)"
        public int BatchCount { get; set; } = 1;               // Number of identical cabinets in batch

        // Adhesive tape
        public double TapeMarginMm { get; set; } = 20;         // Extra overlap/cutting margin per window
        public double TapeRollLengthM { get; set; } = 33;      // Standard roll length in meters

        /// <summary>Helper method: Format Ukrainian human-readable lock name.</summary>
        public static string GetLockTypeName(CabinetLockType type) => type switch
        {
            CabinetLockType.CamKeyed => Loc.T("ui.x416"),
            CabinetLockType.CamTriangle => Loc.T("cs.x0791"),
            CabinetLockType.CamSlotted => Loc.T("ui.x524"),
            CabinetLockType.MagneticLatch => Loc.T("cs.x0660"),
            CabinetLockType.None => Loc.T("ui.x203"),
            _ => Loc.T("cs.x0714")
        };

        /// <summary>Calculates auto-fit gaps so that elements fit within door boundaries without exceeding them.</summary>
        public (double gapX, double gapY, bool fits) CalculateAutoFitGaps(double mainDoorW, double mainDoorH)
        {
            double usableW = Math.Max(10, mainDoorW - 2 * MarginSides);
            double usableH = Math.Max(10, mainDoorH - MarginTop - MarginBottom);
            int cols = Math.Max(1, MeterColumns);
            int rows = (int)Math.Ceiling((double)MeterCount / cols);

            double gapX = cols > 1 ? (usableW - cols * CutoutW) / (cols - 1) : 0;
            double gapY = rows > 1 ? (usableH - rows * CutoutH) / (rows - 1) : 0;
            bool fits = (cols * CutoutW <= usableW) && (rows * CutoutH <= usableH);

            return (Math.Max(0, Math.Round(gapX, 1)), Math.Max(0, Math.Round(gapY, 1)), fits);
        }

        /// <summary>Calculates full bill of materials, door dimensions, grid fitting, sheet metal blanks, and tape consumption.</summary>
        public CabinetBOM Calculate()
        {
            var bom = new CabinetBOM();

            // Inner frame opening
            bom.InnerFrameW = Math.Max(100, CabinetW - 2 * FlangeWidth);
            bom.InnerFrameH = Math.Max(100, CabinetH - 2 * FlangeWidth);

            // Riser door (full height on left or right)
            if (HasRiserDoor)
            {
                bom.RiserW = Math.Max(50, RiserDoorW - 2 * DoorClearance);
                bom.RiserH = Math.Max(100, bom.InnerFrameH - 2 * DoorClearance);
            }
            else
            {
                bom.RiserW = 0;
                bom.RiserH = 0;
            }

            // Remaining width for the modular / metering section
            double leftWidth = HasRiserDoor ? (bom.InnerFrameW - RiserDoorW) : bom.InnerFrameW;

            // Top door
            if (HasTopDoor)
            {
                bom.TopDoorW = Math.Max(50, leftWidth - 2 * DoorClearance);
                bom.TopDoorH = Math.Max(50, TopDoorH - 2 * DoorClearance);
            }
            else
            {
                bom.TopDoorW = 0;
                bom.TopDoorH = 0;
            }

            // Main metering door (+ optional left power channel door below top door)
            double mainH = HasTopDoor ? (bom.InnerFrameH - TopDoorH) : bom.InnerFrameH;
            double mainSectionW = leftWidth;
            if (HasPowerChannelDoor)
            {
                bom.PowerChannelW = Math.Max(50, PowerChannelW - 2 * DoorClearance);
                bom.PowerChannelH = Math.Max(50, mainH - 2 * DoorClearance);
                mainSectionW = Math.Max(100, leftWidth - PowerChannelW);
            }
            else
            {
                bom.PowerChannelW = 0;
                bom.PowerChannelH = 0;
            }
            bom.MainDoorW = Math.Max(50, mainSectionW - 2 * DoorClearance);
            bom.MainDoorH = Math.Max(50, mainH - 2 * DoorClearance);

            // Glass and Cutout overlaps
            bom.CutoutW = CutoutW;
            bom.CutoutH = CutoutH;
            bom.GlassW = GlassW;
            bom.GlassH = GlassH;
            bom.GlassThicknessMm = GlassThicknessMm;
            bom.GlassOverlapX = (GlassW - CutoutW) / 2.0;
            bom.GlassOverlapY = (GlassH - CutoutH) / 2.0;

            // Physical element properties
            bom.MeterBodyW = MeterBodyW;
            bom.MeterBodyH = MeterBodyH;
            bom.MeterBodyDepth = MeterBodyDepth;
            bom.MeterModelName = MeterModelName;

            // Grid calculation and validation
            int cols = Math.Max(1, MeterColumns);
            int rows = (int)Math.Ceiling((double)MeterCount / cols);
            bom.RowsCount = rows;
            bom.ColsCount = cols;

            double maxAllowedW = Math.Max(10, bom.MainDoorW - 2 * MarginSides);
            double maxAllowedH = Math.Max(10, bom.MainDoorH - MarginTop - MarginBottom);
            bom.GridMaxAllowedW = maxAllowedW;
            bom.GridMaxAllowedH = maxAllowedH;

            if (AutoDistributeGrid)
            {
                double stepX = cols > 1 ? (maxAllowedW - CutoutW) / (cols - 1) : 0;
                double stepY = rows > 1 ? (maxAllowedH - CutoutH) / (rows - 1) : 0;
                bom.EffectiveGapX = cols > 1 ? Math.Max(0, stepX - CutoutW) : 0;
                bom.EffectiveGapY = rows > 1 ? Math.Max(0, stepY - CutoutH) : 0;
                bom.GridW = cols > 1 ? ((cols - 1) * stepX + CutoutW) : CutoutW;
                bom.GridH = rows > 1 ? ((rows - 1) * stepY + CutoutH) : CutoutH;
            }
            else
            {
                bom.EffectiveGapX = GridGapX;
                bom.EffectiveGapY = GridGapY;
                bom.GridW = cols * CutoutW + (cols - 1) * GridGapX;
                bom.GridH = rows * CutoutH + (rows - 1) * GridGapY;
            }

            bom.GridExceedsDoor = (bom.GridW > maxAllowedW + 0.5) || (bom.GridH > maxAllowedH + 0.5);
            bom.GridOverflowW = Math.Max(0, bom.GridW - maxAllowedW);
            bom.GridOverflowH = Math.Max(0, bom.GridH - maxAllowedH);

            // Physical collision warnings:
            // 1. Do adjacent glass panes collide?
            bom.MinRecommendedGapX = Math.Max(10.0, 2.0 * bom.GlassOverlapX);
            bom.MinRecommendedGapY = Math.Max(10.0, 2.0 * bom.GlassOverlapY);
            if (cols > 1 && bom.EffectiveGapX < bom.MinRecommendedGapX - 0.5)
            {
                bom.GlassOverlapCollision = true;
                bom.GlassCollisionMessage = Loc.T("cs.x0511", $"{bom.EffectiveGapX:0.#}", $"{bom.MinRecommendedGapX:0.#}");
            }

            // 2. Does the meter physical body fit vertically behind the door without overlapping DIN rails?
            double meterPitchY = CutoutH + bom.EffectiveGapY;
            if (rows > 1 && meterPitchY < MeterBodyH - 0.5)
            {
                bom.MeterPitchCollision = true;
                bom.MeterPitchMessage = Loc.T("cs.x0368", $"{meterPitchY:0.#}", $"{MeterBodyH:0}", MeterModelName);
            }

            // Sheet metal flat pattern & bending calculations (90 deg air bend)
            double r = InsideBendRadiusMm;
            double tDoor = DoorThicknessMm;
            bom.DoorBendAllowanceMm = Math.Round((Math.PI / 2.0) * (r + KFactor * tDoor), 2);
            bom.DoorBendDeductionMm = Math.Round(2.0 * (r + tDoor) - bom.DoorBendAllowanceMm, 2);

            double flangeExt = 2.0 * DoorFlangeHeightMm - 2.0 * bom.DoorBendDeductionMm;
            bom.MainDoorBlankW = Math.Round(bom.MainDoorW + flangeExt, 1);
            bom.MainDoorBlankH = Math.Round(bom.MainDoorH + flangeExt, 1);
            bom.MainDoorWeightKg = Math.Round((bom.MainDoorBlankW * bom.MainDoorBlankH / 1_000_000.0) * tDoor * 7.85, 2);

            if (HasTopDoor)
            {
                bom.TopDoorBlankW = Math.Round(bom.TopDoorW + flangeExt, 1);
                bom.TopDoorBlankH = Math.Round(bom.TopDoorH + flangeExt, 1);
                bom.TopDoorWeightKg = Math.Round((bom.TopDoorBlankW * bom.TopDoorBlankH / 1_000_000.0) * tDoor * 7.85, 2);
            }
            if (HasRiserDoor)
            {
                bom.RiserDoorBlankW = Math.Round(bom.RiserW + flangeExt, 1);
                bom.RiserDoorBlankH = Math.Round(bom.RiserH + flangeExt, 1);
                bom.RiserDoorWeightKg = Math.Round((bom.RiserDoorBlankW * bom.RiserDoorBlankH / 1_000_000.0) * tDoor * 7.85, 2);
            }
            if (HasPowerChannelDoor)
            {
                bom.PowerChannelBlankW = Math.Round(bom.PowerChannelW + flangeExt, 1);
                bom.PowerChannelBlankH = Math.Round(bom.PowerChannelH + flangeExt, 1);
                bom.PowerChannelWeightKg = Math.Round((bom.PowerChannelBlankW * bom.PowerChannelBlankH / 1_000_000.0) * tDoor * 7.85, 2);
            }
            bom.TotalDoorsWeightKg = Math.Round(bom.MainDoorWeightKg + bom.TopDoorWeightKg + bom.RiserDoorWeightKg + bom.PowerChannelWeightKg, 2);

            double bodyAreaSqM = (2.0 * (CabinetW * CabinetDepth + CabinetH * CabinetDepth) + CabinetW * CabinetH) / 1_000_000.0;
            bom.BodyWeightKg = Math.Round(bodyAreaSqM * BodyThicknessMm * 7.85, 2);
            bom.TotalEnclosureWeightKg = Math.Round(bom.TotalDoorsWeightKg + bom.BodyWeightKg, 2);

            // ==========================================
            // LOCK POSITIONING FOR EACH DOOR INDIVIDUALLY
            // ==========================================
            bom.TopDoorLockPositions.Clear();
            bom.MainDoorLockPositions.Clear();
            bom.RiserDoorLockPositions.Clear();
            bom.PowerChannelLockPositions.Clear();

            // 1. Top door locks
            if (HasTopDoor && TopDoorLockType != CabinetLockType.None && TopDoorLockCount > 0)
            {
                double topLockX = bom.TopDoorW - LockEdgeOffsetMm;
                if (TopDoorLockCount == 1)
                {
                    bom.TopDoorLockPositions.Add(new Point(Math.Round(topLockX, 1), Math.Round(bom.TopDoorH / 2.0, 1)));
                }
                else if (TopDoorLockCount == 2)
                {
                    double y1 = Math.Max(25, bom.TopDoorH * 0.25);
                    double y2 = Math.Min(bom.TopDoorH - 25, bom.TopDoorH * 0.75);
                    bom.TopDoorLockPositions.Add(new Point(Math.Round(topLockX, 1), Math.Round(y1, 1)));
                    bom.TopDoorLockPositions.Add(new Point(Math.Round(topLockX, 1), Math.Round(y2, 1)));
                }
            }

            // 2. Main door locks
            if (MainDoorLockType != CabinetLockType.None && MainDoorLockCount > 0)
            {
                double lockX = bom.MainDoorW - LockEdgeOffsetMm;
                if (LockPlacementMode == 1 || MainDoorLockCount == 2) // 2 locks: top and bottom
                {
                    double y1 = Math.Max(40, LockVerticalOffsetMm);
                    double y2 = Math.Min(bom.MainDoorH - 40, bom.MainDoorH - LockVerticalOffsetMm);
                    bom.MainDoorLockPositions.Add(new Point(Math.Round(lockX, 1), Math.Round(y1, 1)));
                    bom.MainDoorLockPositions.Add(new Point(Math.Round(lockX, 1), Math.Round(y2, 1)));
                }
                else if (LockPlacementMode == 2) // Bottom offset
                {
                    double y = Math.Min(bom.MainDoorH - 40, bom.MainDoorH - LockVerticalOffsetMm);
                    bom.MainDoorLockPositions.Add(new Point(Math.Round(lockX, 1), Math.Round(y, 1)));
                }
                else // Center
                {
                    bom.MainDoorLockPositions.Add(new Point(Math.Round(lockX, 1), Math.Round(bom.MainDoorH / 2.0, 1)));
                }
            }

            // 3. Riser door locks
            if (HasRiserDoor && RiserDoorLockType != CabinetLockType.None && RiserDoorLockCount > 0)
            {
                // Riser door opening edge faces the central vertical divider gap
                double rLockX = RiserIsOnRight ? LockEdgeOffsetMm : (bom.RiserW - LockEdgeOffsetMm);
                if (RiserDoorLockCount == 1)
                {
                    bom.RiserDoorLockPositions.Add(new Point(Math.Round(rLockX, 1), Math.Round(bom.RiserH / 2.0, 1)));
                }
                else if (RiserDoorLockCount == 2)
                {
                    double y1 = Math.Max(60, bom.RiserH * 0.25);
                    double y2 = Math.Min(bom.RiserH - 60, bom.RiserH * 0.75);
                    bom.RiserDoorLockPositions.Add(new Point(Math.Round(rLockX, 1), Math.Round(y1, 1)));
                    bom.RiserDoorLockPositions.Add(new Point(Math.Round(rLockX, 1), Math.Round(y2, 1)));
                }
            }

            // 4. Power channel door locks
            if (HasPowerChannelDoor && PowerChannelLockType != CabinetLockType.None && PowerChannelLockCount > 0)
            {
                double pLockX = bom.PowerChannelW - LockEdgeOffsetMm;
                if (PowerChannelLockCount == 1)
                {
                    bom.PowerChannelLockPositions.Add(new Point(Math.Round(pLockX, 1), Math.Round(bom.PowerChannelH / 2.0, 1)));
                }
                else if (PowerChannelLockCount == 2)
                {
                    double y1 = Math.Max(60, bom.PowerChannelH * 0.25);
                    double y2 = Math.Min(bom.PowerChannelH - 60, bom.PowerChannelH * 0.75);
                    bom.PowerChannelLockPositions.Add(new Point(Math.Round(pLockX, 1), Math.Round(y1, 1)));
                    bom.PowerChannelLockPositions.Add(new Point(Math.Round(pLockX, 1), Math.Round(y2, 1)));
                }
            }

            // Tape calculations (per cabinet)
            bom.TapePerWindowMm = 2 * (GlassW + GlassH) + TapeMarginMm;
            bom.TotalTapeM = (MeterCount * bom.TapePerWindowMm) / 1000.0;
            bom.TapeRollsNeeded = Math.Ceiling(bom.TotalTapeM / Math.Max(1.0, TapeRollLengthM));

            // Glass total area (per cabinet)
            bom.GlassAreaSqM = (MeterCount * GlassW * GlassH) / 1_000_000.0;

            // Hardware counts (per cabinet)
            bom.LocksCount = bom.TopDoorLockPositions.Count + bom.MainDoorLockPositions.Count + bom.RiserDoorLockPositions.Count + bom.PowerChannelLockPositions.Count;
            int doors = 0;
            if (HasTopDoor) doors++;
            if (HasRiserDoor) doors++;
            if (HasPowerChannelDoor) doors++;
            doors++; // Main door
            bom.HingesCount = doors * 2;

            // Batch calculations (for BatchCount cabinets)
            int batch = Math.Max(1, BatchCount);
            bom.BatchCount = batch;
            bom.BatchMeterCount = MeterCount * batch;
            bom.BatchGlassCount = MeterCount * batch;
            bom.BatchGlassAreaSqM = bom.GlassAreaSqM * batch;
            bom.BatchTotalTapeM = bom.TotalTapeM * batch;
            bom.BatchTapeRollsNeeded = Math.Ceiling(bom.BatchTotalTapeM / Math.Max(1.0, TapeRollLengthM));
            bom.BatchLocksCount = bom.LocksCount * batch;
            bom.BatchHingesCount = bom.HingesCount * batch;
            bom.BatchTotalWeightKg = Math.Round(bom.TotalEnclosureWeightKg * batch, 1);

            return bom;
        }
    }

    /// <summary>Calculated bill of materials and fabrication specs for floor cabinet.</summary>
    public class CabinetBOM
    {
        public double InnerFrameW { get; set; }
        public double InnerFrameH { get; set; }

        public double TopDoorW { get; set; }
        public double TopDoorH { get; set; }

        public double MainDoorW { get; set; }
        public double MainDoorH { get; set; }

        public double RiserW { get; set; }
        public double RiserH { get; set; }

        public double PowerChannelW { get; set; }
        public double PowerChannelH { get; set; }

        // Component dimensions
        public double CutoutW { get; set; }
        public double CutoutH { get; set; }
        public double GlassW { get; set; }
        public double GlassH { get; set; }
        public double GlassThicknessMm { get; set; }
        public double GlassOverlapX { get; set; }
        public double GlassOverlapY { get; set; }

        public string MeterModelName { get; set; } = "";
        public double MeterBodyW { get; set; }
        public double MeterBodyH { get; set; }
        public double MeterBodyDepth { get; set; }

        // Grid metrics
        public int ColsCount { get; set; }
        public int RowsCount { get; set; }
        public double GridW { get; set; }
        public double GridH { get; set; }
        public double GridMaxAllowedW { get; set; }
        public double GridMaxAllowedH { get; set; }
        public double EffectiveGapX { get; set; }
        public double EffectiveGapY { get; set; }
        public bool GridExceedsDoor { get; set; }
        public double GridOverflowW { get; set; }
        public double GridOverflowH { get; set; }

        // Collision alerts
        public double MinRecommendedGapX { get; set; }
        public double MinRecommendedGapY { get; set; }
        public bool GlassOverlapCollision { get; set; }
        public string GlassCollisionMessage { get; set; } = "";
        public bool MeterPitchCollision { get; set; }
        public string MeterPitchMessage { get; set; } = "";

        // Sheet metal flat pattern & weight
        public double DoorBendAllowanceMm { get; set; }
        public double DoorBendDeductionMm { get; set; }
        public double MainDoorBlankW { get; set; }
        public double MainDoorBlankH { get; set; }
        public double MainDoorWeightKg { get; set; }
        public double TopDoorBlankW { get; set; }
        public double TopDoorBlankH { get; set; }
        public double TopDoorWeightKg { get; set; }
        public double RiserDoorBlankW { get; set; }
        public double RiserDoorBlankH { get; set; }
        public double RiserDoorWeightKg { get; set; }
        public double PowerChannelBlankW { get; set; }
        public double PowerChannelBlankH { get; set; }
        public double PowerChannelWeightKg { get; set; }
        public double TotalDoorsWeightKg { get; set; }
        public double BodyWeightKg { get; set; }
        public double TotalEnclosureWeightKg { get; set; }

        // Lock positions on each individual door
        public List<Point> TopDoorLockPositions { get; set; } = new();
        public List<Point> MainDoorLockPositions { get; set; } = new();
        public List<Point> RiserDoorLockPositions { get; set; } = new();
        public List<Point> PowerChannelLockPositions { get; set; } = new();

        // Per cabinet single totals
        public double TapePerWindowMm { get; set; }
        public double TotalTapeM { get; set; }
        public double TapeRollsNeeded { get; set; }
        public double GlassAreaSqM { get; set; }
        public int LocksCount { get; set; }
        public int HingesCount { get; set; }

        // Batch totals
        public int BatchCount { get; set; } = 1;
        public int BatchMeterCount { get; set; }
        public int BatchGlassCount { get; set; }
        public double BatchGlassAreaSqM { get; set; }
        public double BatchTotalTapeM { get; set; }
        public double BatchTapeRollsNeeded { get; set; }
        public int BatchLocksCount { get; set; }
        public int BatchHingesCount { get; set; }
        public double BatchTotalWeightKg { get; set; }

        public string GenerateSpecificationText(CabinetConfig cfg)
        {
            var sb = new StringBuilder();
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x0038"));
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
            sb.AppendLine(Loc.T("cs.x1399"));
            sb.AppendLine(Loc.T("cs.x1369", $"{cfg.DoorThicknessMm:0.##}"));
            sb.AppendLine(Loc.T("cs.x1371", $"{cfg.BodyThicknessMm:0.##}"));
            sb.AppendLine(Loc.T("cs.x1174", $"{cfg.KFactor:0.##}", $"{cfg.InsideBendRadiusMm:0.#}"));
            sb.AppendLine(Loc.T("cs.x1328", $"{DoorBendAllowanceMm:0.##}", $"{DoorBendDeductionMm:0.##}"));
            sb.AppendLine(Loc.T("cs.x1341", $"{MainDoorBlankW:0.#}", $"{MainDoorBlankH:0.#}", $"{MainDoorWeightKg:0.##}"));
            if (cfg.HasTopDoor)
                sb.AppendLine(Loc.T("cs.x1339", $"{TopDoorBlankW:0.#}", $"{TopDoorBlankH:0.#}", $"{TopDoorWeightKg:0.##}"));
            if (cfg.HasRiserDoor)
                sb.AppendLine(Loc.T("cs.x1344", $"{RiserDoorBlankW:0.#}", $"{RiserDoorBlankH:0.#}", $"{RiserDoorWeightKg:0.##}"));
            if (cfg.HasPowerChannelDoor)
                sb.AppendLine(Loc.T("cs.x1342", $"{PowerChannelBlankW:0.#}", $"{PowerChannelBlankH:0.#}", $"{PowerChannelWeightKg:0.##}"));
            sb.AppendLine(Loc.T("cs.x1185", $"{TotalDoorsWeightKg:0.#}", $"{BodyWeightKg:0.#}", $"{TotalEnclosureWeightKg:0.#}"));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1396"));
            if (cfg.HasTopDoor)
            {
                sb.AppendLine(Loc.T("cs.x0050", $"{TopDoorW:0}", $"{TopDoorH:0}"));
                sb.AppendLine(Loc.T("cs.x0003", CabinetConfig.GetLockTypeName(cfg.TopDoorLockType), TopDoorLockPositions.Count));
                for (int i = 0; i < TopDoorLockPositions.Count; i++)
                    sb.AppendLine(Loc.T("cs.x0001", i + 1, $"{TopDoorLockPositions[i].X:0.#}", $"{TopDoorLockPositions[i].Y:0.#}"));
            }
            sb.AppendLine(Loc.T("cs.x0076", $"{MainDoorW:0}", $"{MainDoorH:0}"));
            sb.AppendLine(Loc.T("cs.x0004", CabinetConfig.GetLockTypeName(cfg.MainDoorLockType), MainDoorLockPositions.Count, $"{cfg.LockEdgeOffsetMm:0.#}"));
            for (int i = 0; i < MainDoorLockPositions.Count; i++)
                sb.AppendLine(Loc.T("cs.x0001", i + 1, $"{MainDoorLockPositions[i].X:0.#}", $"{MainDoorLockPositions[i].Y:0.#}"));
            if (cfg.HasRiserDoor)
            {
                sb.AppendLine(Loc.T("cs.n.riser_door", $"{RiserW:0}", $"{RiserH:0}", cfg.RiserIsOnRight ? Loc.T("cs.n.right") : Loc.T("cs.n.left")));
                sb.AppendLine(Loc.T("cs.x0003", CabinetConfig.GetLockTypeName(cfg.RiserDoorLockType), RiserDoorLockPositions.Count));
                for (int i = 0; i < RiserDoorLockPositions.Count; i++)
                    sb.AppendLine(Loc.T("cs.x0001", i + 1, $"{RiserDoorLockPositions[i].X:0.#}", $"{RiserDoorLockPositions[i].Y:0.#}"));
            }
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1403"));
            sb.AppendLine(Loc.T("cs.x1325", cfg.MeterModelName, $"{MeterBodyW:0}", $"{MeterBodyH:0}", $"{MeterBodyDepth:0}"));
            sb.AppendLine(Loc.T("cs.x1267", cfg.MeterCount, ColsCount, RowsCount));
            sb.AppendLine(Loc.T("cs.x1332", $"{CutoutW:0}", $"{CutoutH:0}"));
            sb.AppendLine(Loc.T("cs.x1293", $"{GlassW:0}", $"{GlassH:0}", $"{GlassThicknessMm:0.#}", cfg.MeterCount));
            sb.AppendLine(Loc.T("cs.x1285", $"{GlassOverlapX:0.#}", $"{GlassOverlapY:0.#}"));
            sb.AppendLine(Loc.T("cs.x1241", $"{GlassAreaSqM:0.000}"));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1406"));
            sb.AppendLine(Loc.T("cs.n.gap_x", $"{EffectiveGapX:0.#}", cfg.AutoDistributeGrid ? Loc.T("cs.n.auto_p") : Loc.T("cs.n.manual_p")));
            sb.AppendLine(Loc.T("cs.n.gap_y", $"{EffectiveGapY:0.#}", cfg.AutoDistributeGrid ? Loc.T("cs.n.auto_p") : Loc.T("cs.n.manual_p")));
            sb.AppendLine(Loc.T("cs.x1213", $"{cfg.MarginTop:0}", $"{cfg.MarginBottom:0}", $"{cfg.MarginSides:0}"));
            sb.AppendLine(Loc.T("cs.x1214", $"{GridW:0}", $"{GridH:0}", $"{GridMaxAllowedW:0}", $"{GridMaxAllowedH:0}"));
            if (GridExceedsDoor)
            {
                sb.AppendLine(Loc.T("cs.x0021", $"{GridOverflowW:0}", $"{GridOverflowH:0}"));
            }
            if (GlassOverlapCollision)
            {
                sb.AppendLine(Loc.T("cs.x0020", GlassCollisionMessage));
            }
            if (MeterPitchCollision)
            {
                sb.AppendLine(Loc.T("cs.x0020", MeterPitchMessage));
            }
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1405"));
            sb.AppendLine(Loc.T("cs.x1307", $"{2 * (GlassW + GlassH):0}"));
            sb.AppendLine(Loc.T("cs.x1196", $"{cfg.TapeMarginMm:0}", $"{TapePerWindowMm:0}", $"{TapePerWindowMm / 1000.0:0.00}"));
            sb.AppendLine(Loc.T("cs.x1237", $"{TotalTapeM:0.00}"));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1409"));
            sb.AppendLine(Loc.T("cs.x1201", LocksCount));
            sb.AppendLine(Loc.T("cs.x1308", HingesCount));

            if (BatchCount > 1)
            {
                sb.AppendLine();
                sb.AppendLine("════════════════════════════════════════════════════════════════");
                sb.AppendLine(Loc.T("cs.x0032", BatchCount));
                sb.AppendLine("════════════════════════════════════════════════════════════════");
                sb.AppendLine(Loc.T("cs.x1204", BatchCount));
                sb.AppendLine(Loc.T("cs.x1207", BatchMeterCount));
                sb.AppendLine(Loc.T("cs.x1294", $"{GlassW:0}", $"{GlassH:0}", BatchGlassCount, $"{BatchGlassAreaSqM:0.000}"));
                sb.AppendLine(Loc.T("cs.x1223", $"{BatchTotalTapeM:0.00}"));
                sb.AppendLine(Loc.T("cs.x1323", $"{cfg.TapeRollLengthM:0}", $"{BatchTapeRollsNeeded:0}"));
                sb.AppendLine(Loc.T("cs.x1246", BatchLocksCount));
                sb.AppendLine(Loc.T("cs.x1309", BatchHingesCount));
                sb.AppendLine(Loc.T("cs.x1236", $"{BatchTotalWeightKg:0.#}"));
            }
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            return sb.ToString();
        }

        /// <summary>Generates a comprehensive summary report for all groups in a project.</summary>
        public static string GenerateProjectSummary(List<NicheGroup> groups, CabinetConfig baseConfig)
        {
            var sb = new StringBuilder();
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x0033"));
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x0451", $"{DateTime.Now:yyyy-MM-dd HH:mm}"));
            sb.AppendLine(Loc.T("cs.x0414", groups.Count));

            int grandTotalCabinets = 0;
            int grandTotalMeters = 0;
            int grandTotalGlass = 0;
            double grandTotalGlassArea = 0;
            double grandTotalTapeM = 0;
            int grandTotalLocks = 0;
            int grandTotalHinges = 0;
            double grandTotalWeight = 0;

            for (int i = 0; i < groups.Count; i++)
            {
                var g = groups[i];
                var cfg = new CabinetConfig
                {
                    CabinetW = g.BoxW,
                    CabinetH = g.BoxH,
                    CabinetDepth = g.DepthMm > 0 ? g.DepthMm : baseConfig.CabinetDepth,
                    FlangeWidth = baseConfig.FlangeWidth,
                    DoorClearance = baseConfig.DoorClearance,
                    DoorThicknessMm = baseConfig.DoorThicknessMm,
                    BodyThicknessMm = baseConfig.BodyThicknessMm,
                    KFactor = baseConfig.KFactor,
                    InsideBendRadiusMm = baseConfig.InsideBendRadiusMm,
                    TopDoorLockType = baseConfig.TopDoorLockType,
                    TopDoorLockCount = baseConfig.TopDoorLockCount,
                    MainDoorLockType = baseConfig.MainDoorLockType,
                    MainDoorLockCount = baseConfig.MainDoorLockCount,
                    LockEdgeOffsetMm = baseConfig.LockEdgeOffsetMm,
                    LockPlacementMode = baseConfig.LockPlacementMode,
                    LockVerticalOffsetMm = baseConfig.LockVerticalOffsetMm,
                    RiserDoorLockType = baseConfig.RiserDoorLockType,
                    RiserDoorLockCount = baseConfig.RiserDoorLockCount,
                    HasTopDoor = baseConfig.HasTopDoor,
                    TopDoorH = baseConfig.TopDoorH,
                    HasRiserDoor = baseConfig.HasRiserDoor,
                    RiserDoorW = baseConfig.RiserDoorW,
                    RiserIsOnRight = baseConfig.RiserIsOnRight,
                    HasPowerChannelDoor = baseConfig.HasPowerChannelDoor,
                    PowerChannelW = baseConfig.PowerChannelW,
                    PowerChannelLockType = baseConfig.PowerChannelLockType,
                    PowerChannelLockCount = baseConfig.PowerChannelLockCount,
                    MeterCount = baseConfig.MeterCount,
                    MeterColumns = baseConfig.MeterColumns,
                    MeterModelName = baseConfig.MeterModelName,
                    MeterBodyW = baseConfig.MeterBodyW,
                    MeterBodyH = baseConfig.MeterBodyH,
                    MeterBodyDepth = baseConfig.MeterBodyDepth,
                    CutoutW = baseConfig.CutoutW,
                    CutoutH = baseConfig.CutoutH,
                    GlassW = baseConfig.GlassW,
                    GlassH = baseConfig.GlassH,
                    GlassThicknessMm = baseConfig.GlassThicknessMm,
                    GridGapX = baseConfig.GridGapX,
                    GridGapY = baseConfig.GridGapY,
                    MarginTop = baseConfig.MarginTop,
                    MarginBottom = baseConfig.MarginBottom,
                    MarginSides = baseConfig.MarginSides,
                    BatchCount = g.Niches.Count,
                    TapeMarginMm = baseConfig.TapeMarginMm,
                    TapeRollLengthM = baseConfig.TapeRollLengthM
                };

                var bom = cfg.Calculate();

                grandTotalCabinets += bom.BatchCount;
                grandTotalMeters += bom.BatchMeterCount;
                grandTotalGlass += bom.BatchGlassCount;
                grandTotalGlassArea += bom.BatchGlassAreaSqM;
                grandTotalTapeM += bom.BatchTotalTapeM;
                grandTotalLocks += bom.BatchLocksCount;
                grandTotalHinges += bom.BatchHingesCount;
                grandTotalWeight += bom.BatchTotalWeightKg;

                sb.AppendLine();
                sb.AppendLine(Loc.T("cs.x1407", i + 1, $"{g.BoxW:0}", $"{g.BoxH:0}", $"{cfg.CabinetDepth:0}", g.Niches.Count));
                sb.AppendLine(Loc.T("cs.x1289", string.Join(", ", g.Niches.ConvertAll(n => $"({n.Entrance}.{n.NicheNo})"))));
                sb.AppendLine(Loc.T("cs.x1340", $"{cfg.DoorThicknessMm:0.##}", $"{bom.MainDoorBlankW:0}", $"{bom.MainDoorBlankH:0}", $"{bom.TopDoorBlankW:0}", $"{bom.TopDoorBlankH:0}", $"{bom.RiserDoorBlankW:0}", $"{bom.RiserDoorBlankH:0}"));
                sb.AppendLine(Loc.T("cs.x1249", CabinetConfig.GetLockTypeName(cfg.MainDoorLockType), CabinetConfig.GetLockTypeName(cfg.TopDoorLockType), CabinetConfig.GetLockTypeName(cfg.RiserDoorLockType)));
                sb.AppendLine(Loc.T("cs.x1354", $"{cfg.GlassW:0}", $"{cfg.GlassH:0}", bom.BatchGlassCount, $"{bom.BatchGlassAreaSqM:0.000}"));
                sb.AppendLine(Loc.T("cs.x1362", $"{bom.BatchTotalTapeM:0.0}", $"{bom.BatchTapeRollsNeeded:0}", $"{cfg.TapeRollLengthM:0}"));
                sb.AppendLine(Loc.T("cs.x1377", bom.BatchLocksCount, bom.BatchHingesCount));
            }

            double grandTapeRolls = Math.Ceiling(grandTotalTapeM / Math.Max(1.0, baseConfig.TapeRollLengthM));

            sb.AppendLine();
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x0036"));
            sb.AppendLine("════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x1240", grandTotalCabinets));
            sb.AppendLine(Loc.T("cs.x1208", grandTotalMeters));
            sb.AppendLine(Loc.T("cs.x1292", $"{baseConfig.GlassW:0}", $"{baseConfig.GlassH:0}", grandTotalGlass, $"{grandTotalGlassArea:0.000}"));
            sb.AppendLine(Loc.T("cs.x1259", $"{grandTotalTapeM:0.0}", $"{grandTapeRolls:0}", $"{baseConfig.TapeRollLengthM:0}"));
            sb.AppendLine(Loc.T("cs.x1247", grandTotalLocks));
            sb.AppendLine(Loc.T("cs.x1309", grandTotalHinges));
            sb.AppendLine(Loc.T("cs.x1234", $"{grandTotalWeight:0.#}"));
            sb.AppendLine("════════════════════════════════════════════════════════════════");

            return sb.ToString();
        }
    }
}
