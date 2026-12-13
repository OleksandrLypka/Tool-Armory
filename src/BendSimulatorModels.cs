using System;
using System.Collections.Generic;
using System.Linq;

namespace ToolArmory
{
    /// <summary>Single bend segment in the part profile (between flange i and i+1).</summary>
    public class PartSegmentItem
    {
        public int Index { get; set; }
        public double LengthMm { get; set; } = 50.0;
        /// <summary>Bend angle to the next flange (+90 = up/left, -90 = down/right, 0 = last flange).</summary>
        public double BendAngleDeg { get; set; } = 90.0;
        /// <summary>Bend sequence order (1..N). 0 for the final flange.</summary>
        public int BendOrder { get; set; } = 1;
        /// <summary>Flip part on this step (180 deg rotation in the horizontal plane).</summary>
        public bool FlipPart { get; set; } = false;
    }

    public class BendStepSimulationResult
    {
        public int StepNumber { get; set; }
        public int BendIndex { get; set; } // 0-based index of bend between segment[BendIndex] and segment[BendIndex+1]
        public double TargetAngleDeg { get; set; }
        public bool IsFlipped { get; set; }
        public bool CanBend => Issues.Count == 0;
        public List<string> Issues { get; set; } = new();
        public List<int> CollidingSegmentIndices { get; set; } = new();
        public double RequiredTonnagePerMeter { get; set; }
        public double RequiredTotalTonnage { get; set; }

        /// <summary>2D part polyline in machine coordinates (0,0 = punch tip at BDC, Y up).</summary>
        public List<ToolPoint2D> PartPolyline { get; set; } = new();
        public List<ToolPoint2D> PunchPolygon { get; set; } = new();
        public List<ToolPoint2D> UpperBeamPolygon { get; set; } = new();
        public List<ToolPoint2D> DiePolygon { get; set; } = new();
        public List<ToolPoint2D> TablePolygon { get; set; } = new();
    }

    public class BendSimulationSummary
    {
        public bool CanBendAll => Steps.Count > 0 && Steps.All(s => s.CanBend);
        public List<BendStepSimulationResult> Steps { get; set; } = new();
        public double MaxTonnagePerMeter => Steps.Count > 0 ? Steps.Max(s => s.RequiredTonnagePerMeter) : 0;
        public double MaxTotalTonnage => Steps.Count > 0 ? Steps.Max(s => s.RequiredTotalTonnage) : 0;
    }

    /// <summary>
    /// 2D Kinematic & Collision Simulation Engine for Press Brake Bending.
    /// Coordinate convention: (0, 0) = bottom of punch tip at BDC (inside bend apex), +X right, +Y UP.
    /// </summary>
    public static class BendSimulatorEngine
    {
        public static List<ToolPoint2D> BuildPunchPolygon(PunchToolInfo punch)
        {
            if (punch == null)
                punch = new PunchToolInfo();

            if (punch.Kind == PunchShapeKind.CustomDxf && punch.CustomProfile != null && punch.CustomProfile.Count >= 3)
                return punch.CustomProfile.ToList();

            double h = Math.Max(40, punch.HeightMm);
            double w = Math.Max(14, punch.BodyWidthMm);
            double halfAng = Math.Clamp(punch.TipAngleDeg / 2.0, 12.0, 60.0) * Math.PI / 180.0;
            double tanA = Math.Tan(halfAng);

            if (punch.Kind == PunchShapeKind.Gooseneck)
            {
                double neckD = Math.Clamp(punch.NeckDepthMm > 0 ? punch.NeckDepthMm : 38.0, 10.0, 120.0);
                double neckH = Math.Clamp(punch.NeckHeightMm > 0 ? punch.NeckHeightMm : 55.0, 18.0, h - 30.0);
                double tipH = Math.Min(18.0, neckH * 0.4);
                double tipRightX = tipH * tanA;
                double tipLeftX = -tipH * tanA;
                double neckWallThick = Math.Max(14.0, w * 0.45);
                double backX = Math.Max(tipRightX + 10.0, neckD + neckWallThick - neckD); // right spine of gooseneck
                double spineRight = Math.Max(tipRightX + 12.0, w * 0.6);
                double pocketInnerRight = Math.Max(4.0, tipRightX * 0.4);
                double topY = h;
                double pocketBottomY = tipH + 4.0;
                double pocketTopY = Math.Min(h - 20.0, pocketBottomY + neckH);

                // Gooseneck profile: pocket opens to the LEFT (-X) so return flanges can tuck in!
                return new List<ToolPoint2D>
                {
                    new(0, 0),
                    new(tipRightX, tipH),
                    new(spineRight, tipH + 14),
                    new(spineRight, topY),
                    new(-neckD, topY),
                    new(-neckD, pocketTopY),
                    new(pocketInnerRight, pocketTopY),
                    new(pocketInnerRight, pocketBottomY),
                    new(tipLeftX, tipH)
                };
            }

            // Straight or Acute punch
            double halfW = w / 2.0;
            double shoulderY = Math.Min(h - 15.0, halfW / Math.Max(0.15, tanA));
            return new List<ToolPoint2D>
            {
                new(0, 0),
                new(halfW, shoulderY),
                new(halfW, h),
                new(-halfW, h),
                new(-halfW, shoulderY)
            };
        }

