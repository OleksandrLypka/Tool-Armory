using System.Windows;
using Microsoft.Win32;

namespace ToolArmory
{
    /// <summary>Dialog with the program settings (units of measurement, tolerance mode, language, global backup).</summary>
    public partial class SettingsWindow : Window
    {
        public LengthUnit InputUnit { get; private set; }
        public LengthUnit ParamUnit { get; private set; }
        public LengthUnit DisplayUnit { get; private set; }
        public bool SeparateTolerance { get; private set; }
        public BoxRounding BoxRounding { get; private set; }
        public AppLanguage SelectedLanguage { get; private set; }
        public AppLanguage SelectedSwPropertyLanguage { get; private set; }
        public AppTheme SelectedTheme { get; private set; }
        public double StandardWorkdayHours { get; private set; } = 8.0;
        public bool StartWithWindows { get; private set; }
        public bool MinimizeToTray { get; private set; }
        public bool DeadlineRemindersEnabled { get; private set; }
        public int DeadlineReminderDaysBefore { get; private set; }
        public bool ImportedFullBackup { get; private set; }

        private static readonly int[] ReminderDayChoices = { 0, 1, 2, 3, 7 };

        public SettingsWindow(Settings current)
        {
            InitializeComponent();

            Title = Loc.T("set.title");
            UnitsHeader.Text = Loc.T("set.units");
            InputUnitLabel.Text = Loc.T("set.input");
            ParamUnitLabel.Text = Loc.T("set.params");
            DisplayUnitLabel.Text = Loc.T("set.display");
            ToleranceLabel.Text = Loc.T("set.tolerance");
            RoundingLabel.Text = Loc.T("set.rounding");
            LanguageLabel.Text = Loc.T("set.language");
            SwPropLangLabel.Text = Loc.T("set.swproplang");
            ThemeLabel.Text = Loc.T("set.theme");
            WorkdayHoursLabel.Text = Loc.T("set.workday_hours");
            SystemHeader.Text = Loc.T("set.system");
            StartWithWindowsCheck.Content = Loc.T("set.startup");
            MinimizeToTrayCheck.Content = Loc.T("set.tray");
            DeadlineRemindersCheck.Content = Loc.T("set.reminders");
            ReminderDaysLabel.Text = Loc.T("set.reminder_days");
            BackupHeader.Text = Loc.T("set.backup.hdr");
            IncludeProjectsBackupCheck.Content = Loc.T("set.backup.include_proj");
            ExportAllSettingsButton.Content = Loc.T("set.backup.export");
            ImportAllSettingsButton.Content = Loc.T("set.backup.import");
            NoteText.Text = Loc.T("set.note");
            VersionText.Text = Loc.T("set.version", AppInfo.VersionText) + "  |  " + Loc.T("set.author", AppInfo.Author);
            OkButton.Content = Loc.T("btn.ok");
            CancelButton.Content = Loc.T("btn.cancel");
            CleanLegacySavesButton.Content = Loc.T("set.clean_legacy");
            CleanLegacySavesButton.Visibility = SettingsStore.HasLegacySaves() ? Visibility.Visible : Visibility.Collapsed;

            // Order of items = order of the enum values (Cm, Mm) / (false, true) / (Uk, En, Pl)
            foreach (var box in new[] { InputUnitBox, ParamUnitBox, DisplayUnitBox })
            {
                box.Items.Add(UnitHelper.Name(LengthUnit.Cm));
                box.Items.Add(UnitHelper.Name(LengthUnit.Mm));
            }
            ToleranceBox.Items.Add(Loc.T("set.tol.sym"));
            ToleranceBox.Items.Add(Loc.T("set.tol.sep"));
            RoundingBox.Items.Add(Loc.T("set.round.nearest"));
            RoundingBox.Items.Add(Loc.T("set.round.up"));
            RoundingBox.Items.Add(Loc.T("set.round.down"));
            LanguageBox.Items.Add("Українська");
            LanguageBox.Items.Add("English");
            LanguageBox.Items.Add("Polski");
            SwPropLangBox.Items.Add("Українська (ЄСКД)");
            SwPropLangBox.Items.Add("English (ISO)");
            SwPropLangBox.Items.Add("Polski");
            ThemeBox.Items.Add(Loc.T("set.theme.light"));
            ThemeBox.Items.Add(Loc.T("set.theme.dark"));

            ReminderDaysBox.Items.Add(Loc.T("set.reminder_days.0"));
            ReminderDaysBox.Items.Add(Loc.T("set.reminder_days.1"));
            ReminderDaysBox.Items.Add(Loc.T("set.reminder_days.2"));
            ReminderDaysBox.Items.Add(Loc.T("set.reminder_days.3"));
            ReminderDaysBox.Items.Add(Loc.T("set.reminder_days.7"));

            InputUnitBox.SelectedIndex = (int)current.InputUnit;
            ParamUnitBox.SelectedIndex = (int)current.ParamUnit;
            DisplayUnitBox.SelectedIndex = (int)current.DisplayUnit;
            ToleranceBox.SelectedIndex = current.SeparateTolerance ? 1 : 0;
            RoundingBox.SelectedIndex = (int)current.BoxRounding;
            LanguageBox.SelectedIndex = (int)current.Language;
            SwPropLangBox.SelectedIndex = (int)current.SwPropertyLanguage;
            ThemeBox.SelectedIndex = (int)current.Theme;
            WorkdayHoursBox.Text = (current.StandardWorkdayHours >= 1 && current.StandardWorkdayHours <= 24 ? current.StandardWorkdayHours : 8.0)
                .ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

            StartWithWindowsCheck.IsChecked = WindowsStartupHelper.IsEnabled() || current.StartWithWindows;
            MinimizeToTrayCheck.IsChecked = current.MinimizeToTray;
            DeadlineRemindersCheck.IsChecked = current.DeadlineRemindersEnabled;
            int dayIdx = System.Array.IndexOf(ReminderDayChoices, current.DeadlineReminderDaysBefore);
            ReminderDaysBox.SelectedIndex = dayIdx >= 0 ? dayIdx : 1;
            ReminderDaysBox.IsEnabled = current.DeadlineRemindersEnabled;
        }

