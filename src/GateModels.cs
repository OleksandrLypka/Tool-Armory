using System;
using System.Collections.Generic;
using System.Text;

namespace ToolArmory
{
    public enum GateStructureType
    {
        DoubleSwing = 0, // Double-leaf swing gate
        SingleSwing = 1, // Single-leaf swing gate
        Sliding = 2      // Sliding (slides along wall)
    }

    public enum GateHingeMode
    {
        Inward90 = 0,     // Inward (0..90 deg)
        Outward90 = 1,    // Outward (0..90 deg)
        Swing180 = 2,     // Double 180 deg wall-mount hinge
        PendulumBoth = 3  // Swinging -90..+90 deg (both inward and outward)
    }

    public enum GateInfillStyle
    {
        SingleDiagonal = 0, // Single diagonal
        CrossDiagonals = 1, // Two diagonals (X-brace)
        VerticalBars = 2,   // Vertical pickets (by pitch)
        HorizontalBars = 3, // Horizontal crossbars (by pitch)
        Mixed = 4           // Mixed pattern (diagonal + verticals + horizontal)
    }

    public class GateProfileSpec
    {
        public string Name { get; set; } = "";
        public double W { get; set; }
        public double H { get; set; }
        public double T { get; set; }
        public double KgPerM => Math.Round(((2 * (W + H) - 4 * T) * T * 0.00785), 2);
    }

    public class GateConfig
    {
        public GateStructureType StructureType { get; set; } = GateStructureType.DoubleSwing;
        public GateHingeMode HingeMode { get; set; } = GateHingeMode.Swing180;

        public double WallHeightMm { get; set; } = 2000;
        public double GateOpeningWMm { get; set; } = 3600;
        public double TopOffsetMm { get; set; } = 20;
        public double BottomOffsetMm { get; set; } = 50;
        public double HingeGapMm { get; set; } = 30;
        public double CenterGapMm { get; set; } = 5;
        public double DualHingeOffsetMm { get; set; } = 60; // Center-to-center distance of double 180 deg hinge

        // Sliding gate extras
        public double SlidingOverlapMm { get; set; } = 150;
        public double CounterweightPct { get; set; } = 40;
        public bool SlidingLeft { get; set; } = true; // true = left (away from wicket), false = right

        // Wicket gate - independent settings
        public bool HasWicket { get; set; } = true;
        public double WicketOpeningWMm { get; set; } = 1000;
        public double WicketTopOffsetMm { get; set; } = 20;
        public double WicketBottomOffsetMm { get; set; } = 50;
        public double WicketHingeGapMm { get; set; } = 30;
        public bool WicketHingeOnRight { get; set; } = true; // true = hinges on right, false = on left
        public GateHingeMode WicketHingeMode { get; set; } = GateHingeMode.Outward90;
        public double MidWallWMm { get; set; } = 550; // Width of middle post between gate and wicket

        // Profiles: Frame (gates), Wicket frame, Posts, Brace/Infill
        public GateProfileSpec FrameProfile { get; set; } = new() { Name = "60×40×2", W = 60, H = 40, T = 2 };
        public GateProfileSpec WicketFrameProfile { get; set; } = new() { Name = "60×40×2", W = 60, H = 40, T = 2 };
        public GateProfileSpec PostProfile { get; set; } = new() { Name = "80×80×3", W = 80, H = 80, T = 3 };
        public GateProfileSpec BraceProfile { get; set; } = new() { Name = "40×20×2", W = 40, H = 20, T = 2 };
        public GateInfillStyle InfillStyle { get; set; } = GateInfillStyle.SingleDiagonal;
        public int GateSectionsCount { get; set; } = 1; // Divide each leaf into 1..4 sections
        public bool UseDiag1 { get; set; } = true;
        public bool UseDiag2 { get; set; } = false;
        public bool UseVerticals { get; set; } = false;
        public int VerticalCount { get; set; } = 4;
        public bool UseHorizontals { get; set; } = false;
        public int HorizontalCount { get; set; } = 3;
        public bool ApplyToWicket { get; set; } = true;
        public int InfillCount { get; set; } = 5; // legacy compat
    }

