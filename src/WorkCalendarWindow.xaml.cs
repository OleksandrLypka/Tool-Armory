using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class WorkCalendarWindow : Window
    {
        private sealed class NoteListRow
        {
            public DateTime Date { get; set; }
            public string DateLabel => Date.ToString("dd.MM.yyyy (ddd)");
            public string BadgeText { get; set; } = "";
            public string NotePreview { get; set; } = "";
        }

        private WorkCalendarData _data;
        private int _viewYear = DateTime.Today.Year;
        private int _viewMonth = DateTime.Today.Month;
        private DateTime _selectedDate = DateTime.Today;
        private readonly HashSet<DateTime> _selectedDates = new() { DateTime.Today };
        private bool _loadingEditor = true;
        private bool _updatingVac = true;
        private VacationCalcResult _lastVacResult;
        private UndoRedoController _undo;

        public WorkCalendarWindow()
        {
            InitializeComponent();
            _data = WorkCalendarStore.Load();
            double savedWorkday = SettingsStore.Load().StandardWorkdayHours;
            if (savedWorkday >= 1 && savedWorkday <= 24)
                _data.StandardDayHours = savedWorkday;
            StdHoursBox.Text = _data.StandardDayHours.ToString("0.#", CultureInfo.InvariantCulture);

            PopulateStatusCombo();
            BuildWeekdayHeaders();
            RenderMonth();
            LoadSelectedDayEditor();
            RefreshNotesList();

            // Initialize Vacation Calculator defaults
            _updatingVac = true;
            VacStartPicker.SelectedDate = DateTime.Today.AddDays(1);
            VacAnnualBox.Text = _data.AnnualVacationDays.ToString(CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(_data.VacationSplitSpec))
                _data.VacationSplitSpec = _data.AnnualVacationDays > 14 ? $"14+{_data.AnnualVacationDays - 14}" : _data.AnnualVacationDays.ToString(CultureInfo.InvariantCulture);
            VacSplitBox.Text = _data.VacationSplitSpec;
            _updatingVac = false;
            _loadingEditor = false;
            RebuildVacationSplitButtons();
            RecalcVacation(syncEndPicker: true);
            _undo = UndoRedoManager.Attach(this, CaptureSnapshot, RestoreSnapshot);

            Action<AppTheme> onTheme = _ => RenderMonth();
            ThemeManager.ThemeChanged += onTheme;
            Closing += (_, _) =>
            {
                ThemeManager.ThemeChanged -= onTheme;
                WorkCalendarStore.Save(_data);
            };
        }

        private void PopulateStatusCombo()
        {
            DayStatusCombo.Items.Clear();
            foreach (WorkDayStatus st in Enum.GetValues(typeof(WorkDayStatus)))
            {
                var (icon, _, _, _, _) = WorkCalendarStore.GetStatusVisual(st);
                string label = string.IsNullOrEmpty(icon)
                    ? WorkCalendarStore.GetStatusFullName(st)
                    : $"{icon} {WorkCalendarStore.GetStatusFullName(st)}";
                DayStatusCombo.Items.Add(new ComboBoxItem { Content = label, Tag = st });
            }
        }

        private void BuildWeekdayHeaders()
        {
            WeekHeadersGrid.Children.Clear();
            string[] names = Loc.T("cal.weekdays").Split('|');
            for (int i = 0; i < 7; i++)
            {
                string txt = i < names.Length ? names[i] : "";
                bool isWknd = i >= 5;
                WeekHeadersGrid.Children.Add(new TextBlock
                {
                    Text = txt,
                    FontWeight = FontWeights.Bold,
                    FontSize = 11.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = isWknd
                        ? new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26))
                        : new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69))
                });
            }
        }

        private void RenderMonth()
        {
            var firstOfMonth = new DateTime(_viewYear, _viewMonth, 1);
            string[] months = Loc.T("cal.months").Split('|');
            string mName = (_viewMonth >= 1 && _viewMonth <= months.Length) ? months[_viewMonth - 1] : firstOfMonth.ToString("MMMM");
            MonthTitleText.Text = $"{mName} {_viewYear}";

            // Monday = 0 .. Sunday = 6
            int offset = ((int)firstOfMonth.DayOfWeek + 6) % 7;
            var gridStart = firstOfMonth.AddDays(-offset);

            CalendarDaysGrid.Children.Clear();

            for (int i = 0; i < 42; i++)
            {
                DateTime dt = gridStart.AddDays(i);
                bool inMonth = dt.Month == _viewMonth && dt.Year == _viewYear;
                bool isToday = dt.Date == DateTime.Today;
                bool isSelected = _selectedDates.Contains(dt.Date);
                bool isWeekend = dt.DayOfWeek == DayOfWeek.Saturday || dt.DayOfWeek == DayOfWeek.Sunday;

                _data.Days.TryGetValue(WorkCalendarStore.Key(dt), out var rec);
                var status = rec?.Status ?? WorkDayStatus.None;
                var (icon, shortLbl, bgHex, borderHex, fgHex) = WorkCalendarStore.GetStatusVisual(status);

                bool dark = ThemeManager.IsDark;
                Brush cellBg = status != WorkDayStatus.None
                    ? BrushFromHex(bgHex)
                    : (dark
                        ? (isWeekend ? BrushFromHex("#162032") : BrushFromHex("#1E293B"))
                        : (isWeekend ? BrushFromHex("#F8FAFC") : Brushes.White));

                Brush cellBorder = isSelected
                    ? BrushFromHex("#2563EB")
                    : (isToday ? BrushFromHex("#3B82F6") : BrushFromHex(status != WorkDayStatus.None ? borderHex : (dark ? "#334155" : "#E2E8F0")));

                var contentStack = new StackPanel { Margin = new Thickness(4, 3, 4, 3) };

                // Top row: day number + overtime / note icons
                var topDock = new DockPanel();
                var badgesPanel = new StackPanel { Orientation = Orientation.Horizontal };
                DockPanel.SetDock(badgesPanel, Dock.Right);

                if (rec != null && rec.OvertimeHours > 0)
                {
                    badgesPanel.Children.Add(new Border
                    {
                        Background = BrushFromHex("#1D4ED8"),
                        CornerRadius = new CornerRadius(3),
                        Padding = new Thickness(3, 0, 3, 0),
                        Margin = new Thickness(2, 0, 0, 0),
                        Child = new TextBlock
                        {
                            Text = $"+{rec.OvertimeHours:0.#}",
                            FontSize = 9.5,
                            FontWeight = FontWeights.Bold,
                            Foreground = Brushes.White
                        }
                    });
                }
                if (rec != null && !string.IsNullOrWhiteSpace(rec.Note))
                {
                    badgesPanel.Children.Add(new TextBlock
                    {
                        Text = "📝",
                        FontSize = 10,
                        Margin = new Thickness(2, 0, 0, 0),
                        ToolTip = rec.Note
                    });
                }
                topDock.Children.Add(badgesPanel);

                var dayNum = new TextBlock
                {
                    Text = dt.Day.ToString(),
                    FontWeight = isToday || isSelected ? FontWeights.Bold : FontWeights.SemiBold,
                    FontSize = 12.5,
                    Foreground = !inMonth
                        ? BrushFromHex("#64748B")
                        : (isWeekend
                            ? BrushFromHex(dark ? "#F87171" : "#DC2626")
                            : BrushFromHex(dark ? "#F1F5F9" : "#0F172A"))
                };
                topDock.Children.Add(dayNum);
                contentStack.Children.Add(topDock);

                // Status badge line
                if (status != WorkDayStatus.None)
                {
                    string extra = "";
                    if ((status == WorkDayStatus.WeekendHours || status == WorkDayStatus.WeekendFull || status == WorkDayStatus.WeekendHalf || status == WorkDayStatus.LeftHalf) && rec.CustomHours > 0)
                        extra = Loc.T("cs.x0024", $"{rec.CustomHours:0.#}");
                    contentStack.Children.Add(new TextBlock
                    {
                        Text = $"{icon} {shortLbl}{extra}",
                        FontSize = 10.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = BrushFromHex(fgHex),
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Margin = new Thickness(0, 3, 0, 0)
                    });
                }

                // Short note preview on tile
                if (rec != null && !string.IsNullOrWhiteSpace(rec.Note))
                {
                    string firstLine = rec.Note.Replace("\r", "").Split('\n').FirstOrDefault()?.Trim() ?? "";
                    contentStack.Children.Add(new TextBlock
                    {
                        Text = firstLine,
                        FontSize = 9.5,
                        Foreground = BrushFromHex(dark ? "#CBD5E1" : "#475569"),
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Margin = new Thickness(0, 2, 0, 0)
                    });
                }

                var btn = new Button
                {
                    Tag = dt,
                    Content = contentStack,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    VerticalContentAlignment = VerticalAlignment.Top,
                    Background = cellBg,
                    BorderBrush = cellBorder,
                    BorderThickness = isSelected ? new Thickness(2.2) : (isToday ? new Thickness(1.6) : new Thickness(1)),
                    Margin = new Thickness(2),
                    Padding = new Thickness(1),
                    Opacity = inMonth ? 1.0 : 0.45,
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                btn.Click += DayCell_Click;
                CalendarDaysGrid.Children.Add(btn);
            }

            UpdateSummaries();
            if (!_updatingVac && VacStartPicker != null)
                RecalcVacation(syncEndPicker: false);
        }

        private void UpdateSummaries()
        {
            var mSum = WorkCalendarStore.ComputeSummary(_data, _viewYear, _viewMonth);
            var ySum = WorkCalendarStore.ComputeSummary(_data, _viewYear, null);

            string[] months = Loc.T("cal.months").Split('|');
            string mName = (_viewMonth >= 1 && _viewMonth <= months.Length) ? months[_viewMonth - 1] : _viewMonth.ToString();

            MonthSumHeader.Text = $"{Loc.T("cal.sum.month")}: {mName} {_viewYear}";
            MonthSumText.Text = FormatSummary(mSum);

            YearSumHeader.Text = $"{Loc.T("cal.sum.year")}: {_viewYear}";
            var bal = WorkCalendarStore.ComputeVacationBalance(_data, DateTime.Today);
            string vacLine = bal.BasedOnHireDate
                ? Loc.T("cal.sum.vac_workyear", bal.RemainingInPeriod, bal.AnnualAllowance, bal.PeriodStart.ToString("dd.MM.yy"), bal.PeriodEnd.ToString("dd.MM.yy"))
                : Loc.T("cal.sum.vac_calyear", bal.RemainingInPeriod, bal.AnnualAllowance, bal.WorkingYearNumber);
            YearSumText.Text = FormatSummary(ySum) + Environment.NewLine + vacLine;

            UpdateVacationBalanceCard(bal);
        }

        private void UpdateVacationBalanceCard(VacationBalanceSummary bal)
        {
            if (VacBalanceHeaderText == null) return;

            if (bal.BasedOnHireDate && bal.HireDate.HasValue)
            {
                VacBalanceHeaderText.Text = Loc.T("cal.vac.bal.hdr_hire",
                    bal.WorkingYearNumber,
                    bal.PeriodStart.ToString("dd.MM.yyyy"),
                    bal.PeriodEnd.ToString("dd.MM.yyyy"));
                JumpToHireDateBtn.Visibility = Visibility.Visible;

                VacBalanceRemainingText.Text = bal.RemainingInPeriod >= 0
                    ? Loc.T("cal.vac.bal.rem_ok", bal.RemainingInPeriod, bal.AnnualAllowance)
                    : Loc.T("cal.vac.bal.rem_over", Math.Abs(bal.RemainingInPeriod), bal.AnnualAllowance);

                VacBalanceDetailsText.Text = Loc.T("cal.vac.bal.det_hire",
                    bal.HireDate.Value.ToString("dd.MM.yyyy"),
                    bal.UsedInPeriod,
                    $"{bal.AccruedSinceHire:0.#}",
                    bal.UsedTotalSinceHire,
                    $"{bal.RemainingAccrued:0.#}");
            }
            else
            {
                VacBalanceHeaderText.Text = Loc.T("cal.vac.bal.hdr_cal", bal.WorkingYearNumber);
                JumpToHireDateBtn.Visibility = Visibility.Collapsed;

                VacBalanceRemainingText.Text = bal.RemainingInPeriod >= 0
                    ? Loc.T("cal.vac.bal.rem_ok", bal.RemainingInPeriod, bal.AnnualAllowance)
                    : Loc.T("cal.vac.bal.rem_over", Math.Abs(bal.RemainingInPeriod), bal.AnnualAllowance);

                VacBalanceDetailsText.Text = Loc.T("cal.vac.bal.det_nohire", bal.UsedInPeriod);
            }

            var chunks = WorkCalendarStore.ParseVacationSplit(_data.VacationSplitSpec, _data.AnnualVacationDays);
            if (chunks.Count > 1)
            {
                string splitLine = WorkCalendarStore.FormatVacationSplitProgress(chunks, bal.UsedInPeriod, bal.TakenBlocksInPeriod);
                if (!string.IsNullOrWhiteSpace(splitLine))
                    VacBalanceDetailsText.Text += Environment.NewLine + splitLine;
            }
        }

        private void JumpToHireDate_Click(object sender, RoutedEventArgs e)
        {
            var hire = WorkCalendarStore.GetHireDate(_data);
            if (!hire.HasValue) return;
            _viewYear = hire.Value.Year;
            _viewMonth = hire.Value.Month;
            _selectedDate = hire.Value;
            _selectedDates.Clear();
            _selectedDates.Add(hire.Value);
            LoadSelectedDayEditor();
            RenderMonth();
            RightTabControl.SelectedIndex = 0;
        }

        private static string FormatSummary(WorkCalendarSummary s)
        {
            string balSign = s.CompBalanceHours > 0 ? "+" : "";
            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cal.sum.line1", s.PresentDays + s.TripDays + s.RemoteDays, $"{s.TotalWorkedHours:0.#}", $"{s.OvertimeHours:0.#}"));
            sb.AppendLine(Loc.T("cal.sum.line2", s.WeekendWorkDays, $"{s.WeekendWorkedHours:0.#}", s.FullLeaveDays + s.HalfLeaveDays, $"{s.LeaveMissedHours:0.#}"));
            sb.Append(Loc.T("cal.sum.line3", s.SickDays, s.VacationDays, s.AbsentDays, $"{balSign}{s.CompBalanceHours:0.#}"));
            return sb.ToString();
        }

        private void DayCell_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not DateTime rawDt) return;
            DateTime dt = rawDt.Date;

            var mods = System.Windows.Input.Keyboard.Modifiers;
            bool shift = (mods & System.Windows.Input.ModifierKeys.Shift) != 0;
            bool ctrl = (mods & System.Windows.Input.ModifierKeys.Control) != 0 || (MultiSelectCheck?.IsChecked == true);

            if (shift)
            {
                DateTime start = _selectedDate <= dt ? _selectedDate : dt;
                DateTime end = _selectedDate <= dt ? dt : _selectedDate;
                if (!ctrl) _selectedDates.Clear();
                for (DateTime cur = start; cur <= end; cur = cur.AddDays(1))
                    _selectedDates.Add(cur);
                _selectedDate = dt;
            }
            else if (ctrl)
            {
                if (_selectedDates.Contains(dt))
                {
                    if (_selectedDates.Count > 1)
                        _selectedDates.Remove(dt);
                }
                else
                {
                    _selectedDates.Add(dt);
                }
                _selectedDate = dt;
            }
            else
            {
                _selectedDates.Clear();
                _selectedDates.Add(dt);
                _selectedDate = dt;
            }

            if (dt.Year != _viewYear || dt.Month != _viewMonth)
            {
                _viewYear = dt.Year;
                _viewMonth = dt.Month;
            }
            LoadSelectedDayEditor();
            RenderMonth();
        }

        private void ResetSelection_Click(object sender, RoutedEventArgs e)
        {
            _selectedDates.Clear();
            _selectedDates.Add(_selectedDate);
            if (MultiSelectCheck != null) MultiSelectCheck.IsChecked = false;
            LoadSelectedDayEditor();
            RenderMonth();
        }

        private void LoadSelectedDayEditor()
        {
            _loadingEditor = true;
            try
            {
                bool multi = _selectedDates.Count > 1;
                if (ResetSelectionBtn != null)
                    ResetSelectionBtn.Visibility = multi ? Visibility.Visible : Visibility.Collapsed;

                if (multi)
                {
                    var ordered = _selectedDates.OrderBy(d => d).ToList();
                    SelectedDateTitle.Text = Loc.T("cal.multi.title", ordered.Count, ordered[0].ToString("dd.MM"), ordered[^1].ToString("dd.MM.yyyy"));
                    if (MultiSelectHintText != null)
                        MultiSelectHintText.Text = Loc.T("cal.multi.note_hint");

                    // Reflect common status if all selected days share the same one, else show primary day's status
                    var firstRec = _data.Days.TryGetValue(WorkCalendarStore.Key(_selectedDate), out var r0) ? r0 : null;
                    var st = firstRec?.Status ?? WorkDayStatus.None;
                    DayStatusCombo.SelectedIndex = Math.Clamp((int)st, 0, DayStatusCombo.Items.Count - 1);
                    CustomHoursBox.Text = firstRec != null && firstRec.CustomHours > 0
                        ? firstRec.CustomHours.ToString("0.##", CultureInfo.InvariantCulture)
                        : "";
                    OvertimeHoursBox.Text = "";
                    DayNoteBox.Text = ""; // Empty so existing per-day notes are NOT overwritten unless user types a note
                    UpdateHoursFieldState(st);
                }
                else
                {
                    SelectedDateTitle.Text = _selectedDate.ToString("dd.MM.yyyy (dddd)");
                    if (MultiSelectHintText != null)
                        MultiSelectHintText.Text = Loc.T("cal.multi.hint");

                    _data.Days.TryGetValue(WorkCalendarStore.Key(_selectedDate), out var rec);
                    var st = rec?.Status ?? WorkDayStatus.None;
                    DayStatusCombo.SelectedIndex = Math.Clamp((int)st, 0, DayStatusCombo.Items.Count - 1);

                    CustomHoursBox.Text = rec != null && rec.CustomHours > 0
                        ? rec.CustomHours.ToString("0.##", CultureInfo.InvariantCulture)
                        : "";
                    OvertimeHoursBox.Text = rec != null && rec.OvertimeHours > 0
                        ? rec.OvertimeHours.ToString("0.##", CultureInfo.InvariantCulture)
                        : "";
                    DayNoteBox.Text = rec?.Note ?? "";

                    UpdateHoursFieldState(st);
                }
            }
            finally
            {
                _loadingEditor = false;
            }
        }

        private static bool StatusUsesCustomHours(WorkDayStatus st) =>
            st == WorkDayStatus.LeftHalf ||
            st == WorkDayStatus.WeekendFull ||
            st == WorkDayStatus.WeekendHalf ||
            st == WorkDayStatus.WeekendHours;

        private void UpdateHoursFieldState(WorkDayStatus st)
        {
            bool needsHours = StatusUsesCustomHours(st);
            CustomHoursBox.IsEnabled = needsHours;
            CustomHoursLabel.Text = st == WorkDayStatus.LeftHalf
                ? Loc.T("cal.lbl.hours_worked_half")
                : Loc.T("cal.lbl.hours_wknd");
        }

        private void QuickStatus_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string name && Enum.TryParse<WorkDayStatus>(name, out var st))
            {
                // Auto-fill standard hours for the clicked preset so user sees & can tweak it immediately
                if (st == WorkDayStatus.WeekendFull)
                {
                    _loadingEditor = true;
                    CustomHoursBox.Text = _data.StandardDayHours.ToString("0.#", CultureInfo.InvariantCulture);
                    _loadingEditor = false;
                }
                else if (st == WorkDayStatus.WeekendHalf || st == WorkDayStatus.LeftHalf)
                {
                    _loadingEditor = true;
                    CustomHoursBox.Text = (_data.StandardDayHours * 0.5).ToString("0.#", CultureInfo.InvariantCulture);
                    _loadingEditor = false;
                }

                if (DayStatusCombo.SelectedIndex == (int)st)
                    SaveEditorToCurrentDay(applyStatus: true, applyHours: true, applyOvertime: false, applyNote: false);
                else
                    DayStatusCombo.SelectedIndex = (int)st;

                if (st == WorkDayStatus.WeekendHours)
                {
                    CustomHoursBox.Focus();
                    CustomHoursBox.SelectAll();
                }
            }
        }

        private void DayEditor_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loadingEditor) return;
            var st = (WorkDayStatus)Math.Clamp(DayStatusCombo.SelectedIndex, 0, Enum.GetValues(typeof(WorkDayStatus)).Length - 1);
            UpdateHoursFieldState(st);

            // Auto-fill default hours when switching to a status that uses hours
            if (st == WorkDayStatus.WeekendFull)
            {
                _loadingEditor = true;
                CustomHoursBox.Text = _data.StandardDayHours.ToString("0.#", CultureInfo.InvariantCulture);
                _loadingEditor = false;
            }
            else if (st == WorkDayStatus.LeftHalf || st == WorkDayStatus.WeekendHalf || (st == WorkDayStatus.WeekendHours && string.IsNullOrWhiteSpace(CustomHoursBox.Text)))
            {
                _loadingEditor = true;
                CustomHoursBox.Text = (_data.StandardDayHours * 0.5).ToString("0.#", CultureInfo.InvariantCulture);
                _loadingEditor = false;
            }

            bool multi = _selectedDates.Count > 1;
            SaveEditorToCurrentDay(applyStatus: true, applyHours: true, applyOvertime: !multi, applyNote: !multi);
        }

        private void DayEditor_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_loadingEditor) return;
            bool multi = _selectedDates.Count > 1;
            if (!multi)
            {
                SaveEditorToCurrentDay(applyStatus: true, applyHours: true, applyOvertime: true, applyNote: true);
            }
            else
            {
                bool isHours = ReferenceEquals(sender, CustomHoursBox);
                bool isOt = ReferenceEquals(sender, OvertimeHoursBox);
                bool isNote = ReferenceEquals(sender, DayNoteBox);
                SaveEditorToCurrentDay(applyStatus: false, applyHours: isHours, applyOvertime: isOt, applyNote: isNote);
            }
        }

        private void SaveEditorToCurrentDay(bool applyStatus = true, bool applyHours = true, bool applyOvertime = true, bool applyNote = true)
        {
            var st = (WorkDayStatus)Math.Clamp(DayStatusCombo.SelectedIndex, 0, Enum.GetValues(typeof(WorkDayStatus)).Length - 1);
            double customH = ParseHours(CustomHoursBox.Text);
            double otH = ParseHours(OvertimeHoursBox.Text);
            string note = DayNoteBox.Text ?? "";

            foreach (var dt in _selectedDates)
            {
                string key = WorkCalendarStore.Key(dt);
                _data.Days.TryGetValue(key, out var existing);
                var rec = existing ?? new WorkDayRecord();

                if (applyStatus)
                {
                    rec.Status = st;
                    if (!StatusUsesCustomHours(st))
                        rec.CustomHours = 0;
                }
                if (applyHours)
                {
                    var effSt = applyStatus ? st : rec.Status;
                    rec.CustomHours = StatusUsesCustomHours(effSt) ? customH : 0;
                }
                if (applyOvertime)
                    rec.OvertimeHours = otH;
                if (applyNote)
                    rec.Note = note;

                if (rec.IsEmpty)
                    _data.Days.Remove(key);
                else
                    _data.Days[key] = rec;
            }

            WorkCalendarStore.Save(_data);
            _undo?.Record();
            RenderMonth();
            RefreshNotesList();
        }

        private string CaptureSnapshot() => JsonSerializer.Serialize(_data);

        private void RestoreSnapshot(string json)
        {
            var restored = JsonSerializer.Deserialize<WorkCalendarData>(json);
            if (restored == null) return;
            _data = restored;
            StdHoursBox.Text = _data.StandardDayHours.ToString("0.#", CultureInfo.InvariantCulture);
            WorkCalendarStore.Save(_data);
            LoadSelectedDayEditor();
            RenderMonth();
            RefreshNotesList();
        }

        private void ClearDay_Click(object sender, RoutedEventArgs e)
        {
            foreach (var dt in _selectedDates)
                _data.Days.Remove(WorkCalendarStore.Key(dt));
            WorkCalendarStore.Save(_data);
            _undo?.Record();
            LoadSelectedDayEditor();
            RenderMonth();
            RefreshNotesList();
        }

        private void StdHoursBox_LostFocus(object sender, RoutedEventArgs e)
        {
            double h = ParseHours(StdHoursBox.Text);
            if (h >= 1 && h <= 24)
            {
                _data.StandardDayHours = h;
                WorkCalendarStore.Save(_data);
                SettingsStore.Update(s => s.StandardWorkdayHours = h);
                UpdateSummaries();
            }
            else
            {
                StdHoursBox.Text = _data.StandardDayHours.ToString("0.#", CultureInfo.InvariantCulture);
            }
        }

        private void FillWorkdays_Click(object sender, RoutedEventArgs e)
        {
            int daysInMonth = DateTime.DaysInMonth(_viewYear, _viewMonth);
            DateTime limit = (_viewYear == DateTime.Today.Year && _viewMonth == DateTime.Today.Month)
                ? DateTime.Today
                : new DateTime(_viewYear, _viewMonth, daysInMonth);

            int added = 0;
            for (int d = 1; d <= daysInMonth; d++)
            {
                var dt = new DateTime(_viewYear, _viewMonth, d);
                if (dt > limit) break;
                if (dt.DayOfWeek == DayOfWeek.Saturday || dt.DayOfWeek == DayOfWeek.Sunday) continue;
                string key = WorkCalendarStore.Key(dt);
                if (!_data.Days.TryGetValue(key, out var rec) || rec.Status == WorkDayStatus.None)
                {
                    rec ??= new WorkDayRecord();
                    rec.Status = WorkDayStatus.Present;
                    _data.Days[key] = rec;
                    added++;
                }
            }

            WorkCalendarStore.Save(_data);
            _undo?.Record();
            LoadSelectedDayEditor();
            RenderMonth();
            MessageBox.Show(this, Loc.T("cal.fill.done", added), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void PrevMonth_Click(object sender, RoutedEventArgs e)
        {
            var dt = new DateTime(_viewYear, _viewMonth, 1).AddMonths(-1);
            _viewYear = dt.Year;
            _viewMonth = dt.Month;
            RenderMonth();
        }

        private void NextMonth_Click(object sender, RoutedEventArgs e)
        {
            var dt = new DateTime(_viewYear, _viewMonth, 1).AddMonths(1);
            _viewYear = dt.Year;
            _viewMonth = dt.Month;
            RenderMonth();
        }

        private void Today_Click(object sender, RoutedEventArgs e)
        {
            _selectedDates.Clear();
            _selectedDates.Add(DateTime.Today);
            _selectedDate = DateTime.Today;
            _viewYear = DateTime.Today.Year;
            _viewMonth = DateTime.Today.Month;
            LoadSelectedDayEditor();
            RenderMonth();
        }

        private void NotesSearchBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshNotesList();

        private void RefreshNotesList()
        {
            string q = NotesSearchBox?.Text?.Trim() ?? "";
            var rows = new List<NoteListRow>();

            foreach (var kv in _data.Days)
            {
                if (!WorkCalendarStore.TryParseKey(kv.Key, out var dt)) continue;
                var rec = kv.Value;
                if (rec == null) continue;
                bool hasNote = !string.IsNullOrWhiteSpace(rec.Note);
                bool hasSpecial = rec.Status != WorkDayStatus.None && rec.Status != WorkDayStatus.Present || rec.OvertimeHours > 0;
                if (!hasNote && !hasSpecial) continue;

                string stFull = WorkCalendarStore.GetStatusFullName(rec.Status);
                string otStr = rec.OvertimeHours > 0 ? Loc.T("cs.x0022", $"{rec.OvertimeHours:0.#}") : "";
                string badge = $"{stFull}{otStr}";

                if (!string.IsNullOrEmpty(q))
                {
                    bool hit = (rec.Note?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                               badge.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                               dt.ToString("dd.MM.yyyy").Contains(q, StringComparison.OrdinalIgnoreCase);
                    if (!hit) continue;
                }

                rows.Add(new NoteListRow
                {
                    Date = dt,
                    BadgeText = badge,
                    NotePreview = string.IsNullOrWhiteSpace(rec.Note) ? "—" : rec.Note.Trim()
                });
            }

            NotesListBox.ItemsSource = rows.OrderByDescending(r => r.Date).Take(120).ToList();
        }

        private void NotesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (NotesListBox.SelectedItem is not NoteListRow row) return;
            _selectedDates.Clear();
            _selectedDates.Add(row.Date);
            _selectedDate = row.Date;
            _viewYear = row.Date.Year;
            _viewMonth = row.Date.Month;
            LoadSelectedDayEditor();
            RenderMonth();
        }

        private void CopyMonthReport_Click(object sender, RoutedEventArgs e)
        {
            var sum = WorkCalendarStore.ComputeSummary(_data, _viewYear, _viewMonth);
            var sb = new StringBuilder();
            sb.AppendLine($"📅 {MonthTitleText.Text}");
            sb.AppendLine(FormatSummary(sum));
            sb.AppendLine();

            int days = DateTime.DaysInMonth(_viewYear, _viewMonth);
            for (int d = 1; d <= days; d++)
            {
                var dt = new DateTime(_viewYear, _viewMonth, d);
                if (!_data.Days.TryGetValue(WorkCalendarStore.Key(dt), out var rec) || rec.IsEmpty) continue;
                string st = WorkCalendarStore.GetStatusFullName(rec.Status);
                string hrs = (rec.Status == WorkDayStatus.LeftHalf || rec.Status == WorkDayStatus.WeekendHours) && rec.CustomHours > 0
                    ? Loc.T("cs.x0024", $"{rec.CustomHours:0.#}") : "";
                string ot = rec.OvertimeHours > 0 ? Loc.T("cs.x0027", $"{rec.OvertimeHours:0.#}") : "";
                string note = string.IsNullOrWhiteSpace(rec.Note) ? "" : $" — {rec.Note.Replace("\r", "").Replace("\n", "; ")}";
                sb.AppendLine($"  {dt:dd.MM (ddd)}: {st}{hrs}{ot}{note}");
            }
            Clipboard.SetText(sb.ToString());
            MessageBox.Show(this, Loc.T("cal.copied"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportCsv_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "CSV (Excel) (*.csv)|*.csv",
                DefaultExt = ".csv",
                FileName = $"Timesheet_{_viewYear}_{_viewMonth:00}.csv"
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("Date;Day;Status;CustomHours;OvertimeHours;Note");
                int days = DateTime.DaysInMonth(_viewYear, _viewMonth);
                for (int d = 1; d <= days; d++)
                {
                    var dt = new DateTime(_viewYear, _viewMonth, d);
                    _data.Days.TryGetValue(WorkCalendarStore.Key(dt), out var rec);
                    string st = rec != null ? WorkCalendarStore.GetStatusFullName(rec.Status) : "";
                    string ch = rec != null && rec.CustomHours > 0 ? rec.CustomHours.ToString("0.##", CultureInfo.InvariantCulture) : "";
                    string ot = rec != null && rec.OvertimeHours > 0 ? rec.OvertimeHours.ToString("0.##", CultureInfo.InvariantCulture) : "";
                    string note = (rec?.Note ?? "").Replace("\r", "").Replace("\n", " ").Replace("\"", "\"\"");
                    sb.AppendLine($"{dt:yyyy-MM-dd};{dt:ddd};\"{st}\";{ch};{ot};\"{note}\"");
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true)); // UTF-8 BOM for Excel
                MessageBox.Show(this, Loc.T("cal.csv_ok", dlg.FileName), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  VACATION DATES CALCULATOR
        // ═══════════════════════════════════════════════════════════════

        private void VacUseSelectedDate_Click(object sender, RoutedEventArgs e)
        {
            VacStartPicker.SelectedDate = _selectedDate;
        }

        private void VacPresetDays_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string s)
                VacDaysBox.Text = s;
        }

        private void VacAnnualBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_data == null) return;
            if (int.TryParse(VacAnnualBox.Text?.Trim(), out int val) && val >= 1 && val <= 365)
            {
                _data.AnnualVacationDays = val;
                var chunks = WorkCalendarStore.ParseVacationSplit(_data.VacationSplitSpec, val);
                if (chunks.Sum() != val && val > 14)
                {
                    _data.VacationSplitSpec = $"14+{val - 14}";
                    _updatingVac = true;
                    VacSplitBox.Text = _data.VacationSplitSpec;
                    _updatingVac = false;
                    RebuildVacationSplitButtons();
                }
                WorkCalendarStore.Save(_data);
                RecalcVacation(syncEndPicker: false);
            }
            else
            {
                VacAnnualBox.Text = _data.AnnualVacationDays.ToString(CultureInfo.InvariantCulture);
            }
        }

        private void VacSplitBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_updatingVac || _data == null || VacSplitBox == null) return;
            var chunks = WorkCalendarStore.ParseVacationSplit(VacSplitBox.Text, 0);
            if (chunks.Count == 0) return;

            int sum = chunks.Sum();
            if (sum >= 1 && sum <= 365)
            {
                _data.VacationSplitSpec = string.Join("+", chunks);
                _data.AnnualVacationDays = sum;
                _updatingVac = true;
                VacAnnualBox.Text = sum.ToString(CultureInfo.InvariantCulture);
                _updatingVac = false;
                RebuildVacationSplitButtons();
                RecalcVacation(syncEndPicker: false);
            }
        }

        private void VacSplitBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_data == null || VacSplitBox == null) return;
            var chunks = WorkCalendarStore.ParseVacationSplit(VacSplitBox.Text, _data.AnnualVacationDays);
            _data.VacationSplitSpec = string.Join("+", chunks);
            int sum = chunks.Sum();
            if (sum >= 1 && sum <= 365)
                _data.AnnualVacationDays = sum;
            _updatingVac = true;
            VacSplitBox.Text = _data.VacationSplitSpec;
            VacAnnualBox.Text = _data.AnnualVacationDays.ToString(CultureInfo.InvariantCulture);
            _updatingVac = false;
            WorkCalendarStore.Save(_data);
            RebuildVacationSplitButtons();
            RecalcVacation(syncEndPicker: false);
        }

        private void RebuildVacationSplitButtons()
        {
            if (VacSplitButtonsPanel == null) return;
            VacSplitButtonsPanel.Children.Clear();
            var chunks = WorkCalendarStore.ParseVacationSplit(_data.VacationSplitSpec, _data.AnnualVacationDays);
            for (int i = 0; i < chunks.Count; i++)
            {
                int days = chunks[i];
                var btn = new Button
                {
                    Content = Loc.T("cal.vac.split.btn", i + 1, days),
                    Tag = days.ToString(CultureInfo.InvariantCulture),
                    Padding = new Thickness(8, 3, 8, 3),
                    Margin = new Thickness(0, 0, 5, 4),
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Background = ThemeManager.AdaptiveBrush("#EFF6FF", "#1E3A8A"),
                    BorderBrush = ThemeManager.AdaptiveBrush("#93C5FD", "#3B82F6"),
                    Foreground = ThemeManager.AdaptiveBrush("#1E3A8A", "#DBEAFE"),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                btn.Click += VacPresetDays_Click;
                VacSplitButtonsPanel.Children.Add(btn);
            }

            if (chunks.Count >= 2)
            {
                var swapBtn = new Button
                {
                    Content = Loc.T("cal.vac.split.swap"),
                    ToolTip = Loc.T("cal.vac.split.swap.tip"),
                    Padding = new Thickness(7, 3, 7, 3),
                    Margin = new Thickness(0, 0, 0, 4),
                    FontSize = 11,
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                swapBtn.Click += VacSwapSplit_Click;
                VacSplitButtonsPanel.Children.Add(swapBtn);
            }
        }

        private void VacSwapSplit_Click(object sender, RoutedEventArgs e)
        {
            var chunks = WorkCalendarStore.ParseVacationSplit(_data.VacationSplitSpec, _data.AnnualVacationDays);
            if (chunks.Count < 2) return;
            chunks.Reverse();
            _data.VacationSplitSpec = string.Join("+", chunks);
            _updatingVac = true;
            VacSplitBox.Text = _data.VacationSplitSpec;
            _updatingVac = false;
            WorkCalendarStore.Save(_data);
            RebuildVacationSplitButtons();
            RecalcVacation(syncEndPicker: false);
        }

        private void VacFirstHalf_Click(object sender, RoutedEventArgs e)
        {
            // Keep whichever duration is currently selected in VacDaysBox (e.g. 12 or 14) and anchor to the 1st of the month
            var baseDt = VacStartPicker.SelectedDate ?? _selectedDate;
            _updatingVac = true;
            VacStartPicker.SelectedDate = new DateTime(baseDt.Year, baseDt.Month, 1);
            _updatingVac = false;
            RecalcVacation(syncEndPicker: true);
        }

        private void VacSecondHalf_Click(object sender, RoutedEventArgs e)
        {
            // Keep whichever duration is currently selected in VacDaysBox (e.g. 12 or 14) and anchor so it finishes at month end
            var baseDt = VacStartPicker.SelectedDate ?? _selectedDate;
            int days = int.TryParse(VacDaysBox.Text?.Trim(), out int d) ? Math.Clamp(d, 1, 365) : 12;
            bool workOnly = VacModeCombo?.SelectedIndex == 1;
            bool skipHol = VacSkipHolidaysCheck?.IsChecked == true;

            DateTime monthEnd = new DateTime(baseDt.Year, baseDt.Month, DateTime.DaysInMonth(baseDt.Year, baseDt.Month));
            DateTime cur = monthEnd;
            int counted = 0;
            int guard = 0;
            while (counted < days && guard++ < 400)
            {
                bool isWknd = cur.DayOfWeek == DayOfWeek.Saturday || cur.DayOfWeek == DayOfWeek.Sunday;
                bool isHol = skipHol && _data.Days.TryGetValue(WorkCalendarStore.Key(cur), out var r) && r?.Status == WorkDayStatus.Holiday;
                bool counts = workOnly ? (!isWknd && !isHol) : !isHol;
                if (counts) counted++;
                if (counted < days) cur = cur.AddDays(-1);
            }

            _updatingVac = true;
            VacStartPicker.SelectedDate = cur;
            _updatingVac = false;
            RecalcVacation(syncEndPicker: true);
        }

        private void VacInputs_Changed(object sender, RoutedEventArgs e) => RecalcVacation(syncEndPicker: true);
        private void VacInputs_TextChanged(object sender, TextChangedEventArgs e) => RecalcVacation(syncEndPicker: true);

        private void VacEndPicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_updatingVac || VacStartPicker?.SelectedDate == null || VacEndPicker?.SelectedDate == null) return;
            DateTime start = VacStartPicker.SelectedDate.Value.Date;
            DateTime end = VacEndPicker.SelectedDate.Value.Date;
            if (end < start)
            {
                _updatingVac = true;
                VacEndPicker.SelectedDate = start;
                _updatingVac = false;
                end = start;
            }

            bool workOnly = VacModeCombo?.SelectedIndex == 1;
            bool skipHol = VacSkipHolidaysCheck?.IsChecked == true;
            int counted = 0;
            for (DateTime d = start; d <= end; d = d.AddDays(1))
            {
                bool isWknd = d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday;
                bool isHol = skipHol && _data.Days.TryGetValue(WorkCalendarStore.Key(d), out var r) && r?.Status == WorkDayStatus.Holiday;
                if (workOnly)
                {
                    if (!isWknd && !isHol) counted++;
                }
                else
                {
                    if (!isHol) counted++;
                }
            }
            counted = Math.Max(1, counted);

            _updatingVac = true;
            VacDaysBox.Text = counted.ToString(CultureInfo.InvariantCulture);
            _updatingVac = false;
            RecalcVacation(syncEndPicker: false);
        }

        private void RecalcVacation(bool syncEndPicker)
        {
            if (_updatingVac || _data == null || VacStartPicker == null || VacDaysBox == null || VacResultDatesText == null) return;
            DateTime start = VacStartPicker.SelectedDate?.Date ?? DateTime.Today;
            int days = int.TryParse(VacDaysBox.Text?.Trim(), out int d) ? Math.Clamp(d, 1, 365) : 14;
            if (int.TryParse(VacAnnualBox?.Text?.Trim(), out int ann) && ann >= 1 && ann <= 365)
                _data.AnnualVacationDays = ann;

            bool workOnly = VacModeCombo?.SelectedIndex == 1;
            bool skipHol = VacSkipHolidaysCheck?.IsChecked == true;

            var res = WorkCalendarStore.CalculateVacation(start, days, workOnly, skipHol, _data);
            _lastVacResult = res;

            if (syncEndPicker && VacEndPicker != null)
            {
                _updatingVac = true;
                VacEndPicker.SelectedDate = res.EndDate;
                _updatingVac = false;
            }

            VacResultDatesText.Text = Loc.T("cal.vac.res.range",
                res.StartDate.ToString("dd.MM.yyyy (ddd)"),
                res.EndDate.ToString("dd.MM.yyyy (ddd)"));

            VacReturnText.Text = Loc.T("cal.vac.res.return",
                res.ReturnToWorkDate.ToString("dd.MM.yyyy (dddd)"));

            string remNote = res.RemainingAfter >= 0
                ? Loc.T("cal.vac.res.rem_ok", res.RemainingAfter, res.AnnualAllowance)
                : Loc.T("cal.vac.res.rem_over", Math.Abs(res.RemainingAfter), res.AnnualAllowance);

            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cal.vac.res.counts", res.CalendarDays, res.WorkDays, res.WeekendDays));
            if (res.HolidayDaysSkipped > 0)
                sb.AppendLine(Loc.T("cal.vac.res.hol", res.HolidayDaysSkipped));
            string periodLabel = res.BasedOnHireDate
                ? $"{res.PeriodStart:dd.MM.yy}–{res.PeriodEnd:dd.MM.yy}"
                : res.StartDate.Year.ToString(CultureInfo.InvariantCulture);
            sb.Append(Loc.T("cal.vac.res.balance", periodLabel, res.UsedVacationInYear, res.RequestedDays, remNote));
            VacDetailsText.Text = sb.ToString();
            UpdateVacationBalanceCard(WorkCalendarStore.ComputeVacationBalance(_data, DateTime.Today));
        }

        private void VacMarkCalendar_Click(object sender, RoutedEventArgs e)
        {
            if (_lastVacResult == null || _lastVacResult.VacationDates.Count == 0) return;

            foreach (var dt in _lastVacResult.VacationDates)
            {
                string key = WorkCalendarStore.Key(dt);
                _data.Days.TryGetValue(key, out var rec);
                rec ??= new WorkDayRecord();
                rec.Status = WorkDayStatus.Vacation;
                rec.CustomHours = 0;
                _data.Days[key] = rec;
            }

            WorkCalendarStore.Save(_data);
            _viewYear = _lastVacResult.StartDate.Year;
            _viewMonth = _lastVacResult.StartDate.Month;
            _selectedDate = _lastVacResult.StartDate;
            _selectedDates.Clear();
            _selectedDates.Add(_selectedDate);
            LoadSelectedDayEditor();
            RenderMonth();
            RefreshNotesList();
            RecalcVacation(syncEndPicker: false);

            MessageBox.Show(this,
                Loc.T("cal.vac.marked", _lastVacResult.VacationDates.Count, _lastVacResult.StartDate.ToString("dd.MM.yyyy"), _lastVacResult.EndDate.ToString("dd.MM.yyyy")),
                Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void VacCopyRequest_Click(object sender, RoutedEventArgs e)
        {
            if (_lastVacResult == null) return;
            var r = _lastVacResult;
            string modeLabel = VacModeCombo?.SelectedIndex == 1 ? Loc.T("cal.vac.unit.work") : Loc.T("cal.vac.unit.cal");
            string text = Loc.T("cal.vac.copy_tpl",
                r.StartDate.ToString("dd.MM.yyyy"),
                r.EndDate.ToString("dd.MM.yyyy"),
                r.RequestedDays,
                modeLabel,
                r.ReturnToWorkDate.ToString("dd.MM.yyyy (dddd)"));
            Clipboard.SetText(text);
            MessageBox.Show(this, Loc.T("cal.copied"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private static double ParseHours(string s)
        {
            string norm = (s ?? "").Trim().Replace(',', '.');
            return double.TryParse(norm, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v >= 0 && v <= 24 ? v : 0;
        }

        private static SolidColorBrush BrushFromHex(string hex) =>
            new((Color)ColorConverter.ConvertFromString(hex));
    }
}
