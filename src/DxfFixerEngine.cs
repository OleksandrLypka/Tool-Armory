using System;
using System.Collections.Generic;
using System.Linq;

namespace ToolArmory
{
    public enum DxfIssueKind
    {
        OpenEndpoint,
        Intersection,
        Duplicate,
        MicroEntity,
        TextEntity
    }

    public class DxfFixOptions
    {
        public double StitchToleranceMm { get; set; } = 0.25;
        public double MicroSegmentToleranceMm { get; set; } = 0.05;
        public double DuplicateToleranceMm { get; set; } = 0.02;
        public double TrimOvershootMm { get; set; } = 1.0;

        public bool StitchOpenContours { get; set; } = true;
        public bool RemoveDuplicates { get; set; } = true;
        public bool RemoveMicroEntities { get; set; } = true;
        public bool TrimShortOvershoots { get; set; } = true;
        public bool RemoveTexts { get; set; } = false;
        public bool MoveToOrigin { get; set; } = false;
    }

    public class DxfIssue
    {
        public DxfIssueKind Kind { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double? SizeMm { get; set; }
        public string Layer { get; set; } = "0";
        public string Description { get; set; } = "";

        public string Icon => Kind switch
        {
            DxfIssueKind.OpenEndpoint => "🔴",
            DxfIssueKind.Intersection => "🟠",
            DxfIssueKind.Duplicate => "🟡",
            DxfIssueKind.MicroEntity => "⚪",
            DxfIssueKind.TextEntity => "💬",
            _ => "•"
        };

        public string KindText => Kind switch
        {
            DxfIssueKind.OpenEndpoint => Loc.T("dxffix.issue.open"),
            DxfIssueKind.Intersection => Loc.T("dxffix.issue.intersect"),
            DxfIssueKind.Duplicate => Loc.T("dxffix.issue.duplicate"),
            DxfIssueKind.MicroEntity => Loc.T("dxffix.issue.micro"),
            DxfIssueKind.TextEntity => Loc.T("dxffix.issue.text"),
            _ => ""
        };

        public string CoordsText => $"({X:0.##}, {Y:0.##})";
    }

    public class DxfAuditReport
    {
        public List<DxfIssue> Issues { get; set; } = new();
        public int TotalEntities { get; set; }
        public int OpenEndpointCount { get; set; }
        public int IntersectionCount { get; set; }
        public int DuplicateCount { get; set; }
        public int MicroEntityCount { get; set; }
        public int TextCount { get; set; }
        public int ClosedContourCount { get; set; }

        public int CriticalIssueCount => OpenEndpointCount + IntersectionCount + DuplicateCount + MicroEntityCount;
        public bool IsLaserReady => TotalEntities > 0 && CriticalIssueCount == 0;
    }

    public class DxfFixResult
    {
        public DxfDocument FixedDocument { get; set; } = new();
        public DxfAuditReport BeforeReport { get; set; } = new();
        public DxfAuditReport AfterReport { get; set; } = new();
        public int DuplicatesRemoved { get; set; }
        public int MicroEntitiesRemoved { get; set; }
        public int OvershootsTrimmed { get; set; }
        public int GapsClosed { get; set; }
        public int ContoursStitched { get; set; }
        public int TextsRemoved { get; set; }
        public bool ShiftedToOrigin { get; set; }
    }

    public class DxfHoleEngraveOptions
    {
        public double TargetDiameterMm { get; set; } = 1.0;
        public double MinSourceDiameterMm { get; set; } = 1.2;
        public double MaxSourceDiameterMm { get; set; } = 40.0; // 0 = no upper limit
        public string TargetLayer { get; set; } = "GRAV";       // empty = keep source layer
        public int TargetColorIndex { get; set; } = 2;          // 2 = Yellow (standard engraving)
        public bool MergeConcentricCountersinks { get; set; } = true;
    }

    public class DxfHoleEngraveResult
    {
        public DxfDocument Document { get; set; } = new();
        public int HolesConverted { get; set; }
        public int ConcentricMerged { get; set; }
        public int SplitArcHolesConverted { get; set; }
    }

    /// <summary>
    /// Pure-C# DXF analyzer & auto-repair engine for laser/plasma/CNC cutting.
    /// Detects and fixes open contours/gaps, contour intersections & short overshoots,
    /// duplicate/overlapping entities, micro-segments, stray texts, and origin shift.
    /// Zero external dependencies.
    /// </summary>
    public static class DxfFixerEngine
    {
        private sealed class SegRef
        {
            public ToolPoint2D A;
            public ToolPoint2D B;
            public string Layer = "0";
            public int Color = 7;
            public int SourceId;
            public bool IsFromArc;
            public double MinX => Math.Min(A.X, B.X);
            public double MaxX => Math.Max(A.X, B.X);
            public double MinY => Math.Min(A.Y, B.Y);
            public double MaxY => Math.Max(A.Y, B.Y);
        }

        private sealed class OpenEndpointRef
        {
            public double X;
            public double Y;
            public string Layer = "0";
            public DxfLine Line;
            public bool LineIsEnd; // false = (X1,Y1), true = (X2,Y2)
            public DxfArc Arc;
        }

