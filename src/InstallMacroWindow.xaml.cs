using System;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class InstallMacroWindow : Window
    {
        public MacroDefinition InstalledMacro { get; private set; }

        public InstallMacroWindow()
        {
            InitializeComponent();
        }

        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("swmacro.install.title"),
                Filter = "SolidWorks Macros (*.swp;*.swb;*.dll)|*.swp;*.swb;*.dll|All files (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) == true)
            {
                FilePathBox.Text = dlg.FileName;
                if (string.IsNullOrWhiteSpace(NameBox.Text))
                    NameBox.Text = Path.GetFileNameWithoutExtension(dlg.FileName);
            }
        }

        private void Install_Click(object sender, RoutedEventArgs e)
        {
            string path = FilePathBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                MessageBox.Show(this, Loc.T("swmacro.err.macrofilemissing"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                InstalledMacro = SolidWorksMacroStore.InstallMacroFile(
                    sourceFilePath: path,
                    name: NameBox.Text,
                    category: CategoryBox.Text,
                    description: DescBox.Text,
                    moduleName: ModuleBox.Text,
                    procedureName: ProcBox.Text,
                    supportsPrt: PrtCheck.IsChecked == true,
                    supportsAsm: AsmCheck.IsChecked == true,
                    supportsDrw: DrwCheck.IsChecked == true,
                    copyToLibrary: CopyCheck.IsChecked == true);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
