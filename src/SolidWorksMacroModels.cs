using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace ToolArmory
{
    public enum MacroKind
    {
        BuiltInProperties = 0,
        BuiltInRebuildSave = 1,
        BuiltInIsometricZoom = 2,
        BuiltInExportPdfStep = 3,
        BuiltInLaunchPrint = 4,
        BuiltInLaunchDxf = 5,
        BuiltInLaunchPropMerge = 6,
        BuiltInLaunchRenumber = 7,
        BuiltInLaunchDrwCheck = 8,
        BuiltInSheetMetalThickness = 9,
        ExternalSwMacro = 10,
        BuiltInReplaceSheetFormat = 11,
        BuiltInFindReplaceNotes = 12,
        BuiltInHideSketchesPlanes = 13,
        BuiltInImageQuality = 14,
        BuiltInMassAndBBox = 15,
        BuiltInMatesTool = 16,
        BuiltInComponentCount = 17,
        BuiltInDeleteEmptyFolders = 18,
        BuiltInInsertBlockCenter = 19,
        BuiltInHoleWizardEngrave = 20,
        BuiltInSavePreviousVersion = 21
    }

    public enum PropertyActionType
    {
        SetOrAdd = 0,
        Delete = 1,
        Rename = 2,
        SetIfEmpty = 3,
        MoveToConfigs = 4,
        MoveToCustom = 5
    }

    public enum PropertyScopeType
    {
        CustomOnly = 0,
        AllConfigurations = 1,
        BothCustomAndConfigs = 2,
        ActiveConfigurationOnly = 3
    }

    public enum MacroParamType
    {
        Text = 0,
        Number = 1,
        Boolean = 2,
        FilePath = 3,
        FolderPath = 4
    }

    public class MacroParameterItem : INotifyPropertyChanged
    {
        private string _name = "";
        private MacroParamType _paramType = MacroParamType.Text;
        private string _value = "";
        private string _description = "";

        public string Name
        {
            get => _name;
            set { if (_name != value) { _name = value; OnPropertyChanged(); } }
        }

        public MacroParamType ParamType
        {
            get => _paramType;
            set { if (_paramType != value) { _paramType = value; OnPropertyChanged(); } }
        }

        public string Value
        {
            get => _value;
            set { if (_value != value) { _value = value; OnPropertyChanged(); } }
        }

        public string Description
        {
            get => _description;
            set { if (_description != value) { _description = value; OnPropertyChanged(); } }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class MacroDefinition
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "";
        public string Category { get; set; } = "Custom";
        public string Description { get; set; } = "";
        public MacroKind Kind { get; set; } = MacroKind.ExternalSwMacro;
        public bool IsBuiltIn { get; set; }
        public string FilePath { get; set; } = "";
        public string ModuleName { get; set; } = "Main";
        public string ProcedureName { get; set; } = "main";
        public bool SupportsPrt { get; set; } = true;
        public bool SupportsAsm { get; set; } = true;
        public bool SupportsDrw { get; set; } = true;
        public bool PatchSwbConsts { get; set; } = true;
        public List<MacroParameterItem> Parameters { get; set; } = new();
        public DateTime InstalledAt { get; set; } = DateTime.UtcNow;

        public string ExtensionsBadge
        {
            get
            {
                if (Kind == MacroKind.BuiltInDeleteEmptyFolders) return "DIR";
                if (Kind == MacroKind.BuiltInInsertBlockCenter) return "LIVE • PRT/ASM";
                var list = new List<string>();
                if (SupportsPrt) list.Add("PRT");
                if (SupportsAsm) list.Add("ASM");
                if (SupportsDrw) list.Add("DRW");
                return list.Count > 0 ? string.Join(" / ", list) : "-";
            }
        }
    }

    public class PropertyRuleItem : INotifyPropertyChanged
    {
        private PropertyActionType _action = PropertyActionType.SetOrAdd;
        private PropertyScopeType _scope = PropertyScopeType.CustomOnly;
        private string _propertyName = "";
        private string _propertyValue = "";
        private bool _overwriteTarget;

        public PropertyActionType Action
        {
            get => _action;
            set { if (_action != value) { _action = value; OnPropertyChanged(); } }
        }

        public PropertyScopeType Scope
        {
            get => _scope;
            set { if (_scope != value) { _scope = value; OnPropertyChanged(); } }
        }

        public string PropertyName
        {
            get => _propertyName;
            set { if (_propertyName != value) { _propertyName = value; OnPropertyChanged(); } }
        }

        public string PropertyValue
        {
            get => _propertyValue;
            set { if (_propertyValue != value) { _propertyValue = value; OnPropertyChanged(); } }
        }

        // Migration conflict policy: false (default) keeps non-empty target values intact
        public bool OverwriteTarget
        {
            get => _overwriteTarget;
            set { if (_overwriteTarget != value) { _overwriteTarget = value; OnPropertyChanged(); } }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class PropertyDryRunEntry
    {
        public string FileName { get; set; } = "";
        public string FilePath { get; set; } = "";
        public string Scope { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public string BeforeValue { get; set; } = "";
        public string AfterValue { get; set; } = "";
        public string ActionLabel { get; set; } = "";
        public string Note { get; set; } = "";
        public bool IsWarning { get; set; }
    }

    public class PropertyRulePreset
    {
        public string Name { get; set; } = "";
        public bool IsBuiltIn { get; set; }
        public List<PropertyRuleItem> Rules { get; set; } = new();
    }

    public class MacroQueueItem : INotifyPropertyChanged
    {
        private bool _isSelected = true;
        private string _status = "";

        public int Index { get; set; }

        public bool IsSelected
        {
            get => _isSelected;
            set { if (_isSelected != value) { _isSelected = value; OnPropertyChanged(); } }
        }

        public string FileName { get; set; } = "";
        public string FilePath { get; set; } = "";
        public string FolderPath { get; set; } = "";
        public string DocTypeLabel { get; set; } = "";
        public BitmapSource FileIcon => SolidWorksThumbnailHelper.GetFileIcon(FilePath);

        public string Status
        {
            get => _status;
            set { if (_status != value) { _status = value; OnPropertyChanged(); } }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class BatchExportOptions
    {
        public string OutputFolder { get; set; } = "";
        public string Format { get; set; } = "PDF"; // PDF, STEP, IGES
        public bool OverwriteExisting { get; set; } = true;
    }

    public class SheetMetalReplaceOptions
    {
        public double? FilterOldThicknessMm { get; set; }
        public double? NewThicknessMm { get; set; }
        public double? NewBendRadiusMm { get; set; }
    }

    public class ReplaceSheetFormatOptions
    {
        public string TemplatePath { get; set; } = "";
        public bool AllSheets { get; set; } = true;
    }

    public class FindReplaceNotesOptions
    {
        public string FindText { get; set; } = "";
        public string ReplaceText { get; set; } = "";
        public bool MatchCase { get; set; } = false;
        public bool IncludeSheetFormat { get; set; } = true;
    }

    public class HideEntitiesOptions
    {
        public bool HideSketches { get; set; } = true;
        public bool HidePlanes { get; set; } = true;
        public bool HideAxesAndPoints { get; set; } = true;
    }

    public class ImageQualityOptions
    {
        // 0 = Fast/Draft (low), 1 = Balanced (medium), 2 = High
        public int PresetLevel { get; set; } = 0;
        public bool DisableSaveTessellation { get; set; } = true;
    }

    public class MassAndBBoxOptions
    {
        public bool WriteMass { get; set; } = true;
        public bool MassAsFormula { get; set; } = true;
        public string MassPropName { get; set; } = "Маса";
        public bool WriteBBox { get; set; } = true;
        public string BBoxPropName { get; set; } = "Габарити";
        public bool WriteSeparateDims { get; set; } = false;
        public string DimLPropName { get; set; } = "L";
        public string DimWPropName { get; set; } = "W";
        public string DimHPropName { get; set; } = "H";
    }

    public enum MatesActionMode
    {
        FixAll = 0,
        FloatAll = 1,
        DeleteBrokenMates = 2
    }

    public class MatesToolOptions
    {
        public MatesActionMode Mode { get; set; } = MatesActionMode.FixAll;
    }

    public class ComponentCountOptions
    {
        public string ExportCsvPath { get; set; } = "";
        public bool IncludeSubassemblies { get; set; } = false;
    }

    public class DeleteEmptyFoldersOptions
    {
        public string RootFolder { get; set; } = "";
        public bool IgnoreSwTempFiles { get; set; } = true;
        public bool PreviewOnly { get; set; } = false;
    }

    public class HoleWizardEngraveOptions
    {
        // 0 = New configuration (e.g. DXF_2mm): suppress Hole Wizard + create Ø2 mm sketch ONLY in that config
        // 1 = New configuration: suppress Hole Wizard ONLY in that config (no sketch)
        // 2 = Unsuppress (restore) Hole Wizard in active config & suppress TA_Engrave sketches
        public int Mode { get; set; } = 0;
        public string TargetConfigName { get; set; } = "DXF_2mm";
        public double TargetDiameterMm { get; set; } = 2.0;
        public string NameFilter { get; set; } = "";
        public bool MakeThroughCut { get; set; } = true;
        public bool ReturnToOriginalConfig { get; set; } = false;
    }

    public class SavePreviousVersionOptions
    {
        // 0 = Auto -1 release, 1 = Auto -2 releases, or explicit year >= 2020 (e.g. 2025, 2024, 2023, 2022)
        public int TargetVersionMode { get; set; } = 0;
        public string OutputFolder { get; set; } = "";
        public string Prefix { get; set; } = "";
        public string Suffix { get; set; } = "";
        public bool IncludeReferences { get; set; } = true;
        public bool IncludeToolbox { get; set; } = false;
        public bool PreserveSubfolders { get; set; } = true;
        public bool SkipExisting { get; set; } = true;
    }

    public class MacroRunOptions
    {
        public bool LaunchSwIfNotRunning { get; set; } = true;
        public bool SaveModifiedDocs { get; set; } = true;
        public bool CloseOpenedDocs { get; set; } = true;
        public bool SilentMode { get; set; } = true;
        public bool OverwritePropertyTargets { get; set; } = false;
        public bool CreateMissingOnMigration { get; set; } = false;
        public BatchExportOptions ExportOptions { get; set; } = new();
        public SheetMetalReplaceOptions SheetMetalOptions { get; set; } = new();
        public ReplaceSheetFormatOptions SheetFormatOptions { get; set; } = new();
        public FindReplaceNotesOptions FindReplaceOptions { get; set; } = new();
        public HideEntitiesOptions HideEntitiesOptions { get; set; } = new();
        public ImageQualityOptions ImageQualityOptions { get; set; } = new();
        public MassAndBBoxOptions MassBBoxOptions { get; set; } = new();
        public MatesToolOptions MatesOptions { get; set; } = new();
        public ComponentCountOptions ComponentCountOptions { get; set; } = new();
        public DeleteEmptyFoldersOptions DeleteEmptyFoldersOptions { get; set; } = new();
        public HoleWizardEngraveOptions HoleWizardOptions { get; set; } = new();
        public SavePreviousVersionOptions SavePrevVersionOptions { get; set; } = new();
    }
}
