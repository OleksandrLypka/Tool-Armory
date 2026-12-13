using System;
using System.Collections.Generic;

namespace ToolArmory
{
    public sealed class StairsCalcInput
    {
        public double TotalHeightMm { get; set; } = 2800;
        public double TotalRunMm { get; set; } = 3600;
        public double WidthMm { get; set; } = 1000;
        public int StepCount { get; set; } = 16;
        public bool TopStepFlushWithLanding { get; set; } = true;
        public double OverhangMm { get; set; } = 30;
        public double TreadThicknessMm { get; set; } = 4;
        public int StringerCount { get; set; } = 2;
        public string StringerProfileName { get; set; } = Loc.T("cs.x1032");
        public double StringerKgPerM { get; set; } = 10.6;
        public double StringerHeightMm { get; set; } = 120;
        public string TreadMaterialName { get; set; } = Loc.T("cs.x0633");
        public double TreadKgPerM2 { get; set; } = 33.0;
    }

    public sealed class StairsCalcResult
    {
        public int Risers { get; set; }
        public int Treads { get; set; }
        public double RiseMm { get; set; }
        public double RunMm { get; set; }
        public double FullTreadDepthMm { get; set; }
        public double AngleDeg { get; set; }
        public double BlondelMm { get; set; }
        public double SafetySumMm { get; set; }
        public double ComfortDiffMm { get; set; }
        public double StringerLengthMm { get; set; }
        public double TotalStringerMeters { get; set; }
        public double TotalTreadAreaM2 { get; set; }
        public double StringersWeightKg { get; set; }
        public double TreadsWeightKg { get; set; }
        public double TotalWeightKg => StringersWeightKg + TreadsWeightKg;
        public int ComfortLevel { get; set; } // 0 = optimal, 1 = acceptable, 2 = warning
        public string ComfortVerdict { get; set; } = "";
    }

    public enum RailingInfillKind
    {
        VerticalBalusters = 0,
        HorizontalBars = 1,
        GlassPanels = 2
    }

    public sealed class RailingCalcInput
    {
        public bool IsSloped { get; set; } = false;
        public double HorizontalLengthMm { get; set; } = 3600;
        public double AngleDeg { get; set; } = 0;
        public double HeightMm { get; set; } = 1000;
        public double MaxPostSpacingMm { get; set; } = 1100;
        public RailingInfillKind InfillKind { get; set; } = RailingInfillKind.VerticalBalusters;

        // Vertical balusters
        public double MaxBalusterGapMm { get; set; } = 110;
        public double BalusterWidthMm { get; set; } = 16;

        // Horizontal bars
        public int HorizontalBarCount { get; set; } = 3;

        // Glass/sheet panel clearances
        public double PanelSideGapMm { get; set; } = 25;
        public double PanelBottomGapMm { get; set; } = 80;
        public double PanelTopGapMm { get; set; } = 60;

        // Profiles
        public string HandrailName { get; set; } = Loc.T("cs.x1044");
        public double HandrailKgPerM { get; set; } = 1.99;
        public string PostName { get; set; } = Loc.T("cs.x1037");
        public double PostWidthMm { get; set; } = 40;
        public double PostKgPerM { get; set; } = 2.38;
        public string InfillName { get; set; } = Loc.T("cs.x1041");
        public double InfillKgPerM { get; set; } = 0.54;
    }

    public sealed class RailingCalcResult
    {
        public double SlopeLengthMm { get; set; }
        public double RiseMm { get; set; }
        public int SpanCount { get; set; }
        public int PostCount { get; set; }
        public double PostSpacingHorizMm { get; set; }
        public double PostSpacingSlopeMm { get; set; }
        public double CutAngleDeg { get; set; }
        public double ComplementaryAngleDeg => 90.0 - CutAngleDeg;

        // Infill results
        public int BalustersPerSpan { get; set; }
        public int TotalBalusters { get; set; }
        public double ActualBalusterGapMm { get; set; }
        public double BalusterLengthMm { get; set; }

        public int HorizontalBarsTotal { get; set; }
        public double HorizontalBarLengthMm { get; set; }
        public double HorizontalBarStepMm { get; set; }