        public static DxfAuditReport Analyze(DxfDocument doc, DxfFixOptions opt = null)
        {
            opt ??= new DxfFixOptions();
            var report = new DxfAuditReport { TotalEntities = doc?.Entities.Count ?? 0 };
            if (doc == null || doc.Entities.Count == 0) return report;

            double microTol = Math.Max(1e-4, opt.MicroSegmentToleranceMm);
            double dupTol = Math.Max(1e-4, opt.DuplicateToleranceMm);
            double connectTol = Math.Max(0.015, dupTol * 1.25);

            var lineSegs = new List<SegRef>();
            var allSegsForIntersect = new List<SegRef>();
            var circles = new List<DxfCircle>();
            var arcs = new List<DxfArc>();
            var openCurves = new List<(ToolPoint2D start, ToolPoint2D end, string layer)>();

            int nextSourceId = 1;

            foreach (var ent in doc.Entities)
            {
                int srcId = nextSourceId++;
                switch (ent)
                {
                    case DxfLine l:
                    {
                        double len = Dist(l.X1, l.Y1, l.X2, l.Y2);
                        if (len < microTol)
                        {
                            report.MicroEntityCount++;
                            report.Issues.Add(new DxfIssue
                            {
                                Kind = DxfIssueKind.MicroEntity,
                                X = (l.X1 + l.X2) * 0.5,
                                Y = (l.Y1 + l.Y2) * 0.5,
                                SizeMm = len,
                                Layer = l.Layer,
                                Description = Loc.T("dxffix.desc.micro_line", $"{len:0.###}")
                            });
                            break;
                        }
                        var s = new SegRef
                        {
                            A = new ToolPoint2D(l.X1, l.Y1),
                            B = new ToolPoint2D(l.X2, l.Y2),
                            Layer = l.Layer,
                            Color = l.ColorIndex,
                            SourceId = srcId
                        };
                        lineSegs.Add(s);
                        allSegsForIntersect.Add(s);
                        openCurves.Add((s.A, s.B, l.Layer));
                        break;
                    }

                    case DxfCircle c:
                    {
                        if (c.Radius < microTol * 0.5)
                        {
                            report.MicroEntityCount++;
                            report.Issues.Add(new DxfIssue
                            {
                                Kind = DxfIssueKind.MicroEntity,
                                X = c.Cx,
                                Y = c.Cy,
                                SizeMm = c.Radius * 2.0,
                                Layer = c.Layer,
                                Description = Loc.T("dxffix.desc.micro_circle", $"{c.Radius * 2.0:0.###}")
                            });
                            break;
                        }
                        circles.Add(c);
                        report.ClosedContourCount++;
                        break;
                    }

                    case DxfArc a:
                    {
                        double sweepDeg = a.EndAngleDeg - a.StartAngleDeg;
                        while (sweepDeg <= 0) sweepDeg += 360.0;
                        double arcLen = a.Radius * sweepDeg * Math.PI / 180.0;
                        if (a.Radius < microTol * 0.5 || arcLen < microTol)
                        {
                            report.MicroEntityCount++;
                            report.Issues.Add(new DxfIssue
                            {
                                Kind = DxfIssueKind.MicroEntity,
                                X = a.Cx,
                                Y = a.Cy,
                                SizeMm = arcLen,
                                Layer = a.Layer,
                                Description = Loc.T("dxffix.desc.micro_arc", $"{arcLen:0.###}")
                            });
                            break;
                        }
                        arcs.Add(a);
                        var pts = SimpleDxfEngine.SampleArc(a, 24);
                        for (int i = 0; i + 1 < pts.Count; i++)
                        {
                            allSegsForIntersect.Add(new SegRef
                            {
                                A = pts[i],
                                B = pts[i + 1],
                                Layer = a.Layer,
                                Color = a.ColorIndex,
                                SourceId = srcId,
                                IsFromArc = true
                            });
                        }
                        if (sweepDeg < 359.5)
                            openCurves.Add((ArcStart(a), ArcEnd(a), a.Layer));
                        else
                            report.ClosedContourCount++;
                        break;
                    }

                    case DxfPolyline p:
                    {
                        if (p.Points.Count < 2)
                        {
                            report.MicroEntityCount++;
                            break;
                        }
                        int count = p.IsClosed ? p.Points.Count : p.Points.Count - 1;
                        int validSegs = 0;
                        for (int i = 0; i < count; i++)
                        {
                            var a = p.Points[i];
                            var b = p.Points[(i + 1) % p.Points.Count];
                            double len = Dist(a, b);
                            if (len < microTol)
                            {
                                report.MicroEntityCount++;
                                report.Issues.Add(new DxfIssue
                                {
                                    Kind = DxfIssueKind.MicroEntity,
                                    X = (a.X + b.X) * 0.5,
                                    Y = (a.Y + b.Y) * 0.5,
                                    SizeMm = len,
                                    Layer = p.Layer,
                                    Description = Loc.T("dxffix.desc.micro_poly", $"{len:0.###}")
                                });
                                continue;
                            }
                            validSegs++;
                            var s = new SegRef
                            {
                                A = a,
                                B = b,
                                Layer = p.Layer,
                                Color = p.ColorIndex,
                                SourceId = srcId
                            };
                            lineSegs.Add(s);
                            allSegsForIntersect.Add(s);
                        }
                        if (validSegs > 0)
                        {
                            bool geometricallyClosed = p.IsClosed || (p.Points.Count >= 3 && Dist(p.Points[0], p.Points[^1]) <= connectTol);
                            if (geometricallyClosed)
                                report.ClosedContourCount++;
                            else
                                openCurves.Add((p.Points[0], p.Points[^1], p.Layer));
                        }
                        break;
                    }

                    case DxfText t:
                    {
                        report.TextCount++;
                        report.Issues.Add(new DxfIssue
                        {
                            Kind = DxfIssueKind.TextEntity,
                            X = t.X,
                            Y = t.Y,
                            Layer = t.Layer,
                            Description = Loc.T("dxffix.desc.text", t.Text)
                        });
                        break;
                    }
                }
            }

            // 1. Duplicate & overlapping line segments
            var dupReported = new HashSet<int>();
            for (int i = 0; i < lineSegs.Count; i++)
            {
                if (dupReported.Contains(i)) continue;
                for (int j = i + 1; j < lineSegs.Count; j++)
                {
                    if (dupReported.Contains(j)) continue;
                    var s1 = lineSegs[i];
                    var s2 = lineSegs[j];
                    if (s1.MaxX + dupTol < s2.MinX || s2.MaxX + dupTol < s1.MinX ||
                        s1.MaxY + dupTol < s2.MinY || s2.MaxY + dupTol < s1.MinY)
                        continue;

                    if (TryGetColinearOverlapMidpoint(s1.A, s1.B, s2.A, s2.B, dupTol, out var mid, out double overlapLen))
                    {
                        dupReported.Add(j);
                        report.DuplicateCount++;
                        report.Issues.Add(new DxfIssue
                        {
                            Kind = DxfIssueKind.Duplicate,
                            X = mid.X,
                            Y = mid.Y,
                            SizeMm = overlapLen,
                            Layer = s2.Layer,
                            Description = Loc.T("dxffix.desc.dup_line", $"{overlapLen:0.##}")
                        });
                    }
                }
            }

            // Duplicate circles
            var dupCircles = new HashSet<int>();
            for (int i = 0; i < circles.Count; i++)
            {
                if (dupCircles.Contains(i)) continue;
                for (int j = i + 1; j < circles.Count; j++)
                {
                    if (dupCircles.Contains(j)) continue;
                    if (Dist(circles[i].Cx, circles[i].Cy, circles[j].Cx, circles[j].Cy) <= dupTol &&
                        Math.Abs(circles[i].Radius - circles[j].Radius) <= dupTol)
                    {
                        dupCircles.Add(j);
                        report.DuplicateCount++;
                        report.Issues.Add(new DxfIssue
                        {
                            Kind = DxfIssueKind.Duplicate,
                            X = circles[j].Cx,
                            Y = circles[j].Cy,
                            SizeMm = circles[j].Radius * 2.0,
                            Layer = circles[j].Layer,
                            Description = Loc.T("dxffix.desc.dup_circle", $"{circles[j].Radius * 2.0:0.##}")
                        });
                    }
                }
            }

            // Duplicate arcs
            var dupArcs = new HashSet<int>();
            for (int i = 0; i < arcs.Count; i++)
            {
                if (dupArcs.Contains(i)) continue;
                for (int j = i + 1; j < arcs.Count; j++)
                {
                    if (dupArcs.Contains(j)) continue;
                    if (AreArcsDuplicate(arcs[i], arcs[j], dupTol))
                    {
                        dupArcs.Add(j);
                        var mid = SimpleDxfEngine.SampleArc(arcs[j], 2)[1];
                        report.DuplicateCount++;
                        report.Issues.Add(new DxfIssue
                        {
                            Kind = DxfIssueKind.Duplicate,
                            X = mid.X,
                            Y = mid.Y,
                            SizeMm = arcs[j].Radius,
                            Layer = arcs[j].Layer,
                            Description = Loc.T("dxffix.desc.dup_arc", $"{arcs[j].Radius:0.##}")
                        });
                    }
                }
            }

            // 2. Open endpoints (graph degree check across all open curves)
            var clusters = new List<(double x, double y, int count, string layer)>();
            void AddEndpoint(ToolPoint2D pt, string layer)
            {
                for (int c = 0; c < clusters.Count; c++)
                {
                    if (Dist(clusters[c].x, clusters[c].y, pt.X, pt.Y) <= connectTol)
                    {
                        int n = clusters[c].count + 1;
                        clusters[c] = ((clusters[c].x * clusters[c].count + pt.X) / n,
                                       (clusters[c].y * clusters[c].count + pt.Y) / n,
                                       n, clusters[c].layer);
                        return;
                    }
                }
                clusters.Add((pt.X, pt.Y, 1, layer));
            }

            foreach (var (s, e, layer) in openCurves)
            {
                AddEndpoint(s, layer);
                AddEndpoint(e, layer);
            }

            var openEnds = clusters.Where(c => c.count == 1).ToList();
            for (int i = 0; i < openEnds.Count; i++)
            {
                double nearestGap = double.PositiveInfinity;
                for (int j = 0; j < openEnds.Count; j++)
                {
                    if (i == j) continue;
                    double d = Dist(openEnds[i].x, openEnds[i].y, openEnds[j].x, openEnds[j].y);
                    if (d < nearestGap) nearestGap = d;
                }

                string desc = double.IsInfinity(nearestGap)
                    ? Loc.T("dxffix.desc.open_single")
                    : (nearestGap <= opt.StitchToleranceMm
                        ? Loc.T("dxffix.desc.open_fixable", $"{nearestGap:0.###}")
                        : Loc.T("dxffix.desc.open_gap", $"{nearestGap:0.##}"));

                report.OpenEndpointCount++;
                report.Issues.Add(new DxfIssue
                {
                    Kind = DxfIssueKind.OpenEndpoint,
                    X = openEnds[i].x,
                    Y = openEnds[i].y,
                    SizeMm = double.IsInfinity(nearestGap) ? null : nearestGap,
                    Layer = openEnds[i].layer,
                    Description = desc
                });
            }

            // 3. Intersections (Segment-Segment, Segment-Circle, Circle-Circle)
            const int maxIntersections = 500;
            var reportedIntPts = new List<ToolPoint2D>();

            bool AddIntersectionPoint(ToolPoint2D pt, string layer, string desc)
            {
                if (report.IntersectionCount >= maxIntersections) return false;
                foreach (var ex in reportedIntPts)
                {
                    if (Dist(ex, pt) <= Math.Max(0.05, dupTol * 2.0)) return true;
                }
                reportedIntPts.Add(pt);
                report.IntersectionCount++;
                report.Issues.Add(new DxfIssue
                {
                    Kind = DxfIssueKind.Intersection,
                    X = pt.X,
                    Y = pt.Y,
                    Layer = layer,
                    Description = desc
                });
                return true;
            }

            double touchTol = Math.Max(0.015, dupTol * 1.5);
            for (int i = 0; i < allSegsForIntersect.Count && report.IntersectionCount < maxIntersections; i++)
            {
                var s1 = allSegsForIntersect[i];
                for (int j = i + 1; j < allSegsForIntersect.Count && report.IntersectionCount < maxIntersections; j++)
                {
                    var s2 = allSegsForIntersect[j];
                    if (s1.IsFromArc && s2.IsFromArc && s1.SourceId == s2.SourceId) continue;
                    if (s1.MaxX + touchTol < s2.MinX || s2.MaxX + touchTol < s1.MinX ||
                        s1.MaxY + touchTol < s2.MinY || s2.MaxY + touchTol < s1.MinY)
                        continue;

                    if (TrySegmentIntersection(s1.A, s1.B, s2.A, s2.B, touchTol, out var ipt, out bool isTJunction))
                    {
                        string desc = isTJunction
                            ? Loc.T("dxffix.desc.tjunction")
                            : (s1.SourceId == s2.SourceId ? Loc.T("dxffix.desc.self_intersect") : Loc.T("dxffix.desc.intersect"));
                        AddIntersectionPoint(ipt, s1.Layer, desc);
                    }
                }
            }

            // Segment vs Circle intersections
            for (int i = 0; i < allSegsForIntersect.Count && report.IntersectionCount < maxIntersections; i++)
            {
                var s = allSegsForIntersect[i];
                foreach (var c in circles)
                {
                    if (s.MaxX + touchTol < c.Cx - c.Radius || s.MinX - touchTol > c.Cx + c.Radius ||
                        s.MaxY + touchTol < c.Cy - c.Radius || s.MinY - touchTol > c.Cy + c.Radius)
                        continue;

                    foreach (var ipt in GetSegmentCircleIntersections(s.A, s.B, c, touchTol))
                        AddIntersectionPoint(ipt, c.Layer, Loc.T("dxffix.desc.intersect_circle"));
                }
            }

            // Circle vs Circle intersections
            for (int i = 0; i < circles.Count && report.IntersectionCount < maxIntersections; i++)
            {
                for (int j = i + 1; j < circles.Count && report.IntersectionCount < maxIntersections; j++)
                {
                    if (dupCircles.Contains(j)) continue;
                    foreach (var ipt in GetCircleCircleIntersections(circles[i], circles[j], touchTol))
                        AddIntersectionPoint(ipt, circles[i].Layer, Loc.T("dxffix.desc.intersect_circle"));
                }
            }

            return report;
        }

