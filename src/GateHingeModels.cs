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

        // Weld fillet leg size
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

            // Weld fillet leg size - reuses shared WeldFilletCalculator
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
                warn = Loc.T("cs.x1428", $"{botTurqBotFromGround:0.#}") +
                       Loc.T("cs.x0536", $"{minBotOff:0}");
            }
            else if (gate.HingeGapMm < h.UpperDiaMm)
            {
                warn = Loc.T("cs.x1388", $"{gate.HingeGapMm:0.#}", $"{h.UpperDiaMm:0.#}");
            }

            string text =
                Loc.T("cs.x1410") +
                Loc.T("cs.x1233", $"{h.UpperHeightMm:0.#}", $"{h.UpperDiaMm:0.#}") +
                Loc.T("cs.x1183", $"{h.LowerTotalHeightMm:0.#}", $"{lowerBase:0.#}", $"{h.LowerPinHeightMm:0.#}", $"{h.LowerBaseDiaMm:0.#}", $"{h.PinDiaMm:0.#}") +
                Loc.T("cs.x1262", $"{h.BallDiaMm:0.#}", $"{h.BallProtrusionMm:0.#}", $"{pocketDepth:0.#}") +
                Loc.T("cs.x1219", $"{upperBore:0.#}", $"{h.AssemblyGapMm:0.#}") +
                Loc.T("cs.x1314", $"{totalH:0.#}") +
                Loc.T("cs.x1413", $"{leafH:0.#}") +
                Loc.T("cs.x1190", $"{topYFromLeafTop:0.#}", $"{topYFromLeafTop + h.UpperHeightMm:0.#}") +
                (h.HingesPerLeaf >= 3 ? Loc.T("cs.x1353", $"{midYFromLeafTop:0.#}") : "") +
                Loc.T("cs.x1288", $"{botYFromLeafBot:0.#}", $"{botYFromLeafBot + h.UpperHeightMm:0.#}") +
                Loc.T("cs.x1278", $"{span:0.#}") +
                Loc.T("cs.x1414", $"{h.AssemblyGapMm:0.#}") +
                Loc.T("cs.x1189", $"{topTurqShoulderFromLeafTop + topOff:0.#}", $"{topTurqBotFromPostTop:0.#}", $"{topTurqBotFromGround:0.#}") +
                (h.HingesPerLeaf >= 3 ? Loc.T("cs.x1352", $"{midTurqBotFromGround:0.#}") : "") +
                Loc.T("cs.x1287", $"{botTurqBotFromGround:0.#}", $"{botTurqBotFromGround + lowerBase:0.#}") +
                Loc.T("cs.x1411") +
                Loc.T("cs.x1225", gate.FrameProfile.Name, $"{frameT:0.#}", $"{leafLeg:0.#}", $"{leafMax:0.#}", $"{h.UpperHeightMm:0.#}") +
                (gate.HasWicket ? Loc.T("cs.x1226", (gate.WicketFrameProfile ?? gate.FrameProfile).Name, $"{wicketT:0.#}", $"{wicketLeg:0.#}", $"{wicketMax:0.#}") : "") +
                Loc.T("cs.n.gate_post_weld", gate.PostProfile?.Name ?? Loc.T("cs.n.post"), $"{postT:0.#}", $"{postLeg:0.#}", $"{lowerBase:0.#}") +
                Loc.T("cs.x1284", $"{stressMpa:0.#}", $"{safety:0.#}");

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
