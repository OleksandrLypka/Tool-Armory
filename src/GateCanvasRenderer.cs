using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ToolArmory
{
    /// <summary>
    /// Renders the 2D Front Elevation, Top Plan (with opening animation/collision detection),
    /// and Hinge Assembly + Alignment diagrams for GateCalculatorWindow.
    /// </summary>
    internal static class GateCanvasRenderer
    {
        public static void RenderFront(Canvas frontCanvas, GateConfig cfg, GateCalcResult res, double zoomFactor, double panX, double panY)
        {
            frontCanvas.Children.Clear();
            double cw = frontCanvas.ActualWidth;
            double ch = frontCanvas.ActualHeight;
            if (cw < 100 || ch < 100) return;

            double pillarW = cfg.MidWallWMm;
            double totalSceneW = pillarW + cfg.GateOpeningWMm + pillarW + (cfg.HasWicket ? (cfg.WicketOpeningWMm + pillarW) : 0);
            double scale = Math.Min((cw - 60) / totalSceneW, (ch - 60) / cfg.WallHeightMm) * zoomFactor;
            if (scale <= 0) return;

            double ox = (cw - totalSceneW * scale) / 2.0 + panX;
            double oy = (ch - cfg.WallHeightMm * scale) / 2.0 + 10 + panY;

            double wallH = cfg.WallHeightMm * scale;
            double pW = pillarW * scale;
            double gateOpenW = cfg.GateOpeningWMm * scale;

            DrawBrickWall(frontCanvas, ox, oy, pW, wallH);

            double gateX = ox + pW;
            double leafY = oy + cfg.TopOffsetMm * scale;
            double leafH = res.LeafH * scale;
            double leafW = res.LeafW * scale;

            if (cfg.StructureType == GateStructureType.DoubleSwing)
            {
                double hGap = cfg.HingeGapMm * scale;
                double cGap = cfg.CenterGapMm * scale;
                DrawSwingLeaf(frontCanvas, cfg, res, gateX + hGap, leafY, leafW, leafH, isLeftHinged: true, isWicket: false);
                DrawSwingLeaf(frontCanvas, cfg, res, gateX + hGap + leafW + cGap, leafY, leafW, leafH, isLeftHinged: false, isWicket: false);
            }
            else if (cfg.StructureType == GateStructureType.SingleSwing)
            {
                double hGap = cfg.HingeGapMm * scale;
                DrawSwingLeaf(frontCanvas, cfg, res, gateX + hGap, leafY, leafW, leafH, isLeftHinged: true, isWicket: false);
            }
            else
            {
                double totalSlideW = res.SlidingTotalW * scale;
                double leafOnlyW = res.LeafW * scale;
                double tailW = totalSlideW - leafOnlyW;
                double sx = cfg.SlidingLeft
                    ? gateX - (cfg.SlidingOverlapMm * 0.5) * scale - tailW
                    : gateX - (cfg.SlidingOverlapMm * 0.5) * scale;

                double mainX = cfg.SlidingLeft ? sx + tailW : sx;
                double tailX = cfg.SlidingLeft ? sx : sx + leafOnlyW;
                DrawSwingLeaf(frontCanvas, cfg, res, mainX, leafY, leafOnlyW, leafH, isLeftHinged: cfg.SlidingLeft, isWicket: false);
                if (tailW > 5)
                    DrawSwingLeaf(frontCanvas, cfg, res, tailX, leafY, tailW, leafH, isLeftHinged: !cfg.SlidingLeft, isWicket: false);
            }

            double midWallX = gateX + gateOpenW;
            DrawBrickWall(frontCanvas, midWallX, oy, pW, wallH);

            if (cfg.HasWicket)
            {
                double wOpenW = cfg.WicketOpeningWMm * scale;
                double wX = midWallX + pW;
                double wLeafW = res.WicketW * scale;
                double wLeafY = oy + cfg.WicketTopOffsetMm * scale;
                double wLeafH = res.WicketH * scale;
                DrawSwingLeaf(frontCanvas, cfg, res, wX + cfg.WicketHingeGapMm * scale, wLeafY, wLeafW, wLeafH, isLeftHinged: !cfg.WicketHingeOnRight, isWicket: true);
                DrawBrickWall(frontCanvas, wX + wOpenW, oy, pW, wallH);
            }

            var dimBrush = new SolidColorBrush(Color.FromRgb(15, 23, 42));
            var leafDimBrush = new SolidColorBrush(Color.FromRgb(2, 132, 199));
            DrawHorizDim(frontCanvas, gateX, gateX + gateOpenW, oy - 22, Loc.T("cs.x0866", $"{cfg.GateOpeningWMm:0}"), dimBrush);

            if (cfg.StructureType == GateStructureType.DoubleSwing)
            {
                double hGap = cfg.HingeGapMm * scale;
                double cGap = cfg.CenterGapMm * scale;
                DrawLeafSizeTag(frontCanvas, gateX + hGap, leafY, leafW, $"{res.LeafW:0.#} × {res.LeafH:0.#}", leafDimBrush);
                DrawLeafSizeTag(frontCanvas, gateX + hGap + leafW + cGap, leafY, leafW, $"{res.LeafW:0.#} × {res.LeafH:0.#}", leafDimBrush);
            }
            else if (cfg.StructureType == GateStructureType.SingleSwing)
            {
                DrawLeafSizeTag(frontCanvas, gateX + cfg.HingeGapMm * scale, leafY, leafW, $"{res.LeafW:0.#} × {res.LeafH:0.#}", leafDimBrush);
            }
            else
            {
                DrawLeafSizeTag(frontCanvas, gateX, leafY, leafW, Loc.T("cs.x0231", $"{res.LeafW:0.#}", $"{res.SlidingTotalW:0.#}", $"{res.LeafH:0.#}"), leafDimBrush);
            }

            var wallLbl = new TextBlock { Text = Loc.T("cs.x0135", $"{cfg.WallHeightMm:0}"), FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = dimBrush, Background = Brushes.White, Padding = new Thickness(2, 0, 2, 0) };
            Canvas.SetLeft(wallLbl, ox + 4);
            Canvas.SetTop(wallLbl, oy + wallH + 4);
            frontCanvas.Children.Add(wallLbl);

            var offLbl = new TextBlock { Text = Loc.T("cs.x0376", $"{cfg.TopOffsetMm:0}", $"{cfg.BottomOffsetMm:0}", $"{cfg.HingeGapMm:0}", $"{cfg.CenterGapMm:0}"), FontSize = 10, Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105)) };
            Canvas.SetLeft(offLbl, gateX);
            Canvas.SetTop(offLbl, oy + wallH + 20);
            frontCanvas.Children.Add(offLbl);

            if (cfg.HasWicket)
            {
                double wX = midWallX + pW;
                double wLeafY = oy + cfg.WicketTopOffsetMm * scale;
                DrawHorizDim(frontCanvas, wX, wX + cfg.WicketOpeningWMm * scale, oy - 22, Loc.T("cs.x1083", $"{cfg.WicketOpeningWMm:0}"), dimBrush);
                DrawLeafSizeTag(frontCanvas, wX + cfg.WicketHingeGapMm * scale, wLeafY, res.WicketW * scale, $"{res.WicketW:0.#} × {res.WicketH:0.#}", leafDimBrush);
            }
        }

        public static void RenderTop(
            Canvas topCanvas,
            GateConfig cfg,
            GateCalcResult res,
            double openSliderValue,
            double zoomFactor,
            double panX,
            double panY,
            out string angleLabel)
        {
            angleLabel = "0°";
            topCanvas.Children.Clear();
            double cw = topCanvas.ActualWidth;
            double ch = topCanvas.ActualHeight;
            if (cw < 100 || ch < 80) return;

            double pct = openSliderValue / 100.0;
            double maxAngle = cfg.HingeMode == GateHingeMode.Swing180 ? 180.0 : 90.0;
            if (cfg.StructureType == GateStructureType.Sliding)
                angleLabel = $"{openSliderValue:0}%";
            else if (cfg.HingeMode == GateHingeMode.PendulumBoth)
                angleLabel = $"{((pct - 0.5) * 180.0):+0;-0;0}°";
            else
                angleLabel = $"{(pct * maxAngle):0}°";

            double pillarW = cfg.MidWallWMm;
            double wallDepth = 380;
            double totalSceneW = pillarW + cfg.GateOpeningWMm + pillarW + (cfg.HasWicket ? (cfg.WicketOpeningWMm + pillarW) : 0);
            double scale = Math.Min((cw - 80) / totalSceneW, (ch - 80) / 2400.0) * zoomFactor;
            if (scale <= 0) return;

            double ox = (cw - totalSceneW * scale) / 2.0 + panX;
            double wallY = ch * 0.42 + panY;
            double pW = pillarW * scale;
            double wD = wallDepth * scale;
            double gateOpenW = cfg.GateOpeningWMm * scale;

            DrawBrickWall(topCanvas, ox, wallY - wD / 2, pW, wD);
            double midWallX = ox + pW + gateOpenW;
            DrawBrickWall(topCanvas, midWallX, wallY - wD / 2, pW, wD);
            if (cfg.HasWicket)
                DrawBrickWall(topCanvas, midWallX + pW + cfg.WicketOpeningWMm * scale, wallY - wD / 2, pW, wD);

            double leafW = res.LeafW * scale;
            double gateX = ox + pW;

            if (cfg.StructureType == GateStructureType.Sliding)
            {
                double totalSlideW = res.SlidingTotalW * scale;
                double tailW = totalSlideW - res.LeafW * scale;
                double slideOffset = pct * gateOpenW;
                double sx = cfg.SlidingLeft
                    ? gateX - (cfg.SlidingOverlapMm * 0.5) * scale - tailW - slideOffset
                    : gateX - (cfg.SlidingOverlapMm * 0.5) * scale + slideOffset;
                bool slidingCollides = cfg.HasWicket && (sx + totalSlideW > midWallX + pW);
                var leaf = new Rectangle
                {
                    Width = totalSlideW,
                    Height = 8,
                    Fill = slidingCollides
                        ? new SolidColorBrush(Color.FromRgb(220, 38, 38))
                        : new SolidColorBrush(Color.FromRgb(30, 41, 59))
                };
                Canvas.SetLeft(leaf, sx);
                Canvas.SetTop(leaf, wallY - wD / 2 - 12);
                topCanvas.Children.Add(leaf);

                if (cfg.HasWicket)
                {
                    var wicketSeg = BuildWicketSegment(cfg, res, pct, scale, midWallX, pW, wallY, wD);
                    DrawLeafSegment(topCanvas, wicketSeg, cfg.WicketHingeMode == GateHingeMode.Swing180 && cfg.DualHingeOffsetMm > 0, slidingCollides);
                }
            }
            else
            {
                double angleRad;
                double dir;
                if (cfg.HingeMode == GateHingeMode.PendulumBoth)
                {
                    double signedDeg = (pct - 0.5) * 180.0;
                    angleRad = Math.Abs(signedDeg) * Math.PI / 180.0;
                    dir = signedDeg >= 0 ? 1.0 : -1.0;
                }
                else
                {
                    angleRad = (pct * maxAngle) * Math.PI / 180.0;
                    dir = cfg.HingeMode == GateHingeMode.Inward90 ? -1.0 : 1.0;
                }

                double hingeOff = cfg.HingeMode == GateHingeMode.Swing180 ? cfg.DualHingeOffsetMm * scale : 0;
                double lx0 = gateX + cfg.HingeGapMm * scale;
                double ly0 = cfg.HingeMode == GateHingeMode.PendulumBoth
                    ? wallY
                    : wallY + (cfg.HingeMode == GateHingeMode.Inward90 ? -wD / 2 : wD / 2);
                var leftSeg = ComputeLeafSegment(lx0, ly0, leafW, angleRad, dir, isLeft: true, hingeOff);

                (double hx, double hy, double px, double py, double ex, double ey)? rightSeg = null;
                if (cfg.StructureType == GateStructureType.DoubleSwing)
                {
                    double rx0 = midWallX - cfg.HingeGapMm * scale;
                    rightSeg = ComputeLeafSegment(rx0, ly0, leafW, angleRad, dir, isLeft: false, hingeOff);
                }

                (double hx, double hy, double px, double py, double ex, double ey)? wicketSeg = cfg.HasWicket
                    ? BuildWicketSegment(cfg, res, pct, scale, midWallX, pW, wallY, wD)
                    : null;

                bool leftHit = false, rightHit = false, wicketHit = false;
                Point? hitPt = null;

                if (rightSeg.HasValue && SegmentsIntersect(leftSeg.px, leftSeg.py, leftSeg.ex, leftSeg.ey, rightSeg.Value.px, rightSeg.Value.py, rightSeg.Value.ex, rightSeg.Value.ey, out Point pLR))
                {
                    leftHit = rightHit = true;
                    hitPt = pLR;
                }
                if (rightSeg.HasValue && wicketSeg.HasValue && SegmentsIntersect(rightSeg.Value.px, rightSeg.Value.py, rightSeg.Value.ex, rightSeg.Value.ey, wicketSeg.Value.px, wicketSeg.Value.py, wicketSeg.Value.ex, wicketSeg.Value.ey, out Point pRW))
                {
                    rightHit = wicketHit = true;
                    hitPt = pRW;
                }
                if (!rightSeg.HasValue && wicketSeg.HasValue && SegmentsIntersect(leftSeg.px, leftSeg.py, leftSeg.ex, leftSeg.ey, wicketSeg.Value.px, wicketSeg.Value.py, wicketSeg.Value.ex, wicketSeg.Value.ey, out Point pLW))
                {
                    leftHit = wicketHit = true;
                    hitPt = pLW;
                }

                DrawLeafSegment(topCanvas, leftSeg, hingeOff > 0, leftHit);
                if (rightSeg.HasValue) DrawLeafSegment(topCanvas, rightSeg.Value, hingeOff > 0, rightHit);
                if (wicketSeg.HasValue) DrawLeafSegment(topCanvas, wicketSeg.Value, cfg.WicketHingeMode == GateHingeMode.Swing180 && cfg.DualHingeOffsetMm > 0, wicketHit);

                if (hitPt.HasValue)
                {
                    var marker = new Ellipse { Width = 12, Height = 12, Fill = Brushes.Red, Stroke = Brushes.White, StrokeThickness = 2 };
                    Canvas.SetLeft(marker, hitPt.Value.X - 6);
                    Canvas.SetTop(marker, hitPt.Value.Y - 6);
                    topCanvas.Children.Add(marker);
                }
            }
        }

        public static void RenderHinges(Canvas hingeCanvas, GateConfig cfg, GateCalcResult res, GateHingeAssemblyConfig h, GateHingePlacementResult r)
        {
            hingeCanvas.Children.Clear();
            double cw = hingeCanvas.ActualWidth;
            double ch = hingeCanvas.ActualHeight;
            if (cw < 200 || ch < 160) return;

            double leftW = cw * 0.44;
            double scaleH = (ch - 60) / Math.Max(120.0, r.TotalAssembledHeightMm);
            double scale = Math.Min(scaleH, 2.2);

            double cx = leftW * 0.45;
            double baseBotY = ch - 28;
            double baseTopY = baseBotY - r.LowerBaseHeightMm * scale;
            double pinTopY = baseTopY - h.LowerPinHeightMm * scale;
            double yelBotY = baseTopY - h.AssemblyGapMm * scale;
            double yelTopY = yelBotY - h.UpperHeightMm * scale;

            double rOuter = (h.UpperDiaMm * 0.5) * scale;
            double rPin = (h.PinDiaMm * 0.5) * scale;
            double rBall = (h.BallDiaMm * 0.5) * scale;

            var turqBrush = new SolidColorBrush(Color.FromRgb(20, 184, 166));
            var yelBrush = new SolidColorBrush(Color.FromRgb(202, 138, 4));
            var ballBrush = new SolidColorBrush(Color.FromRgb(134, 239, 172));

            var turqBase = new Rectangle { Width = rOuter * 2, Height = Math.Max(4, baseBotY - baseTopY), Fill = turqBrush, Stroke = Brushes.DarkSlateGray, StrokeThickness = 1.2 };
            Canvas.SetLeft(turqBase, cx - rOuter);
            Canvas.SetTop(turqBase, baseTopY);
            hingeCanvas.Children.Add(turqBase);

            var turqPin = new Rectangle { Width = rPin * 2, Height = Math.Max(4, baseTopY - pinTopY), Fill = turqBrush, Stroke = Brushes.DarkSlateGray, StrokeThickness = 1.2 };
            Canvas.SetLeft(turqPin, cx - rPin);
            Canvas.SetTop(turqPin, pinTopY);
            hingeCanvas.Children.Add(turqPin);

            double ballCenterY = pinTopY + (h.BallDiaMm * 0.5 - h.BallProtrusionMm) * scale;
            var ball = new Ellipse { Width = rBall * 2, Height = rBall * 2, Fill = ballBrush, Stroke = Brushes.DarkGreen, StrokeThickness = 1.2 };
            Canvas.SetLeft(ball, cx - rBall);
            Canvas.SetTop(ball, ballCenterY - rBall);
            hingeCanvas.Children.Add(ball);

            var yelRect = new Rectangle
            {
                Width = rOuter * 2,
                Height = Math.Max(4, yelBotY - yelTopY),
                Fill = new SolidColorBrush(Color.FromArgb(185, 234, 179, 8)),
                Stroke = yelBrush,
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(yelRect, cx - rOuter);
            Canvas.SetTop(yelRect, yelTopY);
            hingeCanvas.Children.Add(yelRect);

            double weldPx = Math.Max(5, h.PostWallThicknessMm * 2.5);
            hingeCanvas.Children.Add(new Polygon
            {
                Points = new PointCollection { new Point(cx + rOuter, yelTopY + 6), new Point(cx + rOuter + weldPx, yelTopY + 6), new Point(cx + rOuter, yelBotY - 6) },
                Fill = Brushes.OrangeRed
            });
            hingeCanvas.Children.Add(new Polygon
            {
                Points = new PointCollection { new Point(cx - rOuter, baseTopY + 6), new Point(cx - rOuter - weldPx, baseTopY + 6), new Point(cx - rOuter, baseBotY - 6) },
                Fill = Brushes.OrangeRed
            });

            AddCanvasLabel(hingeCanvas, cx - rOuter - 5, yelTopY - 20, Loc.T("cs.x0417", $"{r.TotalAssembledHeightMm:0.#}", $"{h.AssemblyGapMm:0.#}", $"{h.BallDiaMm:0.#}"), Brushes.Navy, bold: true);
            AddCanvasLabel(hingeCanvas, cx + rOuter + 10, (yelTopY + yelBotY) * 0.5 - 8, Loc.T("cs.x0499", $"{h.UpperHeightMm:0.#}", $"{h.UpperDiaMm:0.#}", $"{r.LeafWeldLegMm:0.#}"), Brushes.DarkGoldenrod);
            AddCanvasLabel(hingeCanvas, cx + rOuter + 10, baseTopY - 8, Loc.T("cs.x1391", $"{h.AssemblyGapMm:0.#}"), Brushes.Crimson, bold: true);
            AddCanvasLabel(hingeCanvas, cx + rOuter + 10, (baseTopY + baseBotY) * 0.5 - 8, Loc.T("cs.x0340", $"{r.LowerBaseHeightMm:0.#}", $"{h.LowerPinHeightMm:0.#}", $"{r.PostWeldLegMm:0.#}"), Brushes.Teal);

            double rx = leftW + 25;
            double rw = cw - rx - 20;
            double wallH = Math.Max(400, cfg.WallHeightMm);
            double eScale = (ch - 50) / wallH;

            double groundY = ch - 22;
            double postTopY = groundY - wallH * eScale;
            double leafBotY = groundY - cfg.BottomOffsetMm * eScale;
            double leafTopY = leafBotY - res.LeafH * eScale;

            double postX = rx + 35;
            double postW = 26;
            double leafX = postX + postW + Math.Max(14, cfg.HingeGapMm * eScale * 1.4);
            double leafW = Math.Min(110, rw - (leafX - rx) - 20);

            hingeCanvas.Children.Add(new Line { X1 = rx, X2 = cw - 15, Y1 = groundY, Y2 = groundY, Stroke = Brushes.SaddleBrown, StrokeThickness = 2 });

            var postRect = new Rectangle { Width = postW, Height = Math.Max(10, groundY - postTopY), Fill = new SolidColorBrush(Color.FromRgb(203, 213, 225)), Stroke = Brushes.SlateGray, StrokeThickness = 1.5 };
            Canvas.SetLeft(postRect, postX);
            Canvas.SetTop(postRect, postTopY);
            hingeCanvas.Children.Add(postRect);

            var leafRect = new Rectangle { Width = Math.Max(30, leafW), Height = Math.Max(10, leafBotY - leafTopY), Fill = new SolidColorBrush(Color.FromRgb(226, 232, 240)), Stroke = Brushes.DarkSlateGray, StrokeThickness = 2 };
            Canvas.SetLeft(leafRect, leafX);
            Canvas.SetTop(leafRect, leafTopY);
            hingeCanvas.Children.Add(leafRect);

            void DrawMountedHinge(double turqBotFromGround, double yellowTopFromLeafTop, string tag)
            {
                double tBotY = groundY - turqBotFromGround * eScale;
                double tTopY = tBotY - r.LowerBaseHeightMm * eScale;
                double yTopY = leafTopY + yellowTopFromLeafTop * eScale;
                double yBotY = yTopY + h.UpperHeightMm * eScale;

                double hx = (postX + postW + leafX) * 0.5 - 5;
                var tb = new Rectangle { Width = 10, Height = Math.Max(6, tBotY - tTopY), Fill = turqBrush, Stroke = Brushes.DarkSlateGray, StrokeThickness = 1 };
                Canvas.SetLeft(tb, hx - 2);
                Canvas.SetTop(tb, tTopY);
                hingeCanvas.Children.Add(tb);

                var yb = new Rectangle { Width = 10, Height = Math.Max(6, yBotY - yTopY), Fill = yelBrush, Stroke = Brushes.DarkGoldenrod, StrokeThickness = 1 };
                Canvas.SetLeft(yb, hx + 2);
                Canvas.SetTop(yb, yTopY);
                hingeCanvas.Children.Add(yb);

                AddCanvasLabel(hingeCanvas, leafX + 6, yTopY - 4, tag, Brushes.DarkBlue);
            }

            DrawMountedHinge(r.TopTurqBottomFromGroundMm, r.TopYellowFromLeafTopMm,
                Loc.T("cs.x0377", $"{r.TopTurqBottomFromGroundMm:0.#}", $"{r.TopYellowFromLeafTopMm:0.#}"));

            if (h.HingesPerLeaf >= 3)
            {
                DrawMountedHinge(r.MidTurqBottomFromGroundMm, r.MidYellowFromLeafTopMm,
                    Loc.T("cs.x0931", $"{r.MidTurqBottomFromGroundMm:0.#}"));
            }

            DrawMountedHinge(r.BotTurqBottomFromGroundMm, res.LeafH - r.BotYellowFromLeafBotMm - h.UpperHeightMm,
                Loc.T("cs.x0725", $"{r.BotTurqBottomFromGroundMm:0.#}", $"{r.BotYellowFromLeafBotMm:0.#}"));

            AddCanvasLabel(hingeCanvas, postX - 5, postTopY - 18, Loc.T("cs.x0955"), Brushes.SlateGray, bold: true);
            AddCanvasLabel(hingeCanvas, leafX + 10, leafTopY - 18, Loc.T("cs.x0964"), Brushes.DarkSlateGray, bold: true);
        }

        private static (double hx, double hy, double px, double py, double ex, double ey) BuildWicketSegment(
            GateConfig cfg, GateCalcResult res, double pct, double scale, double midWallX, double pW, double wallY, double wD)
        {
            double wMax = cfg.WicketHingeMode == GateHingeMode.Swing180 ? 180.0 : 90.0;
            double wAng, wDir;
            if (cfg.WicketHingeMode == GateHingeMode.PendulumBoth)
            {
                double sd = (pct - 0.5) * 180.0;
                wAng = Math.Abs(sd) * Math.PI / 180.0;
                wDir = sd >= 0 ? 1.0 : -1.0;
            }
            else
            {
                wAng = (pct * wMax) * Math.PI / 180.0;
                wDir = cfg.WicketHingeMode == GateHingeMode.Inward90 ? -1.0 : 1.0;
            }
            double wHingeOff = cfg.WicketHingeMode == GateHingeMode.Swing180 ? cfg.DualHingeOffsetMm * scale : 0;
            double wOpenLeft = midWallX + pW;
            double wx0 = cfg.WicketHingeOnRight
                ? wOpenLeft + cfg.WicketOpeningWMm * scale - cfg.WicketHingeGapMm * scale
                : wOpenLeft + cfg.WicketHingeGapMm * scale;
            double wy0 = cfg.WicketHingeMode == GateHingeMode.PendulumBoth
                ? wallY
                : wallY + (cfg.WicketHingeMode == GateHingeMode.Inward90 ? -wD / 2 : wD / 2);
            return ComputeLeafSegment(wx0, wy0, res.WicketW * scale, wAng, wDir, isLeft: !cfg.WicketHingeOnRight, wHingeOff);
        }

        private static void DrawLeafSizeTag(Canvas c, double x, double y, double w, string text, Brush brush)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = brush,
                Background = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)),
                Padding = new Thickness(3, 1, 3, 1)
            };
            Canvas.SetLeft(tb, x + w * 0.15);
            Canvas.SetTop(tb, y + 8);
            c.Children.Add(tb);
        }

        private static void DrawBrickWall(Canvas c, double x, double y, double w, double h)
        {
            var r = new Rectangle
            {
                Width = w,
                Height = h,
                Fill = new SolidColorBrush(Color.FromRgb(180, 110, 82)),
                Stroke = new SolidColorBrush(Color.FromRgb(120, 65, 45)),
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(r, x);
            Canvas.SetTop(r, y);
            c.Children.Add(r);
        }

        private static void DrawSwingLeaf(Canvas c, GateConfig cfg, GateCalcResult res, double x, double y, double w, double h, bool isLeftHinged, bool isWicket)
        {
            var frame = new Rectangle
            {
                Width = w,
                Height = h,
                Stroke = new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                StrokeThickness = 3.5,
                Fill = Brushes.Transparent
            };
            Canvas.SetLeft(frame, x);
            Canvas.SetTop(frame, y);
            c.Children.Add(frame);

            var braceBrush = new SolidColorBrush(Color.FromRgb(234, 88, 12));

            if (isWicket && !cfg.ApplyToWicket)
            {
                double x1 = isLeftHinged ? x + 3 : x + w - 3;
                double y1 = y + h - 3;
                double x2 = isLeftHinged ? x + w - 3 : x + 3;
                double y2 = y + 3;
                c.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = braceBrush, StrokeThickness = 2.8 });
                double midY = y + h * 0.5;
                double midX = (x1 + x2) / 2.0;
                c.Children.Add(new Line { X1 = x + 3, Y1 = midY, X2 = midX, Y2 = midY, Stroke = braceBrush, StrokeThickness = 2.5 });
            }
            else
            {
                int sections = isWicket ? 1 : Math.Clamp(cfg.GateSectionsCount, 1, 4);
                double secW = (w - 6) / sections;

                for (int s = 0; s < sections; s++)
                {
                    double sx = x + 3 + s * secW;
                    if (s > 0)
                        c.Children.Add(new Line { X1 = sx, Y1 = y + 3, X2 = sx, Y2 = y + h - 3, Stroke = braceBrush, StrokeThickness = 3.0 });

                    double x1 = isLeftHinged ? sx : sx + secW;
                    double y1 = y + h - 3;
                    double x2 = isLeftHinged ? sx + secW : sx;
                    double y2 = y + 3;

                    if (cfg.UseDiag1)
                        c.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = braceBrush, StrokeThickness = 2.6 });
                    if (cfg.UseDiag2)
                        c.Children.Add(new Line { X1 = x2, Y1 = y1, X2 = x1, Y2 = y2, Stroke = braceBrush, StrokeThickness = 2.6 });

                    if (cfg.UseVerticals)
                    {
                        int vCnt = Math.Max(1, cfg.VerticalCount);
                        double stepX = secW / (vCnt + 1);
                        for (int k = 1; k <= vCnt; k++)
                        {
                            double bx = sx + k * stepX;
                            c.Children.Add(new Line { X1 = bx, Y1 = y + 3, X2 = bx, Y2 = y + h - 3, Stroke = braceBrush, StrokeThickness = 2.0 });
                        }
                        if (s == 0 && !isWicket && res.VerticalPitchMm > 0 && stepX > 18)
                            DrawHorizDim(c, sx, sx + stepX, y + h - 18, $"p={res.VerticalPitchMm:0.#}", braceBrush);
                    }

                    if (cfg.UseHorizontals)
                    {
                        int hCnt = Math.Max(1, cfg.HorizontalCount);
                        double stepY = (h - 6) / (hCnt + 1);
                        for (int k = 1; k <= hCnt; k++)
                        {
                            double by = y + 3 + k * stepY;
                            c.Children.Add(new Line { X1 = sx, Y1 = by, X2 = sx + secW, Y2 = by, Stroke = braceBrush, StrokeThickness = 2.0 });
                        }
                        if (s == 0 && !isWicket && res.HorizontalPitchMm > 0 && stepY > 14)
                        {
                            var pLbl = new TextBlock { Text = $"py={res.HorizontalPitchMm:0.#}", FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = braceBrush, Background = Brushes.White, Padding = new Thickness(2, 0, 2, 0) };
                            Canvas.SetLeft(pLbl, sx + 4);
                            Canvas.SetTop(pLbl, y + 3 + stepY * 0.5 - 7);
                            c.Children.Add(pLbl);
                        }
                    }
                }
            }

            if (cfg.StructureType != GateStructureType.Sliding || isWicket)
            {
                double hx = isLeftHinged ? x - 4 : x + w - 1;
                foreach (double hy in new[] { y + h * 0.18, y + h * 0.82 })
                {
                    var hinge = new Rectangle
                    {
                        Width = 5,
                        Height = Math.Max(8, h * 0.08),
                        Fill = new SolidColorBrush(Color.FromRgb(234, 179, 8)),
                        Stroke = new SolidColorBrush(Color.FromRgb(14, 116, 144)),
                        StrokeThickness = 1
                    };
                    Canvas.SetLeft(hinge, hx);
                    Canvas.SetTop(hinge, hy - hinge.Height / 2);
                    c.Children.Add(hinge);
                }
            }
        }

        private static (double hx, double hy, double px, double py, double ex, double ey) ComputeLeafSegment(
            double hx, double hy, double len, double angleRad, double dir, bool isLeft, double dualHingeOff)
        {
            double px = isLeft ? hx - dualHingeOff * Math.Sin(angleRad * 0.5) : hx + dualHingeOff * Math.Sin(angleRad * 0.5);
            double py = hy + dir * dualHingeOff * (1 - Math.Cos(angleRad * 0.5));
            double ex = isLeft ? px + len * Math.Cos(angleRad) : px - len * Math.Cos(angleRad);
            double ey = py + dir * len * Math.Sin(angleRad);
            return (hx, hy, px, py, ex, ey);
        }

        private static void DrawLeafSegment(Canvas topCanvas, (double hx, double hy, double px, double py, double ex, double ey) seg, bool showLink, bool isColliding)
        {
            if (showLink)
                topCanvas.Children.Add(new Line { X1 = seg.hx, Y1 = seg.hy, X2 = seg.px, Y2 = seg.py, Stroke = Brushes.Blue, StrokeThickness = 2 });

            topCanvas.Children.Add(new Line
            {
                X1 = seg.px,
                Y1 = seg.py,
                X2 = seg.ex,
                Y2 = seg.ey,
                Stroke = isColliding
                    ? new SolidColorBrush(Color.FromRgb(220, 38, 38))
                    : new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                StrokeThickness = 5
            });

            var dot = new Ellipse { Width = 7, Height = 7, Fill = Brushes.Gold, Stroke = Brushes.Teal, StrokeThickness = 1.5 };
            Canvas.SetLeft(dot, seg.px - 3.5);
            Canvas.SetTop(dot, seg.py - 3.5);
            topCanvas.Children.Add(dot);
        }

        private static bool SegmentsIntersect(double x1, double y1, double x2, double y2, double x3, double y3, double x4, double y4, out Point intersection)
        {
            intersection = default;
            double denom = (x1 - x2) * (y3 - y4) - (y1 - y2) * (x3 - x4);
            if (Math.Abs(denom) < 1e-6) return false;
            double t = ((x1 - x3) * (y3 - y4) - (y1 - y3) * (x3 - x4)) / denom;
            double u = -((x1 - x2) * (y1 - y3) - (y1 - y2) * (x1 - x3)) / denom;
            if (t >= 0 && t <= 1 && u >= 0 && u <= 1)
            {
                intersection = new Point(x1 + t * (x2 - x1), y1 + t * (y2 - y1));
                return true;
            }
            return false;
        }

        private static void DrawHorizDim(Canvas c, double x1, double x2, double y, string text, Brush brush)
        {
            c.Children.Add(new Line { X1 = x1, X2 = x2, Y1 = y, Y2 = y, Stroke = brush, StrokeThickness = 1.2 });
            c.Children.Add(new Line { X1 = x1, X2 = x1, Y1 = y - 4, Y2 = y + 4, Stroke = brush, StrokeThickness = 1.2 });
            c.Children.Add(new Line { X1 = x2, X2 = x2, Y1 = y - 4, Y2 = y + 4, Stroke = brush, StrokeThickness = 1.2 });
            var tb = new TextBlock { Text = text, FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = brush, Background = Brushes.White, Padding = new Thickness(3, 0, 3, 0) };
            Canvas.SetLeft(tb, (x1 + x2) / 2 - 36);
            Canvas.SetTop(tb, y - 8);
            c.Children.Add(tb);
        }

        private static void AddCanvasLabel(Canvas c, double x, double y, string text, Brush fg, bool bold = false)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 10.5,
                FontWeight = bold ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = fg,
                Background = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)),
                Padding = new Thickness(2, 0, 2, 0)
            };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, Math.Max(2, y));
            c.Children.Add(tb);
        }
    }
}