        public static DxfFixResult Fix(DxfDocument input, DxfFixOptions opt = null)
        {
            opt ??= new DxfFixOptions();
            var result = new DxfFixResult
            {
                BeforeReport = Analyze(input, opt)
            };

            if (input == null || input.Entities.Count == 0)
            {
                result.AfterReport = result.BeforeReport;
                return result;
            }

            double microTol = Math.Max(1e-4, opt.MicroSegmentToleranceMm);
            double dupTol = Math.Max(1e-4, opt.DuplicateToleranceMm);
            double stitchTol = Math.Max(dupTol, opt.StitchToleranceMm);

            var lines = new List<DxfLine>();
            var arcs = new List<DxfArc>();
            var circles = new List<DxfCircle>();
            var texts = new List<DxfText>();

            // Step 1: Normalize entities (explode polylines to lines for clean dedup/trim/stitch, keep true circles & arcs)
            foreach (var ent in input.Entities)
            {
                switch (ent)
                {
                    case DxfLine l:
                        if (opt.RemoveMicroEntities && Dist(l.X1, l.Y1, l.X2, l.Y2) < microTol)
                        {
                            result.MicroEntitiesRemoved++;
                            continue;
                        }
                        lines.Add(new DxfLine { X1 = l.X1, Y1 = l.Y1, X2 = l.X2, Y2 = l.Y2, Layer = l.Layer, ColorIndex = l.ColorIndex });
                        break;

                    case DxfPolyline p:
                    {
                        if (p.Points.Count < 2) { result.MicroEntitiesRemoved++; continue; }
                        int count = p.IsClosed ? p.Points.Count : p.Points.Count - 1;
                        for (int i = 0; i < count; i++)
                        {
                            var a = p.Points[i];
                            var b = p.Points[(i + 1) % p.Points.Count];
                            if (opt.RemoveMicroEntities && Dist(a, b) < microTol)
                            {
                                result.MicroEntitiesRemoved++;
                                continue;
                            }
                            lines.Add(new DxfLine { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Layer = p.Layer, ColorIndex = p.ColorIndex });
                        }
                        break;
                    }

                    case DxfCircle c:
                        if (opt.RemoveMicroEntities && c.Radius < microTol * 0.5)
                        {
                            result.MicroEntitiesRemoved++;
                            continue;
                        }
                        circles.Add(new DxfCircle { Cx = c.Cx, Cy = c.Cy, Radius = c.Radius, Layer = c.Layer, ColorIndex = c.ColorIndex });
                        break;

                    case DxfArc a:
                    {
                        double sweepDeg = a.EndAngleDeg - a.StartAngleDeg;
                        while (sweepDeg <= 0) sweepDeg += 360.0;
                        double arcLen = a.Radius * sweepDeg * Math.PI / 180.0;
                        if (opt.RemoveMicroEntities && (a.Radius < microTol * 0.5 || arcLen < microTol))
                        {
                            result.MicroEntitiesRemoved++;
                            continue;
                        }
                        arcs.Add(new DxfArc { Cx = a.Cx, Cy = a.Cy, Radius = a.Radius, StartAngleDeg = a.StartAngleDeg, EndAngleDeg = a.EndAngleDeg, Layer = a.Layer, ColorIndex = a.ColorIndex });
                        break;
                    }

                    case DxfText t:
                        if (opt.RemoveTexts)
                            result.TextsRemoved++;
                        else
                            texts.Add(new DxfText { X = t.X, Y = t.Y, Height = t.Height, Text = t.Text, Layer = t.Layer, ColorIndex = t.ColorIndex });
                        break;
                }
            }

            // Step 2: Remove duplicates & merge colinear overlapping line segments
            if (opt.RemoveDuplicates)
            {
                result.DuplicatesRemoved += MergeAndRemoveDuplicateLines(lines, dupTol);
                result.DuplicatesRemoved += RemoveDuplicateCircles(circles, dupTol);
                result.DuplicatesRemoved += RemoveDuplicateArcs(arcs, dupTol);
            }

            // Step 3: Trim short free-end crossing overshoots (classic CAD "X" corner tails)
            if (opt.TrimShortOvershoots && opt.TrimOvershootMm > 1e-4)
            {
                result.OvershootsTrimmed += TrimShortLineOvershoots(lines, opt.TrimOvershootMm, Math.Max(0.015, dupTol * 1.5), microTol);
                if (opt.RemoveMicroEntities)
                {
                    int before = lines.Count;
                    lines.RemoveAll(l => Dist(l.X1, l.Y1, l.X2, l.Y2) < microTol);
                    result.MicroEntitiesRemoved += before - lines.Count;
                }
            }

            // Step 4: Stitch open endpoints within stitchTol
            if (opt.StitchOpenContours && stitchTol > 0)
            {
                result.GapsClosed += StitchOpenEndpoints(lines, arcs, Math.Max(0.015, dupTol * 1.25), stitchTol);
                if (opt.RemoveMicroEntities)
                {
                    int before = lines.Count;
                    lines.RemoveAll(l => Dist(l.X1, l.Y1, l.X2, l.Y2) < microTol);
                    result.MicroEntitiesRemoved += before - lines.Count;
                }
            }

            // Step 5: Assemble output document (chain connected lines into clean polylines)
            var outDoc = new DxfDocument();
            if (opt.StitchOpenContours)
            {
                var (polylines, remainingLines, stitchedCount) = ChainLinesToPolylines(lines, Math.Max(0.015, dupTol * 1.25));
                result.ContoursStitched = stitchedCount;
                foreach (var pl in polylines) outDoc.Entities.Add(pl);
                foreach (var ln in remainingLines) outDoc.Entities.Add(ln);
            }
            else
            {
                foreach (var ln in lines) outDoc.Entities.Add(ln);
            }

            foreach (var a in arcs) outDoc.Entities.Add(a);
            foreach (var c in circles) outDoc.Entities.Add(c);
            foreach (var t in texts) outDoc.Entities.Add(t);

            // Step 6: Optional shift to (0, 0)
            if (opt.MoveToOrigin && outDoc.Entities.Count > 0)
            {
                var (minX, minY, _, _) = outDoc.GetBounds();
                if (Math.Abs(minX) > 1e-4 || Math.Abs(minY) > 1e-4)
                {
                    TranslateDocument(outDoc, -minX, -minY);
                    result.ShiftedToOrigin = true;
                }
            }

            result.FixedDocument = outDoc;
            result.AfterReport = Analyze(outDoc, opt);
            return result;
        }