        public static List<ToolPoint2D> BuildUpperBeamPolygon(PunchToolInfo punch, PressBrakeInfo press)
        {
            double punchH = Math.Max(40, punch?.HeightMm ?? 105);
            double beamH = Math.Max(80, press?.UpperBeamHeightMm ?? 160);
            double halfD = Math.Max(45, (press?.UpperBeamDepthMm ?? 110) / 2.0);
            return new List<ToolPoint2D>
            {
                new(-halfD, punchH),
                new(halfD, punchH),
                new(halfD, punchH + beamH),
                new(-halfD, punchH + beamH)
            };
        }

        public static List<ToolPoint2D> BuildDiePolygon(FactoryDieInfo die, double sheetT, double bendAngleDeg)
        {
            if (die == null)
                die = new FactoryDieInfo { V = 12, Ri = 2.0, Bmin = 9, DieAngleDeg = 85, DieHeightMm = 60, DieWidthMm = 60 };

            if (die.CustomProfile != null && die.CustomProfile.Count >= 3)
                return die.CustomProfile.ToList();

            double v = Math.Max(4.0, die.V);
            double halfV = v / 2.0;
            double halfW = Math.Max(halfV + 14.0, die.DieWidthMm / 2.0);
            double h = Math.Max(30.0, die.DieHeightMm);
            double dieHalfAng = Math.Clamp((die.DieAngleDeg > 0 ? die.DieAngleDeg : 85.0) / 2.0, 15.0, 60.0) * Math.PI / 180.0;
            double vDepth = halfV / Math.Tan(dieHalfAng);

            // Top shoulders of die sit slightly above the punch tip (at Y = topY)
            double bendHalfRad = Math.Clamp((180.0 - Math.Abs(bendAngleDeg)) / 2.0, 15.0, 80.0) * Math.PI / 180.0;
            double topY = Math.Max(1.0, (halfV / Math.Tan(bendHalfRad)) - sheetT - die.Ri * 0.4);
            double bottomY = topY - h;
            double grooveBottomY = Math.Max(bottomY + 6.0, topY - vDepth);

            return new List<ToolPoint2D>
            {
                new(-halfW, topY),
                new(-halfV, topY),
                new(0, grooveBottomY),
                new(halfV, topY),
                new(halfW, topY),
                new(halfW, bottomY),
                new(-halfW, bottomY)
            };
        }

        public static List<ToolPoint2D> BuildTablePolygon(List<ToolPoint2D> diePoly)
        {
            double dieBottom = diePoly.Count > 0 ? diePoly.Min(p => p.Y) : -60;
            return new List<ToolPoint2D>
            {
                new(-180, dieBottom),
                new(180, dieBottom),
                new(180, dieBottom - 80),
                new(-180, dieBottom - 80)
            };
        }