    public class GateCutItem
    {
        public string Element { get; set; } = "";
        public string Profile { get; set; } = "";
        public int Qty { get; set; }
        public double LengthMm { get; set; }
        public string CutAngles { get; set; } = "45° / 45°";
        public double TotalMeters => Math.Round(Qty * LengthMm / 1000.0, 2);
    }

    public class GateCalcResult
    {
        public double LeafW { get; set; }
        public double LeafH { get; set; }
        public int LeafCount { get; set; }
        public double SlidingTotalW { get; set; }
        public double WicketW { get; set; }
        public double WicketH { get; set; }

        public double FrameTotalM { get; set; }
        public double FrameWeightKg { get; set; }
        public double BraceTotalM { get; set; }
        public double BraceWeightKg { get; set; }
        public double TotalWeightKg { get; set; }
        public double SingleLeafWeightKg { get; set; }
        public int HingesCount { get; set; }
        public string HingeRecommendation { get; set; } = "";
        public string InfillPitchInfo { get; set; } = "";
        public double VerticalPitchMm { get; set; }
        public double HorizontalPitchMm { get; set; }
        public double SectionInnerW { get; set; }
        public bool HasCollision { get; set; }
        public string CollisionMessage { get; set; } = Loc.T("ui.x022");

        public List<GateCutItem> CutList { get; set; } = new();
        public string SummaryText { get; set; } = "";
    }

    public static class GateCalculator
    {
        public static readonly GateProfileSpec[] StandardProfiles =
        {
            new() { Name = "60×40×2", W = 60, H = 40, T = 2 },
            new() { Name = "60×40×3", W = 60, H = 40, T = 3 },
            new() { Name = "50×30×2", W = 50, H = 30, T = 2 },
            new() { Name = "40×40×2", W = 40, H = 40, T = 2 },
            new() { Name = "40×20×2", W = 40, H = 20, T = 2 },
            new() { Name = "30×20×2", W = 30, H = 20, T = 2 },
            new() { Name = "20×20×1.5", W = 20, H = 20, T = 1.5 }
        };

        public static GateProfileSpec[] StandardPostProfiles => new GateProfileSpec[] {
            new() { Name = "80×80×3", W = 80, H = 80, T = 3 },
            new() { Name = "80×80×2", W = 80, H = 80, T = 2 },
            new() { Name = "100×100×4", W = 100, H = 100, T = 4 },
            new() { Name = "100×100×3", W = 100, H = 100, T = 3 },
            new() { Name = "60×60×3", W = 60, H = 60, T = 3 },
            new() { Name = "60×60×2", W = 60, H = 60, T = 2 },
            new() { Name = Loc.T("cs.x0514"), W = 40, H = 4, T = 4 }
        };