        /// <summary>
        /// Converts round holes (CIRCLEs and SolidWorks 2x180° split-arc holes) within [MinSourceDiameterMm, MaxSourceDiameterMm]
        /// into small laser engraving/center-punch circles (default Ø1.0 mm), optionally merging concentric countersink circles.
        /// Prevents laser edge hardening on tapped holes (e.g. M16).
        /// </summary>
        public static DxfHoleEngraveResult ConvertHolesToEngravingMarks(DxfDocument input, DxfHoleEngraveOptions opt = null)
        {
            opt ??= new DxfHoleEngraveOptions();
            var res = new DxfHoleEngraveResult();
            if (input == null || input.Entities.Count == 0) return res;

            double targetR = Math.Max(0.1, opt.TargetDiameterMm * 0.5);
            double minDia = Math.Max(0.0, opt.MinSourceDiameterMm);
            double maxDia = opt.MaxSourceDiameterMm;
            const double centerTol = 0.15;

            var outDoc = new DxfDocument();
            var foundCenters = new List<(double cx, double cy, string layer, int color)>();

            // 1. Detect split-arc full circles (e.g. two 180° arcs with same center & radius)
            var arcs = input.Entities.OfType<DxfArc>().ToList();
            var consumedArcs = new HashSet<DxfArc>();

            for (int i = 0; i < arcs.Count; i++)
            {
                if (consumedArcs.Contains(arcs[i])) continue;
                var a0 = arcs[i];
                double dia = a0.Radius * 2.0;
                if (dia < minDia || (maxDia > 0 && dia > maxDia)) continue;

                var group = new List<DxfArc> { a0 };
                double totalSweep = NormalizeSweepDeg(a0.StartAngleDeg, a0.EndAngleDeg);
                for (int j = i + 1; j < arcs.Count; j++)
                {
                    if (consumedArcs.Contains(arcs[j])) continue;
                    var aj = arcs[j];
                    if (Dist(a0.Cx, a0.Cy, aj.Cx, aj.Cy) <= centerTol && Math.Abs(a0.Radius - aj.Radius) <= centerTol)
                    {
                        group.Add(aj);
                        totalSweep += NormalizeSweepDeg(aj.StartAngleDeg, aj.EndAngleDeg);
                    }
                }
                if (totalSweep >= 355.0)
                {
                    foreach (var g in group) consumedArcs.Add(g);
                    foundCenters.Add((a0.Cx, a0.Cy, a0.Layer, a0.ColorIndex));
                    res.SplitArcHolesConverted++;
                }
            }

            // 2. Copy non-hole entities and collect matching DxfCircle entities
            foreach (var ent in input.Entities)
            {
                if (ent is DxfArc arc && consumedArcs.Contains(arc))
                    continue;

                if (ent is DxfCircle c)
                {
                    double dia = c.Radius * 2.0;
                    if (dia >= minDia && (maxDia <= 0 || dia <= maxDia))
                    {
                        foundCenters.Add((c.Cx, c.Cy, c.Layer, c.ColorIndex));
                        continue;
                    }
                    outDoc.AddCircle(c.Cx, c.Cy, c.Radius, c.Layer, c.ColorIndex);
                    continue;
                }

                switch (ent)
                {
                    case DxfLine l:
                        outDoc.AddLine(l.X1, l.Y1, l.X2, l.Y2, l.Layer, l.ColorIndex);
                        break;
                    case DxfArc a:
                        outDoc.AddArc(a.Cx, a.Cy, a.Radius, a.StartAngleDeg, a.EndAngleDeg, a.Layer, a.ColorIndex);
                        break;
                    case DxfPolyline p:
                        outDoc.AddPolyline(p.Points.Select(pt => new ToolPoint2D(pt.X, pt.Y)), p.IsClosed, p.Layer, p.ColorIndex);
                        break;
                    case DxfText t:
                        outDoc.AddText(t.X, t.Y, t.Text, t.Height, t.Layer, t.ColorIndex);
                        break;
                }
            }

            // 3. Emit Ø1 mm (targetR) engraving circles, optionally merging concentric countersinks
            var emitted = new List<(double cx, double cy)>();
            foreach (var h in foundCenters)
            {
                if (opt.MergeConcentricCountersinks && emitted.Any(e => Dist(e.cx, e.cy, h.cx, h.cy) <= centerTol))
                {
                    res.ConcentricMerged++;
                    continue;
                }
                emitted.Add((h.cx, h.cy));
                string layer = string.IsNullOrWhiteSpace(opt.TargetLayer) ? h.layer : opt.TargetLayer.Trim();
                int color = opt.TargetColorIndex > 0 ? opt.TargetColorIndex : h.color;
                outDoc.AddCircle(h.cx, h.cy, targetR, layer, color);
                res.HolesConverted++;
            }

            res.Document = outDoc;
            return res;
        }

