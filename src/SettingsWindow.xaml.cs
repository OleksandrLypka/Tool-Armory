using System.Windows;

namespace ToolArmory
{
    /// <summary>Dialog with the program settings (units of measurement, tolerance mode, language).</summary>
    public partial class SettingsWindow : Window
    {
        public LengthUnit InputUnit { get; private set; }
        public LengthUnit ParamUnit { get; private set; }
        public LengthUnit DisplayUnit { get; private set; }
        public bool SeparateTolerance { get; private set; }
        public BoxRounding BoxRounding { get; private set; }
        public AppLanguage SelectedLanguage { get; private set; }
        public AppLanguage SelectedSwPropertyLanguage { get; private set; }
        public bool StartWithWindows { get; private set; }
        public bool MinimizeToTray { get; private set; }
        public bool DeadlineRemindersEnabled { get; private set; }
        public int DeadlineReminderDaysBefore { get; private set; }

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
            SystemHeader.Text = Loc.T("set.system");
            StartWithWindowsCheck.Content = Loc.T("set.startup");
            MinimizeToTrayCheck.Content = Loc.T("set.tray");
            DeadlineRemindersCheck.Content = Loc.T("set.reminders");
            ReminderDaysLabel.Text = Loc.T("set.reminder_days");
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
    }
}