        public double PanelWidthMm { get; set; }
        public double PanelHeightMm { get; set; }
        public double TotalPanelAreaM2 { get; set; }

        // Totals
        public double HandrailMeters { get; set; }
        public double PostsMeters { get; set; }
        public double InfillMeters { get; set; }
        public double EstimatedWeightKg { get; set; }
        public List<double> PostPositionsHorizMm { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    public static class StairsRailingCalculator
    {
        public static int RecommendStepCount(double heightMm, double runMm, bool topFlush)
        {
            int bestN = Math.Clamp((int)Math.Round(heightMm / 172.0), 2, 60);
            double bestScore = double.MaxValue;
            for (int n = 2; n <= 60; n++)
            {
                double h = heightMm / n;
                int treads = topFlush ? Math.Max(1, n - 1) : n;
                double b = runMm / treads;
                double blondel = 2 * h + b;
                double penalty = Math.Abs(blondel - 620.0);
                if (h < 145 || h > 205) penalty += 200;
                if (b < 240 || b > 340) penalty += 150;
                if (penalty < bestScore)
                {
                    bestScore = penalty;
                    bestN = n;
                }
            }
            return bestN;
        }

        public static StairsCalcResult CalculateStairs(StairsCalcInput inp)
        {
            double H = Math.Max(200, inp.TotalHeightMm);
            double L = Math.Max(300, inp.TotalRunMm);
            double W = Math.Max(300, inp.WidthMm);
            int risers = Math.Clamp(inp.StepCount, 2, 80);
            int treads = inp.TopStepFlushWithLanding ? Math.Max(1, risers - 1) : risers;

            double h = H / risers;
            double b = L / treads;
            double fullDepth = b + Math.Max(0, inp.OverhangMm);
            double angle = Math.Atan2(h, b) * 180.0 / Math.PI;
            double blondel = 2.0 * h + b;
            double safety = h + b;
            double comfort = b - h;

            // Stringer length along pitch + small end-cut margin (150 mm)
            double pitchLen = double.Hypot(H, L);
            double stringerLen = pitchLen + 120.0;
            int stringerCnt = Math.Clamp(inp.StringerCount, 1, 5);
            double totalStringerM = (stringerLen / 1000.0) * stringerCnt;

            double treadAreaM2 = treads * (W / 1000.0) * (fullDepth / 1000.0);
            double stringerKg = totalStringerM * Math.Max(0, inp.StringerKgPerM);
            double treadsKg = treadAreaM2 * Math.Max(0, inp.TreadKgPerM2);

            int level;
            string verdict;
            if (blondel >= 600 && blondel <= 640 && angle >= 25 && angle <= 40 && h >= 145 && h <= 195)
            {
                level = 0;
                verdict = Loc.T("stairs.verdict.optimal");
            }
            else if (blondel >= 570 && blondel <= 670 && angle >= 20 && angle <= 45)
            {
                level = 1;
                verdict = Loc.T("stairs.verdict.ok");
            }
            else
            {
                level = 2;
                verdict = angle > 45 ? Loc.T("stairs.verdict.steep") : Loc.T("stairs.verdict.check");
            }

            return new StairsCalcResult
            {
                Risers = risers,
                Treads = treads,
                RiseMm = h,
                RunMm = b,
                FullTreadDepthMm = fullDepth,
                AngleDeg = angle,
                BlondelMm = blondel,
                SafetySumMm = safety,
                ComfortDiffMm = comfort,
                StringerLengthMm = stringerLen,
                TotalStringerMeters = totalStringerM,
                TotalTreadAreaM2 = treadAreaM2,
                StringersWeightKg = stringerKg,
                TreadsWeightKg = treadsKg,
                ComfortLevel = level,
                ComfortVerdict = verdict
            };
        }

        public static RailingCalcResult CalculateRailing(RailingCalcInput inp)
        {
            double Lh = Math.Max(300, inp.HorizontalLengthMm);
            double ang = inp.IsSloped ? Math.Clamp(inp.AngleDeg, 0, 55) : 0.0;
            double rad = ang * Math.PI / 180.0;
            double cosA = Math.Max(0.2, Math.Cos(rad));
            double tanA = Math.Tan(rad);

            double slopeLen = Lh / cosA;
            double rise = Lh * tanA;
            double H = Math.Clamp(inp.HeightMm, 500, 1800);
            double maxStep = Math.Clamp(inp.MaxPostSpacingMm, 300, 3000);

            int spans = Math.Max(1, (int)Math.Ceiling(slopeLen / maxStep));
            int posts = spans + 1;
            double stepH = Lh / spans;
            double stepS = slopeLen / spans;

            var postPositions = new List<double>(posts);
            for (int i = 0; i < posts; i++)
                postPositions.Add(Math.Round(i * stepH, 1));

            var res = new RailingCalcResult
            {
                SlopeLengthMm = slopeLen,
                RiseMm = rise,
                SpanCount = spans,
                PostCount = posts,
                PostSpacingHorizMm = stepH,
                PostSpacingSlopeMm = stepS,
                CutAngleDeg = ang,
                PostPositionsHorizMm = postPositions,
                HandrailMeters = (slopeLen + 100.0) / 1000.0,
                PostsMeters = (posts * H) / 1000.0
            };

            double clearSpanHoriz = Math.Max(50, stepH - inp.PostWidthMm);
            double clearSpanSlope = Math.Max(50, stepS - inp.PostWidthMm / cosA);

            if (inp.InfillKind == RailingInfillKind.VerticalBalusters)
            {
                double maxGap = Math.Max(30, inp.MaxBalusterGapMm);
                double bw = Math.Max(4, inp.BalusterWidthMm);
                // Clear space = (k + 1) * gap + k * bw  =>  gap = (clear - k*bw)/(k+1) <= maxGap
                int k = Math.Max(1, (int)Math.Ceiling((clearSpanHoriz - maxGap) / (maxGap + bw)));
                double actualGap = (clearSpanHoriz - k * bw) / (k + 1);
                double balLen = Math.Max(200, H - 140.0); // minus handrail + bottom rail/clearance

                res.BalustersPerSpan = k;
                res.TotalBalusters = k * spans;
                res.ActualBalusterGapMm = actualGap;
                res.BalusterLengthMm = balLen;
                // Bottom rail + vertical balusters
                res.InfillMeters = (res.TotalBalusters * balLen + slopeLen) / 1000.0;

                if (actualGap > 120.0)
                    res.Warnings.Add(Loc.T("rail.warn.gap", $"{actualGap:0.#}"));
            }
            else if (inp.InfillKind == RailingInfillKind.HorizontalBars)
            {
                int rows = Math.Clamp(inp.HorizontalBarCount, 1, 12);
                double usableH = Math.Max(200, H - 160.0);
                res.HorizontalBarsTotal = rows;
                res.HorizontalBarLengthMm = slopeLen;
                res.HorizontalBarStepMm = usableH / (rows + 1);
                res.InfillMeters = (rows * slopeLen) / 1000.0;
            }
            else // Glass / Sheet panels
            {
                double pw = Math.Max(50, clearSpanSlope - 2.0 * inp.PanelSideGapMm);
                double ph = Math.Max(150, H - inp.PanelBottomGapMm - inp.PanelTopGapMm);
                res.PanelWidthMm = pw;
                res.PanelHeightMm = ph;
                res.TotalPanelAreaM2 = spans * (pw / 1000.0) * (ph / 1000.0);
                res.InfillMeters = 0;
            }

            double infillKg = inp.InfillKind == RailingInfillKind.GlassPanels
                ? res.TotalPanelAreaM2 * 20.0 // ~8mm glass ≈ 20 kg/m²
                : res.InfillMeters * Math.Max(0, inp.InfillKgPerM);

            res.EstimatedWeightKg =
                res.HandrailMeters * Math.Max(0, inp.HandrailKgPerM) +
                res.PostsMeters * Math.Max(0, inp.PostKgPerM) +
                infillKg;

            if (H < 900)
                res.Warnings.Add(Loc.T("rail.warn.height", $"{H:0}"));

            return res;
        }
    }
}
