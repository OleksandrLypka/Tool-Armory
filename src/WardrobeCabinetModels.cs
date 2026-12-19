using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ToolArmory
{
    public sealed class WardrobeCustomShelf
    {
        public double HeightFromFloorMm { get; set; }
        /// <summary>Optional per-shelf thickness override (<= 0 uses default ShelfThicknessMm).</summary>
        public double ThicknessMm { get; set; } = 0;
    }

    public sealed class WardrobeCustomHook
    {
        public string Wall { get; set; } = "Back"; // "Back", "Left", "Right"
        public double CoordXmm { get; set; }
        public double HeightFromFloorMm { get; set; }
    }

    public sealed class WardrobeCustomSection
    {
        public double WidthMm { get; set; } = 400;
        public List<WardrobeCustomShelf> Shelves { get; set; } = new();
        public bool HasRod { get; set; } = false;
        public double RodHeightFromFloorMm { get; set; } = 1600;
        public List<WardrobeCustomHook> Hooks { get; set; } = new();
    }

    public sealed class WardrobeParams
    {
        public double WidthMm { get; set; } = 800;
        public double HeightMm { get; set; } = 1800;
        public double DepthMm { get; set; } = 500;
        public double PlinthMm { get; set; } = 60;
        public double ThicknessMm { get; set; } = 0.8;
        public double DoorThicknessMm { get; set; } = 0;   // <= 0 means same as ThicknessMm
        public double ShelfThicknessMm { get; set; } = 0;  // <= 0 means same as ThicknessMm
        public double DensityKgM3 { get; set; } = 7850;
        public double FlangeAllowanceMm { get; set; } = 20; // Sheet metal bend flange allowance per edge (0 for LDSP)
        public bool HasVentilation { get; set; } = true;
        public double DoorGapMm { get; set; } = 3.0;

        /// <summary>Free-builder sections (1..6). Each section has its own width, arbitrary shelves, rod, and hooks.</summary>
        public List<WardrobeCustomSection> CustomSections { get; set; } = new();

        // Legacy fallback fields (used only when migrating old settings with empty CustomSections)
        public int Sections { get; set; } = 2;
        public int LayoutMode { get; set; } = 0;
        public bool HasTopShelf { get; set; } = true;
        public double TopShelfDropMm { get; set; } = 280;
        public bool HasBottomShelf { get; set; } = true;
        public double BottomShelfLiftMm { get; set; } = 220;
        public int ExtraShelvesCount { get; set; } = 0;
        public bool HasRod { get; set; } = true;
        public double RodDropBelowShelfMm { get; set; } = 70;
        public int HooksPerSection { get; set; } = 3;
        public int HookPlacementMode { get; set; } = 0;
        public double HookDropBelowShelfMm { get; set; } = 120;
    }

    public sealed class WardrobeBomPart
    {
        public string Name { get; set; } = "";
        public double LengthMm { get; set; }
        public double WidthMm { get; set; }
        public double ThicknessMm { get; set; }
        public int Quantity { get; set; }
        public double SingleAreaM2 => (LengthMm * WidthMm) / 1_000_000.0;
        public double TotalAreaM2 => SingleAreaM2 * Quantity;
        public double WeightKg { get; set; }
    }

    public sealed class WardrobeHookPoint
    {
        public int SectionIndex { get; set; }
        public string Wall { get; set; } = ""; // "Back", "Left", "Right"
        public double CoordXmm { get; set; }   // From left wall of section (or back for side wall)
        public double HeightFromFloorMm { get; set; }
    }

    public sealed class WardrobeShelfPlan
    {
        public int ShelfIndex { get; set; }
        public double HeightFromFloorMm { get; set; }
        public double ThicknessMm { get; set; }
        public bool HasCollision { get; set; }
    }

    public sealed class WardrobeSectionPlan
    {
        public int Index { get; set; }
        public double OuterLeftX { get; set; }
        public double OuterWidthMm { get; set; }
        public double InnerLeftX { get; set; }
        public double InnerWidthMm { get; set; }
        public double DoorWidthMm { get; set; }
        public List<WardrobeShelfPlan> Shelves { get; set; } = new();
        public List<double> ShelfHeightsFromFloorMm => Shelves.Select(s => s.HeightFromFloorMm).ToList();
        public double? RodHeightFromFloorMm { get; set; }
        public List<WardrobeHookPoint> Hooks { get; set; } = new();
        public double HangingClearHeightMm { get; set; }
    }

    public sealed class WardrobeCalcResult
    {
        public WardrobeParams Input { get; set; } = new();
        public double InnerHeightMm { get; set; }
        public double InnerDepthMm { get; set; }
        public double SectionInnerWidthMm { get; set; }
        public double DoorWidthMm { get; set; }
        public double DoorHeightMm { get; set; }

        public List<WardrobeSectionPlan> Sections { get; set; } = new();
        public List<WardrobeBomPart> Parts { get; set; } = new();

        public double TotalSheetAreaM2 { get; set; }
        public double PaintAreaM2 { get; set; }
        public double EstimatedWeightKg { get; set; }

        public int TotalRods { get; set; }
        public int TotalHooks { get; set; }
        public int TotalHinges { get; set; }
        public int TotalLocks { get; set; }
        public int TotalShelfPins { get; set; }

        public List<string> Warnings { get; set; } = new();
    }

    public static class WardrobeCalculator
    {
        /// <summary>Builds a preset's full WardrobeParams including CustomSections.</summary>
        public static WardrobeParams BuildPreset(string tag)
        {
            return tag switch
            {
                "locker1" => new WardrobeParams
                {
                    WidthMm = 400, HeightMm = 1800, DepthMm = 500, PlinthMm = 60,
                    ThicknessMm = 0.8, DoorThicknessMm = 0, ShelfThicknessMm = 0, FlangeAllowanceMm = 20,
                    HasVentilation = true,
                    CustomSections = new List<WardrobeCustomSection>
                    {
                        new()
                        {
                            WidthMm = 400,
                            Shelves = new List<WardrobeCustomShelf>
                            {
                                new() { HeightFromFloorMm = 280 },
                                new() { HeightFromFloorMm = 1520 }
                            },
                            HasRod = true,
                            RodHeightFromFloorMm = 1450,
                            Hooks = BuildDistributedHooks(398, 460, 1400, 2, 1)
                        }
                    }
                },
                "combo" => new WardrobeParams
                {
                    WidthMm = 900, HeightMm = 1900, DepthMm = 500, PlinthMm = 80,
                    ThicknessMm = 0.8, DoorThicknessMm = 0, ShelfThicknessMm = 0, FlangeAllowanceMm = 20,
                    HasVentilation = true,
                    CustomSections = new List<WardrobeCustomSection>
                    {
                        new()
                        {
                            WidthMm = 450,
                            Shelves = BuildEvenShelves(80, 1900, 4)
                        },
                        new()
                        {
                            WidthMm = 450,
                            Shelves = new List<WardrobeCustomShelf>
                            {
                                new() { HeightFromFloorMm = 300 },
                                new() { HeightFromFloorMm = 1600 }
                            },
                            HasRod = true,
                            RodHeightFromFloorMm = 1530,
                            Hooks = BuildDistributedHooks(448, 460, 1480, 3, 2)
                        }
                    }
                },
                "shelves" => new WardrobeParams
                {
                    WidthMm = 800, HeightMm = 1800, DepthMm = 450, PlinthMm = 60,
                    ThicknessMm = 0.8, DoorThicknessMm = 0, ShelfThicknessMm = 0, FlangeAllowanceMm = 20,
                    HasVentilation = false,
                    CustomSections = new List<WardrobeCustomSection>
                    {
                        new() { WidthMm = 400, Shelves = BuildEvenShelves(60, 1800, 4) },
                        new() { WidthMm = 400, Shelves = BuildEvenShelves(60, 1800, 4) }
                    }
                },
                "tool_cab" => new WardrobeParams
                {
                    WidthMm = 2150, HeightMm = 2200, DepthMm = 750, PlinthMm = 100,
                    ThicknessMm = 1.2, DoorThicknessMm = 1.5, ShelfThicknessMm = 1.5, FlangeAllowanceMm = 20,
                    HasVentilation = false,
                    CustomSections = new List<WardrobeCustomSection>
                    {
                        new()
                        {
                            WidthMm = 1000,
                            Shelves = new List<WardrobeCustomShelf>
                            {
                                new() { HeightFromFloorMm = 850 },
                                new() { HeightFromFloorMm = 1750 }
                            },
                            HasRod = false,
                            RodHeightFromFloorMm = 1680,
                            Hooks = BuildDistributedHooks(997, 710, 1700, 3, 0)
                        },
                        new()
                        {
                            WidthMm = 1150,
                            Shelves = new List<WardrobeCustomShelf>
                            {
                                new() { HeightFromFloorMm = 850 },
                                new() { HeightFromFloorMm = 1300 },
                                new() { HeightFromFloorMm = 1750 }
                            }
                        }
                    }
                },
                _ => new WardrobeParams // "locker2" default
                {
                    WidthMm = 800, HeightMm = 1800, DepthMm = 500, PlinthMm = 60,
                    ThicknessMm = 0.8, DoorThicknessMm = 0, ShelfThicknessMm = 0, FlangeAllowanceMm = 20,
                    HasVentilation = true,
                    CustomSections = new List<WardrobeCustomSection>
                    {
                        new()
                        {
                            WidthMm = 400,
                            Shelves = new List<WardrobeCustomShelf>
                            {
                                new() { HeightFromFloorMm = 280 },
                                new() { HeightFromFloorMm = 1520 }
                            },
                            HasRod = true,
                            RodHeightFromFloorMm = 1450,
                            Hooks = BuildDistributedHooks(398, 460, 1400, 3, 0)
                        },
                        new()
                        {
                            WidthMm = 400,
                            Shelves = new List<WardrobeCustomShelf>
                            {
                                new() { HeightFromFloorMm = 280 },
                                new() { HeightFromFloorMm = 1520 }
                            },
                            HasRod = true,
                            RodHeightFromFloorMm = 1450,
                            Hooks = BuildDistributedHooks(398, 460, 1400, 3, 0)
                        }
                    }
                }
            };
        }

        public static List<WardrobeCustomShelf> BuildEvenShelves(double plinthMm, double heightMm, int count)
        {
            var list = new List<WardrobeCustomShelf>();
            if (count <= 0) return list;
            double innerH = Math.Max(100, heightMm - plinthMm);
            double step = innerH / (count + 1);
            for (int k = 1; k <= count; k++)
                list.Add(new WardrobeCustomShelf { HeightFromFloorMm = Math.Round(plinthMm + k * step, 0) });
            return list;
        }

        public static List<WardrobeCustomHook> BuildDistributedHooks(double secInnerW, double innerD, double heightY, int count, int placementMode)
        {
            var list = new List<WardrobeCustomHook>();
            count = Math.Clamp(count, 0, 12);
            if (count == 0) return list;

            if (placementMode == 0) // Back wall
            {
                double margin = Math.Min(120, secInnerW / (count + 1));
                double usable = Math.Max(0, secInnerW - 2 * margin);
                for (int h = 0; h < count; h++)
                {
                    double xLocal = count == 1 ? secInnerW * 0.5 : margin + h * (usable / (count - 1));
                    list.Add(new WardrobeCustomHook { Wall = "Back", CoordXmm = Math.Round(xLocal, 1), HeightFromFloorMm = Math.Round(heightY, 1) });
                }
            }
            else if (placementMode == 1) // Side walls
            {
                int leftCnt = (count + 1) / 2;
                int rightCnt = count / 2;
                for (int h = 0; h < leftCnt; h++)
                    list.Add(new WardrobeCustomHook { Wall = "Left", CoordXmm = Math.Round((h + 1) * (innerD / (leftCnt + 1)), 1), HeightFromFloorMm = Math.Round(heightY, 1) });
                for (int h = 0; h < rightCnt; h++)
                    list.Add(new WardrobeCustomHook { Wall = "Right", CoordXmm = Math.Round((h + 1) * (innerD / (rightCnt + 1)), 1), HeightFromFloorMm = Math.Round(heightY, 1) });
            }
            else // Back + Sides
            {
                if (count >= 2)
                {
                    list.Add(new WardrobeCustomHook { Wall = "Left", CoordXmm = Math.Round(innerD * 0.5, 1), HeightFromFloorMm = Math.Round(heightY, 1) });
                    list.Add(new WardrobeCustomHook { Wall = "Right", CoordXmm = Math.Round(innerD * 0.5, 1), HeightFromFloorMm = Math.Round(heightY, 1) });
                }
                int backCnt = count == 1 ? 1 : Math.Max(0, count - 2);
                for (int h = 0; h < backCnt; h++)
                    list.Add(new WardrobeCustomHook { Wall = "Back", CoordXmm = Math.Round((h + 1) * (secInnerW / (backCnt + 1)), 1), HeightFromFloorMm = Math.Round(heightY, 1) });
            }
            return list;
        }

        public static List<WardrobeCustomSection> BuildSectionsFromLegacy(WardrobeParams p)
        {
            int secCount = Math.Clamp(p.Sections, 1, 6);
            double W = Math.Clamp(p.WidthMm, 250, 4000);
            double H = Math.Clamp(p.HeightMm, 600, 3000);
            double D = Math.Clamp(p.DepthMm, 250, 1200);
            double plinth = Math.Clamp(p.PlinthMm, 0, Math.Min(300, H * 0.25));
            double secW = Math.Round(W / secCount, 1);
            double innerD = Math.Max(150, D - 24);
            var list = new List<WardrobeCustomSection>();

            for (int s = 0; s < secCount; s++)
            {
                bool shelfOnly = p.LayoutMode == 2
                    || (p.LayoutMode == 1 && s == 0 && secCount > 1)
                    || (p.LayoutMode == 3 && s > 0 && secCount > 1);
                var sec = new WardrobeCustomSection { WidthMm = secW };
                if (shelfOnly)
                {
                    sec.Shelves = BuildEvenShelves(plinth, H, Math.Max(1, p.ExtraShelvesCount));
                }
                else
                {
                    double topY = H;
                    if (p.HasTopShelf)
                    {
                        topY = Math.Round(H - p.TopShelfDropMm, 0);
                        if (topY > plinth + 200) sec.Shelves.Add(new WardrobeCustomShelf { HeightFromFloorMm = topY });
                    }
                    if (p.HasBottomShelf)
                    {
                        double botY = Math.Round(plinth + p.BottomShelfLiftMm, 0);
                        if (botY < topY - 200) sec.Shelves.Add(new WardrobeCustomShelf { HeightFromFloorMm = botY });
                    }
                    sec.HasRod = p.HasRod;
                    sec.RodHeightFromFloorMm = Math.Round(topY - p.RodDropBelowShelfMm, 0);
                    sec.Hooks = BuildDistributedHooks(secW - 4, innerD, topY - p.HookDropBelowShelfMm, p.HooksPerSection, p.HookPlacementMode);
                }
                list.Add(sec);
            }
            return list;
        }

        public static WardrobeCalcResult Calculate(WardrobeParams p)
        {
            p ??= BuildPreset("locker2");
            double W = Math.Clamp(p.WidthMm, 250, 4000);
            double H = Math.Clamp(p.HeightMm, 600, 3000);
            double D = Math.Clamp(p.DepthMm, 250, 1200);
            double plinth = Math.Clamp(p.PlinthMm, 0, Math.Min(350, H * 0.30));
            double t = Math.Clamp(p.ThicknessMm, 0.5, 40.0);
            double doorT = p.DoorThicknessMm > 0 ? Math.Clamp(p.DoorThicknessMm, 0.5, 40.0) : t;
            double defaultShelfT = p.ShelfThicknessMm > 0 ? Math.Clamp(p.ShelfThicknessMm, 0.5, 40.0) : t;
            double density = Math.Clamp(p.DensityKgM3, 300, 9000);
            double flange = Math.Clamp(p.FlangeAllowanceMm, 0, 50);
            double doorGap = Math.Clamp(p.DoorGapMm, 1, 10);

            var customSecs = (p.CustomSections != null && p.CustomSections.Count > 0)
                ? p.CustomSections
                : BuildSectionsFromLegacy(p);

            int secCount = Math.Clamp(customSecs.Count, 1, 6);
            double wallStep = t;
            double innerH = Math.Max(200, H - plinth - 2 * wallStep);
            double innerD = Math.Max(150, D - 2 * wallStep - 20);
            double totalPartitions = (secCount - 1) * wallStep;
            double availInnerW = Math.Max(100 * secCount, W - 2 * wallStep - totalPartitions);

            double sumRawW = customSecs.Take(secCount).Sum(s => Math.Max(100, s.WidthMm));
            double wScale = W / Math.Max(1.0, sumRawW);

            double[] secOuterW = new double[secCount];
            double[] secInnerW = new double[secCount];
            double[] secDoorW = new double[secCount];
            for (int s = 0; s < secCount; s++)
            {
                secOuterW[s] = Math.Round(Math.Max(100, customSecs[s].WidthMm) * wScale, 1);
                double frac = secOuterW[s] / Math.Max(1.0, W);
                secInnerW[s] = Math.Max(100, Math.Round(availInnerW * frac, 1));
                secDoorW[s] = Math.Max(90, Math.Round(secOuterW[s] - doorGap * (secCount + 1.0) / secCount, 1));
            }
            double doorH = Math.Max(200, H - plinth - 2 * doorGap);

            var res = new WardrobeCalcResult
            {
                Input = p,
                InnerHeightMm = innerH,
                InnerDepthMm = innerD,
                SectionInnerWidthMm = Math.Round(secInnerW.Average(), 1),
                DoorWidthMm = Math.Round(secDoorW.Average(), 1),
                DoorHeightMm = doorH
            };

            double innerFloorY = plinth + wallStep;
            double innerCeilY = H - wallStep;
            int totalShelvesCount = 0;
            double curOuterX = 0;
            double curInnerX = wallStep;

            for (int s = 0; s < secCount; s++)
            {
                var src = customSecs[s];
                double thisOuterW = secOuterW[s];
                double thisInnerW = secInnerW[s];

                var plan = new WardrobeSectionPlan
                {
                    Index = s + 1,
                    OuterLeftX = curOuterX,
                    OuterWidthMm = thisOuterW,
                    InnerLeftX = curInnerX,
                    InnerWidthMm = thisInnerW,
                    DoorWidthMm = secDoorW[s]
                };
                curOuterX += thisOuterW;
                curInnerX += thisInnerW + wallStep;

                // Shelves sorted bottom-to-top, clamped safely inside the cavity
                var sortedShelves = (src.Shelves ?? new List<WardrobeCustomShelf>())
                    .OrderBy(sh => sh.HeightFromFloorMm)
                    .ToList();
                for (int k = 0; k < sortedShelves.Count; k++)
                {
                    double y = Math.Clamp(Math.Round(sortedShelves[k].HeightFromFloorMm, 1), innerFloorY + 30, innerCeilY - 30);
                    double shT = sortedShelves[k].ThicknessMm > 0
                        ? Math.Clamp(sortedShelves[k].ThicknessMm, 0.5, 40.0)
                        : defaultShelfT;
                    plan.Shelves.Add(new WardrobeShelfPlan
                    {
                        ShelfIndex = k + 1,
                        HeightFromFloorMm = y,
                        ThicknessMm = shT
                    });
                }
                for (int k = 0; k + 1 < plan.Shelves.Count; k++)
                {
                    var sh1 = plan.Shelves[k];
                    var sh2 = plan.Shelves[k + 1];
                    double gap = sh2.HeightFromFloorMm - sh1.HeightFromFloorMm;
                    double minGap = Math.Max(25.0, sh1.ThicknessMm + sh2.ThicknessMm + 10.0);
                    if (gap < minGap)
                    {
                        sh1.HasCollision = true;
                        sh2.HasCollision = true;
                        res.Warnings.Add(Loc.T("ward.warn.shelf_overlap", s + 1, sh1.ShelfIndex, sh2.ShelfIndex, $"{gap:0.#}"));
                    }
                }
                totalShelvesCount += plan.Shelves.Count;

                // Rod
                if (src.HasRod)
                {
                    double yRod = Math.Clamp(Math.Round(src.RodHeightFromFloorMm, 1), innerFloorY + 80, innerCeilY - 30);
                    plan.RodHeightFromFloorMm = yRod;
                    res.TotalRods++;

                    double belowY = plan.Shelves.Where(sh => sh.HeightFromFloorMm < yRod - 10)
                        .Select(sh => sh.HeightFromFloorMm)
                        .DefaultIfEmpty(innerFloorY)
                        .Max();
                    plan.HangingClearHeightMm = Math.Round(yRod - belowY, 0);

                    if (D < 450)
                        res.Warnings.Add(Loc.T("ward.warn.shallow_rod", $"{D:0}"));
                    if (plan.HangingClearHeightMm < 950)
                        res.Warnings.Add(Loc.T("ward.warn.short_hang", s + 1, $"{plan.HangingClearHeightMm:0}"));
                }

                // Hooks
                if (src.Hooks != null && src.Hooks.Count > 0)
                {
                    foreach (var hk in src.Hooks)
                    {
                        double yHk = Math.Clamp(Math.Round(hk.HeightFromFloorMm, 1), innerFloorY + 40, innerCeilY - 20);
                        double maxX = string.Equals(hk.Wall, "Back", StringComparison.OrdinalIgnoreCase) ? thisInnerW : innerD;
                        double xHk = Math.Clamp(Math.Round(hk.CoordXmm, 1), 15, Math.Max(15, maxX - 15));
                        plan.Hooks.Add(new WardrobeHookPoint
                        {
                            SectionIndex = s + 1,
                            Wall = string.IsNullOrWhiteSpace(hk.Wall) ? "Back" : hk.Wall,
                            CoordXmm = xHk,
                            HeightFromFloorMm = yHk
                        });
                    }
                    res.TotalHooks += plan.Hooks.Count;

                    if (!src.HasRod)
                    {
                        double yTopHk = plan.Hooks.Max(h => h.HeightFromFloorMm);
                        double belowY = plan.Shelves.Where(sh => sh.HeightFromFloorMm < yTopHk - 10)
                            .Select(sh => sh.HeightFromFloorMm)
                            .DefaultIfEmpty(innerFloorY)
                            .Max();
                        plan.HangingClearHeightMm = Math.Round(yTopHk - belowY, 0);
                        if (plan.HangingClearHeightMm < 850)
                            res.Warnings.Add(Loc.T("ward.warn.short_hang", s + 1, $"{plan.HangingClearHeightMm:0}"));
                    }
                }

                res.Sections.Add(plan);
            }

            if (secInnerW.Min() < 250)
                res.Warnings.Add(Loc.T("ward.warn.narrow_sec", $"{secInnerW.Min():0}"));
            res.Warnings = res.Warnings.Distinct().ToList();

            // ── Build BOM Parts ──
            double f2 = 2.0 * flange;
            void AddBom(string name, double len, double wid, double partThick, int qty)
            {
                if (qty <= 0) return;
                var part = new WardrobeBomPart
                {
                    Name = name,
                    LengthMm = Math.Round(len, 1),
                    WidthMm = Math.Round(wid, 1),
                    ThicknessMm = partThick,
                    Quantity = qty
                };
                part.WeightKg = Math.Round(part.TotalAreaM2 * (partThick / 1000.0) * density, 2);
                res.Parts.Add(part);
            }

            AddBom(Loc.T("ward.bom.sides"), H + f2, D + f2, t, 2);
            AddBom(Loc.T("ward.bom.topbot"), W + f2, D + f2, t, 2);
            AddBom(Loc.T("ward.bom.back"), H - plinth + f2, W + f2, t, 1);
            if (secCount > 1)
                AddBom(Loc.T("ward.bom.part"), innerH + f2, innerD + f2, t, secCount - 1);

            // Group doors by unique width
            var doorGroups = res.Sections.GroupBy(s => Math.Round(s.DoorWidthMm, 1)).ToList();
            if (doorGroups.Count == 1)
            {
                AddBom(Loc.T("ward.bom.doors"), doorH + f2, doorGroups[0].Key + f2, doorT, secCount);
            }
            else
            {
                foreach (var sec in res.Sections)
                    AddBom($"{Loc.T("ward.bom.doors")} (#{sec.Index})", doorH + f2, sec.DoorWidthMm + f2, doorT, 1);
            }

            // Group shelves by (width, thickness)
            var allShelves = res.Sections
                .SelectMany(sec => sec.Shelves.Select(sh => (SecIdx: sec.Index, Len: Math.Round(sec.InnerWidthMm - 2 + f2, 1), Wid: Math.Round(innerD - 10 + f2, 1), T: sh.ThicknessMm)))
                .ToList();
            var shelfGroups = allShelves.GroupBy(x => (x.Len, x.Wid, x.T)).ToList();
            foreach (var g in shelfGroups)
            {
                string secList = string.Join(",", g.Select(x => "#" + x.SecIdx).Distinct());
                string label = shelfGroups.Count == 1
                    ? Loc.T("ward.bom.shelves")
                    : $"{Loc.T("ward.bom.shelves")} ({secList})";
                AddBom(label, g.Key.Len, g.Key.Wid, g.Key.T, g.Count());
            }

            if (plinth > 0)
                AddBom(Loc.T("ward.bom.plinth"), W, plinth + flange, t, 2);

            res.TotalSheetAreaM2 = res.Parts.Sum(x => x.TotalAreaM2);
            res.PaintAreaM2 = res.TotalSheetAreaM2 * 2.0;
            res.EstimatedWeightKg = res.Parts.Sum(x => x.WeightKg) + (res.TotalRods * 0.35 + res.TotalHooks * 0.06 + secCount * 0.45);

            int hingesPerDoor = doorH >= 1500 ? 3 : 2;
            res.TotalHinges = secCount * hingesPerDoor;
            res.TotalLocks = secCount;
            res.TotalShelfPins = totalShelvesCount * 4;

            return res;
        }

        public static string FormatReport(WardrobeCalcResult r)
        {
            var p = r.Input;
            var sb = new StringBuilder();
            sb.AppendLine($"═══ {Loc.T("win.ward.title")} ═══");
            sb.AppendLine(Loc.T("cs.x0261", Loc.T("ward.rep.outer"), $"{p.WidthMm:0}", $"{p.HeightMm:0}", $"{p.DepthMm:0}", Loc.T("ward.lbl.plinth"), $"{p.PlinthMm:0}", $"{p.ThicknessMm:0.#}"));
            bool asym = r.Sections.Select(s => s.OuterWidthMm).Distinct().Count() > 1;
            string secWText = asym ? string.Join(" / ", r.Sections.Select(s => $"{s.InnerWidthMm:0}")) : $"{r.SectionInnerWidthMm:0.#}";
            string doorWText = asym ? string.Join(" / ", r.Sections.Select(s => $"{s.DoorWidthMm:0}")) : $"{r.DoorWidthMm:0.#}";
            sb.AppendLine(Loc.T("cs.x0262", Loc.T("ward.rep.sections"), r.Sections.Count, secWText, Loc.T("ward.rep.door"), doorWText, $"{r.DoorHeightMm:0.#}"));
            sb.AppendLine();

            foreach (var sec in r.Sections)
            {
                sb.AppendLine($"▸ {Loc.T("ward.rep.sec_hdr", sec.Index, $"{sec.InnerWidthMm:0.#}")}");
                if (sec.Shelves.Count > 0)
                    sb.AppendLine(Loc.T("cs.x0006", Loc.T("ward.rep.shelves"), string.Join(", ", sec.Shelves.Select(sh => $"{sh.HeightFromFloorMm:0} (t{sh.ThicknessMm:0.##})"))));
                if (sec.RodHeightFromFloorMm.HasValue)
                    sb.AppendLine(Loc.T("cs.x0007", Loc.T("ward.rep.rod"), $"{sec.RodHeightFromFloorMm.Value:0}", $"{p.DepthMm / 2.0:0}", $"{sec.HangingClearHeightMm:0}"));
                if (sec.Hooks.Count > 0)
                {
                    var grouped = sec.Hooks.GroupBy(h => h.Wall);
                    foreach (var g in grouped)
                    {
                        string coords = string.Join(", ", g.Select(h => $"{h.CoordXmm:0}"));
                        sb.AppendLine(Loc.T("cs.x0005", Loc.T("ward.rep.hooks"), g.Key, $"{g.First().HeightFromFloorMm:0}", coords, g.Count()));
                    }
                }
            }

            sb.AppendLine();
            sb.AppendLine($"── {Loc.T("ward.rep.bom")} ──");
            foreach (var part in r.Parts)
                sb.AppendLine($"  • {part.Name}: {part.LengthMm:0} × {part.WidthMm:0} × t{part.ThicknessMm:0.##} ({part.Quantity}) = {part.TotalAreaM2:0.00} m² ({part.WeightKg:0.1} kg)");

            var byThick = r.Parts.GroupBy(x => x.ThicknessMm).OrderBy(g => g.Key).ToList();
            if (byThick.Count > 1)
            {
                sb.AppendLine();
                sb.AppendLine(Loc.T("ward.rep.by_thick") + " " + string.Join("  |  ", byThick.Select(g => $"t{g.Key:0.##}: {g.Sum(x => x.TotalAreaM2):0.00} m² ({g.Sum(x => x.WeightKg):0.1} kg)")));
            }

            sb.AppendLine();
            sb.AppendLine($"{Loc.T("ward.rep.totals", $"{r.TotalSheetAreaM2:0.00}", $"{r.PaintAreaM2:0.00}", $"{r.EstimatedWeightKg:0.1}")}");
            sb.AppendLine($"{Loc.T("ward.rep.hw", r.TotalRods, r.TotalHooks, r.TotalHinges, r.TotalLocks, r.TotalShelfPins)}");
            return sb.ToString();
        }
    }
}