        public static GateCalcResult Calculate(GateConfig cfg)
        {
            var res = new GateCalcResult();
            double leafH = Math.Max(200, cfg.WallHeightMm - cfg.TopOffsetMm - cfg.BottomOffsetMm);
            res.LeafH = Math.Round(leafH, 1);

            double fW = cfg.FrameProfile.W; // width of frame tube visible in elevation

            if (cfg.StructureType == GateStructureType.DoubleSwing)
            {
                res.LeafCount = 2;
                double w = (cfg.GateOpeningWMm - 2 * cfg.HingeGapMm - cfg.CenterGapMm) / 2.0;
                res.LeafW = Math.Round(Math.Max(200, w), 1);
            }
            else if (cfg.StructureType == GateStructureType.SingleSwing)
            {
                res.LeafCount = 1;
                double w = cfg.GateOpeningWMm - 2 * cfg.HingeGapMm;
                res.LeafW = Math.Round(Math.Max(200, w), 1);
            }
            else // Sliding (slides along wall)
            {
                res.LeafCount = 1;
                double clearLeaf = cfg.GateOpeningWMm + cfg.SlidingOverlapMm;
                double tail = Math.Round(cfg.GateOpeningWMm * (cfg.CounterweightPct / 100.0), 1);
                res.LeafW = Math.Round(clearLeaf, 1);
                res.SlidingTotalW = Math.Round(clearLeaf + tail, 1);
            }

            // Gate frame cuts
            double gateWidthForCuts = cfg.StructureType == GateStructureType.Sliding ? res.SlidingTotalW : res.LeafW;
            res.CutList.Add(new GateCutItem
            {
                Element = cfg.StructureType == GateStructureType.Sliding ? Loc.T("cs.x0893") : Loc.T("cs.x0896"),
                Profile = cfg.FrameProfile.Name,
                Qty = res.LeafCount * 2,
                LengthMm = Math.Round(gateWidthForCuts, 1),
                CutAngles = "45° / 45°"
            });
            res.CutList.Add(new GateCutItem
            {
                Element = cfg.StructureType == GateStructureType.Sliding ? Loc.T("cs.x0892") : Loc.T("cs.x0895"),
                Profile = cfg.FrameProfile.Name,
                Qty = res.LeafCount * 2,
                LengthMm = Math.Round(res.LeafH, 1),
                CutAngles = "45° / 45°"
            });

            // Orange infill / diagonal braces inside inner opening of each gate leaf (with optional sections 1..4)
            double innerW = Math.Max(50, res.LeafW - 2 * fW);
            double innerH = Math.Max(50, res.LeafH - 2 * fW);
            int sections = Math.Clamp(cfg.GateSectionsCount, 1, 4);
            double secW = (innerW - (sections - 1) * cfg.BraceProfile.W) / sections;
            res.SectionInnerW = Math.Round(secW, 1);

            if (sections > 1)
            {
                res.CutList.Add(new GateCutItem
                {
                    Element = Loc.T("cs.x0966", sections),
                    Profile = cfg.BraceProfile.Name,
                    Qty = res.LeafCount * (sections - 1),
                    LengthMm = Math.Round(innerH, 1),
                    CutAngles = "90° / 90°"
                });
            }

            double diagLen = Math.Round(Math.Sqrt(secW * secW + innerH * innerH), 1);
            double diagAngle = Math.Round(Math.Atan2(innerH, secW) * 180.0 / Math.PI, 1);
            var pitchParts = new List<string>();
            if (sections > 1) pitchParts.Add(Loc.T("cs.x0256", sections, $"{secW:0.#}"));

            int diagCountPerSec = (cfg.UseDiag1 ? 1 : 0) + (cfg.UseDiag2 ? 1 : 0);
            if (diagCountPerSec > 0)
            {
                res.CutList.Add(new GateCutItem
                {
                    Element = diagCountPerSec == 2 ? Loc.T("cs.x0748") : Loc.T("cs.x0747"),
                    Profile = cfg.BraceProfile.Name,
                    Qty = res.LeafCount * sections * diagCountPerSec,
                    LengthMm = diagLen,
                    CutAngles = $"{diagAngle:0.#}° / {90 - diagAngle:0.#}°"
                });
                pitchParts.Add(Loc.T("cs.x0242", diagCountPerSec, $"{diagLen:0.#}", $"{diagAngle:0.#}"));
            }

            if (cfg.UseVerticals)
            {
                int vCnt = Math.Max(1, cfg.VerticalCount);
                double pitchX = Math.Round(secW / (vCnt + 1), 1);
                double clearX = Math.Round(pitchX - cfg.BraceProfile.W, 1);
                res.VerticalPitchMm = pitchX;
                res.CutList.Add(new GateCutItem
                {
                    Element = Loc.T("cs.x0752", $"{pitchX:0.#}"),
                    Profile = cfg.BraceProfile.Name,
                    Qty = res.LeafCount * sections * vCnt,
                    LengthMm = Math.Round(innerH, 1),
                    CutAngles = "90° / 90°"
                });
                pitchParts.Add(Loc.T("cs.x0367", vCnt, $"{pitchX:0.#}", $"{clearX:0.#}"));
            }

            if (cfg.UseHorizontals)
            {
                int hCnt = Math.Max(1, cfg.HorizontalCount);
                double pitchY = Math.Round(innerH / (hCnt + 1), 1);
                double clearY = Math.Round(pitchY - cfg.BraceProfile.H, 1);
                res.HorizontalPitchMm = pitchY;
                res.CutList.Add(new GateCutItem
                {
                    Element = Loc.T("cs.x0754", $"{pitchY:0.#}"),
                    Profile = cfg.BraceProfile.Name,
                    Qty = res.LeafCount * sections * hCnt,
                    LengthMm = Math.Round(secW, 1),
                    CutAngles = "90° / 90°"
                });
                pitchParts.Add(Loc.T("cs.x0442", hCnt, $"{pitchY:0.#}", $"{clearY:0.#}"));
            }

            res.InfillPitchInfo = pitchParts.Count > 0 ? string.Join(" | ", pitchParts) : Loc.T("cs.x0335");

            if (cfg.StructureType == GateStructureType.Sliding && res.SlidingTotalW > res.LeafW)
            {
                double tailW = res.SlidingTotalW - res.LeafW;
                double tailDiag = Math.Round(Math.Sqrt(tailW * tailW + innerH * innerH), 1);
                res.CutList.Add(new GateCutItem
                {
                    Element = Loc.T("cs.x0965"),
                    Profile = cfg.FrameProfile.Name,
                    Qty = 1,
                    LengthMm = Math.Round(innerH, 1),
                    CutAngles = "90° / 90°"
                });
                res.CutList.Add(new GateCutItem
                {
                    Element = Loc.T("cs.x0749"),
                    Profile = cfg.BraceProfile.Name,
                    Qty = 1,
                    LengthMm = tailDiag,
                    CutAngles = Loc.T("cs.x1165")
                });
            }

            // Wicket gate - independent dimensions and settings
            if (cfg.HasWicket)
            {
                var wFrame = cfg.WicketFrameProfile ?? cfg.FrameProfile;
                double wfW = wFrame.W;
                res.WicketW = Math.Round(Math.Max(200, cfg.WicketOpeningWMm - 2 * cfg.WicketHingeGapMm), 1);
                res.WicketH = Math.Round(Math.Max(200, cfg.WallHeightMm - cfg.WicketTopOffsetMm - cfg.WicketBottomOffsetMm), 1);

                res.CutList.Add(new GateCutItem
                {
                    Element = Loc.T("cs.x0898"),
                    Profile = wFrame.Name,
                    Qty = 2,
                    LengthMm = res.WicketW,
                    CutAngles = "45° / 45°"
                });
                res.CutList.Add(new GateCutItem
                {
                    Element = Loc.T("cs.x0897"),
                    Profile = wFrame.Name,
                    Qty = 2,
                    LengthMm = res.WicketH,
                    CutAngles = "45° / 45°"
                });

                double wInnerW = Math.Max(50, res.WicketW - 2 * wfW);
                double wInnerH = Math.Max(50, res.WicketH - 2 * wfW);
                double wDiag = Math.Round(Math.Sqrt(wInnerW * wInnerW + wInnerH * wInnerH), 1);
                double wAng = Math.Round(Math.Atan2(wInnerH, wInnerW) * 180.0 / Math.PI, 1);

                if (cfg.ApplyToWicket)
                {
                    int wDiagCnt = (cfg.UseDiag1 ? 1 : 0) + (cfg.UseDiag2 ? 1 : 0);
                    if (wDiagCnt > 0)
                    {
                        res.CutList.Add(new GateCutItem
                        {
                            Element = Loc.T("cs.x0750"),
                            Profile = cfg.BraceProfile.Name,
                            Qty = wDiagCnt,
                            LengthMm = wDiag,
                            CutAngles = $"{wAng:0.#}° / {90 - wAng:0.#}°"
                        });
                    }
                    if (cfg.UseVerticals)
                    {
                        int wv = Math.Max(1, cfg.VerticalCount);
                        double wpX = Math.Round(wInnerW / (wv + 1), 1);
                        res.CutList.Add(new GateCutItem
                        {
                            Element = Loc.T("cs.x0753", $"{wpX:0.#}"),
                            Profile = cfg.BraceProfile.Name,
                            Qty = wv,
                            LengthMm = Math.Round(wInnerH, 1),
                            CutAngles = "90° / 90°"
                        });
                    }
                    if (cfg.UseHorizontals)
                    {
                        int wh = Math.Max(1, cfg.HorizontalCount);
                        double wpY = Math.Round(wInnerH / (wh + 1), 1);
                        res.CutList.Add(new GateCutItem
                        {
                            Element = Loc.T("cs.x0755", $"{wpY:0.#}"),
                            Profile = cfg.BraceProfile.Name,
                            Qty = wh,
                            LengthMm = Math.Round(wInnerW, 1),
                            CutAngles = "90° / 90°"
                        });
                    }
                }
                else
                {
                    res.CutList.Add(new GateCutItem
                    {
                        Element = Loc.T("cs.x0750"),
                        Profile = cfg.BraceProfile.Name,
                        Qty = 1,
                        LengthMm = wDiag,
                        CutAngles = $"{wAng:0.#}° / {90 - wAng:0.#}°"
                    });
                    res.CutList.Add(new GateCutItem
                    {
                        Element = Loc.T("cs.x0746"),
                        Profile = cfg.BraceProfile.Name,
                        Qty = 1,
                        LengthMm = Math.Round(wInnerW * 0.5, 1),
                        CutAngles = Loc.T("cs.x0114")
                    });
                }
            }

            // Totals by profile
            double fM = 0, bM = 0;
            foreach (var c in res.CutList)
            {
                if (c.Profile == cfg.FrameProfile.Name) fM += c.TotalMeters;
                else bM += c.TotalMeters;
            }
            res.FrameTotalM = Math.Round(fM, 2);
            res.BraceTotalM = Math.Round(bM, 2);
            res.FrameWeightKg = Math.Round(fM * cfg.FrameProfile.KgPerM, 1);
            res.BraceWeightKg = Math.Round(bM * cfg.BraceProfile.KgPerM, 1);
            res.TotalWeightKg = Math.Round(res.FrameWeightKg + res.BraceWeightKg, 1);

            if (cfg.StructureType == GateStructureType.Sliding)
                res.HingesCount = cfg.HasWicket ? 2 : 0;
            else
                res.HingesCount = (res.LeafCount * 2) + (cfg.HasWicket ? 2 : 0);

            // Single leaf weight (frame + brace) and recommended hinge diameter (assuming ~1.5x with cladding/sheeting)
            double singleFrameM = (2 * (res.LeafW + res.LeafH)) / 1000.0;
            double singleBraceM = diagLen / 1000.0;
            res.SingleLeafWeightKg = Math.Round(singleFrameM * cfg.FrameProfile.KgPerM + singleBraceM * cfg.BraceProfile.KgPerM, 1);
            double designLeafLoadKg = res.SingleLeafWeightKg * 1.5; // +50% reserve for cladding / corrugated sheet / wind load

            string recDiam;
            if (designLeafLoadKg <= 40) recDiam = Loc.T("cs.x0293");
            else if (designLeafLoadKg <= 80) recDiam = Loc.T("cs.x0298");
            else if (designLeafLoadKg <= 140) recDiam = Loc.T("cs.x0300");
            else if (designLeafLoadKg <= 220) recDiam = Loc.T("cs.x0302");
            else recDiam = Loc.T("cs.x0305");

            res.HingeRecommendation = Loc.T("cs.x0963", $"{res.SingleLeafWeightKg:0.#}", $"{designLeafLoadKg:0.#}", recDiam);

            // Collision Detection
            var collisions = new List<string>();
            if (cfg.StructureType == GateStructureType.DoubleSwing && cfg.CenterGapMm < 2)
                collisions.Add(Loc.T("cs.x0512"));

            if (cfg.HasWicket)
            {
                if (cfg.StructureType == GateStructureType.Sliding)
                {
                    if (!cfg.SlidingLeft)
                    {
                        collisions.Add(Loc.T("cs.x0419"));
                    }
                    else
                    {
                        double overlapRight = cfg.SlidingOverlapMm * 0.5;
                        if (overlapRight > cfg.MidWallWMm)
                            collisions.Add(Loc.T("cs.x0688", $"{overlapRight:0}", $"{cfg.MidWallWMm:0}"));
                    }
                }
                else
                {
                    bool gateHasRightHinge = cfg.StructureType == GateStructureType.DoubleSwing;
                    if (gateHasRightHinge && cfg.HingeMode == GateHingeMode.Swing180)
                    {
                        // Right gate leaf folds 180° to the right across the middle pillar
                        if (res.LeafW > cfg.MidWallWMm)
                        {
                            double intrude = Math.Round(res.LeafW - cfg.MidWallWMm, 0);
                            collisions.Add(Loc.T("cs.x0855", $"{res.LeafW:0}", $"{cfg.MidWallWMm:0}", intrude));
                        }
                    }
                    else if (gateHasRightHinge && !cfg.WicketHingeOnRight && cfg.HingeMode == cfg.WicketHingeMode)
                    {
                        double minSep = cfg.MidWallWMm + 2 * cfg.HingeGapMm;
                        if (res.LeafW + res.WicketW > minSep)
                            collisions.Add(Loc.T("cs.x1030", $"{res.LeafW + res.WicketW:0}", $"{minSep:0}"));
                    }
                }
            }

            if (collisions.Count > 0)
            {
                res.HasCollision = true;
                res.CollisionMessage = Loc.T("cs.x1471") + string.Join(" | ", collisions);
            }
            else
            {
                res.HasCollision = false;
                res.CollisionMessage = Loc.T("cs.x1466");
            }

            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cs.x1412"));
            sb.AppendLine(Loc.T("cs.x1365", $"{cfg.WallHeightMm:0}", $"{cfg.TopOffsetMm:0}", $"{cfg.BottomOffsetMm:0}"));
            sb.AppendLine(Loc.T("cs.x1331", $"{cfg.GateOpeningWMm:0}", $"{cfg.HingeGapMm:0}", $"{cfg.CenterGapMm:0}"));
            sb.AppendLine(Loc.T("cs.x1364", $"{res.LeafW:0.#}", $"{res.LeafH:0.#}", res.LeafCount));
            sb.AppendLine(Loc.T("cs.x1198", $"{innerW:0.#}", $"{innerH:0.#}"));
            sb.AppendLine(Loc.T("cs.x1253", res.InfillPitchInfo));
            if (cfg.StructureType == GateStructureType.Sliding)
                sb.AppendLine(Loc.T("cs.x1315", $"{res.SlidingTotalW:0.#}"));
            if (cfg.HasWicket)
                sb.AppendLine(Loc.T("cs.x1378", $"{res.WicketW:0.#}", $"{res.WicketH:0.#}", $"{cfg.WicketOpeningWMm:0}"));
            sb.AppendLine(Loc.T("cs.x1333", cfg.FrameProfile.Name, $"{res.FrameTotalM:0.##}", $"{res.FrameWeightKg:0.#}"));
            sb.AppendLine(Loc.T("cs.x1297", cfg.BraceProfile.Name, $"{res.BraceTotalM:0.##}", $"{res.BraceWeightKg:0.#}"));
            sb.AppendLine(Loc.T("cs.x1337", res.HingeRecommendation));
            res.SummaryText = sb.ToString();

            return res;
        }
    }
}
