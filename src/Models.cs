using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ToolArmory
{
    /// <summary>One wall niche. All sizes are stored in millimetres.</summary>
    public class Niche
    {
        public double WidthMm { get; set; }
        public double HeightMm { get; set; }
        public int Entrance { get; set; }
        public int NicheNo { get; set; } // number of the niche inside its entrance ("1)" in the list); shown as "entrance.no"
    }

    /// <summary>Unit of length shown to / entered by the user. Internally everything is millimetres.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum LengthUnit { Cm, Mm }

    /// <summary>Rounding mode for the drawing box size.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum BoxRounding { Nearest, Up, Down }

    /// <summary>Error whose text is written for the end user and can be shown as is.</summary>
    public class UserException : Exception
    {
        public UserException(string message) : base(message) { }
    }

    /// <summary>Program version (shown in the window title). Set in ToolArmory.csproj.</summary>
    public static class AppInfo
    {
        public const string Author = "Oleksandr Lypka";

        public static string VersionText
        {
            get
            {
                var info = typeof(AppInfo).Assembly
                    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                    ?.InformationalVersion;
                if (!string.IsNullOrEmpty(info))
                {
                    int plusIdx = info.IndexOf('+');
                    return plusIdx > 0 ? info.Substring(0, plusIdx) : info;
                }
                var v = typeof(AppInfo).Assembly.GetName().Version;
                return v == null ? "0.6-beta" : $"{v.Major}.{v.Minor}-beta";
            }
        }
    }

    public static class UnitHelper
    {
        public static string Name(LengthUnit unit) => Loc.T(unit == LengthUnit.Cm ? "unit.cm" : "unit.mm");

        /// <summary>Formats a length given in millimetres in the requested unit (no unit suffix).</summary>
        public static string Format(double mm, LengthUnit unit) =>
            (unit == LengthUnit.Cm ? mm / 10.0 : mm).ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>All tunable parameters. Change them here or in the UI, never inside the algorithm.</summary>
    public sealed class SwPropertyDictionary
    {
        public string Code { get; init; }
        public string Title { get; init; }
        public string Material { get; init; }
        public string Weight { get; init; }
        public string Author { get; init; }
        public string Checker { get; init; }
        public string Date { get; init; }
        public string Quantity { get; init; }
        public string TitleSynonym { get; init; }
        public string Format { get; init; }
        public string Section { get; init; }
        public string DocCode { get; init; }
        public string AuthorMigration { get; init; }
        public string Organization { get; init; }
        public string Litera { get; init; }

        public static SwPropertyDictionary Current => Get(SettingsStore.Load().SwPropertyLanguage);

        public static SwPropertyDictionary Get(AppLanguage lang) => lang switch
        {
            AppLanguage.En => new SwPropertyDictionary
            {
                Code = "PartNo",
                Title = "Description",
                Material = "Material",
                Weight = "Weight",
                Author = "DrawnBy",
                Checker = "CheckedBy",
                Date = "Date",
                Quantity = "Quantity",
                TitleSynonym = "Name",
                Format = "Format",
                Section = "Category",
                DocCode = "DocumentCode",
                AuthorMigration = "DrawnBy",
                Organization = "Company",
                Litera = "Revision"
            },
            AppLanguage.Pl => new SwPropertyDictionary
            {
                Code = "Oznaczenie",
                Title = "Nazwa",
                Material = "Materiał",
                Weight = "Masa",
                Author = "Opracował",
                Checker = "Sprawdził",
                Date = "Data",
                Quantity = "Ilość",
                TitleSynonym = "Tytuł",
                Format = "Format",
                Section = "Dział",
                DocCode = "Kod dokumentu",
                AuthorMigration = "Opracował",
                Organization = "Firma",
                Litera = "Rewizja"
            },
            _ => new SwPropertyDictionary
            {
                Code = "Позначення",
                Title = "Найменування",
                Material = "Матеріал",
                Weight = "Маса",
                Author = "Розробник",
                Checker = "Перевірив",
                Date = "Дата",
                Quantity = "Кількість",
                TitleSynonym = "Назва",
                Format = "Формат",
                Section = "Розділ",
                DocCode = "Код документа",
                AuthorMigration = "Розробив",
                Organization = "Організація",
                Litera = "Літера"
            }
        };
    }

    public class Settings
    {
        public LengthUnit InputUnit { get; set; } = LengthUnit.Cm;   // unit of niche sizes in the input text
        public LengthUnit ParamUnit { get; set; } = LengthUnit.Mm;   // unit of the parameter fields
        public LengthUnit DisplayUnit { get; set; } = LengthUnit.Cm; // unit of sizes in the result table / CSV
        public AppLanguage Language { get; set; } = AppLanguage.En; // interface language, English by default (an app preference, not part of a project)
        public AppTheme Theme { get; set; } = AppTheme.Light;       // UI theme (Light / Dark)
        public double StandardWorkdayHours { get; set; } = 8.0;     // Default workday duration (hours) for Work Calendar
        public AppLanguage SwPropertyLanguage { get; set; } = AppLanguage.Uk; // SolidWorks custom property names dictionary (UK / EN / PL)
        public bool SeparateTolerance { get; set; } = false;         // false = symmetric on all sides (default); true = separate W and H
        public BoxRounding BoxRounding { get; set; } = BoxRounding.Nearest; // rounding for the drawing box size

        public double GapMm { get; set; } = 5;            // box-to-niche gap per side (width / all sides)
        public double TrimMm { get; set; } = 60;          // nominal trim protrusion per side (width / all sides)
        public double TrimDiffWMm { get; set; } = 116.2; // trim width - box width (sheet metal bend offset)
        public double TrimDiffHMm { get; set; } = 117.8; // trim height - box height (sheet metal bend offset)
        public double MinLapMm { get; set; } = 25;        // minimal trim overlap on the wall (width / all sides)
        public double HatchDiffWMm { get; set; } = 131.6; // hatch width = trim width - HatchDiffWMm
        public double HatchDiffHMm { get; set; } = 131.2; // hatch height = trim height - HatchDiffHMm
        public double DepthMm { get; set; } = 80;         // box depth
        public double EarMm { get; set; } = 1;            // flat mounting tabs/ears protrusion per side (top, bottom, sides; 0 allowed, standard 1)

        // Height (top/bottom) parameters, used only when SeparateTolerance is true
        public double GapHMm { get; set; } = 5;
        public double TrimHMm { get; set; } = 60;
        public double MinLapHMm { get; set; } = 25;

        [JsonIgnore] public double EffGapHMm => SeparateTolerance ? GapHMm : GapMm;
        [JsonIgnore] public double EffTrimHMm => SeparateTolerance ? TrimHMm : TrimMm;
        [JsonIgnore] public double EffMinLapHMm => SeparateTolerance ? MinLapHMm : MinLapMm;

        /// <summary>Largest gap per side that the trim can still hide (width, height).</summary>
        [JsonIgnore] public double MaxGapWMm => Math.Round(TrimMm - MinLapMm, 2);
        [JsonIgnore] public double MaxGapHMm => Math.Round(EffTrimHMm - EffMinLapHMm, 2);
        [JsonIgnore] public double MaxGapMm => MaxGapWMm;

        /// <summary>
        /// Allowed size spread inside a group (width and height).
        /// Gap per side to box body = GapMm + EarMm + spread / 2, so spread &lt;= 2 * (MaxGap - (GapMm + EarMm)).
        /// </summary>
        [JsonIgnore] public double ToleranceWMm => Math.Round(2 * (MaxGapWMm - (GapMm + EarMm)), 1);
        [JsonIgnore] public double ToleranceHMm => Math.Round(2 * (MaxGapHMm - (EffGapHMm + EarMm)), 1);
        [JsonIgnore] public double ToleranceMm => ToleranceWMm;

        /// <summary>Whether identical boxes should be grouped together in the detailed niche list.</summary>
        public bool GroupNichesByBox { get; set; } = false;

        // First-run & QoL persisted state
        public bool HasShownInitialSettings { get; set; } = false;

        // System tray, Windows startup & deadline reminders
        public bool MinimizeToTray { get; set; } = true;
        public bool StartWithWindows { get; set; } = false;
        public bool DeadlineRemindersEnabled { get; set; } = true;
        public int DeadlineReminderDaysBefore { get; set; } = 1;

        // Manager mode (task JSON assignment)
        public bool ManagerModeEnabled { get; set; } = false;
        public string ManagerName { get; set; } = "";

        // SolidWorks batch macros auto-remembered last fields
        public int MacroExportFormatIndex { get; set; } = 0;
        public string MacroExportFolder { get; set; } = "";
        public bool MacroExportOverwrite { get; set; } = true;
        public string SmFilterOldThick { get; set; } = "";
        public string SmNewThick { get; set; } = "2.0";
        public string SmNewRadius { get; set; } = "2.0";
        public bool MacroWriteMass { get; set; } = true;
        public string MacroMassPropName { get; set; } = "";
        public bool MacroMassAsFormula { get; set; } = true;
        public bool MacroWriteBBox { get; set; } = true;
        public string MacroBBoxPropName { get; set; } = "";
        public bool MacroWriteSeparateDims { get; set; } = false;
        public string MacroDimLProp { get; set; } = "L";
        public string MacroDimWProp { get; set; } = "W";
        public string MacroDimHProp { get; set; } = "H";
        public string EmptyFoldersLastRoot { get; set; } = "";
        public bool EmptyFoldersIgnoreTemp { get; set; } = true;
        public bool EmptyFoldersPreviewOnly { get; set; } = true;

        // SolidWorks DXF Exporter QoL state
        public int SwDxfSourceMode { get; set; } = 0;
        public string SwDxfAssemblyPath { get; set; } = "";
        public string SwDxfSourceFolder { get; set; } = "";
        public bool SwDxfIncludeSubfolders { get; set; } = false;
        public string SwDxfOutputFolder { get; set; } = "";
        public bool SwDxfSkipExisting { get; set; } = true;
        public bool SwDxfSheetMetalOnly { get; set; } = true;
        public bool SwDxfLaunchIfNotRunning { get; set; } = true;
        public bool SwDxfIncludeBendLines { get; set; } = false;
        public bool SwDxfIncludeSketches { get; set; } = false;
        public bool SwDxfIncludeFormingTools { get; set; } = false;
        public bool SwDxfIncludeHiddenEdges { get; set; } = false;
        public bool SwDxfMergeCoplanarFaces { get; set; } = false;
        public bool SwDxfIncludeBoundingBox { get; set; } = false;
        public int SwDxfScanFilterMode { get; set; } = 0; // 0: All, 1: Without DXF, 2: Missing or newer than DXF
        public string SwDxfExcludeMask { get; set; } = "";
        public List<SavedDxfQueueItem> SwDxfQueue { get; set; } = new();

        // Tech calculators QoL state
        public int TechCalcLastTabIndex { get; set; } = 0;

        // Hole layout calculator QoL state
        public double HoleLengthMm { get; set; } = 493.2;
        public int HoleCount { get; set; } = 4;
        public double HoleEdgeLeftMm { get; set; } = 25.0;
        public double HoleEdgeRightMm { get; set; } = 25.0;
        public double HolePitchMm { get; set; } = 150.0;
        public double HoleDiameterMm { get; set; } = 8.5;
        public double HoleHeightMm { get; set; } = 8.5;
        public int HoleShapeIndex { get; set; } = 0; // 0: Circle, 1: Square, 2: Rect, 3: Slot, 4: Hex
        public int HoleModeIndex { get; set; } = 0;

        // SolidWorks pipeline printing QoL state
        public bool HasInitializedPrintPresets { get; set; } = false;
        public List<PrintPreset> PrintPresets { get; set; } = new();
        public string PrintLastFolder { get; set; } = "";
        public string PrintPdfOutputFolder { get; set; } = "";
        public int PrintPdfOutputMode { get; set; } = 0; // 0: Subfolder \PDF, 1: Next to drawing, 2: Custom folder
        public bool PrintPdfPreserveSubfolders { get; set; } = true;
        public bool HasConfiguredPdfMode { get; set; } = false;
        public bool PrintIncludePdfInFolder { get; set; } = true;
        public int PrintFolderFileMode { get; set; } = 0; // 0: All, 1: SLDDRW only, 2: PDF only, 3: Dedup PDF, 4: Dedup SLDDRW
        public string PrintExcludeMask { get; set; } = "";
        public bool PrintIncludeSubfolders { get; set; } = false;
        public List<SavedPrintQueueItem> PrintQueue { get; set; } = new();

        // Blank sheet / plotter paper print dialog persisted state
        public string BlankSheetPrinterName { get; set; } = "";
        public int BlankSheetFormatIndex { get; set; } = 3; // 0: A4, 1: A3, 2: A2, 3: A1, 4: A0, 5: Custom
        public bool BlankSheetLandscape { get; set; } = false; // Portrait default (594mm fits 610mm roll for A1)
        public int BlankSheetModeIndex { get; set; } = 0; // 0: Micro corner marks, 1: Thin border, 2: 10mm grid, 3: Strictly blank
        public double BlankSheetCustomWMm { get; set; } = 610.0;
        public double BlankSheetCustomHMm { get; set; } = 1000.0;
        public int BlankSheetCopies { get; set; } = 1;
        public string BlankSheetPaperSource { get; set; } = "Auto";

        // Gear & Sprocket hub bore / DIN 6885 keyway persisted state
        public double GearBoreDiaMm { get; set; } = 16.0;
        public bool GearIncludeKeyway { get; set; } = true;
        public double SprocketBoreDiaMm { get; set; } = 20.0;
        public bool SprocketIncludeKeyway { get; set; } = true;

        // Scale calculator QoL state
        public double ScaleWrittenMm { get; set; } = 1000.0;
        public double ScaleMeasuredMm { get; set; } = 50.0;

        // Seal / Gasket length calculator persisted state
        public int SealModeIndex { get; set; } = 0;
        public double SealWidthMm { get; set; } = 624.0;
        public double SealHeightMm { get; set; } = 1728.0;
        public double SealStripWidthMm { get; set; } = 15.0;
        public double SealR1Mm { get; set; } = 5.0;
        public double SealR2Mm { get; set; } = 5.0;
        public double SealR3Mm { get; set; } = 10.0;
        public double SealR4Mm { get; set; } = 10.0;
        public int SealReserveMode { get; set; } = 0; // 0 = Percent (%), 1 = Fixed size (mm)
        public double SealReservePct { get; set; } = 2.0;
        public double SealReserveMm { get; set; } = 50.0;

        // K-Factor calculator persisted state
        public int KFactorMaterialIndex { get; set; } = 0;
        public double KFactorThicknessMm { get; set; } = 0.8;
        public double KFactorRadiusMm { get; set; } = 1.7;
        public double KFactorAngleDeg { get; set; } = 90.0;
        public double KFactorValue { get; set; } = 0.38;
        public string KFactorLastDieId { get; set; } = "";

        // Bending simulator persisted state
        public string BendSimLastPressId { get; set; } = "";
        public string BendSimLastPunchId { get; set; } = "";
        public string BendSimLastDieId { get; set; } = "";
        public double BendSimThicknessMm { get; set; } = 1.5;
        public double BendSimBendLengthMm { get; set; } = 1000.0;
        public double BendSimTensileMpa { get; set; } = 400.0;

        // Thread & Engineering Reference persisted state
        public int ThreadRefLastTabIndex { get; set; } = 0;
        public string ThreadRefLastSearch { get; set; } = "";

        // AI DXF Studio persisted state
        public string DxfStudioLastSaveFolder { get; set; } = "";

        // Fast DXF Fixer persisted state
        public string DxfFixLastFolder { get; set; } = "";
        public double DxfFixStitchTolMm { get; set; } = 0.25;
        public double DxfFixMicroTolMm { get; set; } = 0.05;
        public double DxfFixDupTolMm { get; set; } = 0.02;
        public double DxfFixTrimOvershootMm { get; set; } = 1.0;
        public bool DxfFixStitchOpen { get; set; } = true;
        public bool DxfFixRemoveDuplicates { get; set; } = true;
        public bool DxfFixRemoveMicro { get; set; } = true;
        public bool DxfFixTrimOvershoots { get; set; } = true;
        public bool DxfFixRemoveTexts { get; set; } = false;
        public bool DxfFixMoveToOrigin { get; set; } = false;
        public double DxfFixHoleTargetDiaMm { get; set; } = 1.0;
        public double DxfFixHoleMaxDiaMm { get; set; } = 40.0;
        public string DxfFixHoleLayer { get; set; } = "GRAV";
        public bool DxfFixMergeCountersinks { get; set; } = true;

        // SolidWorks Hole Wizard Ø2mm new-configuration macro state
        public int MacroHoleWzdMode { get; set; } = 0;
        public string MacroHoleWzdConfigName { get; set; } = "DXF_2mm";
        public double MacroHoleWzdDiaMm { get; set; } = 2.0;
        public string MacroHoleWzdFilter { get; set; } = "";
        public bool MacroHoleWzdMakeCut { get; set; } = true;
        public bool MacroHoleWzdReturnOrig { get; set; } = false;
        public bool HasUpdatedHoleWzdDefault2mm { get; set; } = false;

        // SolidWorks batch property migration & preset seeding state
        public bool MacroPropOverwriteTarget { get; set; } = false;
        public bool MacroPropCreateMissing { get; set; } = false;
        public bool HasSeededEskdNormPreset { get; set; } = false;
        public bool HasSeededEskdInitPreset { get; set; } = false;

        // SolidWorks batch Save As Previous Version state
        public int MacroPrevVerMode { get; set; } = 0;
        public int MacroPrevVerFolderMode { get; set; } = 0; // 0: Auto subfolder \SW_<year>, 1: Custom folder
        public string MacroPrevVerFolder { get; set; } = "";
        public string MacroPrevVerPrefix { get; set; } = "";
        public string MacroPrevVerSuffix { get; set; } = "";
        public bool MacroPrevVerIncludeRefs { get; set; } = true;
        public bool MacroPrevVerIncludeToolbox { get; set; } = false;
        public bool MacroPrevVerPreserveSub { get; set; } = true;
        public bool MacroPrevVerSkipExisting { get; set; } = true;
        public bool MacroQueueIncludeSubfolders { get; set; } = true;

        // Stairs & Railing configurator persisted state
        public double StairsHeightMm { get; set; } = 2800.0;
        public double StairsRunMm { get; set; } = 3600.0;
        public double StairsWidthMm { get; set; } = 1000.0;
        public int StairsStepCount { get; set; } = 16;
        public double StairsOverhangMm { get; set; } = 30.0;
        public bool StairsTopFlush { get; set; } = true;
        public int StairsStringerCount { get; set; } = 2;
        public bool RailingSloped { get; set; } = false;
        public double RailingLengthMm { get; set; } = 3600.0;
        public double RailingAngleDeg { get; set; } = 35.0;

        // Wardrobe / Locker Cabinet configurator persisted state
        public double WardWidthMm { get; set; } = 800.0;
        public double WardHeightMm { get; set; } = 1800.0;
        public double WardDepthMm { get; set; } = 500.0;
        public double WardPlinthMm { get; set; } = 60.0;
        public double WardThickMm { get; set; } = 0.8;
        public double WardDoorThickMm { get; set; } = 0.0;
        public double WardShelfThickMm { get; set; } = 0.0;
        public double WardFlangeMm { get; set; } = 20.0;
        public int WardMaterialIndex { get; set; } = 0;
        public int WardSections { get; set; } = 2;
        public string WardCustomSectionWidths { get; set; } = "";
        public int WardLayoutMode { get; set; } = 0;
        public bool WardHasTopShelf { get; set; } = true;
        public double WardTopShelfDropMm { get; set; } = 280.0;
        public bool WardHasBottomShelf { get; set; } = true;
        public double WardBottomShelfLiftMm { get; set; } = 220.0;
        public int WardExtraShelves { get; set; } = 0;
        public string WardCustomShelfSpacings { get; set; } = "";
        public List<WardrobeCustomSection> WardCustomSections { get; set; } = new();
        public bool WardHasRod { get; set; } = true;
        public double WardRodDropMm { get; set; } = 70.0;
        public int WardHooksPerSection { get; set; } = 3;
        public double WardHookDropMm { get; set; } = 120.0;
        public int WardHookPlacement { get; set; } = 0;
        public bool WardHasVentilation { get; set; } = true;
        public double RailingHeightMm { get; set; } = 1000.0;
        public double RailingPostStepMm { get; set; } = 1100.0;
        public int RailingInfillMode { get; set; } = 0;
        public double RailingMaxGapMm { get; set; } = 110.0;
        public int RailingHorizRows { get; set; } = 3;
    }

    public class SavedPrintQueueItem
    {
        public string FilePath { get; set; } = "";
        public bool IsEnabled { get; set; } = true;
        public string PresetName { get; set; } = "Власний";
        public string PrinterName { get; set; } = "";
        public string PaperSize { get; set; } = "Auto";
        public string PaperSource { get; set; } = "Auto";
        public string Orientation { get; set; } = "Auto";
        public bool ScaleToFit { get; set; } = true;
        public int Copies { get; set; } = 1;
    }

    public class SavedDxfQueueItem
    {
        public string PartPath { get; set; } = "";
        public string PartName { get; set; } = "";
        public bool IsSelected { get; set; } = true;
        public string DxfPath { get; set; } = "";
    }

    public class PrintPreset
    {
        public string Name { get; set; } = "";
        public string PrinterName { get; set; } = "";
        public string PaperSize { get; set; } = "Auto";     // Auto, A4, A3, A2, A1, A0, Letter
        public string PaperSource { get; set; } = "Auto";   // Auto, Roll, Sheet / Tray
        public string Orientation { get; set; } = "Auto";   // Auto, Landscape, Portrait
        public bool ScaleToFit { get; set; } = true;
        public int Copies { get; set; } = 1;
    }

    /// <summary>A set of niches that share one box size.</summary>
    public class NicheGroup
    {
        public List<Niche> Niches { get; set; } = new();
        public double MinW, MaxW, MinH, MaxH;
        public double BoxW, BoxH, TrimW, TrimH;
        public double HatchW, HatchH;
        public double DepthMm;
        public double MaxGapMm, LapMm;

        public void Compute(Settings s)
        {
            MinW = Niches.Min(n => n.WidthMm);  MaxW = Niches.Max(n => n.WidthMm);
            MinH = Niches.Min(n => n.HeightMm); MaxH = Niches.Max(n => n.HeightMm);

            double nominalBoxW = MinW - 2 * (s.GapMm + s.EarMm);
            double nominalBoxH = MinH - 2 * (s.EffGapHMm + s.EarMm);

            TrimW = Math.Round(nominalBoxW + 2 * s.TrimMm, 1);
            TrimH = Math.Round(nominalBoxH + 2 * s.EffTrimHMm, 1);

            BoxW = Math.Round(TrimW - s.TrimDiffWMm, 1);
            BoxH = Math.Round(TrimH - s.TrimDiffHMm, 1);

            HatchW = Math.Round(TrimW - s.HatchDiffWMm, 1);
            HatchH = Math.Round(TrimH - s.HatchDiffHMm, 1);

            DepthMm = s.DepthMm;

            double gapW = (MaxW - BoxW) / 2.0;
            double gapH = (MaxH - BoxH) / 2.0;
            MaxGapMm = Math.Round(Math.Max(gapW, gapH), 1);

            double lapW = (TrimW - MaxW) / 2.0;
            double lapH = (TrimH - MaxH) / 2.0;
            LapMm = Math.Round(Math.Min(lapW, lapH), 1);
        }
    }

    /// <summary>Saved project file: the raw input text plus the settings.</summary>
    public class ProjectData
    {
        public string InputText { get; set; } = "";
        public Settings Settings { get; set; } = new();
        public Dictionary<string, string> Notes { get; set; } = new();
    }

    /// <summary>One display row of the result table.</summary>
    public class GroupRow : INotifyPropertyChanged
    {
        public int No { get; set; }
        public int Count { get; set; }
        public string Niche { get; set; }
        public string Box { get; set; }
        public string BoxDrawing { get; set; } // Rounded drawing size with depth, e.g. "852 × 768 × 80"
        public string WithTrim { get; set; }
        public string Hatch { get; set; }
        public string MaxGap { get; set; }
        public string Lap { get; set; }

        private string _note = "";
        public string Note
        {
            get => _note;
            set
            {
                if (_note != value)
                {
                    _note = value ?? "";
                    OnPropertyChanged();
                }
            }
        }
        public string Composition { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>One item in the ordered niche-by-niche specification.</summary>
    public class NicheDetailRow : INotifyPropertyChanged
    {
        public string Id { get; set; }        // "(1.1)"
        public int Entrance { get; set; }
        public int NicheNo { get; set; }
        public string Niche { get; set; }     // "84 × 89"
        public string Box { get; set; }       // "70.8 × 102.5"
        public string BoxDrawing { get; set; } // "708 × 1025 × 80"
        public string WithTrim { get; set; }  // "82.8 × 114.5"
        public string Hatch { get; set; }     // "69.6 × 101.4"
        public string GroupName { get; set; } // "Group 1"
        public int GroupNo { get; set; }      // 1

        private string _note = "";
        public string Note
        {
            get => _note;
            set
            {
                if (_note != value)
                {
                    _note = value ?? "";
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>Parses text pasted from the customer document.</summary>
    public static class NicheParser
    {
        // "84 x 89", "87 x105", "- 91x85" (Latin x, Cyrillic x, or multiplication sign)
        private static readonly Regex SizeRx = new(@"(\d+(?:[.,]\d+)?)\s*[xXхХ×]\s*(\d+(?:[.,]\d+)?)");
        // Entrance switch marker (e.g. "(2 entrance)" / "Entrance 2" or localized UK/PL equivalents)
        private static readonly Regex EntranceRx = new(@"(\d+)\s*(?:під|entr|klatk)|(?:під|entr|klatk)\S*\s*(\d+)", RegexOptions.IgnoreCase);
        // Niche number at the start of a line: "1)", "12.", "3 )" (but not "84.5 x 89")
        private static readonly Regex NumberRx = new(@"^\s*(\d+)\s*[\).](?!\d)");

        /// <summary>
        /// Input sizes are in <paramref name="unit"/>; the result is in millimetres.
        /// Non-empty lines that are neither a size nor an entrance header are added to <paramref name="skipped"/>.
        /// </summary>
        public static List<Niche> Parse(string text, LengthUnit unit, List<string> skipped = null)
        {
            var result = new List<Niche>();
            int entrance = 1;
            int ordinal = 0; // position of the niche inside the current entrance (used when the line has no "N)" number)
            foreach (var line in text.Split('\n'))
            {
                var size = SizeRx.Match(line);
                if (size.Success)
                {
                    ordinal++;
                    var num = NumberRx.Match(line);
                    result.Add(new Niche
                    {
                        WidthMm = ToMm(size.Groups[1].Value, unit),
                        HeightMm = ToMm(size.Groups[2].Value, unit),
                        Entrance = entrance,
                        NicheNo = num.Success && num.Index + num.Length <= size.Index ? int.Parse(num.Groups[1].Value) : ordinal,
                    });
                    continue;
                }
                var e = EntranceRx.Match(line);
                if (e.Success)
                {
                    entrance = int.Parse(e.Groups[1].Success ? e.Groups[1].Value : e.Groups[2].Value);
                    ordinal = 0;
                    continue;
                }
                if (skipped != null && !string.IsNullOrWhiteSpace(line)) skipped.Add(line.Trim());
            }
            return result;
        }

        private static double ToMm(string value, LengthUnit unit)
        {
            var raw = double.Parse(value.Replace(',', '.'), CultureInfo.InvariantCulture) * (unit == LengthUnit.Cm ? 10.0 : 1.0);
            return Math.Round(raw, 1);
        }
    }
}
