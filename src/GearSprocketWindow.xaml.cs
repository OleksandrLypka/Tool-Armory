using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ToolArmory
{
    public partial class GearSprocketWindow : Window
    {
        private class ChainSpec
        {
            public string Label { get; set; }
            public double PitchMm { get; set; }
            public double RollerDiaMm { get; set; }
            public double InnerWidthMm { get; set; }
        }

        private readonly double[] _modules = { 0.5, 0.8, 1.0, 1.25, 1.5, 2.0, 2.5, 3.0, 4.0, 5.0, 6.0, 8.0, 10.0, 12.0 };
        private readonly List<ChainSpec> _chains = new()
        {
            new() { Label = "06B-1 (ПР-9.525 / 3/8\")", PitchMm = 9.525, RollerDiaMm = 6.35, InnerWidthMm = 5.72 },
            new() { Label = "08B-1 (ПР-12.7 / 1/2\")", PitchMm = 12.70, RollerDiaMm = 8.51, InnerWidthMm = 7.75 },
            new() { Label = "10B-1 (ПР-15.875 / 5/8\")", PitchMm = 15.875, RollerDiaMm = 10.16, InnerWidthMm = 9.65 },
            new() { Label = "12B-1 (ПР-19.05 / 3/4\")", PitchMm = 19.05, RollerDiaMm = 12.07, InnerWidthMm = 11.68 },
            new() { Label = "16B-1 (ПР-25.4 / 1\")", PitchMm = 25.40, RollerDiaMm = 15.88, InnerWidthMm = 17.02 },
            new() { Label = "20B-1 (ПР-31.75 / 1-1/4\")", PitchMm = 31.75, RollerDiaMm = 19.05, InnerWidthMm = 19.56 },
            new() { Label = "24B-1 (ПР-38.1 / 1-1/2\")", PitchMm = 38.10, RollerDiaMm = 25.40, InnerWidthMm = 25.40 }
        };

        private static readonly double AlphaRad = 20.0 * Math.PI / 180.0;
        private static readonly double CosAlpha = Math.Cos(AlphaRad);
        private static readonly double TanAlpha = Math.Tan(AlphaRad);
        private static readonly double InvAlpha = TanAlpha - AlphaRad;
        private static readonly double[] PreferredChamfersMm = { 0.2, 0.25, 0.3, 0.4, 0.5, 0.6, 0.8, 1.0, 1.2, 1.6, 2.0, 2.5, 3.0, 4.0, 5.0, 6.0, 8.0 };

        private double _detectedModule = 2.0;
        private double _detectedShift = 0.0;
        private int _detectedZ = 20;
        private double? _suggestedAwX1;
        private double? _suggestedAwX2;

        public GearSprocketWindow()
        {
            InitializeComponent();

            foreach (double m in _modules)
                ModuleCombo.Items.Add(m.ToString("0.##", CultureInfo.InvariantCulture));
            ModuleCombo.SelectedIndex = 5; // m = 2.0

            foreach (var c in _chains)
                ChainCombo.Items.Add(c.Label);
            ChainCombo.SelectedIndex = 1; // 08B-1 (12.7)

            Loaded += (_, _) =>
            {
                DetectGearModule();
                CalcGears();
                CalcSprockets();
            };
        }

        private void GearInputChanged(object sender, EventArgs e) { if (IsLoaded) CalcGears(); }
        private void DetectorChanged(object sender, EventArgs e) { if (IsLoaded) DetectGearModule(); }
        private void SprocketInputChanged(object sender, EventArgs e) { if (IsLoaded) CalcSprockets(); }
        private void GearCanvas_SizeChanged(object sender, SizeChangedEventArgs e) { if (IsLoaded) CalcGears(); }
        private void SprocketCanvas_SizeChanged(object sender, SizeChangedEventArgs e) { if (IsLoaded) CalcSprockets(); }

        private static List<double> ParseMeasurements(string raw)
        {
            var result = new List<double>();
            if (string.IsNullOrWhiteSpace(raw)) return result;

            string trimmed = raw.Trim();
            // If semicolons or whitespace are present, split by them and treat ',' as decimal separator;
            // otherwise if multiple commas or comma+dot exist (e.g. "78.84, 77.85, 79.38"), split by comma.
            bool hasSpaceOrSemi = trimmed.Contains(';') || trimmed.Contains(' ') || trimmed.Contains('\t');
            string[] tokens;
            if (hasSpaceOrSemi)
            {
                tokens = trimmed.Split(new[] { ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < tokens.Length; i++)
                    tokens[i] = tokens[i].TrimEnd(',').Replace(',', '.');
            }
            else if (trimmed.Contains('.') && trimmed.Contains(','))
            {
                tokens = trimmed.Split(',', StringSplitOptions.RemoveEmptyEntries);
            }
            else if (trimmed.Count(c => c == ',') > 1)
            {
                tokens = trimmed.Split(',', StringSplitOptions.RemoveEmptyEntries);
            }
            else
            {
                tokens = new[] { trimmed.Replace(',', '.') };
            }

            foreach (string tok in tokens)
            {
                if (double.TryParse(tok.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v > 0)
                    result.Add(v);
            }
            return result;
        }

        private static (int k, double W) ComputeBaseTangent(double m, int z, double x)
        {
            int k;
            if (Math.Abs(x) < 1e-6)
            {
                k = (int)Math.Round(z / 9.0 + 0.5, MidpointRounding.AwayFromZero);
            }
            else
            {
                double cosArg = Math.Clamp((z * CosAlpha) / (z + 2.0 * x), -1.0, 1.0);
                double alphaYDeg = Math.Acos(cosArg) * 180.0 / Math.PI;
                k = (int)Math.Round(z * (alphaYDeg / 180.0) + 0.5, MidpointRounding.AwayFromZero);
            }
            k = Math.Clamp(k, 2, Math.Max(2, z / 2));
            double w = m * CosAlpha * (Math.PI * (k - 0.5) + z * InvAlpha + 2.0 * x * TanAlpha);
            return (k, w);
        }

        private static (int k, double x) ComputeShiftFromW(double m, int z, double wMeasured)
        {
            int kNom = Math.Max(2, (int)Math.Round(z / 9.0 + 0.5, MidpointRounding.AwayFromZero));
            int kMin = Math.Max(2, kNom - 2);
            int kMax = Math.Min(Math.Max(2, z - 1), kNom + 2);

            int bestK = kNom;
            double bestX = double.MaxValue;
            for (int k = kMin; k <= kMax; k++)
            {
                double x = (wMeasured / (m * CosAlpha) - Math.PI * (k - 0.5) - z * InvAlpha) / (2.0 * TanAlpha);
                if (Math.Abs(x) < Math.Abs(bestX))
                {
                    bestX = x;
                    bestK = k;
                }
            }
            return (bestK, bestX);
        }

        private static double SolveInvoluteAngle(double targetInv)
        {
            if (targetInv <= 1e-12) return 0.0;
            double a = Math.Pow(3.0 * targetInv, 1.0 / 3.0);
            for (int i = 0; i < 14; i++)
            {
                double t = Math.Tan(a);
                double f = t - a - targetInv;
                double df = Math.Max(1e-9, t * t);
                a -= f / df;
                if (Math.Abs(f) < 1e-12) break;
            }
            return a;
        }

        private static (double stdChamfer, double heavyChamfer) ComputeRecommendedChamfers(double m)
        {
            double targetStd = 0.4 * m;
            double targetHeavy = 0.6 * m;

            int idxStd = 0;
            double diffStd = double.MaxValue;
            for (int i = 0; i < PreferredChamfersMm.Length; i++)
            {
                double d = Math.Abs(PreferredChamfersMm[i] - targetStd);
                if (d < diffStd) { diffStd = d; idxStd = i; }
            }

            int idxHeavy = idxStd;
            double diffHeavy = double.MaxValue;
            for (int i = 0; i < PreferredChamfersMm.Length; i++)
            {
                double d = Math.Abs(PreferredChamfersMm[i] - targetHeavy);
                if (d < diffHeavy) { diffHeavy = d; idxHeavy = i; }
            }
            if (idxHeavy <= idxStd && idxStd + 1 < PreferredChamfersMm.Length)
                idxHeavy = idxStd + 1;

            return (PreferredChamfersMm[idxStd], PreferredChamfersMm[idxHeavy]);
        }

        private void DetectGearModule()
        {
            DetWarnText.Visibility = Visibility.Collapsed;
            DetWarnText.Text = "";

            if (!int.TryParse(DetZBox.Text?.Trim(), out int z) || z < 5)
            {
                DetResultText.Text = "—";
                return;
            }

            var daList = ParseMeasurements(DetDaBox.Text);
            var dfList = ParseMeasurements(DetDfBox.Text);
            var wList = ParseMeasurements(DetWBox.Text);

            if (daList.Count == 0 && dfList.Count == 0 && wList.Count == 0)
            {
                DetResultText.Text = "—";
                return;
            }

            double? daMax = daList.Count > 0 ? daList.Max() : null;
            double? dfMax = dfList.Count > 0 ? dfList.Max() : null;
            double? wVal = wList.Count > 0 ? wList.Max() : null;

            // Priority 1: df -> Priority 2: W -> Priority 3: da
            double bestM = _modules[0];
            double bestScore = double.MaxValue;
            string sourceTag;

            if (dfMax.HasValue)
            {
                sourceTag = "df";
                foreach (double m in _modules)
                {
                    double diff = Math.Abs(dfMax.Value - m * (z - 2.5));
                    if (diff < bestScore) { bestScore = diff; bestM = m; }
                }
            }
            else if (wVal.HasValue)
            {
                sourceTag = "W";
                foreach (double m in _modules)
                {
                    var (_, xTry) = ComputeShiftFromW(m, z, wVal.Value);
                    double score = Math.Abs(xTry);
                    if (score < bestScore) { bestScore = score; bestM = m; }
                }
            }
            else
            {
                sourceTag = "da";
                foreach (double m in _modules)
                {
                    double diff = Math.Abs(daMax.Value - m * (z + 2.0));
                    if (diff < bestScore) { bestScore = diff; bestM = m; }
                }
            }

            double? xDf = dfMax.HasValue ? (dfMax.Value / bestM - z + 2.5) / 2.0 : null;
            double? xDa = daMax.HasValue ? (daMax.Value / bestM - z - 2.0) / 2.0 : null;
            int? kW = null;
            double? xW = null;
            if (wVal.HasValue)
            {
                var (kMatch, xMatch) = ComputeShiftFromW(bestM, z, wVal.Value);
                kW = kMatch;
                xW = xMatch;
            }

            // Primary shift estimate: df first, then W, then da
            double xPrimary = xDf ?? xW ?? xDa ?? 0.0;
            _detectedModule = bestM;
            _detectedShift = Math.Round(xPrimary, 3);
            _detectedZ = z;

            var sb = new StringBuilder();
            sb.AppendLine(string.Format(
                Loc.T("gear.det.result_ext"),
                bestM.ToString("0.##", CultureInfo.InvariantCulture),
                sourceTag,
                _detectedShift.ToString("+0.###;-0.###;0", CultureInfo.InvariantCulture)));

            var detailParts = new List<string>();
            if (xDf.HasValue) detailParts.Add($"x(df)={xDf.Value:+0.###;-0.###;0}");
            if (xW.HasValue) detailParts.Add($"x(W, k={kW})={xW.Value:+0.###;-0.###;0}");
            if (xDa.HasValue) detailParts.Add($"x(da)={xDa.Value:+0.###;-0.###;0}");
            if (detailParts.Count > 0)
                sb.AppendLine(string.Join("  |  ", detailParts));

            if (daList.Count > 1)
                sb.AppendLine(string.Format(Loc.T("gear.det.wear_spread"), "da", daMax.Value, daMax.Value - daList.Min(), daList.Count));
            if (dfList.Count > 1)
                sb.AppendLine(string.Format(Loc.T("gear.det.wear_spread"), "df", dfMax.Value, dfMax.Value - dfList.Min(), dfList.Count));

            DetResultText.Text = sb.ToString().TrimEnd();

            // Cross-check for tip wear / addendum shortening
            if (xDa.HasValue && xDf.HasValue && xDa.Value < xDf.Value - 0.05)
            {
                double daExpected = bestM * (z + 2.0 + 2.0 * xDf.Value);
                double deficit = Math.Max(0, daExpected - daMax.Value);
                DetWarnText.Text = string.Format(Loc.T("gear.det.warn_tipwear"), xDa.Value, xDf.Value, deficit);
                DetWarnText.Visibility = Visibility.Visible;
            }
            else if (xDa.HasValue && xW.HasValue && !xDf.HasValue && xDa.Value < xW.Value - 0.05)
            {
                double daExpected = bestM * (z + 2.0 + 2.0 * xW.Value);
                double deficit = Math.Max(0, daExpected - daMax.Value);
                DetWarnText.Text = string.Format(Loc.T("gear.det.warn_tipwear_w"), xDa.Value, xW.Value, deficit);
                DetWarnText.Visibility = Visibility.Visible;
            }
        }

        private void ApplyDetectedGear_Click(object sender, RoutedEventArgs e)
        {
            int idx = Array.IndexOf(_modules, _detectedModule);
            if (idx >= 0) ModuleCombo.SelectedIndex = idx;
            GearZ1Box.Text = _detectedZ.ToString(CultureInfo.InvariantCulture);
            GearX1Box.Text = _detectedShift.ToString("0.###", CultureInfo.InvariantCulture);
            CalcGears();
        }

        private void ApplyAwShift_Click(object sender, RoutedEventArgs e)
        {
            if (!_suggestedAwX1.HasValue || !_suggestedAwX2.HasValue) return;
            GearX1Box.Text = _suggestedAwX1.Value.ToString("0.###", CultureInfo.InvariantCulture);
            GearX2Box.Text = _suggestedAwX2.Value.ToString("0.###", CultureInfo.InvariantCulture);
            CalcGears();
        }

        private void CalcGears()
        {
            bool single = SingleGearCheck.IsChecked == true;
            GearZ2Box.IsEnabled = !single;
            GearX2Box.IsEnabled = !single;
            GearAwRow.Visibility = single ? Visibility.Collapsed : Visibility.Visible;
            if (single) GearAwHintText.Text = "";

            if (ModuleCombo.SelectedItem == null) return;
            if (!double.TryParse(ModuleCombo.SelectedItem.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double m)) return;
            if (!int.TryParse(GearZ1Box.Text?.Trim(), out int z1) || z1 < 5) { GearResultBox.Text = ""; return; }
            if (!int.TryParse(GearZ2Box.Text?.Trim(), out int z2) || z2 < 5) z2 = z1;
            double.TryParse(GearX1Box.Text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double x1);
            double.TryParse(GearX2Box.Text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double x2);

            double d1 = m * z1;
            double da1 = m * (z1 + 2.0 + 2.0 * x1);
            double df1 = m * (z1 - 2.5 + 2.0 * x1);
            var (k1, w1) = ComputeBaseTangent(m, z1, x1);

            double d2 = m * z2;
            double da2 = m * (z2 + 2.0 + 2.0 * x2);
            double df2 = m * (z2 - 2.5 + 2.0 * x2);
            var (k2, w2) = ComputeBaseTangent(m, z2, x2);

            double pitch = Math.PI * m;
            double toothH = 2.25 * m;
            double aRef = m * (z1 + z2) / 2.0;

            // Exact involute operating center distance aw from current (x1 + x2)
            double xSumCur = x1 + x2;
            double targetInv = InvAlpha + (2.0 * xSumCur * TanAlpha) / (z1 + z2);
            double alphaWCur = targetInv > 1e-12 ? SolveInvoluteAngle(targetInv) : AlphaRad;
            double awCur = Math.Cos(alphaWCur) > 1e-6 ? aRef * CosAlpha / Math.Cos(alphaWCur) : aRef;
            double ratio = (double)z2 / z1;

            // Reverse aw -> required x_sum & balanced (x1, x2) suggestion
            _suggestedAwX1 = null;
            _suggestedAwX2 = null;
            ApplyAwShiftButton.IsEnabled = false;
            if (!single)
            {
                if (double.TryParse(GearAwBox.Text?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double awReq) && awReq > 0)
                {
                    double cosAwReq = (m * (z1 + z2) * CosAlpha) / (2.0 * awReq);
                    if (cosAwReq > 0.5 && cosAwReq < 0.999999)
                    {
                        double alphaWReq = Math.Acos(cosAwReq);
                        double invAwReq = Math.Tan(alphaWReq) - alphaWReq;
                        double xSumReq = (z1 + z2) * (invAwReq - InvAlpha) / (2.0 * TanAlpha);

                        double xMin1Req = Math.Max(0, (17.0 - z1) / 17.0);
                        double xMin2Req = Math.Max(0, (17.0 - z2) / 17.0);
                        double sx1 = xSumReq * 0.5;
                        double sx2 = xSumReq * 0.5;
                        if (sx1 < xMin1Req && xSumReq >= xMin1Req) { sx1 = xMin1Req; sx2 = xSumReq - sx1; }
                        else if (sx2 < xMin2Req && xSumReq >= xMin2Req) { sx2 = xMin2Req; sx1 = xSumReq - sx2; }

                        sx1 = Math.Round(sx1, 3);
                        sx2 = Math.Round(xSumReq - sx1, 3);
                        _suggestedAwX1 = sx1;
                        _suggestedAwX2 = sx2;
                        ApplyAwShiftButton.IsEnabled = true;

                        GearAwHintText.Text = string.Format(
                            Loc.T("gear.aw.result"),
                            alphaWReq * 180.0 / Math.PI,
                            xSumReq,
                            sx1,
                            sx2);
                    }
                    else
                    {
                        GearAwHintText.Text = string.Format(Loc.T("gear.aw.outofrange"), aRef);
                    }
                }
                else
                {
                    GearAwHintText.Text = "";
                }
            }

            // Undercut check
            double xMin1 = Math.Max(0, Math.Round((17.0 - z1) / 17.0, 3));
            if (z1 < 17 && x1 < xMin1)
                GearWarnText.Text = string.Format(Loc.T("gear.warn.undercut_x"), xMin1.ToString("0.###", CultureInfo.InvariantCulture));
            else
                GearWarnText.Text = "";

            var (cStd, cHeavy) = ComputeRecommendedChamfers(m);

            var sb = new StringBuilder();
            sb.AppendLine($"ГОСТ 13755 / ISO 53 (α=20°, ha*=1, c*=0.25, m={m:0.##} мм)");
            sb.AppendLine($"Крок p = {pitch:0.###} мм | h = {toothH:0.###} мм");
            sb.AppendLine($"Торцева фаска зубців: {cStd:0.##}×45° (станд., ~0.4m) або {cHeavy:0.##}×45° (термообр./монтаж, ~0.6m)");
            sb.AppendLine();
            sb.AppendLine($"[1] Колесо z₁={z1}, x₁={x1:+0.###;-0.###;0}:");
            sb.AppendLine($"  d₁={d1:0.###} | da₁={da1:0.###} | df₁={df1:0.###} мм");
            sb.AppendLine($"  Спільна нормаль: W₁ = {w1:0.###} мм (через k₁ = {k1} зуб.)");
            if (!single)
            {
                sb.AppendLine($"[2] Колесо z₂={z2}, x₂={x2:+0.###;-0.###;0}:");
                sb.AppendLine($"  d₂={d2:0.###} | da₂={da2:0.###} | df₂={df2:0.###} мм");
                sb.AppendLine($"  Спільна нормаль: W₂ = {w2:0.###} мм (через k₂ = {k2} зуб.)");
                sb.AppendLine();
                sb.AppendLine($"Міжосьова: a = {aRef:0.###} мм | aw = {awCur:0.###} мм (αw = {alphaWCur * 180.0 / Math.PI:0.##}°) | u = {ratio:0.###}");
            }
            sb.AppendLine();
            sb.AppendLine("── Таблиця ГОСТ 2.402 / ISO 2203 ──");
            sb.AppendLine($"m = {m:0.##} мм | z = {z1} | α = 20° | x = {x1:+0.###;-0.###;0}");
            sb.AppendLine($"d = {d1:0.###} | da = {da1:0.###} | df = {df1:0.###} мм");
            sb.AppendLine($"W (k={k1}) = {w1:0.###} мм | Фаска: {cStd:0.##}×45° (або {cHeavy:0.##}×45°) | ст. точн. 8-B");
            if (!single)
            {
                sb.AppendLine($"[Колесо 2] z₂={z2}; x₂={x2:+0.###;-0.###;0}; d₂={d2:0.###}; da₂={da2:0.###}; df₂={df2:0.###}; W₂(k={k2})={w2:0.###} мм");
            }

            GearResultBox.Text = sb.ToString();
            DrawGearDiagram(single, z1, z2, d1, da1, df1, d2, da2, df2, awCur);
        }

        private void DrawGearDiagram(bool single, int z1, int z2, double d1, double da1, double df1, double d2, double da2, double df2, double center)
        {
            GearCanvas.Children.Clear();
            double cw = GearCanvas.ActualWidth;
            double ch = GearCanvas.ActualHeight;
            if (cw < 100 || ch < 100) return;

            double pad = 55;
            double cy = ch / 2.0;

            if (single)
            {
                double scale = Math.Min((cw - 2 * pad) / da1, (ch - 2 * pad) / da1);
                if (scale <= 0) return;
                double cx = cw / 2.0;
                DrawGearWheel(GearCanvas, cx, cy, d1 * scale / 2.0, da1 * scale / 2.0, df1 * scale / 2.0, z1, "#EFF6FF", "#2563EB");
                AddCanvasText(GearCanvas, $"z={z1} | da={da1:0.#} | d={d1:0.#}", cx - 65, cy + da1 * scale / 2.0 + 10, "#1E40AF", true);
                return;
            }

            double totalW = da1 / 2.0 + center + da2 / 2.0;
            double totalH = Math.Max(da1, da2);
            double pairScale = Math.Min((cw - 2 * pad) / totalW, (ch - 2 * pad) / totalH);
            if (pairScale <= 0) return;

            double startX = (cw - totalW * pairScale) / 2.0;
            double cx1 = startX + (da1 / 2.0) * pairScale;
            double cx2 = cx1 + center * pairScale;

            DrawGearWheel(GearCanvas, cx1, cy, d1 * pairScale / 2.0, da1 * pairScale / 2.0, df1 * pairScale / 2.0, z1, "#EFF6FF", "#2563EB");
            DrawGearWheel(GearCanvas, cx2, cy, d2 * pairScale / 2.0, da2 * pairScale / 2.0, df2 * pairScale / 2.0, z2, "#FEF3C7", "#D97706");

            var cLine = new Line { X1 = cx1, Y1 = cy, X2 = cx2, Y2 = cy, Stroke = Brushes.DarkSlateGray, StrokeThickness = 1.5, StrokeDashArray = new DoubleCollection { 4, 3 } };
            GearCanvas.Children.Add(cLine);
            AddCanvasText(GearCanvas, $"a = {center:0.#} мм", (cx1 + cx2) / 2.0 - 32, cy - 22, "#0F172A", true);
            AddCanvasText(GearCanvas, $"z₁={z1}\nda₁={da1:0.#}", cx1 - 24, cy + da1 * pairScale / 2.0 + 8, "#1E40AF", true);
            AddCanvasText(GearCanvas, $"z₂={z2}\nda₂={da2:0.#}", cx2 - 24, cy + da2 * pairScale / 2.0 + 8, "#B45309", true);
        }

        private static void DrawGearWheel(Canvas canvas, double cx, double cy, double rPitch, double rOuter, double rRoot, int z, string fillHex, string strokeHex)
        {
            var fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(fillHex));
            var stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(strokeHex));

            // Approximate toothed silhouette
            var fig = new PathFigure { IsClosed = true };
            int steps = Math.Clamp(z, 8, 60) * 4;
            for (int i = 0; i < steps; i++)
            {
                double ang = (i * 2.0 * Math.PI) / steps;
                int phase = i % 4;
                double rad = (phase == 1 || phase == 2) ? rOuter : rRoot;
                var pt = new Point(cx + rad * Math.Cos(ang), cy + rad * Math.Sin(ang));
                if (i == 0) fig.StartPoint = pt;
                else fig.Segments.Add(new LineSegment(pt, true));
            }
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            canvas.Children.Add(new System.Windows.Shapes.Path { Data = geo, Fill = fill, Stroke = stroke, StrokeThickness = 1.4 });

            // Pitch circle dashed
            var pitchCircle = new Ellipse
            {
                Width = rPitch * 2,
                Height = rPitch * 2,
                Stroke = stroke,
                StrokeThickness = 1.1,
                StrokeDashArray = new DoubleCollection { 4, 3 },
                Fill = Brushes.Transparent
            };
            Canvas.SetLeft(pitchCircle, cx - rPitch);
            Canvas.SetTop(pitchCircle, cy - rPitch);
            canvas.Children.Add(pitchCircle);

            // Center bore
            double bore = Math.Max(4, rRoot * 0.25);
            var boreEl = new Ellipse { Width = bore * 2, Height = bore * 2, Fill = Brushes.White, Stroke = stroke, StrokeThickness = 1.2 };
            Canvas.SetLeft(boreEl, cx - bore);
            Canvas.SetTop(boreEl, cy - bore);
            canvas.Children.Add(boreEl);
        }

        private void CalcSprockets()
        {
            bool single = SingleSprocketCheck.IsChecked == true;
            SprZ2Box.IsEnabled = !single;
            SprCenterBox.IsEnabled = !single;

            int idx = ChainCombo.SelectedIndex;
            if (idx < 0 || idx >= _chains.Count) return;
            var ch = _chains[idx];

            if (!int.TryParse(SprZ1Box.Text?.Trim(), out int z1) || z1 < 6) { SprocketResultBox.Text = ""; return; }
            if (!int.TryParse(SprZ2Box.Text?.Trim(), out int z2) || z2 < 6) z2 = z1;
            if (!double.TryParse(SprCenterBox.Text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double cReq) || cReq <= 0)
                cReq = 300;

            double t = ch.PitchMm;
            double d1r = ch.RollerDiaMm;

            double d1 = t / Math.Sin(Math.PI / z1);
            double da1Min = d1 + t * (1.0 - 1.6 / z1) - d1r;
            double da1Max = d1 + 1.25 * t - d1r;
            double df1 = d1 - d1r;

            double d2 = t / Math.Sin(Math.PI / z2);
            double da2Min = d2 + t * (1.0 - 1.6 / z2) - d1r;
            double da2Max = d2 + 1.25 * t - d1r;
            double df2 = d2 - d1r;

            double toothWidth = 0.93 * ch.InnerWidthMm;

            double cPitches = cReq / t;
            double xRaw = 2.0 * cPitches + (z1 + z2) / 2.0 + Math.Pow((z2 - z1) / (2.0 * Math.PI), 2) / Math.Max(0.1, cPitches);
            int linksEven = (int)(Math.Ceiling(xRaw / 2.0) * 2.0);
            if (linksEven < z1 + z2) linksEven = ((z1 + z2 + 1) / 2) * 2;

            double bTerm = linksEven - (z1 + z2) / 2.0;
            double disc = bTerm * bTerm - 8.0 * Math.Pow((z2 - z1) / (2.0 * Math.PI), 2);
            double cExact = disc > 0 ? (t / 4.0) * (bTerm + Math.Sqrt(disc)) : cReq;

            var sb = new StringBuilder();
            sb.AppendLine($"ГОСТ 13568 / ISO 606: {ch.Label}");
            sb.AppendLine($"Крок t={t:0.###} мм | Ролик d₁={d1r:0.##} мм | B₁≈{toothWidth:0.##} мм");
            sb.AppendLine();
            sb.AppendLine($"[1] z₁={z1}: d={d1:0.##}, da={da1Min:0.#}..{da1Max:0.#}, df={df1:0.##} мм");
            if (!single)
            {
                sb.AppendLine($"[2] z₂={z2}: d={d2:0.##}, da={da2Min:0.#}..{da2Max:0.#}, df={df2:0.##} мм");
                sb.AppendLine();
                sb.AppendLine($"Ланцюг: {linksEven} ланок (≈ {linksEven * t / 1000.0:0.###} м)");
                sb.AppendLine($"Точна міжосьова C = {cExact:0.##} мм");
            }
            sb.AppendLine();
            sb.AppendLine("── На кресленні (ГОСТ 2.408 / ISO 606) ──");
            sb.AppendLine($"Зірочка z={z1}; ланцюг {ch.Label}; B₁={toothWidth:0.#}");
            sb.AppendLine($"d={d1:0.##}; da={da1Max:0.#}; df={df1:0.##}");

            SprocketResultBox.Text = sb.ToString();
            DrawSprocketDiagram(single, z1, z2, d1, da1Max, df1, d2, da2Max, df2, cExact);
        }

        private void DrawSprocketDiagram(bool single, int z1, int z2, double d1, double da1, double df1, double d2, double da2, double df2, double cExact)
        {
            SprocketCanvas.Children.Clear();
            double cw = SprocketCanvas.ActualWidth;
            double ch = SprocketCanvas.ActualHeight;
            if (cw < 100 || ch < 100) return;

            double pad = 55;
            double cy = ch / 2.0;

            if (single)
            {
                double scale = Math.Min((cw - 2 * pad) / da1, (ch - 2 * pad) / da1);
                if (scale <= 0) return;
                double cx = cw / 2.0;
                DrawGearWheel(SprocketCanvas, cx, cy, d1 * scale / 2.0, da1 * scale / 2.0, df1 * scale / 2.0, z1, "#ECFDF5", "#059669");
                AddCanvasText(SprocketCanvas, $"z={z1} | da={da1:0.#} | d={d1:0.#}", cx - 65, cy + da1 * scale / 2.0 + 10, "#059669", true);
                return;
            }

            double totalW = da1 / 2.0 + cExact + da2 / 2.0;
            double totalH = Math.Max(da1, da2);
            double pairScale = Math.Min((cw - 2 * pad) / totalW, (ch - 2 * pad) / totalH);
            if (pairScale <= 0) return;

            double startX = (cw - totalW * pairScale) / 2.0;
            double cx1 = startX + (da1 / 2.0) * pairScale;
            double cx2 = cx1 + cExact * pairScale;

            double r1 = d1 * pairScale / 2.0;
            double r2 = d2 * pairScale / 2.0;

            DrawGearWheel(SprocketCanvas, cx1, cy, r1, da1 * pairScale / 2.0, df1 * pairScale / 2.0, z1, "#ECFDF5", "#059669");
            DrawGearWheel(SprocketCanvas, cx2, cy, r2, da2 * pairScale / 2.0, df2 * pairScale / 2.0, z2, "#EFF6FF", "#2563EB");

            // Exact external tangent points for top & bottom chain spans
            double distPx = Math.Max(1.0, cx2 - cx1);
            double sinA = Math.Clamp((r2 - r1) / distPx, -0.95, 0.95);
            double cosA = Math.Sqrt(1.0 - sinA * sinA);

            var topChain = new Line
            {
                X1 = cx1 - r1 * sinA,
                Y1 = cy - r1 * cosA,
                X2 = cx2 - r2 * sinA,
                Y2 = cy - r2 * cosA,
                Stroke = Brushes.DarkOrange,
                StrokeThickness = 2.5
            };
            var botChain = new Line
            {
                X1 = cx1 - r1 * sinA,
                Y1 = cy + r1 * cosA,
                X2 = cx2 - r2 * sinA,
                Y2 = cy + r2 * cosA,
                Stroke = Brushes.DarkOrange,
                StrokeThickness = 2.5
            };
            var centerLine = new Line
            {
                X1 = cx1,
                Y1 = cy,
                X2 = cx2,
                Y2 = cy,
                Stroke = Brushes.DarkSlateGray,
                StrokeThickness = 1.2,
                StrokeDashArray = new DoubleCollection { 4, 3 }
            };
            SprocketCanvas.Children.Add(centerLine);
            SprocketCanvas.Children.Add(topChain);
            SprocketCanvas.Children.Add(botChain);

            AddCanvasText(SprocketCanvas, $"C = {cExact:0.#} мм", (cx1 + cx2) / 2.0 - 32, cy - 20, "#0F172A", true);
            AddCanvasText(SprocketCanvas, $"z₁={z1}\nda₁={da1:0.#}", cx1 - 24, cy + da1 * pairScale / 2.0 + 8, "#059669", true);
            AddCanvasText(SprocketCanvas, $"z₂={z2}\nda₂={da2:0.#}", cx2 - 24, cy + da2 * pairScale / 2.0 + 8, "#1E40AF", true);
        }

        private static void AddCanvasText(Canvas c, string text, double x, double y, string hex, bool bold)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 11.5,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex))
            };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            c.Children.Add(tb);
        }

        private void CopyGearResult_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(GearResultBox.Text))
                Clipboard.SetText(GearResultBox.Text);
        }

        private void CopySprocketResult_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(SprocketResultBox.Text))
                Clipboard.SetText(SprocketResultBox.Text);
        }
    }
}