        private static double NormalizeSweepDeg(double startDeg, double endDeg)
        {
            double s = endDeg - startDeg;
            while (s <= 0) s += 360.0;
            return s;
        }

        /// <summary>Creates a realistic broken sheet-metal DXF sample so the user can test every check & fix in 1 click.</summary>
        public static DxfDocument CreateBrokenSample()
        {
            var doc = new DxfDocument();

            // Outer flange 180 x 110 mm with:
            // - Top edge split with a 0.18 mm gap at x = 90
            // - Bottom-right corner with a 0.8 mm crossing overshoot tail
            // - Bottom edge duplicated + partial colinear overlap
            doc.AddLine(0, 0, 180.8, 0, "CUT", 7);        // overshoot +0.8 mm past x=180
            doc.AddLine(0, 0, 180.0, 0, "CUT", 7);        // duplicate / overlap on bottom
            doc.AddLine(40, 0, 120, 0, "CUT", 7);         // partial overlap on bottom
            doc.AddLine(180, -0.7, 180, 110, "CUT", 7);   // overshoot -0.7 mm below y=0
            doc.AddLine(180, 110, 90.09, 110, "CUT", 7);  // top right segment
            doc.AddLine(89.91, 110, 0, 110, "CUT", 7);    // top left segment (0.18 mm gap!)
            doc.AddLine(0, 110, 0, 0, "CUT", 7);          // left edge

            // Clean mounting holes (Ø10)
            doc.AddCircle(18, 18, 5, "CUT", 3);
            doc.AddCircle(162, 18, 5, "CUT", 3);
            doc.AddCircle(18, 92, 5, "CUT", 3);
            doc.AddCircle(162, 92, 5, "CUT", 3);

            // Duplicate hole on top of (18, 18)
            doc.AddCircle(18, 18, 5, "CUT", 3);

            // Micro-segment junk (0.02 mm)
            doc.AddLine(50, 20, 50.02, 20, "CUT", 7);

            // Intentional large crossing cutout (shows orange intersection warning)
            doc.AddPolyline(new[]
            {
                new ToolPoint2D(65, 35),
                new ToolPoint2D(115, 75),
                new ToolPoint2D(115, 35),
                new ToolPoint2D(65, 75)
            }, closed: true, layer: "CUT", color: 4);

            // Stray text annotation
            doc.AddText(10, 118, "FLANGE 180x110 S=2.0mm", 6, "NOTES", 2);

            return doc;
        }

        // ==================== FIX HELPERS ====================

        private static int MergeAndRemoveDuplicateLines(List<DxfLine> lines, double tol)
        {
            int removed = 0;
            bool mergedAny = true;
            while (mergedAny)
            {
                mergedAny = false;
                for (int i = 0; i < lines.Count; i++)
                {
                    var a = lines[i];
                    for (int j = i + 1; j < lines.Count; j++)
                    {
                        var b = lines[j];
                        if (TryMergeColinearOverlappingLines(a, b, tol, out var merged))
                        {
                            lines[i] = merged;
                            lines.RemoveAt(j);
                            removed++;
                            mergedAny = true;
                            break;
                        }
                    }
                    if (mergedAny) break;
                }
            }
            return removed;
        }

