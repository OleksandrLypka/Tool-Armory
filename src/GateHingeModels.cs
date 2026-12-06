using System;

namespace ToolArmory
{
    public class GateHingeAssemblyConfig
    {
        // Yellow upper sleeve (welded to gate leaf)
        public double UpperHeightMm { get; set; } = 100.0;
        public double UpperDiaMm { get; set; } = 30.0;

        // Turquoise lower pin body (welded to post)
        public double LowerTotalHeightMm { get; set; } = 155.0;
        public double LowerPinHeightMm { get; set; } = 57.0;
        public double LowerBaseDiaMm { get; set; } = 30.0;
        public double PinDiaMm { get; set; } = 21.0;

        // Bearing ball & assembled gap
        public double BallDiaMm { get; set; } = 10.0;
        public double BallProtrusionMm { get; set; } = 4.5;
        public double AssemblyGapMm { get; set; } = 1.0;

        // Placement on leaf
        public int HingesPerLeaf { get; set; } = 2; // 2 or 3
        public double TopOffsetFromLeafTopMm { get; set; } = 150.0;
        public double BotOffsetFromLeafBotMm { get; set; } = 150.0;

        // Welding
        public double PostWallThicknessMm { get; set; } = 3.0;
    }

    public class GateHingePlacementResult
    {
        public double LowerBaseHeightMm { get; set; }
        public double TotalAssembledHeightMm { get; set; }
        public double BallPocketDepthMm { get; set; }
        public double UpperBoreDepthMm { get; set; }

        // Top hinge (relative to leaf & post)
        public double TopYellowFromLeafTopMm { get; set; }
        public double TopTurqShoulderFromLeafTopMm { get; set; }
        public double TopTurqBottomFromLeafTopMm { get; set; }
        public double TopTurqBottomFromPostTopMm { get; set; }
        public double TopTurqBottomFromGroundMm { get; set; }

        // Bottom hinge (relative to leaf & post)
        public double BotYellowFromLeafBotMm { get; set; }
        public double BotTurqShoulderFromLeafBotMm { get; set; }
        public double BotTurqBottomFromLeafBotMm { get; set; }
        public double BotTurqBottomFromGroundMm { get; set; }
        public bool BottomHitsGround => BotTurqBottomFromGroundMm < 5.0;

        // Middle hinge (when 3 hinges)
        public double MidYellowFromLeafTopMm { get; set; }
        public double MidTurqBottomFromGroundMm { get; set; }

        // Span between hinges
        public double CenterToCenterSpanMm { get; set; }

        // Weld fillet leg (катет)
        public double LeafWeldLegMm { get; set; }
        public double LeafWeldMaxMm { get; set; }
        public double PostWeldLegMm { get; set; }
        public double WeldStressMpa { get; set; }
        public double SafetyFactor { get; set; }
        public string WeldWarning { get; set; } = "";
        public string AlignmentText { get; set; } = "";
    }

