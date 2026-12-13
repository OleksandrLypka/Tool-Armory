using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ToolArmory
{
    public abstract class DxfEntity
    {
        public string Layer { get; set; } = "0";
        public int ColorIndex { get; set; } = 7; // 7 = white/black, 1=red, 2=yellow, 3=green, 4=cyan, 5=blue, 6=magenta
    }

    public class DxfLine : DxfEntity
    {
        public double X1 { get; set; }
        public double Y1 { get; set; }
        public double X2 { get; set; }
        public double Y2 { get; set; }
    }

    public class DxfCircle : DxfEntity
    {
        public double Cx { get; set; }
        public double Cy { get; set; }
        public double Radius { get; set; }
    }

    public class DxfArc : DxfEntity
    {
        public double Cx { get; set; }
        public double Cy { get; set; }
        public double Radius { get; set; }
        public double StartAngleDeg { get; set; }
        public double EndAngleDeg { get; set; }
    }

    public class DxfPolyline : DxfEntity
    {
        public List<ToolPoint2D> Points { get; set; } = new();
        public bool IsClosed { get; set; }
    }

    public class DxfText : DxfEntity
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Height { get; set; } = 5.0;
        public string Text { get; set; } = "";
    }

    public class DxfDocument
    {
        public List<DxfEntity> Entities { get; } = new();

        public void AddLine(double x1, double y1, double x2, double y2, string layer = "0", int color = 7)
            => Entities.Add(new DxfLine { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Layer = layer, ColorIndex = color });

        public void AddCircle(double cx, double cy, double r, string layer = "0", int color = 7)
            => Entities.Add(new DxfCircle { Cx = cx, Cy = cy, Radius = Math.Abs(r), Layer = layer, ColorIndex = color });

        public void AddArc(double cx, double cy, double r, double startDeg, double endDeg, string layer = "0", int color = 7)
            => Entities.Add(new DxfArc { Cx = cx, Cy = cy, Radius = Math.Abs(r), StartAngleDeg = startDeg, EndAngleDeg = endDeg, Layer = layer, ColorIndex = color });

        public void AddPolyline(IEnumerable<ToolPoint2D> pts, bool closed = false, string layer = "0", int color = 7)
            => Entities.Add(new DxfPolyline { Points = pts.ToList(), IsClosed = closed, Layer = layer, ColorIndex = color });

        public void AddText(double x, double y, string text, double height = 5.0, string layer = "0", int color = 7)
            => Entities.Add(new DxfText { X = x, Y = y, Text = text ?? "", Height = Math.Max(0.5, height), Layer = layer, ColorIndex = color });

        public DxfDocument Clone()
        {
            var copy = new DxfDocument();
            foreach (var ent in Entities)
            {
                switch (ent)
                {
                    case DxfLine l:
                        copy.AddLine(l.X1, l.Y1, l.X2, l.Y2, l.Layer, l.ColorIndex);
                        break;
                    case DxfCircle c:
                        copy.AddCircle(c.Cx, c.Cy, c.Radius, c.Layer, c.ColorIndex);
                        break;
                    case DxfArc a:
                        copy.AddArc(a.Cx, a.Cy, a.Radius, a.StartAngleDeg, a.EndAngleDeg, a.Layer, a.ColorIndex);
                        break;
                    case DxfPolyline p:
                        copy.AddPolyline(p.Points.Select(pt => new ToolPoint2D(pt.X, pt.Y)), p.IsClosed, p.Layer, p.ColorIndex);
                        break;
                    case DxfText t:
                        copy.AddText(t.X, t.Y, t.Text, t.Height, t.Layer, t.ColorIndex);
                        break;
                }
            }
            return copy;
        }

        public (double minX, double minY, double maxX, double maxY) GetBounds()
        {
            double minX = double.PositiveInfinity, minY = double.PositiveInfinity;
            double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;

            void Expand(double x, double y)
            {
                if (double.IsNaN(x) || double.IsNaN(y) || double.IsInfinity(x) || double.IsInfinity(y)) return;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }

            foreach (var e in Entities)
            {
                switch (e)
                {
                    case DxfLine l:
                        Expand(l.X1, l.Y1);
                        Expand(l.X2, l.Y2);
                        break;
                    case DxfCircle c:
                        Expand(c.Cx - c.Radius, c.Cy - c.Radius);
                        Expand(c.Cx + c.Radius, c.Cy + c.Radius);
                        break;
                    case DxfArc a:
                        foreach (var pt in SimpleDxfEngine.SampleArc(a, 24))
                            Expand(pt.X, pt.Y);
                        break;
                    case DxfPolyline p:
                        foreach (var pt in p.Points)
                            Expand(pt.X, pt.Y);
                        break;
                    case DxfText t:
                        Expand(t.X, t.Y);
                        Expand(t.X + Math.Max(1, t.Text.Length) * t.Height * 0.6, t.Y + t.Height);
                        break;
                }
            }

            if (double.IsInfinity(minX))
                return (0, 0, 100, 100);
            return (minX, minY, maxX, maxY);
        }
    }

    /// <summary>
    /// Zero-dependency pure-C# DXF R12 (AC1009) writer & universal DXF reader
    /// compatible with SolidWorks, AutoCAD, CypCut, TruTops, and press brake tools.
    /// </summary>
    public static class SimpleDxfEngine
    {
        private static string F(double v) => v.ToString("0.######", CultureInfo.InvariantCulture);

        public static List<ToolPoint2D> SampleArc(DxfArc a, int segments = 32)
        {
            var pts = new List<ToolPoint2D>();
            double start = a.StartAngleDeg;
            double end = a.EndAngleDeg;
            double sweep = end - start;
            while (sweep <= 0) sweep += 360.0;
            int n = Math.Max(4, (int)Math.Ceiling(segments * sweep / 360.0));
            for (int i = 0; i <= n; i++)
            {
                double ang = (start + sweep * i / n) * Math.PI / 180.0;
                pts.Add(new ToolPoint2D(a.Cx + a.Radius * Math.Cos(ang), a.Cy + a.Radius * Math.Sin(ang)));
            }
            return pts;
        }

        public static void WriteDxf(string filePath, DxfDocument doc)
        {
            var sb = new StringBuilder(8192);
            void Pair(int code, string val)
            {
                sb.Append(code.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
                sb.Append(val).Append("\r\n");
            }

            // HEADER (AutoCAD R12 AC1009, millimetres)
            Pair(0, "SECTION");
            Pair(2, "HEADER");
            Pair(9, "$ACADVER");
            Pair(1, "AC1009");
            Pair(9, "$INSUNITS");
            Pair(70, "4"); // 4 = Millimeters
            Pair(9, "$MEASUREMENT");
            Pair(70, "1"); // 1 = Metric
            Pair(0, "ENDSEC");

            // ENTITIES
            Pair(0, "SECTION");
            Pair(2, "ENTITIES");

            foreach (var ent in doc.Entities)
            {
                string layer = string.IsNullOrWhiteSpace(ent.Layer) ? "0" : ent.Layer;
                switch (ent)
                {
                    case DxfLine l:
                        Pair(0, "LINE");
                        Pair(8, layer);
                        if (l.ColorIndex != 7) Pair(62, l.ColorIndex.ToString(CultureInfo.InvariantCulture));
                        Pair(10, F(l.X1));
                        Pair(20, F(l.Y1));
                        Pair(30, "0");
                        Pair(11, F(l.X2));
                        Pair(21, F(l.Y2));
                        Pair(31, "0");
                        break;

                    case DxfCircle c:
                        Pair(0, "CIRCLE");
                        Pair(8, layer);
                        if (c.ColorIndex != 7) Pair(62, c.ColorIndex.ToString(CultureInfo.InvariantCulture));
                        Pair(10, F(c.Cx));
                        Pair(20, F(c.Cy));
                        Pair(30, "0");
                        Pair(40, F(c.Radius));
                        break;

                    case DxfArc a:
                        Pair(0, "ARC");
                        Pair(8, layer);
                        if (a.ColorIndex != 7) Pair(62, a.ColorIndex.ToString(CultureInfo.InvariantCulture));
                        Pair(10, F(a.Cx));
                        Pair(20, F(a.Cy));
                        Pair(30, "0");
                        Pair(40, F(a.Radius));
                        Pair(50, F(a.StartAngleDeg));
                        Pair(51, F(a.EndAngleDeg));
                        break;

                    case DxfPolyline p when p.Points.Count >= 2:
                        Pair(0, "POLYLINE");
                        Pair(8, layer);
                        if (p.ColorIndex != 7) Pair(62, p.ColorIndex.ToString(CultureInfo.InvariantCulture));
                        Pair(66, "1");
                        Pair(70, p.IsClosed ? "1" : "0");
                        foreach (var pt in p.Points)
                        {
                            Pair(0, "VERTEX");
                            Pair(8, layer);
                            Pair(10, F(pt.X));
                            Pair(20, F(pt.Y));
                            Pair(30, "0");
                        }
                        Pair(0, "SEQEND");
                        Pair(8, layer);
                        break;

                    case DxfText t when !string.IsNullOrEmpty(t.Text):
                        Pair(0, "TEXT");
                        Pair(8, layer);
                        if (t.ColorIndex != 7) Pair(62, t.ColorIndex.ToString(CultureInfo.InvariantCulture));
                        Pair(10, F(t.X));
                        Pair(20, F(t.Y));
                        Pair(30, "0");
                        Pair(40, F(t.Height));
                        Pair(1, t.Text);
                        break;
                }
            }

            Pair(0, "ENDSEC");
            Pair(0, "EOF");

            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
        }

        public static DxfDocument ReadDxf(string filePath)
        {
            var doc = new DxfDocument();
            if (!File.Exists(filePath)) return doc;

            string[] lines = File.ReadAllLines(filePath);
            var pairs = new List<(int code, string value)>(lines.Length / 2);
            for (int i = 0; i + 1 < lines.Length; i += 2)
            {
                if (int.TryParse(lines[i].Trim(), out int code))
                    pairs.Add((code, lines[i + 1].Trim()));
            }

            bool inEntities = false;
            int idx = 0;
            while (idx < pairs.Count)
            {
                var (code, val) = pairs[idx];
                if (code == 0 && val == "SECTION" && idx + 1 < pairs.Count && pairs[idx + 1].code == 2)
                {
                    inEntities = pairs[idx + 1].value.Equals("ENTITIES", StringComparison.OrdinalIgnoreCase);
                    idx += 2;
                    continue;
                }
                if (code == 0 && val == "ENDSEC")
                {
                    inEntities = false;
                    idx++;
                    continue;
                }
                if (!inEntities || code != 0)
                {
                    idx++;
                    continue;
                }

                string entType = val.ToUpperInvariant();
                idx++;

                if (entType == "POLYLINE")
                {
                    var poly = new DxfPolyline();
                    while (idx < pairs.Count && pairs[idx].code != 0)
                    {
                        if (pairs[idx].code == 8) poly.Layer = pairs[idx].value;
                        else if (pairs[idx].code == 70 && int.TryParse(pairs[idx].value, out int flg)) poly.IsClosed = (flg & 1) != 0;
                        idx++;
                    }
                    while (idx < pairs.Count)
                    {
                        if (pairs[idx].code == 0 && pairs[idx].value.Equals("SEQEND", StringComparison.OrdinalIgnoreCase))
                        {
                            idx++;
                            while (idx < pairs.Count && pairs[idx].code != 0) idx++;
                            break;
                        }
                        if (pairs[idx].code == 0 && pairs[idx].value.Equals("VERTEX", StringComparison.OrdinalIgnoreCase))
                        {
                            idx++;
                            double vx = 0, vy = 0;
                            while (idx < pairs.Count && pairs[idx].code != 0)
                            {
                                if (pairs[idx].code == 10) vx = ParseD(pairs[idx].value);
                                else if (pairs[idx].code == 20) vy = ParseD(pairs[idx].value);
                                idx++;
                            }
                            poly.Points.Add(new ToolPoint2D(vx, vy));
                        }
                        else break;
                    }
                    if (poly.Points.Count >= 2) doc.Entities.Add(poly);
                    continue;
                }

                var props = new List<(int c, string v)>();
                while (idx < pairs.Count && pairs[idx].code != 0)
                {
                    props.Add(pairs[idx]);
                    idx++;
                }

                string layer = props.FirstOrDefault(p => p.c == 8).v ?? "0";
                int color = int.TryParse(props.FirstOrDefault(p => p.c == 62).v, out int cVal) ? cVal : 7;

                switch (entType)
                {
                    case "LINE":
                        doc.AddLine(
                            GetD(props, 10), GetD(props, 20),
                            GetD(props, 11), GetD(props, 21), layer, color);
                        break;

                    case "CIRCLE":
                        doc.AddCircle(GetD(props, 10), GetD(props, 20), GetD(props, 40), layer, color);
                        break;

                    case "ARC":
                        doc.AddArc(GetD(props, 10), GetD(props, 20), GetD(props, 40), GetD(props, 50), GetD(props, 51), layer, color);
                        break;

                    case "LWPOLYLINE":
                    {
                        var rawVerts = new List<(double x, double y, double bulge)>();
                        bool closed = (int.TryParse(props.FirstOrDefault(p => p.c == 70).v, out int f) && (f & 1) != 0);
                        double? curX = null;
                        double? curY = null;
                        double curBulge = 0;

                        void FlushVertex()
                        {
                            if (curX.HasValue && curY.HasValue)
                            {
                                rawVerts.Add((curX.Value, curY.Value, curBulge));
                                curX = null;
                                curY = null;
                                curBulge = 0;
                            }
                        }

                        foreach (var (c, v) in props)
                        {
                            if (c == 10)
                            {
                                FlushVertex();
                                curX = ParseD(v);
                            }
                            else if (c == 20) curY = ParseD(v);
                            else if (c == 42) curBulge = ParseD(v);
                        }
                        FlushVertex();

                        if (rawVerts.Count >= 2)
                        {
                            bool hasBulge = rawVerts.Any(v => Math.Abs(v.bulge) > 1e-6);
                            if (!hasBulge)
                            {
                                doc.AddPolyline(rawVerts.Select(v => new ToolPoint2D(v.x, v.y)), closed, layer, color);
                            }
                            else
                            {
                                int segCount = closed ? rawVerts.Count : rawVerts.Count - 1;
                                for (int s = 0; s < segCount; s++)
                                {
                                    var v1 = rawVerts[s];
                                    var v2 = rawVerts[(s + 1) % rawVerts.Count];
                                    if (Math.Abs(v1.bulge) <= 1e-6)
                                    {
                                        doc.AddLine(v1.x, v1.y, v2.x, v2.y, layer, color);
                                    }
                                    else
                                    {
                                        AddBulgeArc(doc, v1.x, v1.y, v2.x, v2.y, v1.bulge, layer, color);
                                    }
                                }
                            }
                        }
                        break;
                    }

                    case "ELLIPSE":
                    {
                        double cx = GetD(props, 10), cy = GetD(props, 20);
                        double mx = GetD(props, 11), my = GetD(props, 21);
                        double ratio = props.Any(p => p.c == 40) ? GetD(props, 40) : 1.0;
                        double sp = props.Any(p => p.c == 41) ? GetD(props, 41) : 0.0;
                        double ep = props.Any(p => p.c == 42) ? GetD(props, 42) : Math.PI * 2.0;
                        if (ep <= sp) ep += Math.PI * 2.0;
                        double minorX = -my * ratio;
                        double minorY = mx * ratio;
                        var pts = new List<ToolPoint2D>();
                        int steps = 48;
                        for (int s = 0; s <= steps; s++)
                        {
                            double t = sp + (ep - sp) * s / steps;
                            pts.Add(new ToolPoint2D(
                                cx + mx * Math.Cos(t) + minorX * Math.Sin(t),
                                cy + my * Math.Cos(t) + minorY * Math.Sin(t)));
                        }
                        bool isClosed = Math.Abs((ep - sp) - Math.PI * 2.0) < 0.05;
                        if (isClosed && pts.Count > 2) pts.RemoveAt(pts.Count - 1);
                        if (pts.Count >= 2) doc.AddPolyline(pts, isClosed, layer, color);
                        break;
                    }

                    case "TEXT":
                    case "MTEXT":
                    {
                        string txt = props.FirstOrDefault(p => p.c == 1).v ?? "";
                        if (!string.IsNullOrWhiteSpace(txt))
                        {
                            double h = props.Any(p => p.c == 40) ? GetD(props, 40) : 5.0;
                            doc.AddText(GetD(props, 10), GetD(props, 20), txt, h <= 0 ? 5.0 : h, layer, color);
                        }
                        break;
                    }

                    case "SPLINE":
                    {
                        var pts = new List<ToolPoint2D>();
                        double? curX = null;
                        foreach (var (c, v) in props)
                        {
                            if (c == 11 || c == 10) curX = ParseD(v);
                            else if ((c == 21 || c == 20) && curX.HasValue)
                            {
                                pts.Add(new ToolPoint2D(curX.Value, ParseD(v)));
                                curX = null;
                            }
                        }
                        if (pts.Count >= 2) doc.AddPolyline(pts, false, layer, color);
                        break;
                    }
                }
            }

            return doc;
        }

        /// <summary>
        /// Chains DXF line/arc/polyline entities into a single ordered 2D point sequence
        /// suitable for punch/die/part cross-section profiles in the bending simulator.
        /// </summary>
        public static List<ToolPoint2D> ExtractOrderedProfilePoints(DxfDocument doc)
        {
            var segments = new List<(ToolPoint2D a, ToolPoint2D b)>();
            foreach (var ent in doc.Entities)
            {
                switch (ent)
                {
                    case DxfLine l:
                        segments.Add((new ToolPoint2D(l.X1, l.Y1), new ToolPoint2D(l.X2, l.Y2)));
                        break;
                    case DxfArc a:
                        var arcPts = SampleArc(a, 16);
                        for (int i = 0; i + 1 < arcPts.Count; i++)
                            segments.Add((arcPts[i], arcPts[i + 1]));
                        break;
                    case DxfPolyline p:
                        for (int i = 0; i + 1 < p.Points.Count; i++)
                            segments.Add((p.Points[i], p.Points[i + 1]));
                        if (p.IsClosed && p.Points.Count >= 3)
                            segments.Add((p.Points[^1], p.Points[0]));
                        break;
                }
            }

            if (segments.Count == 0) return new List<ToolPoint2D>();

            var used = new bool[segments.Count];
            var chain = new List<ToolPoint2D> { segments[0].a, segments[0].b };
            used[0] = true;

            const double tol = 0.25; // 0.25 mm snap tolerance
            bool progress = true;
            while (progress)
            {
                progress = false;
                var tail = chain[^1];
                for (int i = 0; i < segments.Count; i++)
                {
                    if (used[i]) continue;
                    if (Dist(tail, segments[i].a) <= tol)
                    {
                        chain.Add(segments[i].b);
                        used[i] = true;
                        progress = true;
                        break;
                    }
                    if (Dist(tail, segments[i].b) <= tol)
                    {
                        chain.Add(segments[i].a);
                        used[i] = true;
                        progress = true;
                        break;
                    }
                }
            }

            return chain;
        }

        private static void AddBulgeArc(DxfDocument doc, double x1, double y1, double x2, double y2, double bulge, string layer, int color)
        {
            double dx = x2 - x1, dy = y2 - y1;
            double chord = double.Hypot(dx, dy);
            if (chord < 1e-6) return;

            double theta = 4.0 * Math.Atan(bulge); // signed sweep angle in radians
            double sinHalf = Math.Sin(theta / 2.0);
            if (Math.Abs(sinHalf) < 1e-6)
            {
                doc.AddLine(x1, y1, x2, y2, layer, color);
                return;
            }

            double radius = Math.Abs(chord / (2.0 * sinHalf));
            double midX = (x1 + x2) * 0.5;
            double midY = (y1 + y2) * 0.5;
            double sagittaDist = (chord * 0.5) / Math.Tan(theta / 2.0);
            double nx = -dy / chord;
            double ny = dx / chord;
            double cx = midX + nx * sagittaDist;
            double cy = midY + ny * sagittaDist;

            double a1 = Math.Atan2(y1 - cy, x1 - cx) * 180.0 / Math.PI;
            double a2 = Math.Atan2(y2 - cy, x2 - cx) * 180.0 / Math.PI;
            if (a1 < 0) a1 += 360.0;
            if (a2 < 0) a2 += 360.0;

            // DXF ARC is always CCW from startAngle to endAngle
            if (bulge > 0)
                doc.AddArc(cx, cy, radius, a1, a2, layer, color);
            else
                doc.AddArc(cx, cy, radius, a2, a1, layer, color);
        }

        private static double Dist(ToolPoint2D p1, ToolPoint2D p2)
            => double.Hypot(p1.X - p2.X, p1.Y - p2.Y);

        private static double GetD(List<(int c, string v)> props, int code)
        {
            var found = props.FirstOrDefault(p => p.c == code);
            return found.v != null ? ParseD(found.v) : 0;
        }

        private static double ParseD(string s)
            => double.TryParse(s?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : 0;
    }
}