        public static BendSimulationSummary Simulate(
            IReadOnlyList<PartSegmentItem> segments,
            double sheetThicknessMm,
            double bendLengthMm,
            double tensileStrengthMpa,
            PressBrakeInfo press,
            PunchToolInfo punch,
            FactoryDieInfo die)
        {
            var summary = new BendSimulationSummary();
            if (segments == null || segments.Count < 2)
                return summary;

            int bendCount = segments.Count - 1;
            var orderedBends = Enumerable.Range(0, bendCount)
                .OrderBy(i => segments[i].BendOrder > 0 ? segments[i].BendOrder : 999)
                .ThenBy(i => i)
                .ToList();

            var punchPoly = BuildPunchPolygon(punch);
            var beamPoly = BuildUpperBeamPolygon(punch, press);

            var completedBends = new HashSet<int>();
            int stepNo = 1;

            foreach (int bIdx in orderedBends)
            {
                double rawAngle = segments[bIdx].BendAngleDeg; // +90 = bends UP (positive), -90 = bends DOWN
                if (Math.Abs(rawAngle) < 0.5)
                {
                    completedBends.Add(bIdx);
                    continue;
                }

                double absAngle = Math.Clamp(Math.Abs(rawAngle), 5.0, 165.0);
                // Effective flip: if rawAngle < 0, operator flips sheet upside down to bend in V-die
                bool upsideDown = rawAngle < 0;
                bool flipHoriz = segments[bIdx].FlipPart;

                var diePoly = BuildDiePolygon(die, sheetThicknessMm, absAngle);
                var tablePoly = BuildTablePolygon(diePoly);

                // Build 2D polyline of the sheet at this step:
                // Apex of bend bIdx is at (0, 0).
                // The two flanges adjacent to bend bIdx go symmetrically UP at ±(90 - absAngle/2) from horizontal!
                double halfIncludedRad = ((180.0 - absAngle) / 2.0) * Math.PI / 180.0;
                // Right flange leaves (0,0) at angle (90° - halfIncluded) above +X axis -> direction (sin(halfIncluded), cos(halfIncluded))
                double rightDirAngle = Math.PI / 2.0 - halfIncludedRad;
                double leftDirAngle = Math.PI / 2.0 + halfIncludedRad;

                // Determine which side of bend bIdx goes LEFT vs RIGHT depending on flipHoriz
                var pts = new ToolPoint2D[segments.Count + 1];
                pts[bIdx + 1] = new ToolPoint2D(0, 0);

                // Walk forward from bIdx+1 to end (segments[bIdx+1], segments[bIdx+2], ...)
                double dirFwd = flipHoriz ? leftDirAngle : rightDirAngle;
                double signMul = (upsideDown ? -1.0 : 1.0) * (flipHoriz ? -1.0 : 1.0);

                for (int s = bIdx + 1; s < segments.Count; s++)
                {
                    double len = Math.Max(1.0, segments[s].LengthMm);
                    var prev = pts[s];
                    pts[s + 1] = new ToolPoint2D(prev.X + len * Math.Cos(dirFwd), prev.Y + len * Math.Sin(dirFwd));

                    // If bend s (after segment s) is already completed, turn dirFwd
                    if (s < bendCount && completedBends.Contains(s))
                    {
                        double turnRad = segments[s].BendAngleDeg * signMul * Math.PI / 180.0;
                        dirFwd += turnRad;
                    }
                }

                // Walk backward from bIdx+1 to 0 (segments[bIdx], segments[bIdx-1], ...)
                double dirBwd = flipHoriz ? rightDirAngle : leftDirAngle;
                for (int s = bIdx; s >= 0; s--)
                {
                    double len = Math.Max(1.0, segments[s].LengthMm);
                    var next = pts[s + 1];
                    pts[s] = new ToolPoint2D(next.X + len * Math.Cos(dirBwd), next.Y + len * Math.Sin(dirBwd));

                    // If bend s-1 (before segment s) is already completed, turn dirBwd
                    if (s - 1 >= 0 && completedBends.Contains(s - 1))
                    {
                        double turnRad = -segments[s - 1].BendAngleDeg * signMul * Math.PI / 180.0;
                        dirBwd += turnRad;
                    }
                }

                var step = new BendStepSimulationResult
                {
                    StepNumber = stepNo,
                    BendIndex = bIdx,
                    TargetAngleDeg = rawAngle,
                    IsFlipped = flipHoriz,
                    PartPolyline = pts.ToList(),
                    PunchPolygon = punchPoly,
                    UpperBeamPolygon = beamPoly,
                    DiePolygon = diePoly,
                    TablePolygon = tablePoly
                };

                // 1. Check Press length
                if (press != null && bendLengthMm > press.MaxBendLengthMm)
                    step.Issues.Add(Loc.T("cs.x0472", $"{bendLengthMm:0}", $"{press.MaxBendLengthMm:0}"));

                // 2. Check B_min on adjacent segments
                double bMin = die?.Bmin ?? Math.Max(5.0, (die?.V ?? 10.0) * 0.7);
                if (segments[bIdx].LengthMm < bMin - 0.1)
                {
                    step.Issues.Add(Loc.T("cs.x0796", bIdx + 1, $"{segments[bIdx].LengthMm:0.#}", $"{bMin:0.#}", $"{die?.V:0.#}"));
                    if (!step.CollidingSegmentIndices.Contains(bIdx)) step.CollidingSegmentIndices.Add(bIdx);
                }
                if (segments[bIdx + 1].LengthMm < bMin - 0.1)
                {
                    step.Issues.Add(Loc.T("cs.x0796", bIdx + 2, $"{segments[bIdx + 1].LengthMm:0.#}", $"{bMin:0.#}", $"{die?.V:0.#}"));
                    if (!step.CollidingSegmentIndices.Contains(bIdx + 1)) step.CollidingSegmentIndices.Add(bIdx + 1);
                }

                // 3. Check Tonnage (workshop table or air bending formula)
                double vDie = Math.Max(4.0, die?.V ?? 12.0);
                double fPerM = KFactorCalculation.GetFactoryTonnage(vDie, sheetThicknessMm);
                if (fPerM <= 0)
                {
                    double fKn = (1.42 * tensileStrengthMpa * sheetThicknessMm * sheetThicknessMm) / vDie;
                    fPerM = Math.Round(fKn / 9.81, 1);
                }
                double totalForce = Math.Round(fPerM * (bendLengthMm / 1000.0), 1);
                step.RequiredTonnagePerMeter = fPerM;
                step.RequiredTotalTonnage = totalForce;

                if (press != null && totalForce > press.MaxForceTons)
                    step.Issues.Add(Loc.T("cs.x0841", $"{totalForce:0.#}", $"{press.MaxForceTons:0}"));
                if (punch != null && fPerM > punch.MaxTonnagePerMeter)
                    step.Issues.Add(Loc.T("cs.x0682", $"{fPerM:0.#}", $"{punch.MaxTonnagePerMeter:0}"));
                if (die != null && fPerM > die.MaxTonnagePerMeter)
                    step.Issues.Add(Loc.T("cs.x0681", $"{fPerM:0.#}", $"{die.MaxTonnagePerMeter:0}"));

                // 4. Check punch angle vs bend angle
                double targetIncluded = 180.0 - absAngle;
                if (punch != null && punch.TipAngleDeg > targetIncluded + 2.0)
                    step.Issues.Add(Loc.T("cs.x0617", $"{punch.TipAngleDeg:0}", $"{targetIncluded:0}"));

                // 5. Geometric 2D collision detection (sheet segments vs Punch, Upper Beam, Die, Table, Self)
                double clearanceSkip = Math.Max(8.0, vDie * 0.65);
                for (int s = 0; s < segments.Count; s++)
                {
                    var pA = pts[s];
                    var pB = pts[s + 1];

                    // Trim immediate contact region near active bend apex (0,0) for the two adjacent flanges
                    var testA = pA;
                    var testB = pB;
                    if (s == bIdx)
                    {
                        if (Dist(pA, pB) <= clearanceSkip) continue;
                        testB = MoveAlong(pB, pA, clearanceSkip);
                    }
                    else if (s == bIdx + 1)
                    {
                        if (Dist(pA, pB) <= clearanceSkip) continue;
                        testA = MoveAlong(pA, pB, clearanceSkip);
                    }

                    bool hitPunch = SegmentIntersectsPolygon(testA, testB, punchPoly);
                    bool hitBeam = SegmentIntersectsPolygon(testA, testB, beamPoly);
                    bool hitDie = SegmentIntersectsPolygon(testA, testB, diePoly);
                    bool hitTable = SegmentIntersectsPolygon(testA, testB, tablePoly);

                    if (hitPunch)
                    {
                        step.Issues.Add(Loc.T("cs.x0589", s + 1));
                        if (!step.CollidingSegmentIndices.Contains(s)) step.CollidingSegmentIndices.Add(s);
                    }
                    if (hitBeam)
                    {
                        step.Issues.Add(Loc.T("cs.x0587", s + 1));
                        if (!step.CollidingSegmentIndices.Contains(s)) step.CollidingSegmentIndices.Add(s);
                    }
                    if (hitDie)
                    {
                        step.Issues.Add(Loc.T("cs.x0588", s + 1));
                        if (!step.CollidingSegmentIndices.Contains(s)) step.CollidingSegmentIndices.Add(s);
                    }
                    if (hitTable)
                    {
                        step.Issues.Add(Loc.T("cs.x0590", s + 1));
                        if (!step.CollidingSegmentIndices.Contains(s)) step.CollidingSegmentIndices.Add(s);
                    }
                }

                // 6. Self-intersection check (non-adjacent sheet segments)
                for (int i = 0; i < segments.Count; i++)
                {
                    for (int j = i + 2; j < segments.Count; j++)
                    {
                        if (SegmentsIntersectStrict(pts[i], pts[i + 1], pts[j], pts[j + 1]))
                        {
                            step.Issues.Add(Loc.T("cs.x0926", i + 1, j + 1));
                            if (!step.CollidingSegmentIndices.Contains(i)) step.CollidingSegmentIndices.Add(i);
                            if (!step.CollidingSegmentIndices.Contains(j)) step.CollidingSegmentIndices.Add(j);
                        }
                    }
                }

                summary.Steps.Add(step);
                completedBends.Add(bIdx);
                stepNo++;
            }

            return summary;
        }

