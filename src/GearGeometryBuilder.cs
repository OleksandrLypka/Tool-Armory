using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace ToolArmory
{
    /// <summary>
    /// Standard DIN 6885-1 / GOST 23360-78 parallel hub keyway specification for a given bore diameter.
    /// </summary>
    public sealed class KeywaySpec
    {
        public double MinDiaExclusive { get; init; }
        public double MaxDiaInclusive { get; init; }
        public double WidthB { get; init; }
        public double KeyHeightH { get; init; }
        public double HubDepthT2 { get; init; }

        public string RangeLabel => $"{MinDiaExclusive:0}..{MaxDiaInclusive:0} mm";
    }

    /// <summary>
    /// Pure-C# exact CAD geometry builder for involute spur gears (ISO 21771 / DIN 867),
    /// roller-chain sprockets (ISO 606 / GOST 591), and standard hub bores with optional
    /// DIN 6885-1 / GOST 23360-78 keyways — generating both WPF PathGeometry previews and DXF R12 contours.
    /// </summary>
    public static class GearGeometryBuilder
    {
        private const double AlphaDeg = 20.0;
        private static readonly double AlphaRad = AlphaDeg * Math.PI / 180.0;
        private static readonly double CosAlpha = Math.Cos(AlphaRad);
        private static readonly double TanAlpha = Math.Tan(AlphaRad);
        private static readonly double InvAlpha = TanAlpha - AlphaRad;

        /// <summary>
        /// Standard metric parallel keyway hub table per DIN 6885-1 / GOST 23360-78.
        /// </summary>
        public static readonly KeywaySpec[] StandardKeyways =
        {
            new() { MinDiaExclusive = 6,   MaxDiaInclusive = 8,   WidthB = 2,  KeyHeightH = 2,  HubDepthT2 = 1.0 },
            new() { MinDiaExclusive = 8,   MaxDiaInclusive = 10,  WidthB = 3,  KeyHeightH = 3,  HubDepthT2 = 1.4 },
            new() { MinDiaExclusive = 10,  MaxDiaInclusive = 12,  WidthB = 4,  KeyHeightH = 4,  HubDepthT2 = 1.8 },
            new() { MinDiaExclusive = 12,  MaxDiaInclusive = 17,  WidthB = 5,  KeyHeightH = 5,  HubDepthT2 = 2.3 },
            new() { MinDiaExclusive = 17,  MaxDiaInclusive = 22,  WidthB = 6,  KeyHeightH = 6,  HubDepthT2 = 2.8 },
            new() { MinDiaExclusive = 22,  MaxDiaInclusive = 30,  WidthB = 8,  KeyHeightH = 7,  HubDepthT2 = 3.3 },
            new() { MinDiaExclusive = 30,  MaxDiaInclusive = 38,  WidthB = 10, KeyHeightH = 8,  HubDepthT2 = 3.3 },
            new() { MinDiaExclusive = 38,  MaxDiaInclusive = 44,  WidthB = 12, KeyHeightH = 8,  HubDepthT2 = 3.3 },
            new() { MinDiaExclusive = 44,  MaxDiaInclusive = 50,  WidthB = 14, KeyHeightH = 9,  HubDepthT2 = 3.8 },
            new() { MinDiaExclusive = 50,  MaxDiaInclusive = 58,  WidthB = 16, KeyHeightH = 10, HubDepthT2 = 4.3 },
            new() { MinDiaExclusive = 58,  MaxDiaInclusive = 65,  WidthB = 18, KeyHeightH = 11, HubDepthT2 = 4.4 },
            new() { MinDiaExclusive = 65,  MaxDiaInclusive = 75,  WidthB = 20, KeyHeightH = 12, HubDepthT2 = 4.9 },
            new() { MinDiaExclusive = 75,  MaxDiaInclusive = 85,  WidthB = 22, KeyHeightH = 14, HubDepthT2 = 5.4 },
            new() { MinDiaExclusive = 85,  MaxDiaInclusive = 95,  WidthB = 25, KeyHeightH = 14, HubDepthT2 = 5.4 },
            new() { MinDiaExclusive = 95,  MaxDiaInclusive = 110, WidthB = 28, KeyHeightH = 16, HubDepthT2 = 6.4 },
            new() { MinDiaExclusive = 110, MaxDiaInclusive = 130, WidthB = 32, KeyHeightH = 18, HubDepthT2 = 7.4 },
            new() { MinDiaExclusive = 130, MaxDiaInclusive = 150, WidthB = 36, KeyHeightH = 20, HubDepthT2 = 8.4 },
            new() { MinDiaExclusive = 150, MaxDiaInclusive = 170, WidthB = 40, KeyHeightH = 22, HubDepthT2 = 9.4 },
            new() { MinDiaExclusive = 170, MaxDiaInclusive = 200, WidthB = 45, KeyHeightH = 25, HubDepthT2 = 10.4 },
            new() { MinDiaExclusive = 200, MaxDiaInclusive = 230, WidthB = 50, KeyHeightH = 28, HubDepthT2 = 11.4 },
            new() { MinDiaExclusive = 230, MaxDiaInclusive = 260, WidthB = 56, KeyHeightH = 32, HubDepthT2 = 12.4 },
            new() { MinDiaExclusive = 260, MaxDiaInclusive = 300, WidthB = 63, KeyHeightH = 32, HubDepthT2 = 12.4 }
        };

        /// <summary>
        /// Looks up the standard DIN 6885-1 / GOST 23360-78 keyway for a shaft/bore diameter in mm.
        /// Returns null when diameter is outside the standard range (6..300 mm).
        /// </summary>
        public static KeywaySpec LookupKeyway(double boreDiaMm)
        {
            if (boreDiaMm <= 6.0 || boreDiaMm > 300.0) return null;
            foreach (var spec in StandardKeyways)
            {
                if (boreDiaMm > spec.MinDiaExclusive && boreDiaMm <= spec.MaxDiaInclusive)
                    return spec;
            }
            return null;
        }

        /// <summary>
        /// Computes the minimum radial wall thickness between bore/keyway top corner and root circle df.
        /// Returns negative if the bore or keyway breaks through the root circle.
        /// </summary>
        public static double ComputeMinHubWallMm(double boreDiaMm, bool includeKeyway, double keyB, double keyT2, double dfMm)
        {
            if (boreDiaMm <= 0 || dfMm <= 0) return dfMm / 2.0;
            double rRoot = dfMm / 2.0;
            double rBore = boreDiaMm / 2.0;
            if (!includeKeyway || keyB <= 0 || keyT2 <= 0 || keyB >= boreDiaMm)
                return rRoot - rBore;

            double topCornerR = Math.Sqrt(Math.Pow(keyB / 2.0, 2) + Math.Pow(rBore + keyT2, 2));
            return rRoot - topCornerR;
        }

        #region Internal Geometry Primitives

        private struct Pt2
        {
            public double X;
            public double Y;
            public Pt2(double x, double y) { X = x; Y = y; }
            public Pt2 Rotate(double rad)
            {
                double c = Math.Cos(rad), s = Math.Sin(rad);
                return new Pt2(X * c - Y * s, X * s + Y * c);
            }
            public Pt2 MirrorY() => new(X, -Y);
        }

        private sealed class SpurToothProfile
        {
            // All coordinates in tooth #0 local frame (centered on +X axis, CCW around wheel)
            public double RootHalfAngle;          // Angle on root circle where right fillet starts (positive magnitude)
            public double TipHalfAngle;           // Angle on tip circle where right involute ends (positive magnitude)
            public double Ra;
            public double Rf;
            public bool HasCircularFillet;
            public Pt2 RightFilletCenter;
            public double FilletRadius;
            public Pt2 RightRootPt;               // Start on root circle
            public Pt2 RightFilletEndPt;          // End of right fillet
            public List<Pt2> RightFilletSamples;  // Used when HasCircularFillet == false (rf >= rb)
            public List<Pt2> RightInvolutePts;    // From involute start to tip (inclusive)
        }

        private static SpurToothProfile BuildSpurTooth(double m, int z, double x, double da, double df, int involuteSegments)
        {
            double r = m * z / 2.0;
            double rb = r * CosAlpha;
            double ra = Math.Max(da / 2.0, r + 0.1 * m);
            double rf = Math.Max(0.1 * m, Math.Min(df / 2.0, ra - 0.2 * m));
            double halfPitch = Math.PI / z;

            // Half angular tooth thickness on base circle
            double psiB = (Math.PI + 4.0 * x * TanAlpha) / (2.0 * z) + InvAlpha;

            // Tip involute parameter, clamped so pointed teeth never self-intersect
            double tEnd = ra > rb ? Math.Sqrt((ra * ra) / (rb * rb) - 1.0) : 0.0;
            double phiEnd = tEnd - Math.Atan(tEnd);
            if (psiB - phiEnd < 1e-4)
            {
                // Solve t - atan(t) = max(0, psiB - 1e-4) via Newton-Raphson
                double targetInv = Math.Max(0.0, psiB - 1e-4);
                double alphaTip = SolveInvAngle(targetInv);
                tEnd = Math.Tan(alphaTip);
                ra = rb / Math.Cos(alphaTip);
                phiEnd = tEnd - Math.Atan(tEnd);
            }
            double tipHalfAngle = Math.Max(0.0, psiB - phiEnd);

            var prof = new SpurToothProfile
            {
                Ra = ra,
                Rf = rf,
                TipHalfAngle = tipHalfAngle,
                RightInvolutePts = new List<Pt2>(involuteSegments + 2)
            };

            if (rf < rb - 1e-4)
            {
                // Root lies below base circle: radial flank + exact tangent circular root fillet
                double availSpaceAng = Math.Max(0.002, halfPitch - psiB - 0.002);
                double sinMax = Math.Sin(Math.Min(availSpaceAng, Math.PI / 2.2));
                double rhoMaxSpace = sinMax < 0.99 ? (rf * sinMax) / (1.0 - sinMax) : 0.38 * m;
                double rhoMaxRadial = Math.Max(0.0, (rb * rb - rf * rf) / (2.0 * rf));
                double rho = Math.Min(0.38 * m, Math.Min(rhoMaxSpace, rhoMaxRadial));

                if (rho > 0.02 * m)
                {
                    double rc = rf + rho;
                    double deltaAng = Math.Asin(Math.Clamp(rho / rc, 0.0, 0.999));
                    double rootHalfAng = psiB + deltaAng;
                    double rTan = Math.Sqrt(Math.Max(rf * rf, rc * rc - rho * rho));

                    prof.HasCircularFillet = true;
                    prof.FilletRadius = rho;
                    prof.RootHalfAngle = rootHalfAng;
                    prof.RightFilletCenter = new Pt2(rc * Math.Cos(-rootHalfAng), rc * Math.Sin(-rootHalfAng));
                    prof.RightRootPt = new Pt2(rf * Math.Cos(-rootHalfAng), rf * Math.Sin(-rootHalfAng));
                    prof.RightFilletEndPt = new Pt2(rTan * Math.Cos(-psiB), rTan * Math.Sin(-psiB));

                    // If radial segment remains between rTan and rb, include it as start of flank polyline
                    if (rTan < rb - 1e-4)
                        prof.RightInvolutePts.Add(prof.RightFilletEndPt);
                }
                else
                {
                    prof.HasCircularFillet = false;
                    prof.RootHalfAngle = Math.Min(halfPitch - 0.001, psiB);
                    prof.RightRootPt = new Pt2(rf * Math.Cos(-prof.RootHalfAngle), rf * Math.Sin(-prof.RootHalfAngle));
                    prof.RightFilletEndPt = prof.RightRootPt;
                    prof.RightFilletSamples = new List<Pt2> { prof.RightRootPt };
                    prof.RightInvolutePts.Add(prof.RightRootPt);
                }

                // Exact involute from t = 0 (rb) to tEnd (ra)
                for (int i = 0; i <= involuteSegments; i++)
                {
                    double t = tEnd * i / involuteSegments;
                    double phi = t - Math.Atan(t);
                    double rad = rb * Math.Sqrt(1.0 + t * t);
                    double ang = -(psiB - phi);
                    prof.RightInvolutePts.Add(new Pt2(rad * Math.Cos(ang), rad * Math.Sin(ang)));
                }
            }
            else
            {
                // Root lies on or above base circle (large z or high positive shift): smooth quadratic Bezier root fillet
                double filletH = Math.Min(0.28 * m, (ra - rf) * 0.22);
                double rInvStart = Math.Min(ra - 0.05 * m, rf + filletH);
                double tStart = rInvStart > rb ? Math.Sqrt((rInvStart * rInvStart) / (rb * rb) - 1.0) : 0.0;

                double phi0 = tStart - Math.Atan(tStart);
                double ang0 = -(psiB - phi0);
                var pInv0 = new Pt2(rInvStart * Math.Cos(ang0), rInvStart * Math.Sin(ang0));

                // Angle spacing on root circle for fillet start
                double extraRootAng = Math.Min(0.32 * m / rf, Math.Max(0.002, (halfPitch - Math.Abs(ang0)) * 0.45));
                double rootHalfAng = Math.Min(halfPitch - 0.001, Math.Abs(ang0) + extraRootAng);
                var pRoot = new Pt2(rf * Math.Cos(-rootHalfAng), rf * Math.Sin(-rootHalfAng));

                // Control point on root circle tangent meeting radial direction of pInv0
                double ctrlR = rf / Math.Max(0.5, Math.Cos(extraRootAng));
                var pCtrl = new Pt2(ctrlR * Math.Cos(ang0), ctrlR * Math.Sin(ang0));

                prof.HasCircularFillet = false;
                prof.RootHalfAngle = rootHalfAng;
                prof.RightRootPt = pRoot;
                prof.RightFilletEndPt = pInv0;
                prof.RightFilletSamples = new List<Pt2>(6);
                const int filSteps = 5;
                for (int i = 0; i <= filSteps; i++)
                {
                    double u = (double)i / filSteps;
                    double om = 1.0 - u;
                    double fx = om * om * pRoot.X + 2 * om * u * pCtrl.X + u * u * pInv0.X;
                    double fy = om * om * pRoot.Y + 2 * om * u * pCtrl.Y + u * u * pInv0.Y;
                    prof.RightFilletSamples.Add(new Pt2(fx, fy));
                }

                // Exact involute from tStart to tEnd
                for (int i = 0; i <= involuteSegments; i++)
                {
                    double t = tStart + (tEnd - tStart) * i / involuteSegments;
                    double phi = t - Math.Atan(t);
                    double rad = rb * Math.Sqrt(1.0 + t * t);
                    double ang = -(psiB - phi);
                    prof.RightInvolutePts.Add(new Pt2(rad * Math.Cos(ang), rad * Math.Sin(ang)));
                }
            }

            return prof;
        }

        private static double SolveInvAngle(double targetInv)
        {
            if (targetInv <= 1e-12) return 0.0;
            double a = Math.Pow(3.0 * targetInv, 1.0 / 3.0);
            for (int i = 0; i < 20; i++)
            {
                double t = Math.Tan(a);
                double f = t - a - targetInv;
                double df = t * t;
                if (df < 1e-12) break;
                double step = f / df;
                a -= step;
                if (Math.Abs(step) < 1e-12) break;
            }
            return Math.Clamp(a, 0.0, 1.35);
        }

        private static double RadToDegNorm(double rad)
        {
            double deg = rad * 180.0 / Math.PI;
            deg %= 360.0;
            if (deg < 0) deg += 360.0;
            return deg;
        }

        private static double AngleDeg(Pt2 center, Pt2 pt) => RadToDegNorm(Math.Atan2(pt.Y - center.Y, pt.X - center.X));

        #endregion

        #region Spur Gear DXF Export

        /// <summary>
        /// Builds a complete, watertight DXF R12 document for a shifted involute spur gear
        /// with true circular tip/root arcs, smooth root fillets, involute flanks, optional bore/keyway, and pitch circle.
        /// </summary>
        public static DxfDocument BuildSpurGearDxf(
            double m, int z, double x, double da, double df,
            double boreDiaMm, bool includeKeyway, double keywayB, double keywayT2,
            bool includePitchCircle = true, int involuteSegments = 14)
        {
            var doc = new DxfDocument();
            var prof = BuildSpurTooth(m, z, x, da, df, involuteSegments);
            double pitchStep = 2.0 * Math.PI / z;

            for (int i = 0; i < z; i++)
            {
                double theta = i * pitchStep;
                double nextTheta = (i + 1) * pitchStep;

                // 1. Right (lower) root fillet
                if (prof.HasCircularFillet)
                {
                    var cR = prof.RightFilletCenter.Rotate(theta);
                    var p0R = prof.RightRootPt.Rotate(theta);
                    var p1R = prof.RightFilletEndPt.Rotate(theta);
                    // Concave fillet goes CW from p0R -> p1R, so DXF CCW arc runs p1R -> p0R
                    doc.AddArc(cR.X, cR.Y, prof.FilletRadius, AngleDeg(cR, p1R), AngleDeg(cR, p0R), "0", 7);
                }
                else if (prof.RightFilletSamples != null && prof.RightFilletSamples.Count >= 2)
                {
                    var fPts = new List<ToolPoint2D>(prof.RightFilletSamples.Count);
                    foreach (var p in prof.RightFilletSamples)
                    {
                        var rp = p.Rotate(theta);
                        fPts.Add(new ToolPoint2D(rp.X, rp.Y));
                    }
                    doc.AddPolyline(fPts, closed: false, "0", 7);
                }

                // 2. Right involute flank polyline (root -> tip)
                if (prof.RightInvolutePts.Count >= 2)
                {
                    var invR = new List<ToolPoint2D>(prof.RightInvolutePts.Count);
                    foreach (var p in prof.RightInvolutePts)
                    {
                        var rp = p.Rotate(theta);
                        invR.Add(new ToolPoint2D(rp.X, rp.Y));
                    }
                    doc.AddPolyline(invR, closed: false, "0", 7);
                }

                // 3. True circular tooth tip arc along ra (CCW)
                if (prof.TipHalfAngle > 1e-4)
                {
                    double aStart = RadToDegNorm(theta - prof.TipHalfAngle);
                    double aEnd = RadToDegNorm(theta + prof.TipHalfAngle);
                    doc.AddArc(0, 0, prof.Ra, aStart, aEnd, "0", 7);
                }

                // 4. Left involute flank polyline (tip -> root, mirrored)
                if (prof.RightInvolutePts.Count >= 2)
                {
                    var invL = new List<ToolPoint2D>(prof.RightInvolutePts.Count);
                    for (int k = prof.RightInvolutePts.Count - 1; k >= 0; k--)
                    {
                        var lp = prof.RightInvolutePts[k].MirrorY().Rotate(theta);
                        invL.Add(new ToolPoint2D(lp.X, lp.Y));
                    }
                    doc.AddPolyline(invL, closed: false, "0", 7);
                }

                // 5. Left (upper) root fillet (mirrored)
                if (prof.HasCircularFillet)
                {
                    var cL = prof.RightFilletCenter.MirrorY().Rotate(theta);
                    var p1L = prof.RightFilletEndPt.MirrorY().Rotate(theta);
                    var p0L = prof.RightRootPt.MirrorY().Rotate(theta);
                    // Concave fillet goes CW from p1L -> p0L, so DXF CCW arc runs p0L -> p1L
                    doc.AddArc(cL.X, cL.Y, prof.FilletRadius, AngleDeg(cL, p0L), AngleDeg(cL, p1L), "0", 7);
                }
                else if (prof.RightFilletSamples != null && prof.RightFilletSamples.Count >= 2)
                {
                    var fPts = new List<ToolPoint2D>(prof.RightFilletSamples.Count);
                    for (int k = prof.RightFilletSamples.Count - 1; k >= 0; k--)
                    {
                        var lp = prof.RightFilletSamples[k].MirrorY().Rotate(theta);
                        fPts.Add(new ToolPoint2D(lp.X, lp.Y));
                    }
                    doc.AddPolyline(fPts, closed: false, "0", 7);
                }

                // 6. True circular root space arc along rf (CCW from tooth i to tooth i+1)
                double rootGap = pitchStep - 2.0 * prof.RootHalfAngle;
                if (rootGap > 1e-4)
                {
                    double rStart = RadToDegNorm(theta + prof.RootHalfAngle);
                    double rEnd = RadToDegNorm(nextTheta - prof.RootHalfAngle);
                    doc.AddArc(0, 0, prof.Rf, rStart, rEnd, "0", 7);
                }
            }

            // Optional center bore & DIN 6885-1 / GOST 23360-78 keyway
            AddBoreToDxf(doc, boreDiaMm, includeKeyway, keywayB, keywayT2);

            // Reference pitch circle on dedicated layer
            if (includePitchCircle)
                doc.AddCircle(0, 0, m * z / 2.0, "PITCH", 3);

            return doc;
        }

        private static void AddBoreToDxf(DxfDocument doc, double boreDiaMm, bool includeKeyway, double keyB, double keyT2)
        {
            if (boreDiaMm <= 0.1) return;
            double r = boreDiaMm / 2.0;

            bool validKey = includeKeyway && keyB > 0.1 && keyT2 > 0.1 && keyB < boreDiaMm * 0.92;
            if (!validKey)
            {
                doc.AddCircle(0, 0, r, "0", 7);
                return;
            }

            double halfB = keyB / 2.0;
            double yInt = Math.Sqrt(Math.Max(0.0, r * r - halfB * halfB));
            double yTop = r + keyT2;
            double halfAngDeg = Math.Asin(Math.Clamp(halfB / r, 0.0, 0.999)) * 180.0 / Math.PI;

            // Main bore arc CCW from top-left intersection (90 + halfAng) around bottom to top-right (90 - halfAng)
            doc.AddArc(0, 0, r, 90.0 + halfAngDeg, 90.0 - halfAngDeg, "0", 7);
            // Keyway 3 straight edges forming a watertight closed contour
            doc.AddLine(halfB, yInt, halfB, yTop, "0", 7);
            doc.AddLine(halfB, yTop, -halfB, yTop, "0", 7);
            doc.AddLine(-halfB, yTop, -halfB, yInt, "0", 7);
        }

        #endregion

        #region Spur Gear WPF Preview Geometry

        /// <summary>
        /// Builds an exact WPF PathGeometry of a shifted involute spur gear with true circular arcs
        /// and optional hollow bore/keyway cutout (FillRule.EvenOdd).
        /// </summary>
        public static PathGeometry BuildSpurGearWpfGeometry(
            double cx, double cy, double scale,
            double m, int z, double x, double da, double df,
            double rotationRad,
            double boreDiaMm, bool includeKeyway, double keywayB, double keywayT2)
        {
            int segs = z > 50 ? 5 : 8;
            var prof = BuildSpurTooth(m, z, x, da, df, segs);
            double pitchStep = 2.0 * Math.PI / z;

            Point ToScreen(Pt2 p) => new(cx + p.X * scale, cy - p.Y * scale);

            var fig = new PathFigure { IsClosed = true, IsFilled = true };
            bool started = false;

            void MoveOrLine(Pt2 p)
            {
                var sp = ToScreen(p);
                if (!started)
                {
                    fig.StartPoint = sp;
                    started = true;
                }
                else
                {
                    fig.Segments.Add(new LineSegment(sp, true));
                }
            }

            double raPx = prof.Ra * scale;
            double rfPx = prof.Rf * scale;
            double filPx = prof.FilletRadius * scale;

            for (int i = 0; i < z; i++)
            {
                double theta = rotationRad + i * pitchStep;
                double nextTheta = rotationRad + (i + 1) * pitchStep;

                // 1. Right root fillet
                var p0R = prof.RightRootPt.Rotate(theta);
                if (!started)
                {
                    fig.StartPoint = ToScreen(p0R);
                    started = true;
                }

                if (prof.HasCircularFillet)
                {
                    var p1R = prof.RightFilletEndPt.Rotate(theta);
                    fig.Segments.Add(new ArcSegment(
                        ToScreen(p1R), new Size(filPx, filPx), 0, false, SweepDirection.Clockwise, true));
                }
                else if (prof.RightFilletSamples != null)
                {
                    for (int k = 1; k < prof.RightFilletSamples.Count; k++)
                        MoveOrLine(prof.RightFilletSamples[k].Rotate(theta));
                }

                // 2. Right involute flank
                for (int k = 0; k < prof.RightInvolutePts.Count; k++)
                    MoveOrLine(prof.RightInvolutePts[k].Rotate(theta));

                // 3. Tooth tip arc (CCW)
                if (prof.TipHalfAngle > 1e-4)
                {
                    var tipLeft = prof.RightInvolutePts[prof.RightInvolutePts.Count - 1].MirrorY().Rotate(theta);
                    fig.Segments.Add(new ArcSegment(
                        ToScreen(tipLeft), new Size(raPx, raPx), 0, false, SweepDirection.Counterclockwise, true));
                }

                // 4. Left involute flank (tip -> root)
                for (int k = prof.RightInvolutePts.Count - 2; k >= 0; k--)
                    MoveOrLine(prof.RightInvolutePts[k].MirrorY().Rotate(theta));

                // 5. Left root fillet
                if (prof.HasCircularFillet)
                {
                    var p0L = prof.RightRootPt.MirrorY().Rotate(theta);
                    fig.Segments.Add(new ArcSegment(
                        ToScreen(p0L), new Size(filPx, filPx), 0, false, SweepDirection.Clockwise, true));
                }
                else if (prof.RightFilletSamples != null)
                {
                    for (int k = prof.RightFilletSamples.Count - 2; k >= 0; k--)
                        MoveOrLine(prof.RightFilletSamples[k].MirrorY().Rotate(theta));
                }

                // 6. Root space arc (CCW to next tooth)
                double rootGap = pitchStep - 2.0 * prof.RootHalfAngle;
                if (rootGap > 1e-4)
                {
                    var nextRoot = prof.RightRootPt.Rotate(nextTheta);
                    fig.Segments.Add(new ArcSegment(
                        ToScreen(nextRoot), new Size(rfPx, rfPx), 0, false, SweepDirection.Counterclockwise, true));
                }
            }

            var geo = new PathGeometry { FillRule = FillRule.EvenOdd };
            geo.Figures.Add(fig);

            // Optional hollow bore + keyway figure
            var boreFig = BuildBoreWpfFigure(cx, cy, scale, boreDiaMm, includeKeyway, keywayB, keywayT2);
            if (boreFig != null)
                geo.Figures.Add(boreFig);

            return geo;
        }

        private static PathFigure BuildBoreWpfFigure(
            double cx, double cy, double scale,
            double boreDiaMm, bool includeKeyway, double keyB, double keyT2)
        {
            if (boreDiaMm <= 0.1) return null;
            double r = boreDiaMm / 2.0;
            double rPx = r * scale;
            if (rPx < 2.0) return null;

            bool validKey = includeKeyway && keyB > 0.1 && keyT2 > 0.1 && keyB < boreDiaMm * 0.92;
            if (!validKey)
            {
                // Full circle built from two 180-deg arcs
                var circleFig = new PathFigure { StartPoint = new Point(cx + rPx, cy), IsClosed = true, IsFilled = true };
                circleFig.Segments.Add(new ArcSegment(new Point(cx - rPx, cy), new Size(rPx, rPx), 0, false, SweepDirection.Counterclockwise, true));
                circleFig.Segments.Add(new ArcSegment(new Point(cx + rPx, cy), new Size(rPx, rPx), 0, false, SweepDirection.Counterclockwise, true));
                return circleFig;
            }

            double halfB = keyB / 2.0;
            double yInt = Math.Sqrt(Math.Max(0.0, r * r - halfB * halfB));
            double yTop = r + keyT2;

            Point pTopLeft = new(cx - halfB * scale, cy - yInt * scale);
            Point pTopRight = new(cx + halfB * scale, cy - yInt * scale);
            Point pKeyRight = new(cx + halfB * scale, cy - yTop * scale);
            Point pKeyLeft = new(cx - halfB * scale, cy - yTop * scale);

            var fig = new PathFigure { StartPoint = pTopLeft, IsClosed = true, IsFilled = true };
            // Major bore arc (> 180 deg) CCW from top-left around bottom to top-right
            fig.Segments.Add(new ArcSegment(pTopRight, new Size(rPx, rPx), 0, isLargeArc: true, SweepDirection.Counterclockwise, true));
            fig.Segments.Add(new LineSegment(pKeyRight, true));
            fig.Segments.Add(new LineSegment(pKeyLeft, true));
            return fig;
        }

        #endregion

        #region Chain Sprocket Geometry (ISO 606 / GOST 591)

        private sealed class SprocketToothProfile
        {
            public double Rp;
            public double Ri;        // Roller seating arc radius
            public double R2;        // Convex working flank arc radius
            public double Ra;        // Outer tip radius
            public Pt2 RollerCenter; // (Rp, 0)
            public Pt2 SeatEndPt;    // Upper end of roller seating arc
            public Pt2 FlankCenter;  // Center of convex working flank arc (G1 tangent to seating arc)
            public Pt2 TipRightPt;   // Where working flank reaches Ra (or tooth centerline)
            public double TipAngle;  // Polar angle of TipRightPt (<= pi/z)
            public double HalfPitch; // pi/z
        }

        private static SprocketToothProfile BuildSprocketTooth(double pitchMm, double rollerDiaMm, int z, double daMm)
        {
            double halfPitch = Math.PI / z;
            double rp = pitchMm / (2.0 * Math.Sin(halfPitch));
            // ISO 606 roller seating radius
            double ri = 0.505 * rollerDiaMm + 0.069 * Math.Pow(rollerDiaMm, 1.0 / 3.0);
            double ra = Math.Max(daMm / 2.0, rp + 0.25 * rollerDiaMm);

            // Half seating angle gamma from inward radial axis
            double gammaDeg = Math.Clamp(60.0 - 45.0 / z, 36.0, 56.0);
            double gamma = gammaDeg * Math.PI / 180.0;

            var oR = new Pt2(rp, 0);
            var pSeat = new Pt2(rp - ri * Math.Cos(gamma), ri * Math.Sin(gamma));

            // ISO 606 working flank radius (adjusted gently if needed so arc cleanly intersects Ra before tooth centerline)
            double r2 = Math.Max(0.8 * rollerDiaMm, 0.12 * rollerDiaMm * (z + 2));
            Pt2 c2 = default;
            Pt2 pTip = default;
            double tipAng = halfPitch;

            for (int attempt = 0; attempt < 8; attempt++)
            {
                // Center lies on the tooth (left) side along the normal from oR through pSeat -> exact G1 tangency
                c2 = new Pt2(rp - (ri + r2) * Math.Cos(gamma), (ri + r2) * Math.Sin(gamma));

                if (TryIntersectCircles(0, 0, ra, c2.X, c2.Y, r2, out var i1, out var i2))
                {
                    // Pick the intersection point in the upper-right quadrant closest to pSeat
                    Pt2 pick = PickSprocketTip(i1, i2, pSeat);
                    double ang = Math.Atan2(pick.Y, pick.X);
                    if (ang > 0 && ang <= halfPitch)
                    {
                        pTip = pick;
                        tipAng = ang;
                        break;
                    }
                    // Arc overshot tooth centerline -> tighten r2 slightly so tooth stays clean
                    r2 *= 0.82;
                }
                else
                {
                    r2 *= 1.25;
                }

                // Fallback: intersect working arc with tooth centerline ray theta = halfPitch
                double dx = Math.Cos(halfPitch), dy = Math.Sin(halfPitch);
                double bProj = dx * c2.X + dy * c2.Y;
                double cTerm = c2.X * c2.X + c2.Y * c2.Y - r2 * r2;
                double disc = bProj * bProj - cTerm;
                if (disc >= 0)
                {
                    double rRay = bProj + Math.Sqrt(disc);
                    rRay = Math.Clamp(rRay, rp, ra);
                    pTip = new Pt2(rRay * dx, rRay * dy);
                    tipAng = halfPitch;
                }
                else
                {
                    pTip = new Pt2(ra * dx, ra * dy);
                    tipAng = halfPitch;
                }
            }

            return new SprocketToothProfile
            {
                Rp = rp,
                Ri = ri,
                R2 = r2,
                Ra = ra,
                RollerCenter = oR,
                SeatEndPt = pSeat,
                FlankCenter = c2,
                TipRightPt = pTip,
                TipAngle = tipAng,
                HalfPitch = halfPitch
            };
        }

        private static bool TryIntersectCircles(
            double x0, double y0, double r0,
            double x1, double y1, double r1,
            out Pt2 p1, out Pt2 p2)
        {
            p1 = p2 = default;
            double dx = x1 - x0, dy = y1 - y0;
            double d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-9 || d > r0 + r1 || d < Math.Abs(r0 - r1)) return false;

            double a = (r0 * r0 - r1 * r1 + d * d) / (2.0 * d);
            double h2 = r0 * r0 - a * a;
            if (h2 < 0) h2 = 0;
            double h = Math.Sqrt(h2);

            double xm = x0 + a * dx / d;
            double ym = y0 + a * dy / d;
            double rx = -dy * (h / d);
            double ry = dx * (h / d);

            p1 = new Pt2(xm + rx, ym + ry);
            p2 = new Pt2(xm - rx, ym - ry);
            return true;
        }

        private static Pt2 PickSprocketTip(Pt2 a, Pt2 b, Pt2 pSeat)
        {
            double da = (a.X - pSeat.X) * (a.X - pSeat.X) + (a.Y - pSeat.Y) * (a.Y - pSeat.Y);
            double db = (b.X - pSeat.X) * (b.X - pSeat.X) + (b.Y - pSeat.Y) * (b.Y - pSeat.Y);
            // Prefer intersection with Y > pSeat.Y (moving upward toward tooth tip)
            bool aUp = a.Y > pSeat.Y;
            bool bUp = b.Y > pSeat.Y;
            if (aUp && !bUp) return a;
            if (bUp && !aUp) return b;
            return da <= db ? a : b;
        }

        /// <summary>
        /// Builds an all-arc watertight DXF R12 contour for a roller-chain sprocket (ISO 606 / GOST 591),
        /// with optional bore, DIN 6885-1 keyway, and pitch circle.
        /// </summary>
        public static DxfDocument BuildSprocketDxf(
            double pitchMm, double rollerDiaMm, int z, double daMm,
            double boreDiaMm, bool includeKeyway, double keywayB, double keywayT2,
            bool includePitchCircle = true)
        {
            var doc = new DxfDocument();
            var prof = BuildSprocketTooth(pitchMm, rollerDiaMm, z, daMm);
            double pitchStep = 2.0 * Math.PI / z;

            for (int i = 0; i < z; i++)
            {
                double theta = i * pitchStep;
                double nextTheta = (i + 1) * pitchStep;

                // 1. Roller seating pocket arc around oR (concave CW from lower SeatEnd -> upper SeatEnd)
                var oR = prof.RollerCenter.Rotate(theta);
                var pSeatLow = prof.SeatEndPt.MirrorY().Rotate(theta);
                var pSeatUp = prof.SeatEndPt.Rotate(theta);
                // DXF CCW arc runs pSeatUp -> pSeatLow
                doc.AddArc(oR.X, oR.Y, prof.Ri, AngleDeg(oR, pSeatUp), AngleDeg(oR, pSeatLow), "0", 7);

                // 2. Convex right flank arc of tooth i (CCW around c2 from pSeatUp -> pTipR)
                var c2R = prof.FlankCenter.Rotate(theta);
                var pTipR = prof.TipRightPt.Rotate(theta);
                doc.AddArc(c2R.X, c2R.Y, prof.R2, AngleDeg(c2R, pSeatUp), AngleDeg(c2R, pTipR), "0", 7);

                // 3. Tooth tip arc along Ra (CCW from pTipR to mirrored pTipL of next roller space)
                double tipSpan = 2.0 * (prof.HalfPitch - prof.TipAngle);
                var pTipL = prof.TipRightPt.MirrorY().Rotate(nextTheta);
                if (tipSpan > 1e-4)
                {
                    doc.AddArc(0, 0, prof.Ra, RadToDegNorm(theta + prof.TipAngle), RadToDegNorm(nextTheta - prof.TipAngle), "0", 7);
                }

                // 4. Convex left flank arc of tooth i (CCW around mirrored c2 of next space from pTipL -> next pSeatLow)
                var c2L = prof.FlankCenter.MirrorY().Rotate(nextTheta);
                var pNextSeatLow = prof.SeatEndPt.MirrorY().Rotate(nextTheta);
                doc.AddArc(c2L.X, c2L.Y, prof.R2, AngleDeg(c2L, pTipL), AngleDeg(c2L, pNextSeatLow), "0", 7);
            }

            AddBoreToDxf(doc, boreDiaMm, includeKeyway, keywayB, keywayT2);

            if (includePitchCircle)
                doc.AddCircle(0, 0, prof.Rp, "PITCH", 3);

            return doc;
        }

        /// <summary>
        /// Builds an exact all-arc WPF PathGeometry for a roller-chain sprocket with optional bore/keyway cutout.
        /// </summary>
        public static PathGeometry BuildSprocketWpfGeometry(
            double cx, double cy, double scale,
            double pitchMm, double rollerDiaMm, int z, double daMm,
            double boreDiaMm, bool includeKeyway, double keywayB, double keywayT2)
        {
            var prof = BuildSprocketTooth(pitchMm, rollerDiaMm, z, daMm);
            double pitchStep = 2.0 * Math.PI / z;

            Point ToScreen(Pt2 p) => new(cx + p.X * scale, cy - p.Y * scale);

            double riPx = prof.Ri * scale;
            double r2Px = prof.R2 * scale;
            double raPx = prof.Ra * scale;

            var fig = new PathFigure { IsClosed = true, IsFilled = true };
            var firstPt = prof.SeatEndPt.MirrorY();
            fig.StartPoint = ToScreen(firstPt);

            for (int i = 0; i < z; i++)
            {
                double theta = i * pitchStep;
                double nextTheta = (i + 1) * pitchStep;

                var pSeatUp = prof.SeatEndPt.Rotate(theta);
                var pTipR = prof.TipRightPt.Rotate(theta);
                var pTipL = prof.TipRightPt.MirrorY().Rotate(nextTheta);
                var pNextSeatLow = prof.SeatEndPt.MirrorY().Rotate(nextTheta);

                // 1. Concave roller seating arc (CW)
                fig.Segments.Add(new ArcSegment(ToScreen(pSeatUp), new Size(riPx, riPx), 0, false, SweepDirection.Clockwise, true));

                // 2. Convex right tooth flank arc (CCW)
                fig.Segments.Add(new ArcSegment(ToScreen(pTipR), new Size(r2Px, r2Px), 0, false, SweepDirection.Counterclockwise, true));

                // 3. Tooth tip arc (CCW)
                if (prof.HalfPitch - prof.TipAngle > 1e-4)
                    fig.Segments.Add(new ArcSegment(ToScreen(pTipL), new Size(raPx, raPx), 0, false, SweepDirection.Counterclockwise, true));

                // 4. Convex left tooth flank arc (CCW)
                fig.Segments.Add(new ArcSegment(ToScreen(pNextSeatLow), new Size(r2Px, r2Px), 0, false, SweepDirection.Counterclockwise, true));
            }

            var geo = new PathGeometry { FillRule = FillRule.EvenOdd };
            geo.Figures.Add(fig);

            var boreFig = BuildBoreWpfFigure(cx, cy, scale, boreDiaMm, includeKeyway, keywayB, keywayT2);
            if (boreFig != null)
                geo.Figures.Add(boreFig);

            return geo;
        }

        #endregion
    }
}