        private static bool TryMergeColinearOverlappingLines(DxfLine a, DxfLine b, double tol, out DxfLine merged)
        {
            merged = null;
            double dx1 = a.X2 - a.X1, dy1 = a.Y2 - a.Y1;
            double len1 = double.Hypot(dx1, dy1);
            double dx2 = b.X2 - b.X1, dy2 = b.Y2 - b.Y1;
            double len2 = double.Hypot(dx2, dy2);
            if (len1 < 1e-9 || len2 < 1e-9) return false;

            double ux = dx1 / len1, uy = dy1 / len1;
            double vx = dx2 / len2, vy = dy2 / len2;

            // Parallel check
            double cross = Math.Abs(ux * vy - uy * vx);
            if (cross > 1e-3) return false;

            // Perpendicular distance of b's endpoints to line a
            double d1 = Math.Abs((b.X1 - a.X1) * (-uy) + (b.Y1 - a.Y1) * ux);
            double d2 = Math.Abs((b.X2 - a.X1) * (-uy) + (b.Y2 - a.Y1) * ux);
            if (d1 > tol || d2 > tol) return false;

            // Project onto line a's axis
            double pb1 = (b.X1 - a.X1) * ux + (b.Y1 - a.Y1) * uy;
            double pb2 = (b.X2 - a.X1) * ux + (b.Y2 - a.Y1) * uy;
            double bMin = Math.Min(pb1, pb2), bMax = Math.Max(pb1, pb2);

            // Must genuinely overlap (not merely touch end-to-end)
            double overlap = Math.Min(len1, bMax) - Math.Max(0.0, bMin);
            if (overlap <= tol) return false;

            double minP = Math.Min(0.0, bMin);
            double maxP = Math.Max(len1, bMax);
            merged = new DxfLine
            {
                X1 = a.X1 + ux * minP,
                Y1 = a.Y1 + uy * minP,
                X2 = a.X1 + ux * maxP,
                Y2 = a.Y1 + uy * maxP,
                Layer = a.Layer,
                ColorIndex = a.ColorIndex
            };
            return true;
        }

        private static int RemoveDuplicateCircles(List<DxfCircle> circles, double tol)
        {
            int removed = 0;
            for (int i = 0; i < circles.Count; i++)
            {
                for (int j = circles.Count - 1; j > i; j--)
                {
                    if (Dist(circles[i].Cx, circles[i].Cy, circles[j].Cx, circles[j].Cy) <= tol &&
                        Math.Abs(circles[i].Radius - circles[j].Radius) <= tol)
                    {
                        circles.RemoveAt(j);
                        removed++;
                    }
                }
            }
            return removed;
        }

        private static int RemoveDuplicateArcs(List<DxfArc> arcs, double tol)
        {
            int removed = 0;
            for (int i = 0; i < arcs.Count; i++)
            {
                for (int j = arcs.Count - 1; j > i; j--)
                {
                    if (AreArcsDuplicate(arcs[i], arcs[j], tol))
                    {
                        arcs.RemoveAt(j);
                        removed++;
                    }
                }
            }
            return removed;
        }

        private static int TrimShortLineOvershoots(List<DxfLine> lines, double maxTailMm, double touchTol, double microTol)
        {
            int trimmed = 0;
            for (int pass = 0; pass < 4; pass++)
            {
                bool changed = false;

                // Count endpoint degrees so we ONLY trim free dangling ends
                bool IsFreeEnd(double x, double y, DxfLine self)
                {
                    foreach (var other in lines)
                    {
                        if (ReferenceEquals(other, self)) continue;
                        if (Dist(x, y, other.X1, other.Y1) <= touchTol || Dist(x, y, other.X2, other.Y2) <= touchTol)
                            return false;
                    }
                    return true;
                }

                for (int i = 0; i < lines.Count; i++)
                {
                    var l1 = lines[i];
                    var a1 = new ToolPoint2D(l1.X1, l1.Y1);
                    var b1 = new ToolPoint2D(l1.X2, l1.Y2);
                    for (int j = i + 1; j < lines.Count; j++)
                    {
                        var l2 = lines[j];
                        var a2 = new ToolPoint2D(l2.X1, l2.Y1);
                        var b2 = new ToolPoint2D(l2.X2, l2.Y2);

                        if (!TrySegmentIntersection(a1, b1, a2, b2, touchTol, out var ipt, out _))
                            continue;

                        // Check each of the 4 endpoints for a short free tail past ipt
                        double d1a = Dist(a1, ipt), d1b = Dist(b1, ipt);
                        if (d1a > microTol && d1a <= maxTailMm && d1b > maxTailMm && IsFreeEnd(l1.X1, l1.Y1, l1))
                        {
                            l1.X1 = ipt.X; l1.Y1 = ipt.Y;
                            a1 = ipt;
                            trimmed++;
                            changed = true;
                        }
                        else if (d1b > microTol && d1b <= maxTailMm && d1a > maxTailMm && IsFreeEnd(l1.X2, l1.Y2, l1))
                        {
                            l1.X2 = ipt.X; l1.Y2 = ipt.Y;
                            b1 = ipt;
                            trimmed++;
                            changed = true;
                        }

                        double d2a = Dist(a2, ipt), d2b = Dist(b2, ipt);
                        if (d2a > microTol && d2a <= maxTailMm && d2b > maxTailMm && IsFreeEnd(l2.X1, l2.Y1, l2))
                        {
                            l2.X1 = ipt.X; l2.Y1 = ipt.Y;
                            trimmed++;
                            changed = true;
                        }
                        else if (d2b > microTol && d2b <= maxTailMm && d2a > maxTailMm && IsFreeEnd(l2.X2, l2.Y2, l2))
                        {
                            l2.X2 = ipt.X; l2.Y2 = ipt.Y;
                            trimmed++;
                            changed = true;
                        }
                    }
                }
                if (!changed) break;
            }
            return trimmed;
        }

