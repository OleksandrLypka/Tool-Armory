using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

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
            new() { Label = Loc.T("cs.x0047"), PitchMm = 9.525, RollerDiaMm = 6.35, InnerWidthMm = 5.72 },
            new() { Label = Loc.T("cs.x0048"), PitchMm = 12.70, RollerDiaMm = 8.51, InnerWidthMm = 7.75 },
            new() { Label = Loc.T("cs.x0063"), PitchMm = 15.875, RollerDiaMm = 10.16, InnerWidthMm = 9.65 },
            new() { Label = Loc.T("cs.x0069"), PitchMm = 19.05, RollerDiaMm = 12.07, InnerWidthMm = 11.68 },
            new() { Label = Loc.T("cs.x0073"), PitchMm = 25.40, RollerDiaMm = 15.88, InnerWidthMm = 17.02 },
            new() { Label = Loc.T("cs.x0080"), PitchMm = 31.75, RollerDiaMm = 19.05, InnerWidthMm = 19.56 },
            new() { Label = Loc.T("cs.x0083"), PitchMm = 38.10, RollerDiaMm = 25.40, InnerWidthMm = 25.40 }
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
        private double _lastM = 2.0;
        private int _lastZ1 = 20;
        private int _lastZ2 = 40;
        private double _lastX1;
        private double _lastX2;
        private double _lastDa1;
        private double _lastDf1;
        private double _lastDa2;
        private double _lastDf2;
        private double _lastAw;
        private double _lastAlphaWDeg = 20.0;
        private bool _lastSingle;

        private double _lastSprPitch = 12.7;
        private double _lastSprRoller = 8.51;
        private string _lastSprLabel = "08B-1";
        private int _lastSprZ1 = 15;
        private int _lastSprZ2 = 38;
        private double _lastSprDa1;
        private double _lastSprDf1;
        private double _lastSprDa2;
        private double _lastSprDf2;
        private bool _lastSprSingle;

        private bool _updatingHub;

        public GearSprocketWindow()
        {
            _updatingHub = true;
            InitializeComponent();

            foreach (double m in _modules)
                ModuleCombo.Items.Add(m.ToString("0.##", CultureInfo.InvariantCulture));
            ModuleCombo.SelectedIndex = 5; // m = 2.0

            foreach (var c in _chains)
                ChainCombo.Items.Add(c.Label);
            ChainCombo.SelectedIndex = 1; // 08B-1 (12.7)

            var s = SettingsStore.Load();
            GearBoreDiaBox.Text = Math.Max(0, s.GearBoreDiaMm).ToString("0.##", CultureInfo.InvariantCulture);
            GearKeywayCheck.IsChecked = s.GearIncludeKeyway;
            ApplyStandardKeywayToUi(GearBoreDiaBox, GearKeywayBBox, GearKeywayT2Box);

            SprBoreDiaBox.Text = Math.Max(0, s.SprocketBoreDiaMm).ToString("0.##", CultureInfo.InvariantCulture);
            SprKeywayCheck.IsChecked = s.SprocketIncludeKeyway;
            ApplyStandardKeywayToUi(SprBoreDiaBox, SprKeywayBBox, SprKeywayT2Box);
            _updatingHub = false;

            Action<AppTheme> onTheme = _ => { if (IsLoaded) { CalcGears(); CalcSprockets(); } };
            ThemeManager.ThemeChanged += onTheme;
            Closed += (_, _) => ThemeManager.ThemeChanged -= onTheme;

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

        private void GearBoreDia_Changed(object sender, TextChangedEventArgs e)
        {
            if (_updatingHub) return;
            _updatingHub = true;
            ApplyStandardKeywayToUi(GearBoreDiaBox, GearKeywayBBox, GearKeywayT2Box);
            _updatingHub = false;
            PersistHubSettings();
            if (IsLoaded) CalcGears();
        }

        private void GearKeywayOpt_Changed(object sender, RoutedEventArgs e)
        {
            if (_updatingHub) return;
            PersistHubSettings();
            if (IsLoaded) CalcGears();
        }

        private void GearKeywayCustom_Changed(object sender, TextChangedEventArgs e)
        {
            if (_updatingHub) return;
            if (IsLoaded) CalcGears();
        }

        private void ResetGearKeywayStd_Click(object sender, RoutedEventArgs e)
        {
            _updatingHub = true;
            ApplyStandardKeywayToUi(GearBoreDiaBox, GearKeywayBBox, GearKeywayT2Box);
            _updatingHub = false;
            if (IsLoaded) CalcGears();
        }

        private void SprBoreDia_Changed(object sender, TextChangedEventArgs e)
        {
            if (_updatingHub) return;
            _updatingHub = true;
            ApplyStandardKeywayToUi(SprBoreDiaBox, SprKeywayBBox, SprKeywayT2Box);
            _updatingHub = false;
            PersistHubSettings();
            if (IsLoaded) CalcSprockets();
        }

        private void SprKeywayOpt_Changed(object sender, RoutedEventArgs e)
        {
            if (_updatingHub) return;
            PersistHubSettings();
            if (IsLoaded) CalcSprockets();
        }

        private void SprKeywayCustom_Changed(object sender, TextChangedEventArgs e)
        {
            if (_updatingHub) return;
            if (IsLoaded) CalcSprockets();
        }

        private void ResetSprKeywayStd_Click(object sender, RoutedEventArgs e)
        {
            _updatingHub = true;
            ApplyStandardKeywayToUi(SprBoreDiaBox, SprKeywayBBox, SprKeywayT2Box);
            _updatingHub = false;
            if (IsLoaded) CalcSprockets();
        }

        private static double ParseNonNeg(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0.0;
            return double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v > 0
                ? v
                : 0.0;
        }

        private static void ApplyStandardKeywayToUi(TextBox boreBox, TextBox bBox, TextBox t2Box)
        {
            double d = ParseNonNeg(boreBox?.Text);
            var spec = GearGeometryBuilder.LookupKeyway(d);
            if (spec != null)
            {
                bBox.Text = spec.WidthB.ToString("0.##", CultureInfo.InvariantCulture);
                t2Box.Text = spec.HubDepthT2.ToString("0.##", CultureInfo.InvariantCulture);
            }
            else
            {
                bBox.Text = "";
                t2Box.Text = "";
            }
        }

        private void PersistHubSettings()
        {
            double gBore = ParseNonNeg(GearBoreDiaBox?.Text);
            bool gKey = GearKeywayCheck?.IsChecked == true;
            double sBore = ParseNonNeg(SprBoreDiaBox?.Text);
            bool sKey = SprKeywayCheck?.IsChecked == true;
            SettingsStore.Update(s =>
            {
                s.GearBoreDiaMm = gBore;
                s.GearIncludeKeyway = gKey;
                s.SprocketBoreDiaMm = sBore;
                s.SprocketIncludeKeyway = sKey;
            });
        }

        private (double bore, bool useKey, double keyB, double keyT2) ReadHubInputs(
            TextBox boreBox, CheckBox keyCheck, Grid dimsPanel, TextBox bBox, TextBox t2Box, TextBlock hintText, double dfMm)
        {
            double bore = ParseNonNeg(boreBox?.Text);
            bool keyWanted = keyCheck?.IsChecked == true && bore > 0.1;
            if (dimsPanel != null)
                dimsPanel.Visibility = keyWanted ? Visibility.Visible : Visibility.Collapsed;

            double keyB = keyWanted ? ParseNonNeg(bBox?.Text) : 0.0;
            double keyT2 = keyWanted ? ParseNonNeg(t2Box?.Text) : 0.0;

            if (hintText != null)
            {
                if (bore <= 0.1)
                {
                    hintText.Text = Loc.T("gear.hub.no_bore");
                    hintText.Foreground = ThemeManager.AdaptiveBrush("#475569", "#94A3B8");
                }
                else
                {
                    var spec = GearGeometryBuilder.LookupKeyway(bore);
                    double wall = GearGeometryBuilder.ComputeMinHubWallMm(bore, keyWanted, keyB, keyT2, dfMm);
                    string info;
                    if (keyWanted && keyB > 0 && keyT2 > 0)
                    {
                        string stdTag = spec != null ? $"DIN 6885 ({spec.WidthB:0}×{spec.KeyHeightH:0})" : Loc.T("gear.hub.custom");
                        info = string.Format(Loc.T("gear.hub.info_key"), stdTag, keyB, keyT2, bore + keyT2, wall);
                    }
                    else if (keyWanted && spec == null)
                    {
                        info = Loc.T("gear.hub.out_of_std");
                    }
                    else
                    {
                        info = string.Format(Loc.T("gear.hub.info_bore"), bore, wall);
                    }

                    if (wall < 2.0)
                    {
                        hintText.Text = "⚠ " + info + " — " + Loc.T("gear.hub.warn_thin");
                        hintText.Foreground = ThemeManager.AdaptiveBrush("#B91C1C", "#F87171");
                    }
                    else
                    {
                        hintText.Text = info;
                        hintText.Foreground = ThemeManager.AdaptiveBrush("#475569", "#94A3B8");
                    }
                }
            }

            return (bore, keyWanted && keyB > 0 && keyT2 > 0 && keyB < bore * 0.92, keyB, keyT2);
        }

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

        private static double ComputeTipThickness(double m, int z, double x)
        {
            double d = m * z;
            double db = d * CosAlpha;
            double da = m * (z + 2.0 + 2.0 * x);
            if (da <= db || da <= 0) return 0;
            double alphaA = Math.Acos(Math.Clamp(db / da, -1.0, 1.0));
            double invAlphaA = Math.Tan(alphaA) - alphaA;
            double sHalfAngle = (Math.PI + 4.0 * x * TanAlpha) / (2.0 * z) + InvAlpha - invAlphaA;
            return Math.Max(0, da * sHalfAngle);
        }

        private static double ComputeContactRatio(double m, int z1, double x1, int z2, double x2, double alphaWRad)
        {
            double db1 = m * z1 * CosAlpha;
            double da1 = m * (z1 + 2.0 + 2.0 * x1);
            double db2 = m * z2 * CosAlpha;
            double da2 = m * (z2 + 2.0 + 2.0 * x2);
            if (da1 <= db1 || da2 <= db2) return 0;
            double alphaA1 = Math.Acos(Math.Clamp(db1 / da1, -1.0, 1.0));
            double alphaA2 = Math.Acos(Math.Clamp(db2 / da2, -1.0, 1.0));
            double tanW = Math.Tan(alphaWRad);
            return (z1 * (Math.Tan(alphaA1) - tanW) + z2 * (Math.Tan(alphaA2) - tanW)) / (2.0 * Math.PI);
        }

        private void SetDetectorInputError(bool daErr, bool dfErr)
        {
            if (daErr)
            {
                DetDaBox.Background = ThemeManager.AdaptiveBrush("#FEE2E2", "#7F1D1D");
                DetDaBox.BorderBrush = ThemeManager.AdaptiveBrush("#DC2626", "#F87171");
            }
            else
            {
                DetDaBox.ClearValue(Control.BackgroundProperty);
                DetDaBox.ClearValue(Control.BorderBrushProperty);
            }

            if (dfErr)
            {
                DetDfBox.Background = ThemeManager.AdaptiveBrush("#FEE2E2", "#7F1D1D");
                DetDfBox.BorderBrush = ThemeManager.AdaptiveBrush("#DC2626", "#F87171");
            }
            else
            {
                DetDfBox.ClearValue(Control.BackgroundProperty);
                DetDfBox.ClearValue(Control.BorderBrushProperty);
            }
        }

        private void DetectGearModule()
        {
            DetWarnText.Visibility = Visibility.Collapsed;
            DetWarnText.Text = "";
            SetDetectorInputError(false, false);

            if (!int.TryParse(DetZBox.Text?.Trim(), out int z) || z < 5)
            {
                DetKHintText.Text = "";
                DetResultText.Text = "—";
                return;
            }

            // Live span hint k ≈ z / 9 + 0.5 right next to W input
            int kHint = Math.Clamp((int)Math.Round(z / 9.0 + 0.5, MidpointRounding.AwayFromZero), 2, Math.Max(2, z / 2));
            DetKHintText.Text = string.Format(Loc.T("gear.det.k_hint"), kHint);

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

            var warnings = new List<string>();
            bool badHeightPair = false;

            // Sanity check: df must always be strictly smaller than da
            if (daMax.HasValue && dfMax.HasValue && dfMax.Value >= daMax.Value)
            {
                SetDetectorInputError(true, true);
                DetWarnText.Text = Loc.T("gear.det.err_df_ge_da");
                DetWarnText.Visibility = Visibility.Visible;
                DetResultText.Text = "—";
                return;
            }

            // Joint module selection: prefer (da + W) when df is absent or fails tooth-height sanity check
            double bestM = _modules[0];
            double bestScore = double.MaxValue;
            string sourceTag;

            double PickModuleByDaW()
            {
                double mBest = _modules[0];
                double sBest = double.MaxValue;
                foreach (double m in _modules)
                {
                    double xDaTry = (daMax.Value / m - z - 2.0) / 2.0;
                    var (_, xWTry) = ComputeShiftFromW(m, z, wVal.Value);
                    double score = Math.Abs(xDaTry - xWTry) + 0.35 * Math.Abs(xWTry) + (Math.Abs(xWTry) > 1.2 ? 5.0 : 0.0);
                    if (score < sBest) { sBest = score; mBest = m; }
                }
                return mBest;
            }

            if (daMax.HasValue && dfMax.HasValue)
            {
                // Preliminary module estimate from (da + df) / (2*z - 0.5) is shift-independent
                double mRough = (daMax.Value + dfMax.Value) / (2.0 * z - 0.5);
                double mFromAvg = _modules.OrderBy(m => Math.Abs(m - mRough)).First();
                double measured2H = daMax.Value - dfMax.Value;
                double expected2H = 4.5 * mFromAvg;
                double relErr = Math.Abs(measured2H - expected2H) / Math.Max(1e-6, expected2H);

                if (relErr > 0.15)
                {
                    badHeightPair = true;
                    SetDetectorInputError(true, true);
                    warnings.Add(string.Format(
                        Loc.T("gear.det.warn_height_mismatch"),
                        measured2H,
                        expected2H,
                        mFromAvg.ToString("0.##", CultureInfo.InvariantCulture),
                        relErr * 100.0));
                }
            }

            if (daMax.HasValue && wVal.HasValue && (!dfMax.HasValue || badHeightPair))
            {
                sourceTag = "da+W";
                bestM = PickModuleByDaW();
            }
            else if (dfMax.HasValue && !badHeightPair)
            {
                sourceTag = daMax.HasValue ? "da+df" : "df";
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

            // Re-verify tooth height against final chosen bestM if both da & df are entered
            if (daMax.HasValue && dfMax.HasValue && !badHeightPair)
            {
                double measured2H = daMax.Value - dfMax.Value;
                double expected2H = 4.5 * bestM;
                double relErr = Math.Abs(measured2H - expected2H) / Math.Max(1e-6, expected2H);
                if (relErr > 0.15)
                {
                    badHeightPair = true;
                    SetDetectorInputError(true, true);
                    warnings.Add(string.Format(
                        Loc.T("gear.det.warn_height_mismatch"),
                        measured2H,
                        expected2H,
                        bestM.ToString("0.##", CultureInfo.InvariantCulture),
                        relErr * 100.0));
                }
            }

            double? xDf = (dfMax.HasValue && !badHeightPair) ? (dfMax.Value / bestM - z + 2.5) / 2.0 : null;
            double? xDa = daMax.HasValue ? (daMax.Value / bestM - z - 2.0) / 2.0 : null;
            int? kW = null;
            double? xW = null;
            double? wearFromW = null;
            if (wVal.HasValue)
            {
                var (kMatch, xMatch) = ComputeShiftFromW(bestM, z, wVal.Value);
                kW = kMatch;
                xW = xMatch;
                double refX = xDa ?? 0.0;
                double wRef = bestM * CosAlpha * (Math.PI * (kMatch - 0.5) + z * InvAlpha + 2.0 * refX * TanAlpha);
                wearFromW = wRef - wVal.Value;
            }

            // Primary shift estimate: W first when df is missing/suspect, else df -> W -> da
            double xPrimary = (badHeightPair ? (xW ?? xDa) : (xW ?? xDf ?? xDa)) ?? 0.0;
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
            if (xW.HasValue) detailParts.Add($"x(W, k={kW})={xW.Value:+0.###;-0.###;0}");
            if (xDa.HasValue) detailParts.Add($"x(da)={xDa.Value:+0.###;-0.###;0}");
            if (xDf.HasValue) detailParts.Add($"x(df)={xDf.Value:+0.###;-0.###;0}");
            if (detailParts.Count > 0)
                sb.AppendLine(string.Join("  |  ", detailParts));

            if (wearFromW.HasValue && Math.Abs(wearFromW.Value) >= 0.01)
                sb.AppendLine(string.Format(Loc.T("gear.det.w_wear"), wearFromW.Value, xDa.HasValue ? "da" : "x=0"));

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
                warnings.Add(string.Format(Loc.T("gear.det.warn_tipwear"), xDa.Value, xDf.Value, deficit));
            }
            else if (xDa.HasValue && xW.HasValue && !xDf.HasValue && xDa.Value < xW.Value - 0.05)
            {
                double daExpected = bestM * (z + 2.0 + 2.0 * xW.Value);
                double deficit = Math.Max(0, daExpected - daMax.Value);
                warnings.Add(string.Format(Loc.T("gear.det.warn_tipwear_w"), xDa.Value, xW.Value, deficit));
            }

            if (warnings.Count > 0)
            {
                DetWarnText.Text = string.Join(Environment.NewLine, warnings);
                DetWarnText.Visibility = Visibility.Visible;
            }
        }

        private void ReverseXFromW_Click(object sender, RoutedEventArgs e)
        {
            var wList = ParseMeasurements(DetWBox.Text);
            if (wList.Count == 0)
            {
                MessageBox.Show(this, Loc.T("gear.det.err_no_w"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            int z = int.TryParse(DetZBox.Text?.Trim(), out int dz) && dz >= 5
                ? dz
                : (int.TryParse(GearZ1Box.Text?.Trim(), out int gz) && gz >= 5 ? gz : 20);

            double m = _detectedModule;
            if (ModuleCombo.SelectedItem != null &&
                double.TryParse(ModuleCombo.SelectedItem.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double selM) &&
                selM > 0)
            {
                // Prefer current calculator module if da/df weren't provided, else use detected module
                if (string.IsNullOrWhiteSpace(DetDaBox.Text) && string.IsNullOrWhiteSpace(DetDfBox.Text))
                    m = selM;
            }

            double wMeas = wList.Max();
            var (k, xCalc) = ComputeShiftFromW(m, z, wMeas);
            double wNomZero = m * CosAlpha * (Math.PI * (k - 0.5) + z * InvAlpha);
            double wearVsZero = wNomZero - wMeas;

            int idx = Array.IndexOf(_modules, m);
            if (idx >= 0) ModuleCombo.SelectedIndex = idx;
            GearZ1Box.Text = z.ToString(CultureInfo.InvariantCulture);
            GearX1Box.Text = Math.Round(xCalc, 4).ToString("0.####", CultureInfo.InvariantCulture);
            CalcGears();

            MessageBox.Show(
                this,
                string.Format(Loc.T("gear.det.rev_w_msg"), m.ToString("0.##", CultureInfo.InvariantCulture), z, k, wMeas, xCalc, wNomZero, wearVsZero),
                Title,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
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

            // Undercut, tip-pointing, jamming, and contact ratio diagnostics
            var warnLines = new List<string>();
            double xMin1 = Math.Max(0, Math.Round((17.0 - z1) / 17.0, 3));
            if (z1 < 17 && x1 < xMin1)
                warnLines.Add(string.Format(Loc.T("gear.warn.undercut_wheel"), "1", z1, xMin1.ToString("0.###", CultureInfo.InvariantCulture)));

            double sa1 = ComputeTipThickness(m, z1, x1);
            if (sa1 < 0.25 * m)
                warnLines.Add(string.Format(Loc.T("gear.warn.pointing_wheel"), "1", sa1, 0.25 * m));

            double epsAlpha = 0;
            if (!single)
            {
                double xMin2 = Math.Max(0, Math.Round((17.0 - z2) / 17.0, 3));
                if (z2 < 17 && x2 < xMin2)
                    warnLines.Add(string.Format(Loc.T("gear.warn.undercut_wheel"), "2", z2, xMin2.ToString("0.###", CultureInfo.InvariantCulture)));

                double sa2 = ComputeTipThickness(m, z2, x2);
                if (sa2 < 0.25 * m)
                    warnLines.Add(string.Format(Loc.T("gear.warn.pointing_wheel"), "2", sa2, 0.25 * m));

                epsAlpha = ComputeContactRatio(m, z1, x1, z2, x2, alphaWCur);
                if (epsAlpha > 0 && epsAlpha < 1.15)
                    warnLines.Add(string.Format(Loc.T("gear.warn.low_contact"), epsAlpha));

                double awCheck = double.TryParse(GearAwBox.Text?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double awUser) && awUser > 0
                    ? awUser
                    : awCur;
                double c12 = awCheck - (da1 + df2) / 2.0;
                double c21 = awCheck - (da2 + df1) / 2.0;
                double cMin = Math.Min(c12, c21);
                if (cMin <= 0.02)
                    warnLines.Add(string.Format(Loc.T("gear.warn.jamming"), cMin, awCheck));
            }
            GearWarnText.Text = string.Join(Environment.NewLine, warnLines);

            _lastM = m;
            _lastZ1 = z1;
            _lastZ2 = z2;
            _lastX1 = x1;
            _lastX2 = x2;
            _lastDa1 = da1;
            _lastDf1 = df1;
            _lastDa2 = da2;
            _lastDf2 = df2;
            _lastAw = awCur;
            _lastAlphaWDeg = alphaWCur * 180.0 / Math.PI;
            _lastSingle = single;
            if (ExportGearDxfZ2Btn != null)
                ExportGearDxfZ2Btn.Visibility = single ? Visibility.Collapsed : Visibility.Visible;

            var (bore, useKey, keyB, keyT2) = ReadHubInputs(
                GearBoreDiaBox, GearKeywayCheck, GearKeywayDimsPanel, GearKeywayBBox, GearKeywayT2Box, GearHubHintText, df1);

            var (cStd, cHeavy) = ComputeRecommendedChamfers(m);

            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cs.x0438", $"{m:0.##}"));
            sb.AppendLine(Loc.T("cs.x0602", $"{pitch:0.###}", $"{toothH:0.###}"));
            sb.AppendLine(Loc.T("cs.x0999", $"{cStd:0.##}", $"{cHeavy:0.##}"));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x0209", z1, $"{x1:+0.###;-0.###;0}"));
            sb.AppendLine(Loc.T("cs.x0015", $"{d1:0.###}", $"{da1:0.###}", $"{df1:0.###}"));
            sb.AppendLine(Loc.T("cs.x0017", $"{w1:0.###}", k1) + $"  |  sa₁ = {sa1:0.###} mm");
            if (bore > 0.1)
            {
                sb.AppendLine(useKey
                    ? string.Format(Loc.T("gear.hub.summary_key"), bore, keyB, keyT2, bore + keyT2)
                    : string.Format(Loc.T("gear.hub.summary_bore"), bore));
            }
            if (!single)
            {
                double sa2 = ComputeTipThickness(m, z2, x2);
                sb.AppendLine(Loc.T("cs.x0211", z2, $"{x2:+0.###;-0.###;0}"));
                sb.AppendLine(Loc.T("cs.x0016", $"{d2:0.###}", $"{da2:0.###}", $"{df2:0.###}"));
                sb.AppendLine(Loc.T("cs.x0018", $"{w2:0.###}", k2) + $"  |  sa₂ = {sa2:0.###} mm");
                sb.AppendLine();
                sb.AppendLine(Loc.T("cs.x0675", $"{aRef:0.###}", $"{awCur:0.###}", $"{alphaWCur * 180.0 / Math.PI:0.##}", $"{ratio:0.###}") + $"  |  εα = {epsAlpha:0.##}");
            }
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1408"));
            sb.AppendLine(Loc.T("cs.x0222", $"{m:0.##}", z1, $"{x1:+0.###;-0.###;0}"));
            sb.AppendLine(Loc.T("cs.x0214", $"{d1:0.###}", $"{da1:0.###}", $"{df1:0.###}"));
            sb.AppendLine(Loc.T("cs.x0206", k1, $"{w1:0.###}", $"{cStd:0.##}", $"{cHeavy:0.##}"));
            if (!single)
            {
                sb.AppendLine(Loc.T("cs.x0212", z2, $"{x2:+0.###;-0.###;0}", $"{d2:0.###}", $"{da2:0.###}", $"{df2:0.###}", k2, $"{w2:0.###}"));
            }

            GearResultBox.Text = sb.ToString();
            DrawGearDiagram(single, m, z1, x1, z2, x2, d1, da1, df1, d2, da2, df2, awCur, bore, useKey, keyB, keyT2);
        }

        private void DrawGearDiagram(
            bool single, double m, int z1, double x1, int z2, double x2,
            double d1, double da1, double df1, double d2, double da2, double df2, double center,
            double bore, bool useKey, double keyB, double keyT2)
        {
            GearCanvas.Children.Clear();
            double cw = GearCanvas.ActualWidth;
            double ch = GearCanvas.ActualHeight;
            if (cw < 100 || ch < 100) return;

            double pad = 55;
            double cy = ch / 2.0;

            var blueFill = ThemeManager.AdaptiveBrush("#EFF6FF", "#1E3A5F");
            var blueStroke = ThemeManager.AdaptiveBrush("#2563EB", "#60A5FA");
            var amberFill = ThemeManager.AdaptiveBrush("#FEF3C7", "#451A03");
            var amberStroke = ThemeManager.AdaptiveBrush("#D97706", "#FBBF24");
            var textBlue = ThemeManager.AdaptiveBrush("#1E40AF", "#93C5FD");
            var textAmber = ThemeManager.AdaptiveBrush("#B45309", "#FCD34D");
            var textMain = ThemeManager.AdaptiveBrush("#0F172A", "#F1F5F9");

            if (single)
            {
                double scale = Math.Min((cw - 2 * pad) / da1, (ch - 2 * pad) / da1);
                if (scale <= 0) return;
                double cx = cw / 2.0;
                DrawSpurGearWheel(GearCanvas, cx, cy, scale, m, z1, x1, d1, da1, df1, 0.0, bore, useKey, keyB, keyT2, blueFill, blueStroke);
                AddCanvasText(GearCanvas, $"z={z1} | da={da1:0.#} | d={d1:0.#}", cx - 65, cy + da1 * scale / 2.0 + 10, textBlue, true);
                return;
            }

            double totalW = da1 / 2.0 + center + da2 / 2.0;
            double totalH = Math.Max(da1, da2);
            double pairScale = Math.Min((cw - 2 * pad) / totalW, (ch - 2 * pad) / totalH);
            if (pairScale <= 0) return;

            double startX = (cw - totalW * pairScale) / 2.0;
            double cx1 = startX + (da1 / 2.0) * pairScale;
            double cx2 = cx1 + center * pairScale;

            // Wheel 1 tooth #0 faces +X; Wheel 2 rotated by pi + pi/z2 so tooth space faces -X for clean meshing
            DrawSpurGearWheel(GearCanvas, cx1, cy, pairScale, m, z1, x1, d1, da1, df1, 0.0, bore, useKey, keyB, keyT2, blueFill, blueStroke);
            DrawSpurGearWheel(GearCanvas, cx2, cy, pairScale, m, z2, x2, d2, da2, df2, Math.PI + Math.PI / z2, bore, useKey, keyB, keyT2, amberFill, amberStroke);

            var cLine = new Line { X1 = cx1, Y1 = cy, X2 = cx2, Y2 = cy, Stroke = ThemeManager.AdaptiveBrush("#475569", "#94A3B8"), StrokeThickness = 1.4, StrokeDashArray = new DoubleCollection { 4, 3 } };
            GearCanvas.Children.Add(cLine);
            AddCanvasText(GearCanvas, Loc.T("cs.x0213", $"{center:0.#}"), (cx1 + cx2) / 2.0 - 32, cy - 22, textMain, true);
            AddCanvasText(GearCanvas, $"z₁={z1}\nda₁={da1:0.#}", cx1 - 24, cy + da1 * pairScale / 2.0 + 8, textBlue, true);
            AddCanvasText(GearCanvas, $"z₂={z2}\nda₂={da2:0.#}", cx2 - 24, cy + da2 * pairScale / 2.0 + 8, textAmber, true);
        }

        private static void DrawSpurGearWheel(
            Canvas canvas, double cx, double cy, double scale,
            double m, int z, double x, double d, double da, double df, double rotationRad,
            double bore, bool useKey, double keyB, double keyT2,
            Brush fill, Brush stroke)
        {
            var geo = GearGeometryBuilder.BuildSpurGearWpfGeometry(
                cx, cy, scale, m, z, x, da, df, rotationRad, bore, useKey, keyB, keyT2);
            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = geo,
                Fill = fill,
                Stroke = stroke,
                StrokeThickness = 1.4,
                StrokeLineJoin = PenLineJoin.Round
            });

            // Dashed pitch circle (d)
            double rPitchPx = d * scale / 2.0;
            var pitchCircle = new Ellipse
            {
                Width = rPitchPx * 2,
                Height = rPitchPx * 2,
                Stroke = stroke,
                StrokeThickness = 1.0,
                Opacity = 0.75,
                StrokeDashArray = new DoubleCollection { 4, 3 },
                Fill = Brushes.Transparent
            };
            Canvas.SetLeft(pitchCircle, cx - rPitchPx);
            Canvas.SetTop(pitchCircle, cy - rPitchPx);
            canvas.Children.Add(pitchCircle);

            // Center crosshair
            double chLen = Math.Clamp(df * scale * 0.14, 5, 14);
            var chBrush = ThemeManager.AdaptiveBrush("#94A3B8", "#64748B");
            canvas.Children.Add(new Line { X1 = cx - chLen, Y1 = cy, X2 = cx + chLen, Y2 = cy, Stroke = chBrush, StrokeThickness = 0.9 });
            canvas.Children.Add(new Line { X1 = cx, Y1 = cy - chLen, X2 = cx, Y2 = cy + chLen, Stroke = chBrush, StrokeThickness = 0.9 });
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

            _lastSprPitch = t;
            _lastSprRoller = d1r;
            _lastSprLabel = ch.Label;
            _lastSprZ1 = z1;
            _lastSprZ2 = z2;
            _lastSprDa1 = da1Max;
            _lastSprDf1 = df1;
            _lastSprDa2 = da2Max;
            _lastSprDf2 = df2;
            _lastSprSingle = single;
            if (ExportSprDxfZ2Btn != null)
                ExportSprDxfZ2Btn.Visibility = single ? Visibility.Collapsed : Visibility.Visible;

            var (bore, useKey, keyB, keyT2) = ReadHubInputs(
                SprBoreDiaBox, SprKeywayCheck, SprKeywayDimsPanel, SprKeywayBBox, SprKeywayT2Box, SprHubHintText, df1);

            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cs.x0437", ch.Label));
            sb.AppendLine(Loc.T("cs.x0603", $"{t:0.###}", $"{d1r:0.##}", $"{toothWidth:0.##}"));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x0208", z1, $"{d1:0.##}", $"{da1Min:0.#}", $"{da1Max:0.#}", $"{df1:0.##}"));
            if (bore > 0.1)
            {
                sb.AppendLine(useKey
                    ? string.Format(Loc.T("gear.hub.summary_key"), bore, keyB, keyT2, bore + keyT2)
                    : string.Format(Loc.T("gear.hub.summary_bore"), bore));
            }
            if (!single)
            {
                sb.AppendLine(Loc.T("cs.x0210", z2, $"{d2:0.##}", $"{da2Min:0.#}", $"{da2Max:0.#}", $"{df2:0.##}"));
                sb.AppendLine();
                sb.AppendLine(Loc.T("cs.x0624", linksEven, $"{linksEven * t / 1000.0:0.###}"));
                sb.AppendLine(Loc.T("cs.x1021", $"{cExact:0.##}"));
            }
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1400"));
            sb.AppendLine(Loc.T("cs.x0559", z1, ch.Label, $"{toothWidth:0.#}"));
            sb.AppendLine($"d={d1:0.##}; da={da1Max:0.#}; df={df1:0.##}");

            SprocketResultBox.Text = sb.ToString();
            DrawSprocketDiagram(single, t, d1r, z1, z2, d1, da1Max, df1, d2, da2Max, df2, cExact, bore, useKey, keyB, keyT2);
        }

        private void DrawSprocketDiagram(
            bool single, double pitchMm, double rollerDiaMm, int z1, int z2,
            double d1, double da1, double df1, double d2, double da2, double df2, double cExact,
            double bore, bool useKey, double keyB, double keyT2)
        {
            SprocketCanvas.Children.Clear();
            double cw = SprocketCanvas.ActualWidth;
            double ch = SprocketCanvas.ActualHeight;
            if (cw < 100 || ch < 100) return;

            double pad = 55;
            double cy = ch / 2.0;

            var greenFill = ThemeManager.AdaptiveBrush("#ECFDF5", "#064E3B");
            var greenStroke = ThemeManager.AdaptiveBrush("#059669", "#34D399");
            var blueFill = ThemeManager.AdaptiveBrush("#EFF6FF", "#1E3A5F");
            var blueStroke = ThemeManager.AdaptiveBrush("#2563EB", "#60A5FA");
            var textGreen = ThemeManager.AdaptiveBrush("#059669", "#6EE7B7");
            var textBlue = ThemeManager.AdaptiveBrush("#1E40AF", "#93C5FD");
            var textMain = ThemeManager.AdaptiveBrush("#0F172A", "#F1F5F9");

            if (single)
            {
                double scale = Math.Min((cw - 2 * pad) / da1, (ch - 2 * pad) / da1);
                if (scale <= 0) return;
                double cx = cw / 2.0;
                DrawSprocketWheel(SprocketCanvas, cx, cy, scale, pitchMm, rollerDiaMm, z1, d1, da1, df1, bore, useKey, keyB, keyT2, greenFill, greenStroke);
                AddCanvasText(SprocketCanvas, $"z={z1} | da={da1:0.#} | d={d1:0.#}", cx - 65, cy + da1 * scale / 2.0 + 10, textGreen, true);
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

            DrawSprocketWheel(SprocketCanvas, cx1, cy, pairScale, pitchMm, rollerDiaMm, z1, d1, da1, df1, bore, useKey, keyB, keyT2, greenFill, greenStroke);
            DrawSprocketWheel(SprocketCanvas, cx2, cy, pairScale, pitchMm, rollerDiaMm, z2, d2, da2, df2, bore, useKey, keyB, keyT2, blueFill, blueStroke);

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
                Stroke = ThemeManager.AdaptiveBrush("#475569", "#94A3B8"),
                StrokeThickness = 1.2,
                StrokeDashArray = new DoubleCollection { 4, 3 }
            };
            SprocketCanvas.Children.Add(centerLine);
            SprocketCanvas.Children.Add(topChain);
            SprocketCanvas.Children.Add(botChain);

            AddCanvasText(SprocketCanvas, Loc.T("cs.x0128", $"{cExact:0.#}"), (cx1 + cx2) / 2.0 - 32, cy - 20, textMain, true);
            AddCanvasText(SprocketCanvas, $"z₁={z1}\nda₁={da1:0.#}", cx1 - 24, cy + da1 * pairScale / 2.0 + 8, textGreen, true);
            AddCanvasText(SprocketCanvas, $"z₂={z2}\nda₂={da2:0.#}", cx2 - 24, cy + da2 * pairScale / 2.0 + 8, textBlue, true);
        }

        private static void DrawSprocketWheel(
            Canvas canvas, double cx, double cy, double scale,
            double pitchMm, double rollerDiaMm, int z, double d, double da, double df,
            double bore, bool useKey, double keyB, double keyT2,
            Brush fill, Brush stroke)
        {
            var geo = GearGeometryBuilder.BuildSprocketWpfGeometry(
                cx, cy, scale, pitchMm, rollerDiaMm, z, da, bore, useKey, keyB, keyT2);
            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = geo,
                Fill = fill,
                Stroke = stroke,
                StrokeThickness = 1.4,
                StrokeLineJoin = PenLineJoin.Round
            });

            double rPitchPx = d * scale / 2.0;
            var pitchCircle = new Ellipse
            {
                Width = rPitchPx * 2,
                Height = rPitchPx * 2,
                Stroke = stroke,
                StrokeThickness = 1.0,
                Opacity = 0.75,
                StrokeDashArray = new DoubleCollection { 4, 3 },
                Fill = Brushes.Transparent
            };
            Canvas.SetLeft(pitchCircle, cx - rPitchPx);
            Canvas.SetTop(pitchCircle, cy - rPitchPx);
            canvas.Children.Add(pitchCircle);

            double chLen = Math.Clamp(df * scale * 0.14, 5, 14);
            var chBrush = ThemeManager.AdaptiveBrush("#94A3B8", "#64748B");
            canvas.Children.Add(new Line { X1 = cx - chLen, Y1 = cy, X2 = cx + chLen, Y2 = cy, Stroke = chBrush, StrokeThickness = 0.9 });
            canvas.Children.Add(new Line { X1 = cx, Y1 = cy - chLen, X2 = cx, Y2 = cy + chLen, Stroke = chBrush, StrokeThickness = 0.9 });
        }

        private static void AddCanvasText(Canvas c, string text, double x, double y, Brush brush, bool bold)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 11.5,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = brush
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

        private List<(string Name, string Symbol, string Value)> BuildEskdParameterRows()
        {
            double m = _lastM;
            int z = _lastZ1;
            double x = _lastX1;
            double d = m * z;
            double h = 2.25 * m;
            var (k, w) = ComputeBaseTangent(m, z, x);

            string xStr = Math.Abs(x) < 1e-5 ? "—" : x.ToString("+0.###;-0.###;0", CultureInfo.InvariantCulture);
            string awStr = _lastSingle ? "—" : _lastAw.ToString("0.###", CultureInfo.InvariantCulture);

            return new List<(string, string, string)>
            {
                (Loc.T("gear.eskd.row.m"), "m", m.ToString("0.##", CultureInfo.InvariantCulture)),
                (Loc.T("gear.eskd.row.z"), "z", z.ToString(CultureInfo.InvariantCulture)),
                (Loc.T("gear.eskd.row.beta"), "β", "—"),
                (Loc.T("gear.eskd.row.dir"), "—", "—"),
                (Loc.T("gear.eskd.row.contour"), "—", Loc.T("gear.eskd.row.contour_val")),
                (Loc.T("gear.eskd.row.x"), "x", xStr),
                (Loc.T("gear.eskd.row.accuracy"), "—", Loc.T("gear.eskd.row.accuracy_val")),
                (Loc.T("gear.eskd.row.w"), $"W (k={k})", w.ToString("0.###", CultureInfo.InvariantCulture)),
                (Loc.T("gear.eskd.row.d"), "d", d.ToString("0.###", CultureInfo.InvariantCulture)),
                (Loc.T("gear.eskd.row.h"), "h", h.ToString("0.###", CultureInfo.InvariantCulture)),
                (Loc.T("gear.eskd.row.aw"), "a_w", awStr)
            };
        }

        private void CopyEskdTable_Click(object sender, RoutedEventArgs e)
        {
            var rows = BuildEskdParameterRows();
            var sb = new StringBuilder();
            foreach (var r in rows)
                sb.AppendLine($"{r.Name}\t{r.Symbol}\t{r.Value}");
            Clipboard.SetText(sb.ToString());
            MessageBox.Show(this, Loc.T("gear.eskd.copied"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportEskdCsv_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("gear.btn.eskd_csv"),
                Filter = "CSV (Excel / SolidWorks Table) (*.csv)|*.csv",
                DefaultExt = ".csv",
                FileName = $"Gear_ESKD_m{_lastM:0.##}_z{_lastZ1}.csv"
            };
            if (dlg.ShowDialog(this) != true) return;

            var rows = BuildEskdParameterRows();
            var sb = new StringBuilder();
            sb.AppendLine($"{Loc.T("gear.eskd.col.param")};{Loc.T("gear.eskd.col.sym")};{Loc.T("gear.eskd.col.val")}");
            foreach (var r in rows)
                sb.AppendLine($"\"{r.Name}\";\"{r.Symbol}\";\"{r.Value}\"");
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show(this, string.Format(Loc.T("gear.export.saved"), dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportSwEquations_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("gear.btn.sw_eq"),
                Filter = "SolidWorks Equations (*.txt)|*.txt",
                DefaultExt = ".txt",
                FileName = $"Gear_Equations_m{_lastM:0.##}_z{_lastZ1}.txt"
            };
            if (dlg.ShowDialog(this) != true) return;

            double m = _lastM;
            int z = _lastZ1;
            double x = _lastX1;
            double d = m * z;
            double db = d * CosAlpha;
            double da = m * (z + 2.0 + 2.0 * x);
            double df = m * (z - 2.5 + 2.0 * x);
            var (k, w) = ComputeBaseTangent(m, z, x);

            var sb = new StringBuilder();
            sb.AppendLine($"\"m\"= {m.ToString("0.####", CultureInfo.InvariantCulture)}mm");
            sb.AppendLine($"\"z\"= {z}");
            sb.AppendLine("\"alpha\"= 20deg");
            sb.AppendLine($"\"x\"= {x.ToString("0.####", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"\"d\"= \"m\" * \"z\"");
            sb.AppendLine("\"db\"= \"d\" * cos(\"alpha\")");
            sb.AppendLine("\"da\"= \"m\" * (\"z\" + 2 + 2 * \"x\")");
            sb.AppendLine("\"df\"= \"m\" * (\"z\" - 2.5 + 2 * \"x\")");
            sb.AppendLine($"\"k_span\"= {k}");
            sb.AppendLine($"\"W_ref\"= {w.ToString("0.####", CultureInfo.InvariantCulture)}mm");
            if (!_lastSingle)
            {
                sb.AppendLine($"\"z2\"= {_lastZ2}");
                sb.AppendLine($"\"x2\"= {_lastX2.ToString("0.####", CultureInfo.InvariantCulture)}");
                sb.AppendLine($"\"aw\"= {_lastAw.ToString("0.####", CultureInfo.InvariantCulture)}mm");
            }

            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(false));
            MessageBox.Show(this, string.Format(Loc.T("gear.export.sw_eq_saved"), dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportSwInvoluteCurve_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("gear.btn.sw_crv"),
                Filter = "SolidWorks XYZ Curve (*.sldcrv;*.txt)|*.sldcrv;*.txt",
                DefaultExt = ".sldcrv",
                FileName = $"Involute_m{_lastM:0.##}_z{_lastZ1}_x{_lastX1:0.###}.sldcrv"
            };
            if (dlg.ShowDialog(this) != true) return;

            // Exact shifted involute flank from max(rb, rf) to ra in millimeters (X Y Z)
            double m = _lastM;
            int z = _lastZ1;
            double x = _lastX1;
            double r = m * z / 2.0;
            double rb = r * CosAlpha;
            double ra = m * (z + 2.0 + 2.0 * x) / 2.0;
            double rf = m * (z - 2.5 + 2.0 * x) / 2.0;

            double rStart = Math.Max(rb, rf);
            double tStart = rStart > rb ? Math.Sqrt((rStart * rStart) / (rb * rb) - 1.0) : 0.0;
            double tEnd = ra > rb ? Math.Sqrt((ra * ra) / (rb * rb) - 1.0) : 0.0;

            // Half-tooth angular offset on base circle so tooth is symmetric around +X axis
            double psiB = (Math.PI + 4.0 * x * TanAlpha) / (2.0 * z) + InvAlpha;

            const int steps = 40;
            var sb = new StringBuilder();
            for (int i = 0; i <= steps; i++)
            {
                double t = tStart + (tEnd - tStart) * i / steps;
                double phi = t - Math.Atan(t);
                double rad = rb * Math.Sqrt(1.0 + t * t);
                double ang = psiB - phi;
                double px = rad * Math.Cos(ang);
                double py = rad * Math.Sin(ang);
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0:0.######}\t{1:0.######}\t0", px, py));
            }

            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(false));
            MessageBox.Show(this, string.Format(Loc.T("gear.export.sw_crv_saved"), dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportGearDxfZ1_Click(object sender, RoutedEventArgs e)
            => ExportGearDxfWheel(_lastM, _lastZ1, _lastX1, _lastDa1, _lastDf1);

        private void ExportGearDxfZ2_Click(object sender, RoutedEventArgs e)
            => ExportGearDxfWheel(_lastM, _lastZ2, _lastX2, _lastDa2, _lastDf2);

        private void ExportGearDxfWheel(double m, int z, double x, double da, double df)
        {
            var (bore, useKey, keyB, keyT2) = ReadHubInputs(
                GearBoreDiaBox, GearKeywayCheck, GearKeywayDimsPanel, GearKeywayBBox, GearKeywayT2Box, GearHubHintText, df);

            string hubSuffix = bore > 0.1
                ? (useKey ? $"_d{bore:0.#}_k{keyB:0.#}" : $"_d{bore:0.#}")
                : "";
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("gear.btn.dxf_z1"),
                Filter = "AutoCAD DXF (*.dxf)|*.dxf",
                DefaultExt = ".dxf",
                FileName = $"Gear_m{m:0.##}_z{z}_x{x:0.###}{hubSuffix}.dxf"
            };
            if (dlg.ShowDialog(this) != true) return;

            var doc = GearGeometryBuilder.BuildSpurGearDxf(
                m, z, x, da, df, bore, useKey, keyB, keyT2, includePitchCircle: true, involuteSegments: 14);
            SimpleDxfEngine.WriteDxf(dlg.FileName, doc);
            MessageBox.Show(this, string.Format(Loc.T("gear.export.dxf_saved"), dlg.FileName, z), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportSprocketDxfZ1_Click(object sender, RoutedEventArgs e)
            => ExportSprocketDxfWheel(_lastSprPitch, _lastSprRoller, _lastSprZ1, _lastSprDa1, _lastSprDf1);

        private void ExportSprocketDxfZ2_Click(object sender, RoutedEventArgs e)
            => ExportSprocketDxfWheel(_lastSprPitch, _lastSprRoller, _lastSprZ2, _lastSprDa2, _lastSprDf2);

        private void ExportSprocketDxfWheel(double pitchMm, double rollerDiaMm, int z, double da, double df)
        {
            var (bore, useKey, keyB, keyT2) = ReadHubInputs(
                SprBoreDiaBox, SprKeywayCheck, SprKeywayDimsPanel, SprKeywayBBox, SprKeywayT2Box, SprHubHintText, df);

            string hubSuffix = bore > 0.1
                ? (useKey ? $"_d{bore:0.#}_k{keyB:0.#}" : $"_d{bore:0.#}")
                : "";
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("gear.btn.dxf_z1"),
                Filter = "AutoCAD DXF (*.dxf)|*.dxf",
                DefaultExt = ".dxf",
                FileName = $"Sprocket_p{pitchMm:0.##}_z{z}{hubSuffix}.dxf"
            };
            if (dlg.ShowDialog(this) != true) return;

            var doc = GearGeometryBuilder.BuildSprocketDxf(
                pitchMm, rollerDiaMm, z, da, bore, useKey, keyB, keyT2, includePitchCircle: true);
            SimpleDxfEngine.WriteDxf(dlg.FileName, doc);
            MessageBox.Show(this, string.Format(Loc.T("gear.export.dxf_saved"), dlg.FileName, z), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CopySprocketResult_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(SprocketResultBox.Text))
                Clipboard.SetText(SprocketResultBox.Text);
        }
    }
}
