using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class SolidWorksConfigSyncWindow : Window
    {
        public class SyncItem : INotifyPropertyChanged
        {
            private bool _isSelected = true;
            private string _existingConfigName = "";
            private string _targetConfigName = "";
            private string _note = "";
            private string _status = "";

            public int No { get; set; }
            public bool IsSelected { get => _isSelected; set { _isSelected = value; OnPropertyChanged(); } }
            public string ExistingConfigName { get => _existingConfigName; set { _existingConfigName = value; OnPropertyChanged(); } }
            public string TargetConfigName { get => _targetConfigName; set { _targetConfigName = value; OnPropertyChanged(); } }
            public double BoxWMm { get; set; }
            public double BoxHMm { get; set; }
            public double DepthMm { get; set; }
            public string BoxDrawing { get; set; }
            public int Count { get; set; }
            public string Note { get => _note; set { _note = value; OnPropertyChanged(); } }
            public string Status { get => _status; set { _status = value; OnPropertyChanged(); } }

            public event PropertyChangedEventHandler PropertyChanged;
            private void OnPropertyChanged([CallerMemberName] string name = null) =>
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public ObservableCollection<string> ExistingConfigs { get; } = new();
        public ObservableCollection<string> GlobalVariables { get; } = new();
        private readonly ObservableCollection<SyncItem> _items = new();

        public SolidWorksConfigSyncWindow(IReadOnlyList<NicheGroup> groups, IReadOnlyList<GroupRow> rows, double depthMm)
        {
            InitializeComponent();
            DataContext = this;
            SyncGrid.ItemsSource = _items;

            var dict = SwPropertyDictionary.Current;
            PropCodeNameBox.Text = dict.Code;
            PropTitleNameBox.Text = dict.Title;
            PropQtyNameBox.Text = dict.Quantity;

            if (groups != null && rows != null)
            {
                for (int i = 0; i < groups.Count && i < rows.Count; i++)
                {
                    var g = groups[i];
                    var r = rows[i];
                    _items.Add(new SyncItem
                    {
                        No = r.No,
                        IsSelected = true,
                        BoxWMm = Math.Round(g.BoxW, 1),
                        BoxHMm = Math.Round(g.BoxH, 1),
                        DepthMm = Math.Round(depthMm, 1),
                        BoxDrawing = r.BoxDrawing,
                        Count = r.Count,
                        Note = r.Note ?? "",
                        Status = Loc.T("swmacro.status.pending")
                    });
                }
            }

            ApplyNameTemplate();
            TryAutoDetectActiveModel();
        }

        private void TryAutoDetectActiveModel()
        {
            try
            {
                object swApp = SolidWorksDxfExporter.TryGetActiveSolidWorks();
                if (swApp == null) return;
                object doc = SolidWorksComHelper.Call(swApp, "ActiveDoc");
                if (doc == null) return;

                int docType = SolidWorksComHelper.CallInt(doc, "GetType");
                if (docType != 1 && docType != 2) return; // Part or Assembly

                string path = SolidWorksComHelper.CallString(doc, "GetPathName");
                if (!string.IsNullOrWhiteSpace(path))
                {
                    ModelPathBox.Text = path;
                    LoadConfigsFromDoc(doc);
                }
            }
            catch { }
        }

        private void BrowseModel_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "SolidWorks Models (*.sldprt;*.sldasm)|*.sldprt;*.sldasm"
            };
            if (dlg.ShowDialog(this) == true)
            {
                ModelPathBox.Text = dlg.FileName;
                ReadConfigs_Click(sender, e);
            }
        }

        private void TakeActiveModel_Click(object sender, RoutedEventArgs e)
        {
            TryAutoDetectActiveModel();
            if (string.IsNullOrWhiteSpace(ModelPathBox.Text))
                MessageBox.Show(this, Loc.T("swmacro.err.noopendocs"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ReadConfigs_Click(object sender, RoutedEventArgs e)
        {
            string path = ModelPathBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;

            try
            {
                object swApp = SolidWorksDxfExporter.GetOrLaunchSolidWorks(true);
                int docType = SolidWorksMacroRunner.GetDocTypeFromPath(path);
                if (docType != 1 && docType != 2) return;

                object doc = SolidWorksComHelper.OpenDoc6(swApp, path, docType, out _);
                if (doc != null)
                    LoadConfigsFromDoc(doc);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadConfigsFromDoc(object doc)
        {
            ExistingConfigs.Clear();
            ExistingConfigs.Add("");
            object namesObj = SolidWorksComHelper.Call(doc, "GetConfigurationNames");
            if (namesObj is Array arr)
            {
                foreach (object item in arr)
                {
                    string s = item?.ToString();
                    if (!string.IsNullOrWhiteSpace(s))
                        ExistingConfigs.Add(s);
                }
            }

            // Auto-match existing configs if names match
            foreach (var it in _items)
            {
                var match = ExistingConfigs.FirstOrDefault(c =>
                    !string.IsNullOrEmpty(c) &&
                    (string.Equals(c, it.TargetConfigName, StringComparison.OrdinalIgnoreCase) ||
                     (!string.IsNullOrWhiteSpace(it.Note) && string.Equals(c, it.Note, StringComparison.OrdinalIgnoreCase))));
                if (!string.IsNullOrEmpty(match))
                    it.ExistingConfigName = match;
            }

            // Read Global Variables from EquationMgr
            GlobalVariables.Clear();
            GlobalVariables.Add("");
            try
            {
                object eqMgr = SolidWorksComHelper.Call(doc, "GetEquationMgr");
                if (eqMgr != null)
                {
                    int eqCount = SolidWorksComHelper.CallInt(eqMgr, "GetCount");
                    for (int i = 0; i < eqCount; i++)
                    {
                        bool isGlobal = false;
                        try { isGlobal = SolidWorksComHelper.CallBool(eqMgr, "GlobalVariable", i); } catch { }
                        string eq = SolidWorksComHelper.CallString(eqMgr, "Equation", i);
                        if (string.IsNullOrWhiteSpace(eq)) continue;

                        int eqPos = eq.IndexOf('=');
                        if (eqPos <= 0) continue;
                        string lhs = eq.Substring(0, eqPos).Trim().Trim('"');
                        if (isGlobal || !lhs.Contains("@"))
                        {
                            if (!string.IsNullOrWhiteSpace(lhs) && !GlobalVariables.Contains(lhs))
                                GlobalVariables.Add(lhs);
                        }
                    }
                }
            }
            catch { }

            StatusText.Text = string.Format(Loc.T("swsync.configs_loaded"), Math.Max(0, ExistingConfigs.Count - 1));
        }

        private void ApplyTemplate_Click(object sender, RoutedEventArgs e) => ApplyNameTemplate();

        private void ApplyNameTemplate()
        {
            string tpl = NameTemplateBox.Text ?? "{Note}_№{No}_{BoxDrawing}";
            foreach (var it in _items)
            {
                string raw = tpl
                    .Replace("{No}", it.No.ToString(), StringComparison.OrdinalIgnoreCase)
                    .Replace("{Note}", it.Note ?? "", StringComparison.OrdinalIgnoreCase)
                    .Replace("{BoxDrawing}", it.BoxDrawing ?? "", StringComparison.OrdinalIgnoreCase)
                    .Replace("{W}", it.BoxWMm.ToString("0.#", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
                    .Replace("{H}", it.BoxHMm.ToString("0.#", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
                    .Replace("{D}", it.DepthMm.ToString("0.#", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
                    .Trim('_', ' ', '-', '/');

                while (raw.Contains("__")) raw = raw.Replace("__", "_");
                it.TargetConfigName = string.IsNullOrWhiteSpace(raw) ? $"Config_{it.No}" : raw;
            }
        }

        private async void RunSync_Click(object sender, RoutedEventArgs e)
        {
            string path = ModelPathBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                MessageBox.Show(this, Loc.T("swsync.err.nomodel"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selected = _items.Where(x => x.IsSelected).ToList();
            if (selected.Count == 0) return;

            bool saveModel = SaveModelCheck.IsChecked == true;
            string pCode = PropCodeNameBox.Text?.Trim() ?? "";
            string pTitle = PropTitleNameBox.Text?.Trim() ?? "";
            string pW = PropWNameBox.Text?.Trim() ?? "";
            string pH = PropHNameBox.Text?.Trim() ?? "";
            string pD = PropDNameBox.Text?.Trim() ?? "";
            string pQty = PropQtyNameBox.Text?.Trim() ?? "";
            string dimW = DimWBox.Text?.Trim() ?? "";
            string dimH = DimHBox.Text?.Trim() ?? "";
            string dimD = DimDBox.Text?.Trim() ?? "";

            SyncButton.IsEnabled = false;
            try
            {
                int okCount = await Task.Run(() =>
                {
                    object swApp = SolidWorksDxfExporter.GetOrLaunchSolidWorks(true);
                    int docType = SolidWorksMacroRunner.GetDocTypeFromPath(path);
                    object doc = SolidWorksComHelper.OpenDoc6(swApp, path, docType, out _);
                    if (doc == null) throw new InvalidOperationException("Cannot open SolidWorks document.");

                    string title = SolidWorksComHelper.CallString(doc, "GetTitle");
                    SolidWorksComHelper.ActivateDoc(swApp, title);

                    var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    if (SolidWorksComHelper.Call(doc, "GetConfigurationNames") is Array arr)
                    {
                        foreach (object c in arr)
                            if (c != null) existing.Add(c.ToString());
                    }

                    int done = 0;
                    foreach (var it in selected)
                    {
                        try
                        {
                            string targetName = string.IsNullOrWhiteSpace(it.TargetConfigName) ? $"Config_{it.No}" : it.TargetConfigName.Trim();
                            string oldName = it.ExistingConfigName?.Trim() ?? "";

                            // Rename existing config if requested and different
                            if (!string.IsNullOrEmpty(oldName) &&
                                existing.Contains(oldName) &&
                                !string.Equals(oldName, targetName, StringComparison.OrdinalIgnoreCase) &&
                                !existing.Contains(targetName))
                            {
                                object cfgObj = SolidWorksComHelper.Call(doc, "GetConfigurationByName", oldName);
                                if (cfgObj != null)
                                {
                                    SolidWorksComHelper.SetProp(cfgObj, "Name", targetName);
                                    existing.Remove(oldName);
                                    existing.Add(targetName);
                                }
                            }

                            // Create config if it does not exist yet
                            if (!existing.Contains(targetName))
                            {
                                SolidWorksComHelper.Call(doc, "AddConfiguration3", targetName, "", "", 1);
                                existing.Add(targetName);
                            }

                            SolidWorksComHelper.CallBool(doc, "ShowConfiguration2", targetName);

                            // Write optional dimensions (meters)
                            SetDimensionMm(doc, dimW, it.BoxWMm);
                            SetDimensionMm(doc, dimH, it.BoxHMm);
                            SetDimensionMm(doc, dimD, it.DepthMm);

                            // Write configuration custom properties
                            object ext = SolidWorksComHelper.Call(doc, "Extension");
                            object propMgr = ext.GetType().InvokeMember("CustomPropertyManager", BindingFlags.GetProperty, null, ext, new object[] { targetName });
                            if (propMgr != null)
                            {
                                if (!string.IsNullOrEmpty(pCode))
                                    SolidWorksComHelper.CallInt(propMgr, "Add3", pCode, 30, string.IsNullOrWhiteSpace(it.Note) ? targetName : it.Note, 1);
                                if (!string.IsNullOrEmpty(pTitle))
                                    SolidWorksComHelper.CallInt(propMgr, "Add3", pTitle, 30, $"Люк ревізійний {it.BoxDrawing}", 1);
                                if (!string.IsNullOrEmpty(pW))
                                    SolidWorksComHelper.CallInt(propMgr, "Add3", pW, 30, it.BoxWMm.ToString("0.#", CultureInfo.InvariantCulture), 1);
                                if (!string.IsNullOrEmpty(pH))
                                    SolidWorksComHelper.CallInt(propMgr, "Add3", pH, 30, it.BoxHMm.ToString("0.#", CultureInfo.InvariantCulture), 1);
                                if (!string.IsNullOrEmpty(pD))
                                    SolidWorksComHelper.CallInt(propMgr, "Add3", pD, 30, it.DepthMm.ToString("0.#", CultureInfo.InvariantCulture), 1);
                                if (!string.IsNullOrEmpty(pQty))
                                    SolidWorksComHelper.CallInt(propMgr, "Add3", pQty, 30, it.Count.ToString(CultureInfo.InvariantCulture), 1);
                            }

                            done++;
                            Dispatcher.Invoke(() => it.Status = Loc.T("swmacro.status.ok"));
                        }
                        catch (Exception ex)
                        {
                            Dispatcher.Invoke(() => it.Status = Loc.T("swmacro.status.error") + ": " + ex.Message);
                        }
                    }

                    SolidWorksComHelper.CallBool(doc, "EditRebuild3");
                    try
                    {
                        object eqMgr = SolidWorksComHelper.Call(doc, "GetEquationMgr");
                        if (eqMgr != null) SolidWorksComHelper.CallInt(eqMgr, "EvaluateAll");
                        SolidWorksComHelper.CallBool(doc, "EditRebuild3");
                    }
                    catch { }
                    if (saveModel)
                    {
                        object[] saveArgs = { 1, 0, 0 };
                        var pmod = new ParameterModifier(3);
                        pmod[1] = true;
                        pmod[2] = true;
                        doc.GetType().InvokeMember("Save3", BindingFlags.InvokeMethod, null, doc, saveArgs, new[] { pmod }, null, null);
                    }
                    return done;
                });

                StatusText.Text = string.Format(Loc.T("swsync.done"), okCount, selected.Count);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SyncButton.IsEnabled = true;
            }
        }

        private static void SetDimensionMm(object doc, string varOrDimName, double mm)
        {
            if (string.IsNullOrWhiteSpace(varOrDimName) || mm <= 0) return;
            string cleanName = varOrDimName.Trim().Trim('"');

            // 1. Try SolidWorks Global Variable (EquationMgr) if no '@' or if found in EquationMgr
            try
            {
                object eqMgr = SolidWorksComHelper.Call(doc, "GetEquationMgr");
                if (eqMgr != null)
                {
                    int eqCount = SolidWorksComHelper.CallInt(eqMgr, "GetCount");
                    for (int i = 0; i < eqCount; i++)
                    {
                        string eq = SolidWorksComHelper.CallString(eqMgr, "Equation", i);
                        if (string.IsNullOrWhiteSpace(eq)) continue;
                        int eqPos = eq.IndexOf('=');
                        if (eqPos <= 0) continue;
                        string lhs = eq.Substring(0, eqPos).Trim().Trim('"');
                        if (string.Equals(lhs, cleanName, StringComparison.OrdinalIgnoreCase))
                        {
                            string newEq = $"\"{lhs}\" = {mm.ToString("0.###", CultureInfo.InvariantCulture)}";
                            try
                            {
                                // 2 = swThisConfiguration
                                SolidWorksComHelper.CallInt(eqMgr, "SetEquationAndConfigurationOption", i, newEq, 2, null);
                            }
                            catch
                            {
                                eqMgr.GetType().InvokeMember("Equation", BindingFlags.SetProperty, null, eqMgr, new object[] { i, newEq });
                            }
                            return;
                        }
                    }
                }
            }
            catch { }

            // 2. Fallback to direct sketch/feature dimension (e.g. D1@Sketch1)
            object param = SolidWorksComHelper.Call(doc, "Parameter", cleanName);
            if (param != null)
                SolidWorksComHelper.CallInt(param, "SetSystemValue3", mm / 1000.0, 2, null); // 2 = swThisConfiguration
        }
    }
}