        private static int StitchOpenEndpoints(List<DxfLine> lines, List<DxfArc> arcs, double connectTol, double stitchTol)
        {
            var allEnds = new List<OpenEndpointRef>();
            foreach (var l in lines)
            {
                allEnds.Add(new OpenEndpointRef { X = l.X1, Y = l.Y1, Layer = l.Layer, Line = l, LineIsEnd = false });
                allEnds.Add(new OpenEndpointRef { X = l.X2, Y = l.Y2, Layer = l.Layer, Line = l, LineIsEnd = true });
            }
            foreach (var a in arcs)
            {
                double sweep = a.EndAngleDeg - a.StartAngleDeg;
                while (sweep <= 0) sweep += 360.0;
                if (sweep >= 359.5) continue;
                var s = ArcStart(a);
                var e = ArcEnd(a);
                allEnds.Add(new OpenEndpointRef { X = s.X, Y = s.Y, Layer = a.Layer, Arc = a });
                allEnds.Add(new OpenEndpointRef { X = e.X, Y = e.Y, Layer = a.Layer, Arc = a });
            }

            // Find endpoints that have no neighbor within connectTol (degree == 1)
            var open = new List<OpenEndpointRef>();
            for (int i = 0; i < allEnds.Count; i++)
            {
                bool hasNeighbor = false;
                for (int j = 0; j < allEnds.Count; j++)
                {
                    if (i == j) continue;
                    if (Dist(allEnds[i].X, allEnds[i].Y, allEnds[j].X, allEnds[j].Y) <= connectTol)
                    {
                        hasNeighbor = true;
                        break;
                    }
                }
                if (!hasNeighbor) open.Add(allEnds[i]);
            }

            // Greedily pair nearest open endpoints within stitchTol
            var candidates = new List<(int i, int j, double d)>();
            for (int i = 0; i < open.Count; i++)
            {
                for (int j = i + 1; j < open.Count; j++)
                {
                    if (open[i].Line != null && ReferenceEquals(open[i].Line, open[j].Line)) continue;
                    double d = Dist(open[i].X, open[i].Y, open[j].X, open[j].Y);
                    if (d <= stitchTol)
                        candidates.Add((i, j, d));
                }
            }
            candidates.Sort((a, b) => a.d.CompareTo(b.d));

            var used = new bool[open.Count];
            int closedGaps = 0;
            foreach (var (i, j, _) in candidates)
            {
                if (used[i] || used[j]) continue;
                var e1 = open[i];
                var e2 = open[j];
                used[i] = used[j] = true;

                if (e1.Line != null && e2.Line != null)
                {
                    double mx = (e1.X + e2.X) * 0.5;
                    double my = (e1.Y + e2.Y) * 0.5;
                    SetLineEnd(e1.Line, e1.LineIsEnd, mx, my);
                    SetLineEnd(e2.Line, e2.LineIsEnd, mx, my);
                    closedGaps++;
                }
                else if (e1.Line != null && e2.Arc != null)
                {
                    SetLineEnd(e1.Line, e1.LineIsEnd, e2.X, e2.Y);
                    closedGaps++;
                }
                else if (e2.Line != null && e1.Arc != null)
                {
                    SetLineEnd(e2.Line, e2.LineIsEnd, e1.X, e1.Y);
                    closedGaps++;
                }
                else if (e1.Arc != null && e2.Arc != null)
                {
                    lines.Add(new DxfLine { X1 = e1.X, Y1 = e1.Y, X2 = e2.X, Y2 = e2.Y, Layer = e1.Layer, ColorIndex = e1.Arc.ColorIndex });
                    closedGaps++;
                }
            }

            // Also snap any remaining single open line endpoint onto an existing vertex within stitchTol
            for (int i = 0; i < open.Count; i++)
            {
                if (used[i] || open[i].Line == null) continue;
                var e = open[i];
                OpenEndpointRef best = null;
                double bestD = stitchTol;
                foreach (var target in allEnds)
                {
                    if (ReferenceEquals(target.Line, e.Line)) continue;
                    double d = Dist(e.X, e.Y, target.X, target.Y);
                    if (d <= bestD)
                    {
                        bestD = d;
                        best = target;
                    }
                }
                if (best != null)
                {
                    SetLineEnd(e.Line, e.LineIsEnd, best.X, best.Y);
                    closedGaps++;
                }
            }

            return closedGaps;
        }

        private static void SetLineEnd(DxfLine l, bool isEnd, double x, double y)
        {
            if (isEnd) { l.X2 = x; l.Y2 = y; }
            else { l.X1 = x; l.Y1 = y; }
        }

        private static (List<DxfPolyline> polylines, List<DxfLine> singles, int stitchedCount) ChainLinesToPolylines(List<DxfLine> lines, double tol)
        {
            var polylines = new List<DxfPolyline>();
            var singles = new List<DxfLine>();
            var used = new bool[lines.Count];
            int stitchedCount = 0;

            for (int i = 0; i < lines.Count; i++)
            {
                if (used[i]) continue;
                used[i] = true;
                var seed = lines[i];
                var chain = new List<ToolPoint2D> { new(seed.X1, seed.Y1), new(seed.X2, seed.Y2) };
                int segsUsed = 1;

                // Extend forward
                bool extended = true;
                while (extended)
                {
                    extended = false;
                    var tail = chain[^1];
                    for (int j = 0; j < lines.Count; j++)
                    {
                        if (used[j]) continue;
                        var cand = lines[j];
                        if (!string.Equals(cand.Layer, seed.Layer, StringComparison.OrdinalIgnoreCase) || cand.ColorIndex != seed.ColorIndex)
                            continue;
                        if (Dist(tail.X, tail.Y, cand.X1, cand.Y1) <= tol)
                        {
                            chain.Add(new ToolPoint2D(cand.X2, cand.Y2));
                            used[j] = true;
                            segsUsed++;
                            extended = true;
                            break;
                        }
                        if (Dist(tail.X, tail.Y, cand.X2, cand.Y2) <= tol)
                        {
                            chain.Add(new ToolPoint2D(cand.X1, cand.Y1));
                            used[j] = true;
                            segsUsed++;
                            extended = true;
                            break;
                        }
                    }
                }

                // Extend backward
                extended = true;
                while (extended)
                {
                    extended = false;
                    var head = chain[0];
                    for (int j = 0; j < lines.Count; j++)
                    {
                        if (used[j]) continue;
                        var cand = lines[j];
                        if (!string.Equals(cand.Layer, seed.Layer, StringComparison.OrdinalIgnoreCase) || cand.ColorIndex != seed.ColorIndex)
                            continue;
                        if (Dist(head.X, head.Y, cand.X2, cand.Y2) <= tol)
                        {
                            chain.Insert(0, new ToolPoint2D(cand.X1, cand.Y1));
                            used[j] = true;
                            segsUsed++;
                            extended = true;
                            break;
                        }
                        if (Dist(head.X, head.Y, cand.X1, cand.Y1) <= tol)
                        {
                            chain.Insert(0, new ToolPoint2D(cand.X2, cand.Y2));
                            used[j] = true;
                            segsUsed++;
                            extended = true;
                            break;
                        }
                    }
                }

                if (segsUsed == 1)
                {
                    singles.Add(seed);
                }
                else
                {
                    bool closed = chain.Count >= 4 && Dist(chain[0], chain[^1]) <= tol;
                    if (closed) chain.RemoveAt(chain.Count - 1);
                    polylines.Add(new DxfPolyline
                    {
                        Points = chain,
                        IsClosed = closed,
                        Layer = seed.Layer,
                        ColorIndex = seed.ColorIndex
                    });
                    stitchedCount++;
                }
            }

            return (polylines, singles, stitchedCount);
        }

        private static void TranslateDocument(DxfDocument doc, double dx, double dy)
        {
            foreach (var ent in doc.Entities)
            {
                switch (ent)
                {
                    case DxfLine l:
                        l.X1 += dx; l.Y1 += dy;
                        l.X2 += dx; l.Y2 += dy;
                        break;
                    case DxfCircle c:
                        c.Cx += dx; c.Cy += dy;
                        break;
                    case DxfArc a:
                        a.Cx += dx; a.Cy += dy;
                        break;
                    case DxfPolyline p:
                        foreach (var pt in p.Points) { pt.X += dx; pt.Y += dy; }
                        break;
                    case DxfText t:
                        t.X += dx; t.Y += dy;
                        break;
                }
            }
        }

        // ==================== GEOMETRY MATH ====================