        /// <summary>
        /// Automatically searches for a collision-free bend order (and Flip combinations) for up to 6 bends.
        /// </summary>
        public static bool TryAutoFindSequence(
            List<PartSegmentItem> segments,
            double t, double bendLen, double tensile,
            PressBrakeInfo press, PunchToolInfo punch, FactoryDieInfo die)
        {
            int bendCount = segments.Count - 1;
            if (bendCount <= 0 || bendCount > 6) return false;

            var indices = Enumerable.Range(0, bendCount).ToArray();
            var perms = GetPermutations(indices).Take(720).ToList();

            foreach (var perm in perms)
            {
                // Try both default flips and flipped on bends > 0
                int flipCombos = bendCount <= 4 ? (1 << bendCount) : 2;
                for (int mask = 0; mask < flipCombos; mask++)
                {
                    for (int k = 0; k < bendCount; k++)
                    {
                        segments[perm[k]].BendOrder = k + 1;
                        segments[perm[k]].FlipPart = ((mask >> k) & 1) == 1;
                    }

                    var res = Simulate(segments, t, bendLen, tensile, press, punch, die);
                    if (res.CanBendAll)
                        return true;
                }
            }

            return false;
        }

        private static IEnumerable<int[]> GetPermutations(int[] arr)
        {
            if (arr.Length <= 1) { yield return arr; yield break; }
            for (int i = 0; i < arr.Length; i++)
            {
                int first = arr[i];
                var rest = arr.Where((_, idx) => idx != i).ToArray();
                foreach (var sub in GetPermutations(rest))
                {
                    var combined = new int[arr.Length];
                    combined[0] = first;
                    Array.Copy(sub, 0, combined, 1, sub.Length);
                    yield return combined;
                }
            }
        }