    public static class GateHingeCalculator
    {
        public static GateHingePlacementResult Calculate(GateConfig gate, GateCalcResult gateRes, GateHingeAssemblyConfig h)
        {
            double lowerBase = Math.Max(10.0, h.LowerTotalHeightMm - h.LowerPinHeightMm);
            double totalH = lowerBase + h.AssemblyGapMm + h.UpperHeightMm;
            double pocketDepth = Math.Max(1.0, h.BallDiaMm - h.BallProtrusionMm);
            double upperBore = Math.Max(5.0, (h.LowerPinHeightMm - h.AssemblyGapMm) + h.BallProtrusionMm);

            double leafH = Math.Max(200.0, gateRes.LeafH);
            double leafW = Math.Max(200.0, gateRes.LeafW);
            double botOff = gate.BottomOffsetMm;
            double topOff = gate.TopOffsetMm;

            // Top hinge
            double topYFromLeafTop = Math.Max(0.0, h.TopOffsetFromLeafTopMm);
            double topTurqShoulderFromLeafTop = topYFromLeafTop + h.UpperHeightMm + h.AssemblyGapMm;
            double topTurqBotFromLeafTop = topTurqShoulderFromLeafTop + lowerBase;
            double topTurqBotFromPostTop = topOff + topTurqBotFromLeafTop;
            double topTurqBotFromGround = (botOff + leafH) - topTurqBotFromLeafTop;

            // Bottom hinge
            double botYFromLeafBot = Math.Max(0.0, h.BotOffsetFromLeafBotMm);
            double botTurqShoulderFromLeafBot = botYFromLeafBot - h.AssemblyGapMm;
            double botTurqBotFromLeafBot = botTurqShoulderFromLeafBot - lowerBase;
            double botTurqBotFromGround = botOff + botTurqBotFromLeafBot;

            // Span between yellow centers
            double topCenterFromLeafTop = topYFromLeafTop + h.UpperHeightMm * 0.5;
            double botCenterFromLeafTop = leafH - (botYFromLeafBot + h.UpperHeightMm * 0.5);
            double span = Math.Max(100.0, botCenterFromLeafTop - topCenterFromLeafTop);

            // Middle hinge
            double midYFromLeafTop = (topYFromLeafTop + (leafH - botYFromLeafBot - h.UpperHeightMm)) * 0.5;
            double midTurqBotFromLeafTop = midYFromLeafTop + h.UpperHeightMm + h.AssemblyGapMm + lowerBase;
            double midTurqBotFromGround = (botOff + leafH) - midTurqBotFromLeafTop;

            // Weld fillet leg (катет) — reuses shared WeldFilletCalculator
            double frameT = Math.Max(1.0, gate.FrameProfile.T);
            double wicketT = Math.Max(1.0, (gate.WicketFrameProfile ?? gate.FrameProfile).T);
            double postT = Math.Max(1.0, h.PostWallThicknessMm);

            var (leafLeg, _, leafMax) = WeldFilletCalculator.RecommendLeg(frameT);
            var (wicketLeg, _, wicketMax) = WeldFilletCalculator.RecommendLeg(wicketT);
            var (postLeg, _, _) = WeldFilletCalculator.RecommendLeg(postT);

            // Shear stress check on top hinge (2 vertical seams along UpperHeightMm)
            double leafWeightN = Math.Max(10.0, gateRes.SingleLeafWeightKg) * 9.81 * 2.0; // dynamic factor 2.0
            double horizontalForceN = leafWeightN * (leafW * 0.5) / span;
            double verticalPerHingeN = leafWeightN / Math.Max(2, h.HingesPerLeaf);
            double resultantN = Math.Sqrt(horizontalForceN * horizontalForceN + verticalPerHingeN * verticalPerHingeN);

            double seamLen = 2.0 * h.UpperHeightMm; // two vertical welds on each side of Ø30 cylinder
            double stressMpa = WeldFilletCalculator.CalcShearStressMpa(resultantN, leafLeg, seamLen);
            double safety = WeldFilletCalculator.CalcSafetyFactor(stressMpa, 180.0);

            string warn = "";
            if (botTurqBotFromGround < 5.0)
            {
                double minBotOff = Math.Ceiling(lowerBase + h.AssemblyGapMm - botOff + 20.0);
                warn = $"⚠ УВАГА: Нижня бірюзова частина виходить за межі землі ({botTurqBotFromGround:0.#} мм)! " +
                       $"Збільшіть відступ знизу до ≥ {minBotOff:0} мм.";
            }
            else if (gate.HingeGapMm < h.UpperDiaMm)
            {
                warn = $"ℹ Зазор на завіси ({gate.HingeGapMm:0.#} мм) менший за Ø{h.UpperDiaMm:0.#} мм — завіси варяться накладним способом (по грані профілю, як із монтажною планкою).";
            }

            string text =
                $"═══ ВУЗОЛ ЗАВІСИ (1 шт) ═══\n" +
                $"• Жовта (ворота):    H = {h.UpperHeightMm:0.#} мм, Ø{h.UpperDiaMm:0.#} мм\n" +
                $"• Бірюзова (стовп):  H = {h.LowerTotalHeightMm:0.#} мм (база {lowerBase:0.#} + палець {h.LowerPinHeightMm:0.#}), Ø{h.LowerBaseDiaMm:0.#}/Ø{h.PinDiaMm:0.#} мм\n" +
                $"• Кулька підшипника: Ø{h.BallDiaMm:0.#} мм (виступ {h.BallProtrusionMm:0.#} мм, лунка {pocketDepth:0.#} мм)\n" +
                $"• Глухий отвір у жовтій: {upperBore:0.#} мм → дає зазор {h.AssemblyGapMm:0.#} мм\n" +
                $"• Повна висота в зборі:  {totalH:0.#} мм\n\n" +
                $"═══ РОЗМІТКА НА ВОРОТАХ (СТУЛКА H={leafH:0.#} мм) ═══\n" +
                $"• Верхня жовта: верх на {topYFromLeafTop:0.#} мм від верху стулки (низ на {topYFromLeafTop + h.UpperHeightMm:0.#} мм)\n" +
                (h.HingesPerLeaf >= 3 ? $"• Середня жовта: верх на {midYFromLeafTop:0.#} мм від верху стулки\n" : "") +
                $"• Нижня жовта:  низ на {botYFromLeafBot:0.#} мм від низу стулки (верх на {botYFromLeafBot + h.UpperHeightMm:0.#} мм)\n" +
                $"• Міжцентрова відстань між навісами: {span:0.#} мм\n\n" +
                $"═══ РОЗМІТКА НА СТОВПЧИКУ (ЗАЗОР {h.AssemblyGapMm:0.#} мм) ═══\n" +
                $"• Верхня бірюзова: уступ на {topTurqShoulderFromLeafTop + topOff:0.#} мм від верху стовпа, низ на {topTurqBotFromPostTop:0.#} мм від верху (або {topTurqBotFromGround:0.#} мм від землі)\n" +
                (h.HingesPerLeaf >= 3 ? $"• Середня бірюзова: низ на {midTurqBotFromGround:0.#} мм від землі\n" : "") +
                $"• Нижня бірюзова:  низ на {botTurqBotFromGround:0.#} мм від землі (уступ на {botTurqBotFromGround + lowerBase:0.#} мм від землі)\n\n" +
                $"═══ ЗВАРНИЙ КАТЕТ ═══\n" +
                $"• До стулки воріт ({gate.FrameProfile.Name}, стінка {frameT:0.#} мм):  катет K = {leafLeg:0.#} мм (макс. {leafMax:0.#} мм, 2 шви по {h.UpperHeightMm:0.#} мм)\n" +
                (gate.HasWicket ? $"• До хвіртки ({(gate.WicketFrameProfile ?? gate.FrameProfile).Name}, стінка {wicketT:0.#} мм):  катет K = {wicketLeg:0.#} мм (макс. {wicketMax:0.#} мм)\n" : "") +
                $"• До стовпа ({gate.PostProfile?.Name ?? "Стовп"}, стінка {postT:0.#} мм):  катет K = {postLeg:0.#} мм (2 шви по {lowerBase:0.#} мм)\n" +
                $"• Навантаження на верхній шов: {stressMpa:0.#} МПа | Запас міцності: {safety:0.#}× ✔";

            return new GateHingePlacementResult
            {
                LowerBaseHeightMm = lowerBase,
                TotalAssembledHeightMm = totalH,
                BallPocketDepthMm = pocketDepth,
                UpperBoreDepthMm = upperBore,
                TopYellowFromLeafTopMm = topYFromLeafTop,
                TopTurqShoulderFromLeafTopMm = topTurqShoulderFromLeafTop,
                TopTurqBottomFromLeafTopMm = topTurqBotFromLeafTop,
                TopTurqBottomFromPostTopMm = topTurqBotFromPostTop,
                TopTurqBottomFromGroundMm = topTurqBotFromGround,
                BotYellowFromLeafBotMm = botYFromLeafBot,
                BotTurqShoulderFromLeafBotMm = botTurqShoulderFromLeafBot,
                BotTurqBottomFromLeafBotMm = botTurqBotFromLeafBot,
                BotTurqBottomFromGroundMm = botTurqBotFromGround,
                MidYellowFromLeafTopMm = midYFromLeafTop,
                MidTurqBottomFromGroundMm = midTurqBotFromGround,
                CenterToCenterSpanMm = span,
                LeafWeldLegMm = leafLeg,
                LeafWeldMaxMm = leafMax,
                PostWeldLegMm = postLeg,
                WeldStressMpa = Math.Round(stressMpa, 1),
                SafetyFactor = Math.Round(safety, 1),
                WeldWarning = warn,
                AlignmentText = text
            };
        }
    }
}