        private static bool TryGetColinearOverlapMidpoint(ToolPoint2D a1, ToolPoint2D b1, ToolPoint2D a2, ToolPoint2D b2, double tol, out ToolPoint2D mid, out double overlapLen)
        {
            mid = new ToolPoint2D();
            overlapLen = 0;

            double dx1 = b1.X - a1.X, dy1 = b1.Y - a1.Y;
            double len1 = double.Hypot(dx1, dy1);
            double dx2 = b2.X - a2.X, dy2 = b2.Y - a2.Y;
            double len2 = double.Hypot(dx2, dy2);
            if (len1 < 1e-9 || len2 < 1e-9) return false;

            double ux = dx1 / len1, uy = dy1 / len1;
            double vx = dx2 / len2, vy = dy2 / len2;
            if (Math.Abs(ux * vy - uy * vx) > 1e-3) return false;

            double d1 = Math.Abs((a2.X - a1.X) * (-uy) + (a2.Y - a1.Y) * ux);
            double d2 = Math.Abs((b2.X - a1.X) * (-uy) + (b2.Y - a1.Y) * ux);
            if (d1 > tol || d2 > tol) return false;

            double p1 = (a2.X - a1.X) * ux + (a2.Y - a1.Y) * uy;
            double p2 = (b2.X - a1.X) * ux + (b2.Y - a1.Y) * uy;
            double ovStart = Math.Max(0.0, Math.Min(p1, p2));
            double ovEnd = Math.Min(len1, Math.Max(p1, p2));
            overlapLen = ovEnd - ovStart;
            if (overlapLen <= tol) return false;

            double mp = (ovStart + ovEnd) * 0.5;
            mid = new ToolPoint2D(a1.X + ux * mp, a1.Y + uy * mp);
            return true;
        }

        private static bool TrySegmentIntersection(
            ToolPoint2D a1, ToolPoint2D b1,
            ToolPoint2D a2, ToolPoint2D b2,
            double touchTol,
            out ToolPoint2D ipt,
            out bool isTJunction)
        {
            ipt = new ToolPoint2D();
            isTJunction = false;

            // Connected endpoints are normal corners, not intersections
            if (Dist(a1, a2) <= touchTol || Dist(a1, b2) <= touchTol ||
                Dist(b1, a2) <= touchTol || Dist(b1, b2) <= touchTol)
                return false;

            double x1 = a1.X, y1 = a1.Y, x2 = b1.X, y2 = b1.Y;
            double x3 = a2.X, y3 = a2.Y, x4 = b2.X, y4 = b2.Y;
            double denom = (x1 - x2) * (y3 - y4) - (y1 - y2) * (x3 - x4);
            if (Math.Abs(denom) < 1e-9) return false;

            double t = ((x1 - x3) * (y3 - y4) - (y1 - y3) * (x3 - x4)) / denom;
            double u = -((x1 - x2) * (y1 - y3) - (y1 - y2) * (x1 - x3)) / denom;

            double len1 = Dist(a1, b1);
            double len2 = Dist(a2, b2);
            if (len1 < 1e-9 || len2 < 1e-9) return false;

            double epsT = touchTol / len1;
            double epsU = touchTol / len2;

            if (t < -epsT || t > 1.0 + epsT || u < -epsU || u > 1.0 + epsU)
                return false;

            bool endT = t <= epsT || t >= 1.0 - epsT;
            bool endU = u <= epsU || u >= 1.0 - epsU;
            if (endT && endU) return false;

            isTJunction = endT || endU;
            ipt = new ToolPoint2D(x1 + t * (x2 - x1), y1 + t * (y2 - y1));
            return true;
        }

        private static List<ToolPoint2D> GetSegmentCircleIntersections(ToolPoint2D a, ToolPoint2D b, DxfCircle c, double touchTol)
        {
            var res = new List<ToolPoint2D>();
            double dx = b.X - a.X, dy = b.Y - a.Y;
            double fx = a.X - c.Cx, fy = a.Y - c.Cy;
            double qa = dx * dx + dy * dy;
            if (qa < 1e-12) return res;
            double qb = 2.0 * (fx * dx + fy * dy);
            double qc = fx * fx + fy * fy - c.Radius * c.Radius;
            double disc = qb * qb - 4.0 * qa * qc;
            if (disc <= 1e-9) return res; // skip pure tangency

            double sqrtD = Math.Sqrt(disc);
            double len = Math.Sqrt(qa);
            double eps = touchTol / len;

            foreach (double t in new[] { (-qb - sqrtD) / (2.0 * qa), (-qb + sqrtD) / (2.0 * qa) })
            {
                if (t > eps && t < 1.0 - eps)
                    res.Add(new ToolPoint2D(a.X + t * dx, a.Y + t * dy));
            }
            return res;
        }

        private static List<ToolPoint2D> GetCircleCircleIntersections(DxfCircle c1, DxfCircle c2, double touchTol)
        {
            var res = new List<ToolPoint2D>();
            double d = Dist(c1.Cx, c1.Cy, c2.Cx, c2.Cy);
            if (d < 1e-6) return res;
            if (d >= c1.Radius + c2.Radius - touchTol || d <= Math.Abs(c1.Radius - c2.Radius) + touchTol)
                return res;

            double a = (c1.Radius * c1.Radius - c2.Radius * c2.Radius + d * d) / (2.0 * d);
            double hSq = c1.Radius * c1.Radius - a * a;
            if (hSq <= 0) return res;
            double h = Math.Sqrt(hSq);

            double xm = c1.Cx + a * (c2.Cx - c1.Cx) / d;
            double ym = c1.Cy + a * (c2.Cy - c1.Cy) / d;
            double rx = -(c2.Cy - c1.Cy) * (h / d);
            double ry = (c2.Cx - c1.Cx) * (h / d);

            res.Add(new ToolPoint2D(xm + rx, ym + ry));
            res.Add(new ToolPoint2D(xm - rx, ym - ry));
            return res;
        }

        private static bool AreArcsDuplicate(DxfArc a, DxfArc b, double tol)
        {
            if (Dist(a.Cx, a.Cy, b.Cx, b.Cy) > tol) return false;
            if (Math.Abs(a.Radius - b.Radius) > tol) return false;
            return Dist(ArcStart(a), ArcStart(b)) <= tol && Dist(ArcEnd(a), ArcEnd(b)) <= tol;
        }

        private static ToolPoint2D ArcStart(DxfArc a)
        {
            double rad = a.StartAngleDeg * Math.PI / 180.0;
            return new ToolPoint2D(a.Cx + a.Radius * Math.Cos(rad), a.Cy + a.Radius * Math.Sin(rad));
        }

        private static ToolPoint2D ArcEnd(DxfArc a)
        {
            double rad = a.EndAngleDeg * Math.PI / 180.0;
            return new ToolPoint2D(a.Cx + a.Radius * Math.Cos(rad), a.Cy + a.Radius * Math.Sin(rad));
        }

        private static double Dist(ToolPoint2D a, ToolPoint2D b) => double.Hypot(a.X - b.X, a.Y - b.Y);
        private static double Dist(double x1, double y1, double x2, double y2) => double.Hypot(x1 - x2, y1 - y2);
    }
}