        private void Reminders_Toggled(object sender, RoutedEventArgs e)
        {
            if (ReminderDaysBox != null)
                ReminderDaysBox.IsEnabled = DeadlineRemindersCheck.IsChecked == true;
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            InputUnit = (LengthUnit)InputUnitBox.SelectedIndex;
            ParamUnit = (LengthUnit)ParamUnitBox.SelectedIndex;
            DisplayUnit = (LengthUnit)DisplayUnitBox.SelectedIndex;
            SeparateTolerance = ToleranceBox.SelectedIndex == 1;
            BoxRounding = (BoxRounding)RoundingBox.SelectedIndex;
            SelectedLanguage = (AppLanguage)LanguageBox.SelectedIndex;
            SelectedSwPropertyLanguage = (AppLanguage)Math.Max(0, SwPropLangBox.SelectedIndex);
            SelectedTheme = (AppTheme)Math.Clamp(ThemeBox.SelectedIndex, 0, 1);
            string whRaw = (WorkdayHoursBox.Text ?? "").Trim().Replace(',', '.');
            StandardWorkdayHours = double.TryParse(whRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double wh) && wh >= 1 && wh <= 24 ? wh : 8.0;
            StartWithWindows = StartWithWindowsCheck.IsChecked == true;
            MinimizeToTray = MinimizeToTrayCheck.IsChecked == true;
            DeadlineRemindersEnabled = DeadlineRemindersCheck.IsChecked == true;
            int rIdx = Math.Clamp(ReminderDaysBox.SelectedIndex, 0, ReminderDayChoices.Length - 1);
            DeadlineReminderDaysBefore = ReminderDayChoices[rIdx];
            DialogResult = true;
        }

        private void CleanLegacySaves_Click(object sender, RoutedEventArgs e)
        {
            var confirm = MessageBox.Show(
                this,
                Loc.T("set.clean_legacy.confirm", SettingsStore.LegacyDirectory),
                Title,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                SettingsStore.CleanLegacySaves();
                CleanLegacySavesButton.Visibility = Visibility.Collapsed;
                MessageBox.Show(this, Loc.T("set.clean_legacy.done"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportAllSettings_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "ToolArmory Backup (*.tabackup.json)|*.tabackup.json|JSON (*.json)|*.json",
                DefaultExt = ".tabackup.json",
                FileName = $"ToolArmory_Backup_{System.DateTime.Now:yyyy-MM-dd}.tabackup.json"
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                bool includeProj = IncludeProjectsBackupCheck.IsChecked == true;
                int count = SettingsBundleStore.ExportAll(dlg.FileName, includeProj);
                MessageBox.Show(this, Loc.T("set.backup.export_ok", count, dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ImportAllSettings_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "ToolArmory Backup (*.tabackup.json;*.json)|*.tabackup.json;*.json|All files (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) != true) return;

            var confirm = MessageBox.Show(
                this,
                Loc.T("set.backup.import_confirm"),
                Title,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var (count, loaded) = SettingsBundleStore.ImportAll(dlg.FileName);
                InputUnitBox.SelectedIndex = (int)loaded.InputUnit;
                ParamUnitBox.SelectedIndex = (int)loaded.ParamUnit;
                DisplayUnitBox.SelectedIndex = (int)loaded.DisplayUnit;
                ToleranceBox.SelectedIndex = loaded.SeparateTolerance ? 1 : 0;
                RoundingBox.SelectedIndex = (int)loaded.BoxRounding;
                LanguageBox.SelectedIndex = (int)loaded.Language;
                SwPropLangBox.SelectedIndex = (int)loaded.SwPropertyLanguage;
                StartWithWindowsCheck.IsChecked = loaded.StartWithWindows;
                MinimizeToTrayCheck.IsChecked = loaded.MinimizeToTray;
                DeadlineRemindersCheck.IsChecked = loaded.DeadlineRemindersEnabled;
                int dayIdx = System.Array.IndexOf(ReminderDayChoices, loaded.DeadlineReminderDaysBefore);
                ReminderDaysBox.SelectedIndex = dayIdx >= 0 ? dayIdx : 1;
                ReminderDaysBox.IsEnabled = loaded.DeadlineRemindersEnabled;

                ImportedFullBackup = true;
                MessageBox.Show(this, Loc.T("set.backup.import_ok", count), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