        private static double Dist(ToolPoint2D a, ToolPoint2D b) => double.Hypot(a.X - b.X, a.Y - b.Y);

        private static ToolPoint2D MoveAlong(ToolPoint2D from, ToolPoint2D to, double dist)
        {
            double d = Dist(from, to);
            if (d <= 1e-6) return from;
            double f = Math.Min(1.0, dist / d);
            return new ToolPoint2D(from.X + (to.X - from.X) * f, from.Y + (to.Y - from.Y) * f);
        }

        private static bool SegmentIntersectsPolygon(ToolPoint2D a, ToolPoint2D b, List<ToolPoint2D> poly)
        {
            if (poly == null || poly.Count < 3) return false;
            if (PointInPolygon(a, poly) || PointInPolygon(b, poly)) return true;
            var mid = new ToolPoint2D((a.X + b.X) * 0.5, (a.Y + b.Y) * 0.5);
            if (PointInPolygon(mid, poly)) return true;

            for (int i = 0; i < poly.Count; i++)
            {
                var p1 = poly[i];
                var p2 = poly[(i + 1) % poly.Count];
                if (SegmentsIntersectStrict(a, b, p1, p2))
                    return true;
            }
            return false;
        }

        private static bool PointInPolygon(ToolPoint2D pt, List<ToolPoint2D> poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                double xi = poly[i].X, yi = poly[i].Y;
                double xj = poly[j].X, yj = poly[j].Y;
                bool intersect = ((yi > pt.Y) != (yj > pt.Y)) &&
                                 (pt.X < (xj - xi) * (pt.Y - yi) / ((yj - yi) == 0 ? 1e-12 : (yj - yi)) + xi);
                if (intersect) inside = !inside;
            }
            return inside;
        }

        private static bool SegmentsIntersectStrict(ToolPoint2D p1, ToolPoint2D p2, ToolPoint2D p3, ToolPoint2D p4)
        {
            double d1 = Cross(p3, p4, p1);
            double d2 = Cross(p3, p4, p2);
            double d3 = Cross(p1, p2, p3);
            double d4 = Cross(p1, p2, p4);

            const double eps = 1e-5;
            if (((d1 > eps && d2 < -eps) || (d1 < -eps && d2 > eps)) &&
                ((d3 > eps && d4 < -eps) || (d3 < -eps && d4 > eps)))
                return true;

            return false;
        }

        private static double Cross(ToolPoint2D a, ToolPoint2D b, ToolPoint2D c)
            => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
    }
}
