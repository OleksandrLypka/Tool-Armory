using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class SolidWorksMacroWindow : Window
    {
        public class EnumOption<T>
        {
            public T Value { get; set; }
            public string Label { get; set; }
        }

        private readonly List<MacroDefinition> _allMacros = new();
        private readonly List<PropertyRulePreset> _propPresets = new();
        private readonly List<BlockCenterPreset> _blockPresets = new();
        private readonly List<SheetFormatPreset> _sheetFmtPresets = new();
        private readonly List<FindReplaceNotesPreset> _findNotesPresets = new();
        private readonly ObservableCollection<MacroQueueItem> _queue = new();
        private readonly ObservableCollection<PropertyRuleItem> _propertyRules = new();
        private readonly ObservableCollection<MacroParameterItem> _extMacroParams = new();
        private bool _loadingExtMacro;
        private CancellationTokenSource _cts;
        private bool _isBusy;

        public SolidWorksMacroWindow()
        {
            InitializeComponent();

            ColPropAction.ItemsSource = new List<EnumOption<PropertyActionType>>
            {
                new() { Value = PropertyActionType.SetOrAdd, Label = Loc.T("swmacro.action.set") },
                new() { Value = PropertyActionType.SetIfEmpty, Label = Loc.T("swmacro.action.setifempty") },
                new() { Value = PropertyActionType.MoveToConfigs, Label = Loc.T("swmacro.action.movetoconfigs") },
                new() { Value = PropertyActionType.MoveToCustom, Label = Loc.T("swmacro.action.movetocustom") },
                new() { Value = PropertyActionType.Delete, Label = Loc.T("swmacro.action.delete") },
                new() { Value = PropertyActionType.Rename, Label = Loc.T("swmacro.action.rename") }
            };

            ColPropScope.ItemsSource = new List<EnumOption<PropertyScopeType>>
            {
                new() { Value = PropertyScopeType.CustomOnly, Label = Loc.T("swmacro.scope.custom") },
                new() { Value = PropertyScopeType.AllConfigurations, Label = Loc.T("swmacro.scope.configs") },
                new() { Value = PropertyScopeType.ActiveConfigurationOnly, Label = Loc.T("swmacro.scope.activeconfig") },
                new() { Value = PropertyScopeType.BothCustomAndConfigs, Label = Loc.T("swmacro.scope.both") }
            };

            ColExtParamType.ItemsSource = new List<EnumOption<MacroParamType>>
            {
                new() { Value = MacroParamType.Text, Label = Loc.T("swmacro.ext.type.text") },
                new() { Value = MacroParamType.Number, Label = Loc.T("swmacro.ext.type.number") },
                new() { Value = MacroParamType.Boolean, Label = Loc.T("swmacro.ext.type.bool") },
                new() { Value = MacroParamType.FilePath, Label = Loc.T("swmacro.ext.type.file") },
                new() { Value = MacroParamType.FolderPath, Label = Loc.T("swmacro.ext.type.folder") }
            };

            PropertyRulesGrid.ItemsSource = _propertyRules;
            ExtMacroParamsGrid.ItemsSource = _extMacroParams;
            QueueGrid.ItemsSource = _queue;
            QueueHelper.TrackSelectionChanges(_queue, nameof(MacroQueueItem.IsSelected), () =>
            {
                UpdateQueueSelectionCount();
                UpdatePrevVerTargetPreview();
            });
            ApplyFolderGrouping();
            ApplyQueueFilter();

            // Default starter rule and quick buttons from SW property dictionary (UK / EN / PL)
            var swDict = SwPropertyDictionary.Current;
            QuickMatBtn.Content = swDict.Material;
            QuickMatBtn.Tag = $"{swDict.Material}|\"SW-Material\"";
            QuickMassBtn.Content = swDict.Weight;
            QuickMassBtn.Tag = $"{swDict.Weight}|\"SW-Mass\"";
            QuickCodeBtn.Content = swDict.Code;
            QuickCodeBtn.Tag = $"{swDict.Code}|$PRP:\"SW-File Name\"";
            QuickTitleBtn.Content = swDict.Title;
            QuickTitleBtn.Tag = $"{swDict.Title}|$PRP:\"SW-File Name\"";
            QuickAuthorBtn.Content = swDict.Author;
            QuickAuthorBtn.Tag = $"{swDict.Author}|";
            QuickDateBtn.Content = swDict.Date;
            QuickDateBtn.Tag = $"{swDict.Date}|{{Date}}";
            MassPropNameBox.Text = swDict.Weight;

            _propertyRules.Add(new PropertyRuleItem
            {
                Action = PropertyActionType.SetOrAdd,
                Scope = PropertyScopeType.CustomOnly,
                PropertyName = swDict.Author,
                PropertyValue = ""
            });

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            ExportFolderBox.Text = Path.Combine(desktop, "Export");
            PrevVerFolderBox.Text = Path.Combine(desktop, "SW_PreviousVersion");

            LoadRememberedMacroFields(swDict);
            ReloadPropPresets();
            ReloadToolPresets();
            ReloadMacros();

            Closing += (_, _) => SaveRememberedMacroFields();
        }

        private void LoadRememberedMacroFields(SwPropertyDictionary swDict)
        {
            var s = SettingsStore.Load();
            ExportFormatCombo.SelectedIndex = Math.Clamp(s.MacroExportFormatIndex, 0, Math.Max(0, ExportFormatCombo.Items.Count - 1));
            if (!string.IsNullOrWhiteSpace(s.MacroExportFolder))
                ExportFolderBox.Text = s.MacroExportFolder;
            ExportOverwriteCheck.IsChecked = s.MacroExportOverwrite;

            SmFilterOldThickBox.Text = s.SmFilterOldThick ?? "";
            if (!string.IsNullOrWhiteSpace(s.SmNewThick)) SmNewThickBox.Text = s.SmNewThick;
            if (!string.IsNullOrWhiteSpace(s.SmNewRadius)) SmNewRadiusBox.Text = s.SmNewRadius;

            WriteMassCheck.IsChecked = s.MacroWriteMass;
            MassPropNameBox.Text = string.IsNullOrWhiteSpace(s.MacroMassPropName) ? swDict.Weight : s.MacroMassPropName;
            MassAsFormulaCheck.IsChecked = s.MacroMassAsFormula;
            WriteBBoxCheck.IsChecked = s.MacroWriteBBox;
            if (!string.IsNullOrWhiteSpace(s.MacroBBoxPropName)) BBoxPropNameBox.Text = s.MacroBBoxPropName;
            WriteSeparateDimsCheck.IsChecked = s.MacroWriteSeparateDims;
            if (!string.IsNullOrWhiteSpace(s.MacroDimLProp)) DimLPropBox.Text = s.MacroDimLProp;
            if (!string.IsNullOrWhiteSpace(s.MacroDimWProp)) DimWPropBox.Text = s.MacroDimWProp;
            if (!string.IsNullOrWhiteSpace(s.MacroDimHProp)) DimHPropBox.Text = s.MacroDimHProp;

            EmptyFoldersPathBox.Text = s.EmptyFoldersLastRoot ?? "";
            EmptyFoldersTempCheck.IsChecked = s.EmptyFoldersIgnoreTemp;
            EmptyFoldersPreviewCheck.IsChecked = s.EmptyFoldersPreviewOnly;

            // One-time upgrade of legacy DXF_1mm / 1.0 mm default to DXF_2mm / 2.0 mm
            string hwCfg = string.IsNullOrWhiteSpace(s.MacroHoleWzdConfigName) ? "DXF_2mm" : s.MacroHoleWzdConfigName;
            double hwDiaInit = s.MacroHoleWzdDiaMm > 0 ? s.MacroHoleWzdDiaMm : 2.0;
            if (!s.HasUpdatedHoleWzdDefault2mm)
            {
                if (string.Equals(hwCfg, "DXF_1mm", StringComparison.OrdinalIgnoreCase) && Math.Abs(hwDiaInit - 1.0) < 1e-6)
                {
                    hwCfg = "DXF_2mm";
                    hwDiaInit = 2.0;
                }
                string finalCfg = hwCfg;
                double finalDia = hwDiaInit;
                SettingsStore.Update(st =>
                {
                    st.MacroHoleWzdConfigName = finalCfg;
                    st.MacroHoleWzdDiaMm = finalDia;
                    st.HasUpdatedHoleWzdDefault2mm = true;
                });
            }

            HoleWzdModeCombo.SelectedIndex = Math.Clamp(s.MacroHoleWzdMode, 0, 2);
            HoleWzdConfigNameBox.Text = hwCfg;
            HoleWzdDiaBox.Text = hwDiaInit.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            HoleWzdFilterBox.Text = s.MacroHoleWzdFilter ?? "";
            HoleWzdCutCheck.IsChecked = s.MacroHoleWzdMakeCut;
            HoleWzdReturnOrigCheck.IsChecked = s.MacroHoleWzdReturnOrig;
            PropOverwriteTargetCheck.IsChecked = s.MacroPropOverwriteTarget;
            PropCreateMissingCheck.IsChecked = s.MacroPropCreateMissing;

            SelectPrevVerModeCombo(s.MacroPrevVerMode);
            PrevVerFolderModeCombo.SelectedIndex = Math.Clamp(s.MacroPrevVerFolderMode, 0, 1);
            if (!string.IsNullOrWhiteSpace(s.MacroPrevVerFolder))
                PrevVerFolderBox.Text = s.MacroPrevVerFolder;
            PrevVerPrefixBox.Text = s.MacroPrevVerPrefix ?? "";
            PrevVerSuffixBox.Text = s.MacroPrevVerSuffix ?? "";
            PrevVerRefsCheck.IsChecked = s.MacroPrevVerIncludeRefs;
            PrevVerToolboxCheck.IsChecked = s.MacroPrevVerIncludeToolbox;
            PrevVerPreserveSubCheck.IsChecked = s.MacroPrevVerPreserveSub;
            PrevVerSkipExistingCheck.IsChecked = s.MacroPrevVerSkipExisting;
            QueueSubfoldersCheck.IsChecked = s.MacroQueueIncludeSubfolders;
            UpdatePrevVerTargetPreview();
        }

        private void SelectPrevVerModeCombo(int modeOrYear)
        {
            string tagStr = modeOrYear.ToString(System.Globalization.CultureInfo.InvariantCulture);
            for (int i = 0; i < PrevVerTargetCombo.Items.Count; i++)
            {
                if (PrevVerTargetCombo.Items[i] is ComboBoxItem cbi &&
                    string.Equals(cbi.Tag as string, tagStr, StringComparison.Ordinal))
                {
                    PrevVerTargetCombo.SelectedIndex = i;
                    return;
                }
            }
            PrevVerTargetCombo.SelectedIndex = 0;
        }

        private int ReadPrevVerModeCombo()
        {
            if (PrevVerTargetCombo.SelectedItem is ComboBoxItem cbi &&
                int.TryParse(cbi.Tag as string, out int val))
                return val;
            return 0;
        }

        private void SaveRememberedMacroFields()
        {
            SettingsStore.Update(s =>
            {
                s.MacroExportFormatIndex = Math.Max(0, ExportFormatCombo.SelectedIndex);
                s.MacroExportFolder = ExportFolderBox.Text?.Trim() ?? "";
                s.MacroExportOverwrite = ExportOverwriteCheck.IsChecked == true;

                s.SmFilterOldThick = SmFilterOldThickBox.Text?.Trim() ?? "";
                s.SmNewThick = SmNewThickBox.Text?.Trim() ?? "2.0";
                s.SmNewRadius = SmNewRadiusBox.Text?.Trim() ?? "2.0";

                s.MacroWriteMass = WriteMassCheck.IsChecked == true;
                s.MacroMassPropName = MassPropNameBox.Text?.Trim() ?? "";
                s.MacroMassAsFormula = MassAsFormulaCheck.IsChecked == true;
                s.MacroWriteBBox = WriteBBoxCheck.IsChecked == true;
                s.MacroBBoxPropName = BBoxPropNameBox.Text?.Trim() ?? "";
                s.MacroWriteSeparateDims = WriteSeparateDimsCheck.IsChecked == true;
                s.MacroDimLProp = DimLPropBox.Text?.Trim() ?? "L";
                s.MacroDimWProp = DimWPropBox.Text?.Trim() ?? "W";
                s.MacroDimHProp = DimHPropBox.Text?.Trim() ?? "H";

                s.EmptyFoldersLastRoot = EmptyFoldersPathBox.Text?.Trim() ?? "";
                s.EmptyFoldersIgnoreTemp = EmptyFoldersTempCheck.IsChecked == true;
                s.EmptyFoldersPreviewOnly = EmptyFoldersPreviewCheck.IsChecked == true;

                s.MacroHoleWzdMode = Math.Max(0, HoleWzdModeCombo.SelectedIndex);
                s.MacroHoleWzdConfigName = string.IsNullOrWhiteSpace(HoleWzdConfigNameBox.Text) ? "DXF_2mm" : HoleWzdConfigNameBox.Text.Trim();
                s.MacroHoleWzdDiaMm = double.TryParse((HoleWzdDiaBox.Text ?? "").Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double hwd) && hwd > 0 ? hwd : 2.0;
                s.MacroHoleWzdFilter = HoleWzdFilterBox.Text?.Trim() ?? "";
                s.MacroHoleWzdMakeCut = HoleWzdCutCheck.IsChecked == true;
                s.MacroHoleWzdReturnOrig = HoleWzdReturnOrigCheck.IsChecked == true;
                s.MacroPropOverwriteTarget = PropOverwriteTargetCheck.IsChecked == true;
                s.MacroPropCreateMissing = PropCreateMissingCheck.IsChecked == true;

                s.MacroPrevVerMode = ReadPrevVerModeCombo();
                s.MacroPrevVerFolderMode = Math.Clamp(PrevVerFolderModeCombo?.SelectedIndex ?? 0, 0, 1);
                s.MacroPrevVerFolder = PrevVerFolderBox.Text?.Trim() ?? "";
                s.MacroPrevVerPrefix = PrevVerPrefixBox.Text ?? "";
                s.MacroPrevVerSuffix = PrevVerSuffixBox.Text ?? "";
                s.MacroPrevVerIncludeRefs = PrevVerRefsCheck.IsChecked == true;
                s.MacroPrevVerIncludeToolbox = PrevVerToolboxCheck.IsChecked == true;
                s.MacroPrevVerPreserveSub = PrevVerPreserveSubCheck.IsChecked == true;
                s.MacroPrevVerSkipExisting = PrevVerSkipExistingCheck.IsChecked == true;
                s.MacroQueueIncludeSubfolders = QueueSubfoldersCheck?.IsChecked == true;
            });
        }

        private void ReloadToolPresets(string selectBlock = null, string selectSheetFmt = null, string selectFindNotes = null)
        {
            var data = MacroPresetsStore.Load();

            _blockPresets.Clear();
            _blockPresets.AddRange(data.BlockPresets);
            BlockPresetCombo.ItemsSource = null;
            BlockPresetCombo.ItemsSource = _blockPresets;
            if (_blockPresets.Count > 0)
            {
                BlockPresetCombo.SelectedItem = !string.IsNullOrWhiteSpace(selectBlock)
                    ? _blockPresets.FirstOrDefault(p => p.Name.Equals(selectBlock, StringComparison.OrdinalIgnoreCase)) ?? _blockPresets[0]
                    : _blockPresets[0];
            }

            _sheetFmtPresets.Clear();
            _sheetFmtPresets.AddRange(data.SheetFormatPresets);
            SheetFmtPresetCombo.ItemsSource = null;
            SheetFmtPresetCombo.ItemsSource = _sheetFmtPresets;
            if (_sheetFmtPresets.Count > 0)
            {
                SheetFmtPresetCombo.SelectedItem = !string.IsNullOrWhiteSpace(selectSheetFmt)
                    ? _sheetFmtPresets.FirstOrDefault(p => p.Name.Equals(selectSheetFmt, StringComparison.OrdinalIgnoreCase)) ?? _sheetFmtPresets[0]
                    : _sheetFmtPresets[0];
            }

            _findNotesPresets.Clear();
            _findNotesPresets.AddRange(data.FindReplacePresets);
            FindNotesPresetCombo.ItemsSource = null;
            FindNotesPresetCombo.ItemsSource = _findNotesPresets;
            if (_findNotesPresets.Count > 0)
            {
                FindNotesPresetCombo.SelectedItem = !string.IsNullOrWhiteSpace(selectFindNotes)
                    ? _findNotesPresets.FirstOrDefault(p => p.Name.Equals(selectFindNotes, StringComparison.OrdinalIgnoreCase)) ?? _findNotesPresets[0]
                    : _findNotesPresets[0];
            }
        }

        private void ReloadMacros(string selectId = null)
        {
            _allMacros.Clear();
            _allMacros.AddRange(SolidWorksMacroStore.GetAllMacros());
            ApplyMacroFilter(selectId);
        }

        private void ApplyMacroFilter(string selectId = null)
        {
            string q = MacroSearchBox.Text?.Trim() ?? "";
            var filtered = string.IsNullOrEmpty(q)
                ? _allMacros.ToList()
                : _allMacros.Where(m =>
                    (m.Name?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (m.Category?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (m.Description?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();

            MacroListBox.ItemsSource = null;
            MacroListBox.ItemsSource = filtered;
            if (filtered.Count > 0)
            {
                var target = !string.IsNullOrEmpty(selectId)
                    ? filtered.FirstOrDefault(m => m.Id == selectId) ?? filtered[0]
                    : filtered[0];
                MacroListBox.SelectedItem = target;
            }
        }

        private void MacroSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyMacroFilter((MacroListBox.SelectedItem as MacroDefinition)?.Id);
        }

        private void MacroListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var macro = MacroListBox.SelectedItem as MacroDefinition;
            if (macro == null) return;

            SelectedMacroTitle.Text = macro.Name;
            SelectedMacroDesc.Text = macro.Description;
            SelectedMacroBadge.Text = macro.IsBuiltIn
                ? $"{Loc.T("swmacro.badge.builtin")} • {macro.ExtensionsBadge}"
                : $"SWP • {macro.ExtensionsBadge}";

            DeleteMacroButton.IsEnabled = !macro.IsBuiltIn;

            PropertiesConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInProperties ? Visibility.Visible : Visibility.Collapsed;
            ExportConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInExportPdfStep ? Visibility.Visible : Visibility.Collapsed;
            SavePrevVerConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInSavePreviousVersion ? Visibility.Visible : Visibility.Collapsed;
            SheetMetalConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInSheetMetalThickness ? Visibility.Visible : Visibility.Collapsed;
            SheetFormatConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInReplaceSheetFormat ? Visibility.Visible : Visibility.Collapsed;
            FindNotesConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInFindReplaceNotes ? Visibility.Visible : Visibility.Collapsed;
            HideEntitiesConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInHideSketchesPlanes ? Visibility.Visible : Visibility.Collapsed;
            ImageQualityConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInImageQuality ? Visibility.Visible : Visibility.Collapsed;
            MassBBoxConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInMassAndBBox ? Visibility.Visible : Visibility.Collapsed;
            MatesConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInMatesTool ? Visibility.Visible : Visibility.Collapsed;
            CompCountConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInComponentCount ? Visibility.Visible : Visibility.Collapsed;
            EmptyFoldersConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInDeleteEmptyFolders ? Visibility.Visible : Visibility.Collapsed;
            InsertBlockConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInInsertBlockCenter ? Visibility.Visible : Visibility.Collapsed;
            HoleWizardConfigPanel.Visibility = macro.Kind == MacroKind.BuiltInHoleWizardEngrave ? Visibility.Visible : Visibility.Collapsed;
            ExternalMacroPanel.Visibility = macro.Kind == MacroKind.ExternalSwMacro ? Visibility.Visible : Visibility.Collapsed;

            bool isDedicatedLauncher = macro.Kind == MacroKind.BuiltInLaunchPrint
                || macro.Kind == MacroKind.BuiltInLaunchDxf
                || macro.Kind == MacroKind.BuiltInLaunchPropMerge
                || macro.Kind == MacroKind.BuiltInLaunchRenumber
                || macro.Kind == MacroKind.BuiltInLaunchDrwCheck;
            DedicatedLauncherPanel.Visibility = isDedicatedLauncher ? Visibility.Visible : Visibility.Collapsed;
            RunButton.IsEnabled = !_isBusy && !isDedicatedLauncher;

            if (macro.Kind == MacroKind.BuiltInLaunchPrint)
                LaunchDedicatedToolButton.Content = Loc.T("btn.sw.print");
            else if (macro.Kind == MacroKind.BuiltInLaunchDxf)
                LaunchDedicatedToolButton.Content = Loc.T("btn.sw.dxf");
            else if (macro.Kind == MacroKind.BuiltInLaunchPropMerge)
                LaunchDedicatedToolButton.Content = Loc.T("swmacro.props.merge");
            else if (macro.Kind == MacroKind.BuiltInLaunchRenumber)
                LaunchDedicatedToolButton.Content = Loc.T("win.renum.title");
            else if (macro.Kind == MacroKind.BuiltInLaunchDrwCheck)
                LaunchDedicatedToolButton.Content = Loc.T("win.drwcheck.title");

            if (macro.Kind == MacroKind.ExternalSwMacro)
            {
                _loadingExtMacro = true;
                try
                {
                    ExtMacroPathBox.Text = macro.FilePath ?? "";
                    ExtMacroModuleBox.Text = macro.ModuleName ?? "Main";
                    ExtMacroProcBox.Text = macro.ProcedureName ?? "main";
                    ExtMacroPrtCheck.IsChecked = macro.SupportsPrt;
                    ExtMacroAsmCheck.IsChecked = macro.SupportsAsm;
                    ExtMacroDrwCheck.IsChecked = macro.SupportsDrw;
                    ExtMacroPatchSwbCheck.IsChecked = macro.PatchSwbConsts;

                    _extMacroParams.Clear();
                    foreach (var p in macro.Parameters ?? new List<MacroParameterItem>())
                        _extMacroParams.Add(p);
                }
                finally
                {
                    _loadingExtMacro = false;
                }
            }
        }

        private void InstallMacro_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new InstallMacroWindow { Owner = this };
            if (dlg.ShowDialog() == true && dlg.InstalledMacro != null)
            {
                ReloadMacros(dlg.InstalledMacro.Id);
                AppendLog($"[INFO] Installed macro: {dlg.InstalledMacro.Name}");
            }
        }

        private void DeleteMacro_Click(object sender, RoutedEventArgs e)
        {
            var macro = MacroListBox.SelectedItem as MacroDefinition;
            if (macro == null || macro.IsBuiltIn) return;

            var res = MessageBox.Show(
                this,
                string.Format(Loc.T("swmacro.confirm.delete"), macro.Name),
                Title,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (res != MessageBoxResult.Yes) return;

            SolidWorksMacroStore.DeleteInstalledMacro(macro.Id);
            ReloadMacros();
        }

        private void OpenMacrosFolder_Click(object sender, RoutedEventArgs e)
        {
            Directory.CreateDirectory(SolidWorksMacroStore.MacrosDirectory);
            Process.Start(new ProcessStartInfo
            {
                FileName = SolidWorksMacroStore.MacrosDirectory,
                UseShellExecute = true
            });
        }

        private void MacroListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var macro = MacroListBox.SelectedItem as MacroDefinition;
            if (macro == null) return;
            bool isDedicated = macro.Kind == MacroKind.BuiltInLaunchPrint
                || macro.Kind == MacroKind.BuiltInLaunchDxf
                || macro.Kind == MacroKind.BuiltInLaunchPropMerge
                || macro.Kind == MacroKind.BuiltInLaunchRenumber
                || macro.Kind == MacroKind.BuiltInLaunchDrwCheck;
            if (isDedicated)
                LaunchDedicatedTool_Click(sender, e);
        }

        private void LaunchDedicatedTool_Click(object sender, RoutedEventArgs e)
        {
            var macro = MacroListBox.SelectedItem as MacroDefinition;
            if (macro == null) return;

            string queueFolder = _queue.FirstOrDefault()?.FolderPath;
            if (macro.Kind == MacroKind.BuiltInLaunchPrint)
                WindowManager.ShowOrFocus<SolidWorksPrintWindow>();
            else if (macro.Kind == MacroKind.BuiltInLaunchDxf)
                WindowManager.ShowOrFocus<SolidWorksDxfExportWindow>();
            else if (macro.Kind == MacroKind.BuiltInLaunchPropMerge)
                OpenPropMerge_Click(sender, e);
            else if (macro.Kind == MacroKind.BuiltInLaunchRenumber)
                WindowManager.ShowOrReplace(() => new BatchRenumberWindow(queueFolder));
            else if (macro.Kind == MacroKind.BuiltInLaunchDrwCheck)
                WindowManager.ShowOrReplace(() => new DrawingCoverageWindow(queueFolder));
        }

        private void OpenPropMerge_Click(object sender, RoutedEventArgs e)
        {
            var selected = _queue.Where(x => x.IsSelected).ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.err.noqueue"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            new PropertyConflictWindow(selected, LaunchSwCheck.IsChecked == true) { Owner = this }.ShowDialog();
        }

        #region Property Rules

        private void AddPropertyRule_Click(object sender, RoutedEventArgs e)
        {
            _propertyRules.Add(new PropertyRuleItem());
        }

        private void RemovePropertyRule_Click(object sender, RoutedEventArgs e)
        {
            if (PropertyRulesGrid.SelectedItem is PropertyRuleItem item)
                _propertyRules.Remove(item);
            else if (_propertyRules.Count > 0)
                _propertyRules.RemoveAt(_propertyRules.Count - 1);
        }

        private void QuickProp_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string tag) return;
            var parts = tag.Split('|');
            string name = parts[0];
            string val = parts.Length > 1 ? parts[1] : "";

            _propertyRules.Add(new PropertyRuleItem
            {
                Action = PropertyActionType.SetOrAdd,
                Scope = PropertyScopeType.CustomOnly,
                PropertyName = name,
                PropertyValue = val
            });
        }

        private void ReloadPropPresets(string selectName = null)
        {
            _propPresets.Clear();
            _propPresets.AddRange(SolidWorksMacroStore.GetAllPropertyPresets());
            PropPresetCombo.ItemsSource = null;
            PropPresetCombo.ItemsSource = _propPresets;
            if (_propPresets.Count > 0)
            {
                var target = !string.IsNullOrWhiteSpace(selectName)
                    ? _propPresets.FirstOrDefault(p => p.Name.Equals(selectName, StringComparison.OrdinalIgnoreCase)) ?? _propPresets[0]
                    : _propPresets[0];
                PropPresetCombo.SelectedItem = target;
            }
        }

        private List<PropertyRuleItem> CloneCurrentPropertyRules() =>
            _propertyRules.Select(r => new PropertyRuleItem
            {
                Action = r.Action,
                Scope = r.Scope,
                PropertyName = r.PropertyName ?? "",
                PropertyValue = r.PropertyValue ?? "",
                OverwriteTarget = r.OverwriteTarget
            }).ToList();

        private void LoadRulesIntoGrid(IEnumerable<PropertyRuleItem> rules)
        {
            _propertyRules.Clear();
            foreach (var r in rules ?? Enumerable.Empty<PropertyRuleItem>())
            {
                _propertyRules.Add(new PropertyRuleItem
                {
                    Action = r.Action,
                    Scope = r.Scope,
                    PropertyName = r.PropertyName ?? "",
                    PropertyValue = r.PropertyValue ?? "",
                    OverwriteTarget = r.OverwriteTarget
                });
            }
        }

        private void ApplyPropPreset_Click(object sender, RoutedEventArgs e)
        {
            var preset = PropPresetCombo.SelectedItem as PropertyRulePreset
                ?? _propPresets.FirstOrDefault(p => p.Name.Equals(PropPresetCombo.Text?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (preset == null) return;

            LoadRulesIntoGrid(preset.Rules);
            AppendLog($"[INFO] Applied property preset: {preset.Name} ({preset.Rules.Count} rules)");
        }

        private void SavePropPreset_Click(object sender, RoutedEventArgs e)
        {
            string name = PropPresetCombo.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(this, Loc.T("swmacro.props.preset.noname"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_propertyRules.Count == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.err.norules"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var allPresets = SolidWorksMacroStore.LoadUserPropertyPresets();
            var existing = allPresets.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            var snapshot = CloneCurrentPropertyRules();
            if (existing != null)
            {
                existing.Rules = snapshot;
            }
            else
            {
                allPresets.Add(new PropertyRulePreset { Name = name, IsBuiltIn = false, Rules = snapshot });
            }

            SolidWorksMacroStore.SaveUserPropertyPresets(allPresets);
            ReloadPropPresets(name);
            AppendLog($"[INFO] Saved property preset: {name} ({snapshot.Count} rules)");
            MessageBox.Show(this, string.Format(Loc.T("swmacro.props.preset.saved"), name, snapshot.Count), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void DeletePropPreset_Click(object sender, RoutedEventArgs e)
        {
            var preset = PropPresetCombo.SelectedItem as PropertyRulePreset
                ?? _propPresets.FirstOrDefault(p => p.Name.Equals(PropPresetCombo.Text?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (preset == null) return;

            var allPresets = SolidWorksMacroStore.LoadUserPropertyPresets();
            allPresets.RemoveAll(p => p.Name.Equals(preset.Name, StringComparison.OrdinalIgnoreCase));
            SolidWorksMacroStore.SaveUserPropertyPresets(allPresets);
            ReloadPropPresets();
            AppendLog($"[INFO] Deleted property preset: {preset.Name}");
        }

        private void ResetPropPresets_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, Loc.T("cat.reset.confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            SolidWorksMacroStore.ResetPropertyPresetsToDefaults();
            ReloadPropPresets();
            AppendLog("[INFO] Reset property presets to factory defaults.");
        }

        private void ExportPropRulesJson_Click(object sender, RoutedEventArgs e)
        {
            if (_propertyRules.Count == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.err.norules"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string presetName = string.IsNullOrWhiteSpace(PropPresetCombo.Text)
                ? "PropertyRules"
                : PropPresetCombo.Text.Trim();
            string safeName = ProjectChecklistStore.SanitizeFileNamePart(presetName);

            var dlg = new SaveFileDialog
            {
                Title = Loc.T("swmacro.props.json.export"),
                Filter = Loc.T("swmacro.props.json.filter"),
                DefaultExt = ".taprops.json",
                FileName = $"{safeName}.taprops.json"
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                var pkg = new PropertyRulePreset
                {
                    Name = presetName,
                    IsBuiltIn = false,
                    Rules = CloneCurrentPropertyRules()
                };
                SolidWorksMacroStore.ExportPropertyPresetToFile(dlg.FileName, pkg);
                AppendLog($"[INFO] Exported {pkg.Rules.Count} property rule(s) to {dlg.FileName}");
                MessageBox.Show(this, string.Format(Loc.T("swmacro.props.json.exported"), pkg.Rules.Count, dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ImportPropRulesJson_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("swmacro.props.json.import"),
                Filter = Loc.T("swmacro.props.json.filter")
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                var imported = SolidWorksMacroStore.ImportPropertyPresetFromFile(dlg.FileName);
                LoadRulesIntoGrid(imported.Rules);
                PropPresetCombo.Text = imported.Name;
                AppendLog($"[INFO] Imported {imported.Rules.Count} property rule(s) from {dlg.FileName}");

                var saveAsk = MessageBox.Show(
                    this,
                    string.Format(Loc.T("swmacro.props.json.imported"), imported.Name, imported.Rules.Count),
                    Title, MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (saveAsk == MessageBoxResult.Yes)
                {
                    SavePropPreset_Click(sender, e);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ReadSampleProperties_Click(object sender, RoutedEventArgs e)
        {
            string samplePath = (QueueGrid.SelectedItem as MacroQueueItem)?.FilePath
                ?? _queue.FirstOrDefault()?.FilePath;

            if (string.IsNullOrWhiteSpace(samplePath))
            {
                var dlg = new OpenFileDialog
                {
                    Filter = "SolidWorks Files & Templates (*.sldprt;*.sldasm;*.slddrw;*.prtdot;*.asmdot;*.drwdot)|*.sldprt;*.sldasm;*.slddrw;*.prtdot;*.asmdot;*.drwdot"
                };
                if (dlg.ShowDialog(this) != true) return;
                samplePath = dlg.FileName;
            }

            try
            {
                var entries = SolidWorksMacroRunner.ReadPropertiesFromFile(samplePath, LaunchSwCheck.IsChecked == true);
                if (entries.Count == 0)
                {
                    MessageBox.Show(this, Loc.T("swmacro.props.empty"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // Load unique property names into rules (keeping existing if user wants, or replacing empty)
                var uniqueCustom = entries
                    .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .ToList();

                _propertyRules.Clear();
                foreach (var entry in uniqueCustom)
                {
                    _propertyRules.Add(new PropertyRuleItem
                    {
                        Action = PropertyActionType.SetOrAdd,
                        Scope = entry.Scope == Loc.T("swmacro.scope.custom")
                            ? PropertyScopeType.CustomOnly
                            : PropertyScopeType.AllConfigurations,
                        PropertyName = entry.Name,
                        PropertyValue = entry.Value
                    });
                }

                AppendLog($"[INFO] Loaded {uniqueCustom.Count} properties from {Path.GetFileName(samplePath)}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region Queue Management

        private void AddFiles_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Multiselect = true,
                Filter = "SolidWorks Files & Templates (*.sldprt;*.sldasm;*.slddrw;*.prtdot;*.asmdot;*.drwdot)|*.sldprt;*.sldasm;*.slddrw;*.prtdot;*.asmdot;*.drwdot|Parts (*.sldprt;*.prtdot)|*.sldprt;*.prtdot|Assemblies (*.sldasm;*.asmdot)|*.sldasm;*.asmdot|Drawings (*.slddrw;*.drwdot)|*.slddrw;*.drwdot|Templates (*.prtdot;*.asmdot;*.drwdot)|*.prtdot;*.asmdot;*.drwdot"
            };
            if (dlg.ShowDialog(this) == true)
                AddPathsToQueue(dlg.FileNames);
        }

        private void AddFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog
            {
                Title = Loc.T("swmacro.queue.addfolder"),
                Multiselect = true
            };
            if (dlg.ShowDialog(this) != true) return;

            string[] folders = dlg.FolderNames != null && dlg.FolderNames.Length > 0
                ? dlg.FolderNames
                : (!string.IsNullOrWhiteSpace(dlg.FolderName) ? new[] { dlg.FolderName } : Array.Empty<string>());
            if (folders.Length == 0) return;

            var exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".sldprt", ".sldasm", ".slddrw", ".prtdot", ".asmdot", ".drwdot" };
            var enumOpts = new EnumerationOptions
            {
                RecurseSubdirectories = QueueSubfoldersCheck?.IsChecked != false,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint
            };

            var found = new List<string>();
            foreach (string folder in folders)
            {
                if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) continue;
                try
                {
                    foreach (string f in Directory.EnumerateFiles(folder, "*.*", enumOpts))
                    {
                        if (Path.GetFileName(f).StartsWith("~$", StringComparison.Ordinal)) continue;
                        if (exts.Contains(Path.GetExtension(f)))
                            found.Add(f);
                    }
                }
                catch (Exception ex)
                {
                    AppendLog($"[ERR] Folder scan failed ({folder}): {ex.Message}");
                }
            }

            if (found.Count == 0)
            {
                AppendLog($"[QUEUE] 0 SolidWorks files found in: {string.Join(", ", folders)}");
                return;
            }

            int before = _queue.Count;
            AddPathsToQueue(found);
            int added = _queue.Count - before;
            if (added == 0)
                AppendLog($"[QUEUE] All {found.Count} file(s) from selected folder(s) are already in queue.");
        }

        private void AddFromActiveAsm_Click(object sender, RoutedEventArgs e)
        {
            var paths = SolidWorksMacroRunner.GetActiveAssemblyFilePaths(includeAssemblyItself: true);
            if (paths.Count == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.err.noactiveasm"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            AddPathsToQueue(paths);
        }

        private void AddFromOpenDocs_Click(object sender, RoutedEventArgs e)
        {
            var paths = SolidWorksMacroRunner.GetOpenDocumentPaths();
            if (paths.Count == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.err.noopendocs"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            AddPathsToQueue(paths);
        }

        private void AddPathsToQueue(IEnumerable<string> paths)
        {
            var existing = new HashSet<string>(_queue.Select(x => x.FilePath), StringComparer.OrdinalIgnoreCase);
            int added = 0;

            foreach (string raw in paths)
            {
                if (string.IsNullOrWhiteSpace(raw) || !File.Exists(raw)) continue;
                string full = Path.GetFullPath(raw);
                if (SolidWorksMacroRunner.GetDocTypeFromPath(full) == 0) continue;
                if (!existing.Add(full)) continue;

                _queue.Add(new MacroQueueItem
                {
                    Index = _queue.Count + 1,
                    IsSelected = true,
                    FileName = Path.GetFileName(full),
                    FilePath = full,
                    FolderPath = Path.GetDirectoryName(full) ?? "",
                    DocTypeLabel = SolidWorksMacroRunner.GetDocTypeLabel(full),
                    Status = Loc.T("swmacro.status.pending")
                });
                added++;
            }

            if (added > 0)
                AppendLog($"[QUEUE] +{added} file(s)");
        }

        private void SelectAllQueue_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in GetVisibleQueueItems()) item.IsSelected = true;
        }

        private void SelectNoneQueue_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in GetVisibleQueueItems()) item.IsSelected = false;
        }

        private List<MacroQueueItem> GetVisibleQueueItems()
        {
            var view = CollectionViewSource.GetDefaultView(_queue);
            return view != null ? view.OfType<MacroQueueItem>().ToList() : _queue.ToList();
        }

        private void GroupByFolderCheck_Changed(object sender, RoutedEventArgs e) => ApplyFolderGrouping();

        private void ApplyFolderGrouping()
        {
            var view = CollectionViewSource.GetDefaultView(_queue);
            if (view == null) return;
            view.GroupDescriptions.Clear();
            if (GroupByFolderCheck?.IsChecked == true)
                view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(MacroQueueItem.FolderPath)));
        }

        private void CollapseAllFolders_Click(object sender, RoutedEventArgs e) =>
            QueueHelper.SetAllFolderGroupsExpanded(QueueGrid, false);

        private void ExpandAllFolders_Click(object sender, RoutedEventArgs e) =>
            QueueHelper.SetAllFolderGroupsExpanded(QueueGrid, true);

        private void FolderEnable_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string folder)
                QueueHelper.SetFolderEnabled(_queue, x => x.FolderPath, (x, v) => x.IsSelected = v, folder, true);
        }

        private void FolderDisable_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string folder)
                QueueHelper.SetFolderEnabled(_queue, x => x.FolderPath, (x, v) => x.IsSelected = v, folder, false);
        }

        private void FolderRemove_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string folder) return;
            var toRemove = _queue.Where(x => string.Equals(x.FolderPath, folder, StringComparison.OrdinalIgnoreCase)).ToList();
            if (toRemove.Count == 0) return;
            if (!QueueHelper.ConfirmDelete(this, Loc.T("cs.x0393", folder, toRemove.Count))) return;
            foreach (var item in toRemove) _queue.Remove(item);
            ReindexQueue();
        }

        private void QueueFilter_Changed(object sender, EventArgs e)
        {
            if (IsLoaded) ApplyQueueFilter();
        }

        private void ClearQueueFilter_Click(object sender, RoutedEventArgs e)
        {
            if (QueueSearchBox != null) QueueSearchBox.Text = "";
            if (QueueTypeFilterCombo != null) QueueTypeFilterCombo.SelectedIndex = 0;
            ApplyQueueFilter();
        }

        private void ApplyQueueFilter()
        {
            var view = CollectionViewSource.GetDefaultView(_queue);
            if (view == null) return;

            string query = QueueSearchBox?.Text?.Trim() ?? "";
            int flt = QueueTypeFilterCombo?.SelectedIndex ?? 0;

            if (string.IsNullOrEmpty(query) && flt == 0)
            {
                view.Filter = null;
            }
            else
            {
                view.Filter = obj =>
                {
                    if (obj is not MacroQueueItem item) return false;
                    if (!QueueHelper.MatchesSearch(query, item.FileName, item.FolderPath, item.DocTypeLabel, item.Status))
                        return false;

                    return flt switch
                    {
                        1 => item.FilePath.EndsWith(".sldprt", StringComparison.OrdinalIgnoreCase) || item.FilePath.EndsWith(".prtdot", StringComparison.OrdinalIgnoreCase),
                        2 => item.FilePath.EndsWith(".sldasm", StringComparison.OrdinalIgnoreCase) || item.FilePath.EndsWith(".asmdot", StringComparison.OrdinalIgnoreCase),
                        3 => item.FilePath.EndsWith(".slddrw", StringComparison.OrdinalIgnoreCase) || item.FilePath.EndsWith(".drwdot", StringComparison.OrdinalIgnoreCase),
                        4 => item.IsSelected,
                        _ => true
                    };
                };
            }
            UpdateQueueSelectionCount();
        }

        private void RemoveSelectedQueue_Click(object sender, RoutedEventArgs e)
        {
            var toRemove = QueueGrid.SelectedItems.Cast<MacroQueueItem>().ToList();
            if (toRemove.Count == 0)
                toRemove = _queue.Where(x => x.IsSelected).ToList();

            foreach (var item in toRemove)
                _queue.Remove(item);

            ReindexQueue();
        }

        private void ClearQueue_Click(object sender, RoutedEventArgs e)
        {
            _queue.Clear();
        }

        private void ReindexQueue()
        {
            for (int i = 0; i < _queue.Count; i++)
                _queue[i].Index = i + 1;
        }

        private void BrowseExportFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog();
            if (dlg.ShowDialog(this) == true)
                ExportFolderBox.Text = dlg.FolderName;
        }

        private void BrowsePrevVerFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog();
            if (Directory.Exists(PrevVerFolderBox.Text?.Trim()))
                dlg.InitialDirectory = PrevVerFolderBox.Text.Trim();
            if (dlg.ShowDialog(this) == true)
            {
                PrevVerFolderBox.Text = dlg.FolderName;
                PrevVerFolderModeCombo.SelectedIndex = 1;
                UpdatePrevVerTargetPreview();
            }
        }

        private void PrevVerOptions_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) UpdatePrevVerTargetPreview();
        }

        private void PrevVerFolderText_Changed(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded) UpdatePrevVerTargetPreview();
        }

        private string ResolvePrevVerPreviewFolder()
        {
            int folderMode = Math.Clamp(PrevVerFolderModeCombo?.SelectedIndex ?? 0, 0, 1);
            if (folderMode == 1)
                return PrevVerFolderBox?.Text?.Trim() ?? "";

            int verMode = ReadPrevVerModeCombo();
            string folderTag = verMode >= 2020 ? $"SW_{verMode}" : (verMode == 1 ? "SW_prev2" : "SW_prev1");

            var selected = _queue.Where(x => x.IsSelected && !string.IsNullOrWhiteSpace(x.FilePath)).ToList();
            if (selected.Count == 0)
                selected = _queue.Where(x => !string.IsNullOrWhiteSpace(x.FilePath)).ToList();

            string commonRoot = ComputeCommonFolder(selected.Select(x => x.FilePath));
            return string.IsNullOrWhiteSpace(commonRoot) ? "" : Path.Combine(commonRoot, folderTag);
        }

        private static string ComputeCommonFolder(IEnumerable<string> filePaths)
        {
            var dirs = filePaths?
                .Select(p => Path.GetDirectoryName(Path.GetFullPath(p)))
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Select(d => d.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (dirs == null || dirs.Count == 0) return "";
            if (dirs.Count == 1) return dirs[0];

            string[] first = dirs[0].Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            int commonLen = first.Length;
            for (int i = 1; i < dirs.Count; i++)
            {
                string[] parts = dirs[i].Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                commonLen = Math.Min(commonLen, parts.Length);
                for (int k = 0; k < commonLen; k++)
                {
                    if (!string.Equals(first[k], parts[k], StringComparison.OrdinalIgnoreCase))
                    {
                        commonLen = k;
                        break;
                    }
                }
                if (commonLen == 0) return "";
            }
            string joined = string.Join(Path.DirectorySeparatorChar.ToString(), first.Take(commonLen));
            if (joined.Length == 2 && joined[1] == ':') joined += Path.DirectorySeparatorChar;
            return joined;
        }

        private void UpdatePrevVerTargetPreview()
        {
            if (PrevVerFolderModeCombo == null || PrevVerCustomFolderGrid == null || PrevVerTargetPreviewText == null)
                return;

            int folderMode = Math.Clamp(PrevVerFolderModeCombo.SelectedIndex, 0, 1);
            PrevVerCustomFolderGrid.Visibility = folderMode == 1 ? Visibility.Visible : Visibility.Collapsed;

            string target = ResolvePrevVerPreviewFolder();
            PrevVerTargetPreviewText.Text = string.IsNullOrWhiteSpace(target)
                ? Loc.T("swmacro.prevver.preview_auto")
                : $"→ {target}";
            PrevVerTargetPreviewText.ToolTip = PrevVerTargetPreviewText.Text;
        }

        private void OpenPrevVerFolder_Click(object sender, RoutedEventArgs e)
        {
            string target = ResolvePrevVerPreviewFolder();
            if (!string.IsNullOrWhiteSpace(target) && !Directory.Exists(target))
            {
                string parent = Path.GetDirectoryName(target);
                if (!string.IsNullOrWhiteSpace(parent) && Directory.Exists(parent))
                    target = parent;
            }
            if (!string.IsNullOrWhiteSpace(target) && Directory.Exists(target))
            {
                Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true });
            }
        }

        private void BrowseSheetFormat_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "SolidWorks Sheet Format (*.slddrt)|*.slddrt|All files (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) == true)
                SheetFormatPathBox.Text = dlg.FileName;
        }

        #region Tool Presets (Sheet Format, Find/Replace, Blocks)

        private void ApplySheetFmtPreset_Click(object sender, RoutedEventArgs e)
        {
            var p = SheetFmtPresetCombo.SelectedItem as SheetFormatPreset
                ?? _sheetFmtPresets.FirstOrDefault(x => x.Name.Equals(SheetFmtPresetCombo.Text?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (p == null) return;
            SheetFormatPathBox.Text = p.TemplatePath ?? "";
            SheetFormatAllSheetsCheck.IsChecked = p.AllSheets;
        }

        private void SaveSheetFmtPreset_Click(object sender, RoutedEventArgs e)
        {
            string name = SheetFmtPresetCombo.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name))
                name = Path.GetFileNameWithoutExtension(SheetFormatPathBox.Text?.Trim() ?? "");
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(this, Loc.T("swmacro.props.preset.noname"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var item = new SheetFormatPreset
            {
                Name = name,
                TemplatePath = SheetFormatPathBox.Text?.Trim() ?? "",
                AllSheets = SheetFormatAllSheetsCheck.IsChecked == true
            };
            MacroPresetsStore.Update(d =>
            {
                d.SheetFormatPresets.RemoveAll(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                d.SheetFormatPresets.Add(item);
            });
            ReloadToolPresets(selectSheetFmt: name);
            AppendLog($"[INFO] Saved sheet format preset: {name}");
        }

        private void DeleteSheetFmtPreset_Click(object sender, RoutedEventArgs e)
        {
            string name = (SheetFmtPresetCombo.SelectedItem as SheetFormatPreset)?.Name ?? SheetFmtPresetCombo.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name)) return;
            MacroPresetsStore.Update(d => d.SheetFormatPresets.RemoveAll(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
            ReloadToolPresets();
        }

        private void ExportSheetFmtPresetsJson_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("swmacro.props.json.export"),
                Filter = "ToolArmory Sheet Formats (*.tasheetfmt.json)|*.tasheetfmt.json|JSON (*.json)|*.json",
                DefaultExt = ".tasheetfmt.json",
                FileName = "SheetFormat_Presets.tasheetfmt.json"
            };
            if (dlg.ShowDialog(this) != true) return;
            var list = _sheetFmtPresets.Count > 0
                ? _sheetFmtPresets
                : new List<SheetFormatPreset> { new() { Name = "SheetFormat", TemplatePath = SheetFormatPathBox.Text?.Trim() ?? "", AllSheets = SheetFormatAllSheetsCheck.IsChecked == true } };
            MacroPresetsStore.ExportToFile(dlg.FileName, list);
            MessageBox.Show(this, string.Format(Loc.T("swmacro.presets.json.exported"), list.Count, dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ImportSheetFmtPresetsJson_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("swmacro.props.json.import"),
                Filter = "ToolArmory Sheet Formats (*.tasheetfmt.json)|*.tasheetfmt.json|JSON (*.json)|*.json"
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var imported = MacroPresetsStore.ImportPresetsFromFile<SheetFormatPreset>(dlg.FileName);
                if (imported.Count == 0) return;
                MacroPresetsStore.Update(d =>
                {
                    foreach (var it in imported)
                    {
                        if (string.IsNullOrWhiteSpace(it.Name)) it.Name = Path.GetFileNameWithoutExtension(it.TemplatePath);
                        d.SheetFormatPresets.RemoveAll(x => x.Name.Equals(it.Name, StringComparison.OrdinalIgnoreCase));
                        d.SheetFormatPresets.Add(it);
                    }
                });
                ReloadToolPresets(selectSheetFmt: imported[0].Name);
                ApplySheetFmtPreset_Click(sender, e);
                MessageBox.Show(this, string.Format(Loc.T("swmacro.presets.json.imported"), imported.Count), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void ApplyFindNotesPreset_Click(object sender, RoutedEventArgs e)
        {
            var p = FindNotesPresetCombo.SelectedItem as FindReplaceNotesPreset
                ?? _findNotesPresets.FirstOrDefault(x => x.Name.Equals(FindNotesPresetCombo.Text?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (p == null) return;
            FindNoteTextBox.Text = p.FindText ?? "";
            ReplaceNoteTextBox.Text = p.ReplaceText ?? "";
            FindNoteMatchCaseCheck.IsChecked = p.MatchCase;
            FindNoteIncludeFmtCheck.IsChecked = p.IncludeSheetFormat;
        }

        private void SaveFindNotesPreset_Click(object sender, RoutedEventArgs e)
        {
            string name = FindNotesPresetCombo.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(FindNoteTextBox.Text))
                name = $"{FindNoteTextBox.Text.Trim()} -> {ReplaceNoteTextBox.Text?.Trim()}";
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(this, Loc.T("swmacro.props.preset.noname"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var item = new FindReplaceNotesPreset
            {
                Name = name,
                FindText = FindNoteTextBox.Text ?? "",
                ReplaceText = ReplaceNoteTextBox.Text ?? "",
                MatchCase = FindNoteMatchCaseCheck.IsChecked == true,
                IncludeSheetFormat = FindNoteIncludeFmtCheck.IsChecked == true
            };
            MacroPresetsStore.Update(d =>
            {
                d.FindReplacePresets.RemoveAll(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                d.FindReplacePresets.Add(item);
            });
            ReloadToolPresets(selectFindNotes: name);
            AppendLog($"[INFO] Saved find/replace preset: {name}");
        }

        private void DeleteFindNotesPreset_Click(object sender, RoutedEventArgs e)
        {
            string name = (FindNotesPresetCombo.SelectedItem as FindReplaceNotesPreset)?.Name ?? FindNotesPresetCombo.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name)) return;
            MacroPresetsStore.Update(d => d.FindReplacePresets.RemoveAll(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
            ReloadToolPresets();
        }

        private void ExportFindNotesPresetsJson_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("swmacro.props.json.export"),
                Filter = "ToolArmory Find/Replace (*.tafindrep.json)|*.tafindrep.json|JSON (*.json)|*.json",
                DefaultExt = ".tafindrep.json",
                FileName = "FindReplace_Presets.tafindrep.json"
            };
            if (dlg.ShowDialog(this) != true) return;
            var list = _findNotesPresets.Count > 0
                ? _findNotesPresets
                : new List<FindReplaceNotesPreset> { new() { Name = "Replace", FindText = FindNoteTextBox.Text ?? "", ReplaceText = ReplaceNoteTextBox.Text ?? "", MatchCase = FindNoteMatchCaseCheck.IsChecked == true, IncludeSheetFormat = FindNoteIncludeFmtCheck.IsChecked == true } };
            MacroPresetsStore.ExportToFile(dlg.FileName, list);
            MessageBox.Show(this, string.Format(Loc.T("swmacro.presets.json.exported"), list.Count, dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ImportFindNotesPresetsJson_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("swmacro.props.json.import"),
                Filter = "ToolArmory Find/Replace (*.tafindrep.json)|*.tafindrep.json|JSON (*.json)|*.json"
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var imported = MacroPresetsStore.ImportPresetsFromFile<FindReplaceNotesPreset>(dlg.FileName);
                if (imported.Count == 0) return;
                MacroPresetsStore.Update(d =>
                {
                    foreach (var it in imported)
                    {
                        if (string.IsNullOrWhiteSpace(it.Name)) it.Name = $"{it.FindText} -> {it.ReplaceText}";
                        d.FindReplacePresets.RemoveAll(x => x.Name.Equals(it.Name, StringComparison.OrdinalIgnoreCase));
                        d.FindReplacePresets.Add(it);
                    }
                });
                ReloadToolPresets(selectFindNotes: imported[0].Name);
                ApplyFindNotesPreset_Click(sender, e);
                MessageBox.Show(this, string.Format(Loc.T("swmacro.presets.json.imported"), imported.Count), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void ApplyBlockPreset_Click(object sender, RoutedEventArgs e)
        {
            var p = BlockPresetCombo.SelectedItem as BlockCenterPreset
                ?? _blockPresets.FirstOrDefault(x => x.Name.Equals(BlockPresetCombo.Text?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (p == null) return;
            BlockFilePathBox.Text = p.BlockFilePath ?? "";
            BlockScaleBox.Text = p.Scale.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
            BlockAngleBox.Text = p.AngleDegrees.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
            BlockLinkCheck.IsChecked = p.LinkToFile;
            BlockHealCenterCheck.IsChecked = p.HealInsertionPoint;
            BlockSaveHealedCombo.SelectedIndex = Math.Clamp((int)p.SaveHealedMode, 0, 2);
            BlockLockCheck.IsChecked = p.LockPosition;
        }

        private void SaveBlockPreset_Click(object sender, RoutedEventArgs e)
        {
            string name = BlockPresetCombo.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name))
                name = Path.GetFileNameWithoutExtension(BlockFilePathBox.Text?.Trim() ?? "");
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(this, Loc.T("swmacro.props.preset.noname"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var opts = ReadInsertBlockOptions();
            var item = new BlockCenterPreset
            {
                Name = name,
                BlockFilePath = opts.BlockFilePath,
                Scale = opts.Scale,
                AngleDegrees = opts.AngleDegrees,
                LinkToFile = opts.LinkToFile,
                HealInsertionPoint = opts.HealInsertionPoint,
                SaveHealedMode = opts.SaveHealedMode,
                LockPosition = opts.LockPosition
            };
            MacroPresetsStore.Update(d =>
            {
                d.BlockPresets.RemoveAll(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                d.BlockPresets.Add(item);
            });
            ReloadToolPresets(selectBlock: name);
            AppendLog($"[INFO] Saved block preset: {name}");
        }

        private void DeleteBlockPreset_Click(object sender, RoutedEventArgs e)
        {
            string name = (BlockPresetCombo.SelectedItem as BlockCenterPreset)?.Name ?? BlockPresetCombo.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name)) return;
            MacroPresetsStore.Update(d => d.BlockPresets.RemoveAll(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
            ReloadToolPresets();
        }

        private void ExportBlockPresetsJson_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("swmacro.props.json.export"),
                Filter = "ToolArmory Block Presets (*.tablocks.json)|*.tablocks.json|JSON (*.json)|*.json",
                DefaultExt = ".tablocks.json",
                FileName = "SketchBlocks_Presets.tablocks.json"
            };
            if (dlg.ShowDialog(this) != true) return;
            var opts = ReadInsertBlockOptions();
            var list = _blockPresets.Count > 0
                ? _blockPresets
                : new List<BlockCenterPreset>
                {
                    new()
                    {
                        Name = Path.GetFileNameWithoutExtension(opts.BlockFilePath),
                        BlockFilePath = opts.BlockFilePath,
                        Scale = opts.Scale,
                        AngleDegrees = opts.AngleDegrees,
                        LinkToFile = opts.LinkToFile,
                        HealInsertionPoint = opts.HealInsertionPoint,
                        SaveHealedMode = opts.SaveHealedMode,
                        LockPosition = opts.LockPosition
                    }
                };
            MacroPresetsStore.ExportToFile(dlg.FileName, list);
            MessageBox.Show(this, string.Format(Loc.T("swmacro.presets.json.exported"), list.Count, dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ImportBlockPresetsJson_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("swmacro.props.json.import"),
                Filter = "ToolArmory Block Presets (*.tablocks.json)|*.tablocks.json|JSON (*.json)|*.json"
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var imported = MacroPresetsStore.ImportPresetsFromFile<BlockCenterPreset>(dlg.FileName);
                if (imported.Count == 0) return;
                MacroPresetsStore.Update(d =>
                {
                    foreach (var it in imported)
                    {
                        if (string.IsNullOrWhiteSpace(it.Name)) it.Name = Path.GetFileNameWithoutExtension(it.BlockFilePath);
                        d.BlockPresets.RemoveAll(x => x.Name.Equals(it.Name, StringComparison.OrdinalIgnoreCase));
                        d.BlockPresets.Add(it);
                    }
                });
                ReloadToolPresets(selectBlock: imported[0].Name);
                ApplyBlockPreset_Click(sender, e);
                MessageBox.Show(this, string.Format(Loc.T("swmacro.presets.json.imported"), imported.Count), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        #endregion

        private void BrowseBomCsv_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv",
                DefaultExt = ".csv",
                FileName = "Assembly_BOM.csv"
            };
            if (dlg.ShowDialog(this) == true)
                CompCountCsvBox.Text = dlg.FileName;
        }

        private void BrowseEmptyRoot_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog();
            if (dlg.ShowDialog(this) == true)
                EmptyFoldersPathBox.Text = dlg.FolderName;
        }

        private void BrowseBlockFile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "SOLIDWORKS Sketch Block (*.sldblk)|*.sldblk|All files (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) == true)
                BlockFilePathBox.Text = dlg.FileName;
        }

        private InsertBlockCenterOptions ReadInsertBlockOptions() => new()
        {
            BlockFilePath = BlockFilePathBox.Text?.Trim() ?? "",
            Scale = ParseNullableDouble(BlockScaleBox.Text) ?? 1.0,
            AngleDegrees = ParseNullableDouble(BlockAngleBox.Text) ?? 0.0,
            LinkToFile = BlockLinkCheck.IsChecked == true,
            HealInsertionPoint = BlockHealCenterCheck.IsChecked == true,
            SaveHealedMode = (HealedBlockSaveMode)Math.Clamp(BlockSaveHealedCombo.SelectedIndex, 0, 2),
            LockPosition = BlockLockCheck.IsChecked == true
        };

        private void CopyBlockVba_Click(object sender, RoutedEventArgs e)
        {
            var opts = ReadInsertBlockOptions();
            string vba = SolidWorksBlockCenterHelper.GenerateVbaMacro(
                opts.Scale, opts.AngleDegrees, opts.LinkToFile, opts.HealInsertionPoint, opts.SaveHealedMode, opts.LockPosition);
            Clipboard.SetText(vba);
            AppendLog("[INFO] " + Loc.T("swmacro.block.vbacopied"));
            MessageBox.Show(this, Loc.T("swmacro.block.vbacopied"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void SaveBlockVba_Click(object sender, RoutedEventArgs e)
        {
            var opts = ReadInsertBlockOptions();
            var dlg = new SaveFileDialog
            {
                Filter = "SOLIDWORKS VBA Module (*.bas)|*.bas|Text (*.txt)|*.txt",
                DefaultExt = ".bas",
                FileName = "InsertBlockAtFaceCenter.bas"
            };
            if (dlg.ShowDialog(this) != true) return;

            string vba = SolidWorksBlockCenterHelper.GenerateVbaMacro(
                opts.Scale, opts.AngleDegrees, opts.LinkToFile, opts.HealInsertionPoint, opts.SaveHealedMode, opts.LockPosition);
            File.WriteAllText(dlg.FileName, vba, System.Text.Encoding.UTF8);
            AppendLog($"[INFO] Saved VBA macro: {dlg.FileName}");
            MessageBox.Show(this, string.Format(Loc.T("swmacro.block.vbasaved"), dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void PersistSelectedExternalMacro()
        {
            if (_loadingExtMacro) return;
            var macro = MacroListBox.SelectedItem as MacroDefinition;
            if (macro == null || macro.Kind != MacroKind.ExternalSwMacro) return;

            macro.FilePath = ExtMacroPathBox.Text?.Trim() ?? "";
            macro.ModuleName = string.IsNullOrWhiteSpace(ExtMacroModuleBox.Text) ? "Main" : ExtMacroModuleBox.Text.Trim();
            macro.ProcedureName = string.IsNullOrWhiteSpace(ExtMacroProcBox.Text) ? "main" : ExtMacroProcBox.Text.Trim();
            macro.SupportsPrt = ExtMacroPrtCheck.IsChecked == true;
            macro.SupportsAsm = ExtMacroAsmCheck.IsChecked == true;
            macro.SupportsDrw = ExtMacroDrwCheck.IsChecked == true;
            macro.PatchSwbConsts = ExtMacroPatchSwbCheck.IsChecked == true;
            macro.Parameters = _extMacroParams.ToList();

            var customMacros = SolidWorksMacroStore.LoadInstalledMacros();
            var stored = customMacros.FirstOrDefault(m => m.Id == macro.Id);
            if (stored != null)
            {
                stored.FilePath = macro.FilePath;
                stored.ModuleName = macro.ModuleName;
                stored.ProcedureName = macro.ProcedureName;
                stored.SupportsPrt = macro.SupportsPrt;
                stored.SupportsAsm = macro.SupportsAsm;
                stored.SupportsDrw = macro.SupportsDrw;
                stored.PatchSwbConsts = macro.PatchSwbConsts;
                stored.Parameters = macro.Parameters.Select(p => new MacroParameterItem
                {
                    Name = p.Name,
                    ParamType = p.ParamType,
                    Value = p.Value,
                    Description = p.Description
                }).ToList();
                SolidWorksMacroStore.SaveInstalledMacros(customMacros);
            }
            SelectedMacroBadge.Text = $"SWP • {macro.ExtensionsBadge}";
        }

        private void ExtMacroField_LostFocus(object sender, RoutedEventArgs e) => PersistSelectedExternalMacro();

        private void ExtMacroFlag_Changed(object sender, RoutedEventArgs e) => PersistSelectedExternalMacro();

        private void ExtMacroParamsGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (_loadingExtMacro) return;
            Dispatcher.BeginInvoke(new Action(PersistSelectedExternalMacro));
        }

        private void BrowseExtMacroFile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("swmacro.install.title"),
                Filter = "SOLIDWORKS Macros (*.swp;*.swb;*.dll)|*.swp;*.swb;*.dll|All files (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) == true)
            {
                ExtMacroPathBox.Text = dlg.FileName;
                PersistSelectedExternalMacro();
            }
        }

        private void AddExtParam_Click(object sender, RoutedEventArgs e)
        {
            var p = new MacroParameterItem
            {
                Name = $"PARAM_{_extMacroParams.Count + 1}",
                ParamType = MacroParamType.Text,
                Value = "",
                Description = ""
            };
            _extMacroParams.Add(p);
            ExtMacroParamsGrid.SelectedItem = p;
            PersistSelectedExternalMacro();
        }

        private void RemoveExtParam_Click(object sender, RoutedEventArgs e)
        {
            if (ExtMacroParamsGrid.SelectedItem is not MacroParameterItem item) return;
            _extMacroParams.Remove(item);
            PersistSelectedExternalMacro();
        }

        private void BrowseExtParamValue_Click(object sender, RoutedEventArgs e)
        {
            if (ExtMacroParamsGrid.SelectedItem is not MacroParameterItem item)
            {
                MessageBox.Show(this, Loc.T("swmacro.ext.params.selectrow"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (item.ParamType == MacroParamType.FolderPath)
            {
                var dlg = new OpenFolderDialog();
                if (dlg.ShowDialog(this) == true)
                {
                    item.Value = dlg.FolderName;
                    PersistSelectedExternalMacro();
                }
            }
            else
            {
                var dlg = new OpenFileDialog { Filter = "All files (*.*)|*.*" };
                if (dlg.ShowDialog(this) == true)
                {
                    item.Value = dlg.FileName;
                    if (item.ParamType == MacroParamType.Text) item.ParamType = MacroParamType.FilePath;
                    PersistSelectedExternalMacro();
                }
            }
        }

        private void ScanExtParams_Click(object sender, RoutedEventArgs e)
        {
            string path = ExtMacroPathBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                MessageBox.Show(this, Loc.T("swmacro.err.macrofilemissing"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var scanned = ExternalMacroParamHelper.ScanParametersFromFile(path);
            if (scanned.Count == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.ext.params.scannone"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            int added = 0;
            var existingNames = new HashSet<string>(_extMacroParams.Select(p => p.Name?.Trim() ?? ""), StringComparer.OrdinalIgnoreCase);
            foreach (var p in scanned)
            {
                if (existingNames.Add(p.Name))
                {
                    _extMacroParams.Add(p);
                    added++;
                }
            }
            PersistSelectedExternalMacro();
            MessageBox.Show(this, string.Format(Loc.T("swmacro.ext.params.scandone"), scanned.Count, added), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CopyExtParamVba_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(ExternalMacroParamHelper.GetVbaParamReaderSnippet());
            AppendLog("[INFO] " + Loc.T("swmacro.ext.params.vbacopied"));
            MessageBox.Show(this, Loc.T("swmacro.ext.params.vbacopied"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CopyLog_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(LogBox.Text))
                Clipboard.SetText(LogBox.Text);
        }

        #endregion

        #region Batch Run

        private async void RunBatch_Click(object sender, RoutedEventArgs e)
        {
            var macro = MacroListBox.SelectedItem as MacroDefinition;
            if (macro == null) return;
            SaveRememberedMacroFields();

            var selectedItems = _queue.Where(x => x.IsSelected).ToList();

            if (macro.Kind == MacroKind.BuiltInInsertBlockCenter)
            {
                if (string.IsNullOrWhiteSpace(BlockFilePathBox.Text))
                {
                    BrowseBlockFile_Click(sender, e);
                    if (string.IsNullOrWhiteSpace(BlockFilePathBox.Text)) return;
                }

                var blockOpts = ReadInsertBlockOptions();
                SetBusy(true);
                RunProgressBar.Value = 0;
                RunProgressBar.Maximum = 1;
                RunSummaryText.Text = "";
                LogBox.Clear();
                try
                {
                    await Task.Run(() => SolidWorksBlockCenterHelper.InsertBlockAtFaceCenter(
                        blockOpts,
                        msg => Dispatcher.Invoke(() => AppendLog(msg)),
                        confirmOverwrite: (path, dxMm, dyMm) => Dispatcher.Invoke(() =>
                            MessageBox.Show(
                                this,
                                string.Format(Loc.T("swmacro.block.confirm_overwrite"), Path.GetFileName(path), dxMm, dyMm, path),
                                Title,
                                MessageBoxButton.YesNo,
                                MessageBoxImage.Question) == MessageBoxResult.Yes)));
                    RunProgressBar.Value = 1;
                    RunSummaryText.Text = string.Format(Loc.T("swmacro.run.summary"), 1, 0, 0);
                }
                catch (Exception ex)
                {
                    AppendLog($"[ERR] {ex.Message}");
                    RunSummaryText.Text = string.Format(Loc.T("swmacro.run.summary"), 0, 0, 1);
                    MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                finally
                {
                    SetBusy(false);
                }
                return;
            }

            if (macro.Kind != MacroKind.BuiltInDeleteEmptyFolders && selectedItems.Count == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.err.noqueue"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (macro.Kind == MacroKind.ExternalSwMacro)
            {
                PersistSelectedExternalMacro();
            }

            var rulesSnapshot = _propertyRules.Select(r => new PropertyRuleItem
            {
                Action = r.Action,
                Scope = r.Scope,
                PropertyName = r.PropertyName,
                PropertyValue = r.PropertyValue,
                OverwriteTarget = r.OverwriteTarget
            }).ToList();

            string fmt = (ExportFormatCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "PDF";
            var runOpts = new MacroRunOptions
            {
                LaunchSwIfNotRunning = LaunchSwCheck.IsChecked == true,
                SaveModifiedDocs = SaveDocsCheck.IsChecked == true,
                CloseOpenedDocs = CloseDocsCheck.IsChecked == true,
                OverwritePropertyTargets = PropOverwriteTargetCheck.IsChecked == true,
                CreateMissingOnMigration = PropCreateMissingCheck.IsChecked == true,
                ExportOptions = new BatchExportOptions
                {
                    Format = fmt,
                    OutputFolder = ExportFolderBox.Text?.Trim() ?? "",
                    OverwriteExisting = ExportOverwriteCheck.IsChecked == true
                },
                SheetMetalOptions = new SheetMetalReplaceOptions
                {
                    FilterOldThicknessMm = ParseNullableDouble(SmFilterOldThickBox.Text),
                    NewThicknessMm = ParseNullableDouble(SmNewThickBox.Text),
                    NewBendRadiusMm = ParseNullableDouble(SmNewRadiusBox.Text)
                },
                SheetFormatOptions = new ReplaceSheetFormatOptions
                {
                    TemplatePath = SheetFormatPathBox.Text?.Trim() ?? "",
                    AllSheets = SheetFormatAllSheetsCheck.IsChecked == true
                },
                FindReplaceOptions = new FindReplaceNotesOptions
                {
                    FindText = FindNoteTextBox.Text ?? "",
                    ReplaceText = ReplaceNoteTextBox.Text ?? "",
                    MatchCase = FindNoteMatchCaseCheck.IsChecked == true,
                    IncludeSheetFormat = FindNoteIncludeFmtCheck.IsChecked == true
                },
                HideEntitiesOptions = new HideEntitiesOptions
                {
                    HideSketches = HideSketchesCheck.IsChecked == true,
                    HidePlanes = HidePlanesCheck.IsChecked == true,
                    HideAxesAndPoints = HideAxesCheck.IsChecked == true
                },
                ImageQualityOptions = new ImageQualityOptions
                {
                    PresetLevel = Math.Max(0, ImgQualPresetCombo.SelectedIndex),
                    DisableSaveTessellation = ImgQualNoTessCheck.IsChecked == true
                },
                MassBBoxOptions = new MassAndBBoxOptions
                {
                    WriteMass = WriteMassCheck.IsChecked == true,
                    MassAsFormula = MassAsFormulaCheck.IsChecked == true,
                    MassPropName = MassPropNameBox.Text?.Trim() ?? "",
                    WriteBBox = WriteBBoxCheck.IsChecked == true,
                    BBoxPropName = BBoxPropNameBox.Text?.Trim() ?? "",
                    WriteSeparateDims = WriteSeparateDimsCheck.IsChecked == true,
                    DimLPropName = DimLPropBox.Text?.Trim() ?? "L",
                    DimWPropName = DimWPropBox.Text?.Trim() ?? "W",
                    DimHPropName = DimHPropBox.Text?.Trim() ?? "H"
                },
                MatesOptions = new MatesToolOptions
                {
                    Mode = (MatesActionMode)Math.Max(0, MatesModeCombo.SelectedIndex)
                },
                ComponentCountOptions = new ComponentCountOptions
                {
                    ExportCsvPath = CompCountCsvBox.Text?.Trim() ?? "",
                    IncludeSubassemblies = CompCountSubAsmCheck.IsChecked == true
                },
                DeleteEmptyFoldersOptions = new DeleteEmptyFoldersOptions
                {
                    RootFolder = EmptyFoldersPathBox.Text?.Trim() ?? "",
                    IgnoreSwTempFiles = EmptyFoldersTempCheck.IsChecked == true,
                    PreviewOnly = EmptyFoldersPreviewCheck.IsChecked == true
                },
                HoleWizardOptions = new HoleWizardEngraveOptions
                {
                    Mode = Math.Max(0, HoleWzdModeCombo.SelectedIndex),
                    TargetConfigName = string.IsNullOrWhiteSpace(HoleWzdConfigNameBox.Text) ? "DXF_2mm" : HoleWzdConfigNameBox.Text.Trim(),
                    TargetDiameterMm = double.TryParse((HoleWzdDiaBox.Text ?? "").Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double hwDia) && hwDia > 0 ? hwDia : 2.0,
                    NameFilter = HoleWzdFilterBox.Text?.Trim() ?? "",
                    MakeThroughCut = HoleWzdCutCheck.IsChecked == true,
                    ReturnToOriginalConfig = HoleWzdReturnOrigCheck.IsChecked == true
                },
                SavePrevVersionOptions = new SavePreviousVersionOptions
                {
                    TargetVersionMode = ReadPrevVerModeCombo(),
                    OutputFolder = (PrevVerFolderModeCombo?.SelectedIndex ?? 0) == 0 ? "" : (PrevVerFolderBox.Text?.Trim() ?? ""),
                    Prefix = PrevVerPrefixBox.Text ?? "",
                    Suffix = PrevVerSuffixBox.Text ?? "",
                    IncludeReferences = PrevVerRefsCheck.IsChecked == true,
                    IncludeToolbox = PrevVerToolboxCheck.IsChecked == true,
                    PreserveSubfolders = PrevVerPreserveSubCheck.IsChecked == true,
                    SkipExisting = PrevVerSkipExistingCheck.IsChecked == true
                }
            };

            SetBusy(true);
            RunProgressBar.Value = 0;
            RunProgressBar.Maximum = Math.Max(1, selectedItems.Count);
            RunSummaryText.Text = "";
            LogBox.Clear();
            _cts = new CancellationTokenSource();

            try
            {
                var res = await Task.Run(() => SolidWorksMacroRunner.RunBatch(
                    macro,
                    selectedItems,
                    rulesSnapshot,
                    runOpts,
                    onItemUpdated: (item, status) => Dispatcher.Invoke(() => item.Status = status),
                    onLog: msg => Dispatcher.Invoke(() => AppendLog(msg)),
                    onProgress: (done, total) => Dispatcher.Invoke(() =>
                    {
                        RunProgressBar.Maximum = Math.Max(1, total);
                        RunProgressBar.Value = done;
                        RunSummaryText.Text = $"{done} / {total}";
                    }),
                    _cts.Token));

                RunSummaryText.Text = string.Format(Loc.T("swmacro.run.summary"), res.Succeeded, res.Skipped, res.Failed);
            }
            catch (OperationCanceledException)
            {
                AppendLog("[STOP] Cancelled by user.");
            }
            catch (Exception ex)
            {
                AppendLog($"[FATAL] {ex.Message}");
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetBusy(false);
                _cts?.Dispose();
                _cts = null;
            }
        }

        private static double? ParseNullableDouble(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            return double.TryParse(raw.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v)
                ? v
                : null;
        }

        private async void DryRunProperties_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            SaveRememberedMacroFields();

            var selectedItems = _queue.Where(x => x.IsSelected).ToList();
            if (selectedItems.Count == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.err.noqueue"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_propertyRules.Count == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.err.norules"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var rulesSnapshot = CloneCurrentPropertyRules();
            var runOpts = new MacroRunOptions
            {
                LaunchSwIfNotRunning = LaunchSwCheck.IsChecked == true,
                SaveModifiedDocs = false,
                CloseOpenedDocs = CloseDocsCheck.IsChecked == true,
                OverwritePropertyTargets = PropOverwriteTargetCheck.IsChecked == true,
                CreateMissingOnMigration = PropCreateMissingCheck.IsChecked == true
            };

            SetBusy(true);
            RunProgressBar.Value = 0;
            RunProgressBar.Maximum = Math.Max(1, selectedItems.Count);
            RunSummaryText.Text = Loc.T("swmacro.dryrun.running");
            LogBox.Clear();
            _cts = new CancellationTokenSource();

            List<PropertyDryRunEntry> previewEntries = null;
            try
            {
                previewEntries = await Task.Run(() => SolidWorksMacroRunner.RunPropertiesDryRun(
                    selectedItems,
                    rulesSnapshot,
                    runOpts,
                    onLog: msg => Dispatcher.Invoke(() => AppendLog(msg)),
                    onProgress: (done, total) => Dispatcher.Invoke(() =>
                    {
                        RunProgressBar.Maximum = Math.Max(1, total);
                        RunProgressBar.Value = done;
                        RunSummaryText.Text = $"{done} / {total}";
                    }),
                    _cts.Token));

                RunSummaryText.Text = string.Format(Loc.T("swmacro.dryrun.done"), previewEntries.Count);
            }
            catch (OperationCanceledException)
            {
                AppendLog("[STOP] Dry-Run cancelled by user.");
            }
            catch (Exception ex)
            {
                AppendLog($"[FATAL] {ex.Message}");
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetBusy(false);
                _cts?.Dispose();
                _cts = null;
            }

            if (previewEntries == null) return;

            if (previewEntries.Count == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.dryrun.nochanges"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new PropertyDryRunWindow(previewEntries) { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                RunBatch_Click(sender, e);
            }
        }

        private void StopBatch_Click(object sender, RoutedEventArgs e)
        {
            _cts?.Cancel();
        }

        private void SetBusy(bool busy)
        {
            _isBusy = busy;
            RunButton.IsEnabled = !busy;
            PropDryRunBtn.IsEnabled = !busy;
            StopButton.IsEnabled = busy;
            MacroListBox.IsEnabled = !busy;
        }

        private void AppendLog(string line)
        {
            LogBox.AppendText(line + Environment.NewLine);
            LogBox.ScrollToEnd();
        }

        private void UpdateQueueSelectionCount()
        {
            if (QueueSelectionCountText == null) return;
            var view = CollectionViewSource.GetDefaultView(_queue);
            int shown = view?.Cast<object>().Count() ?? _queue.Count;
            int selected = _queue.Count(x => x.IsSelected);
            QueueSelectionCountText.Text = Loc.T("q.shown_selected", shown, _queue.Count, selected);
        }

        #endregion
    }
}
