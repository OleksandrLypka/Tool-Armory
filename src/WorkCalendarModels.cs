using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ToolArmory
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WorkDayStatus
    {
        None = 0,
        Present = 1,       // Present at work (full day)
        LeftHalf = 2,      // Personal leave (half day / hours)
        LeftFull = 3,      // Personal leave (full day)
        Absent = 4,        // Absent
        SickLeave = 5,     // Sick leave
        Vacation = 6,      // Vacation
        WeekendFull = 7,   // Weekend work (full day)
        WeekendHalf = 8,   // Weekend work (half day)
        WeekendHours = 9,  // Weekend work (custom hours)
        BusinessTrip = 10, // Business trip / on-site installation
        Remote = 11,       // Remote work
        Holiday = 12       // Holiday / comp day off
    }

    public class WorkDayRecord
    {
        public WorkDayStatus Status { get; set; } = WorkDayStatus.None;
        /// <summary>Custom hours for WeekendHours (worked) or LeftHalf (worked hours, default half-day).</summary>
        public double CustomHours { get; set; } = 0;
        /// <summary>Extra hours added on top of a regular workday (overtime).</summary>
        public double OvertimeHours { get; set; } = 0;
        public string Note { get; set; } = "";

        [JsonIgnore]
        public bool IsEmpty =>
            Status == WorkDayStatus.None &&
            Math.Abs(CustomHours) < 1e-6 &&
            Math.Abs(OvertimeHours) < 1e-6 &&
            string.IsNullOrWhiteSpace(Note);
    }

    public class WorkCalendarData
    {
        public double StandardDayHours { get; set; } = 8.0;
        public int AnnualVacationDays { get; set; } = 24;
        /// <summary>Key = "yyyy-MM-dd"</summary>
        public Dictionary<string, WorkDayRecord> Days { get; set; } = new(StringComparer.Ordinal);
    }

    public sealed class VacationCalcResult
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public DateTime ReturnToWorkDate { get; set; }
        public int RequestedDays { get; set; }
        public int CalendarDays { get; set; }
        public int WorkDays { get; set; }
        public int WeekendDays { get; set; }
        public int HolidayDaysSkipped { get; set; }
        public int UsedVacationInYear { get; set; }
        public int AnnualAllowance { get; set; }
        public int RemainingAfter => AnnualAllowance - UsedVacationInYear - RequestedDays;
        public List<DateTime> VacationDates { get; set; } = new();
    }

    public class WorkCalendarSummary
    {
        public int PresentDays { get; set; }
        public int HalfLeaveDays { get; set; }
        public int FullLeaveDays { get; set; }
        public int AbsentDays { get; set; }
        public int SickDays { get; set; }
        public int VacationDays { get; set; }
        public int WeekendWorkDays { get; set; }
        public int TripDays { get; set; }
        public int RemoteDays { get; set; }
        public int HolidayDays { get; set; }

        public double RegularWorkedHours { get; set; }
        public double OvertimeHours { get; set; }
        public double WeekendWorkedHours { get; set; }
        public double LeaveMissedHours { get; set; }
        public double TotalWorkedHours => RegularWorkedHours + OvertimeHours + WeekendWorkedHours;
        /// <summary>Positive = company owes you hours/days off; Negative = you took more time off than overtime.</summary>
        public double CompBalanceHours => (OvertimeHours + WeekendWorkedHours) - LeaveMissedHours;
    }

    public static class WorkCalendarStore
    {
        public static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ToolArmory", "work_calendar.json");

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public static WorkCalendarData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath, Encoding.UTF8);
                    var data = JsonSerializer.Deserialize<WorkCalendarData>(json);
                    if (data != null)
                    {
                        data.Days ??= new Dictionary<string, WorkDayRecord>(StringComparer.Ordinal);
                        if (data.StandardDayHours <= 0 || data.StandardDayHours > 24)
                            data.StandardDayHours = 8.0;
                        if (data.AnnualVacationDays <= 0 || data.AnnualVacationDays > 365)
                            data.AnnualVacationDays = 24;
                        return data;
                    }
                }
            }
            catch { }
            return new WorkCalendarData();
        }

        public static void Save(WorkCalendarData data)
        {
            if (data == null) return;
            // Prune completely empty records to keep the JSON tiny and fast
            var emptyKeys = data.Days.Where(kv => kv.Value == null || kv.Value.IsEmpty).Select(kv => kv.Key).ToList();
            foreach (var k in emptyKeys) data.Days.Remove(k);

            string dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(data, JsonOpts), Encoding.UTF8);
        }

        public static string Key(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public static bool TryParseKey(string key, out DateTime date) =>
            DateTime.TryParseExact(key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

        public static WorkCalendarSummary ComputeSummary(WorkCalendarData data, int year, int? month = null)
        {
            var sum = new WorkCalendarSummary();
            if (data?.Days == null) return sum;
            double std = data.StandardDayHours > 0 ? data.StandardDayHours : 8.0;

            foreach (var kv in data.Days)
            {
                if (!TryParseKey(kv.Key, out var dt)) continue;
                if (dt.Year != year) continue;
                if (month.HasValue && dt.Month != month.Value) continue;
                var rec = kv.Value;
                if (rec == null) continue;

                double ot = Math.Max(0, rec.OvertimeHours);
                sum.OvertimeHours += ot;

                switch (rec.Status)
                {
                    case WorkDayStatus.Present:
                        sum.PresentDays++;
                        sum.RegularWorkedHours += std;
                        break;
                    case WorkDayStatus.LeftHalf:
                    {
                        sum.HalfLeaveDays++;
                        double worked = rec.CustomHours > 0 ? Math.Min(std, rec.CustomHours) : std * 0.5;
                        sum.RegularWorkedHours += worked;
                        sum.LeaveMissedHours += Math.Max(0, std - worked);
                        break;
                    }
                    case WorkDayStatus.LeftFull:
                        sum.FullLeaveDays++;
                        sum.LeaveMissedHours += std;
                        break;
                    case WorkDayStatus.Absent:
                        sum.AbsentDays++;
                        sum.LeaveMissedHours += std;
                        break;
                    case WorkDayStatus.SickLeave:
                        sum.SickDays++;
                        break;
                    case WorkDayStatus.Vacation:
                        sum.VacationDays++;
                        break;
                    case WorkDayStatus.WeekendFull:
                        sum.WeekendWorkDays++;
                        sum.WeekendWorkedHours += rec.CustomHours > 0 ? rec.CustomHours : std;
                        break;
                    case WorkDayStatus.WeekendHalf:
                        sum.WeekendWorkDays++;
                        sum.WeekendWorkedHours += rec.CustomHours > 0 ? rec.CustomHours : std * 0.5;
                        break;
                    case WorkDayStatus.WeekendHours:
                        sum.WeekendWorkDays++;
                        sum.WeekendWorkedHours += rec.CustomHours > 0 ? rec.CustomHours : std * 0.5;
                        break;
                    case WorkDayStatus.BusinessTrip:
                        sum.TripDays++;
                        sum.RegularWorkedHours += std;
                        break;
                    case WorkDayStatus.Remote:
                        sum.RemoteDays++;
                        sum.RegularWorkedHours += std;
                        break;
                    case WorkDayStatus.Holiday:
                        sum.HolidayDays++;
                        break;
                }
            }
            return sum;
        }

        public static VacationCalcResult CalculateVacation(
            DateTime startDate,
            int daysCount,
            bool workdaysOnly,
            bool skipCalendarHolidays,
            WorkCalendarData data)
        {
            daysCount = Math.Clamp(daysCount, 1, 365);
            DateTime start = startDate.Date;

            bool IsCalHoliday(DateTime d) =>
                data?.Days != null &&
                data.Days.TryGetValue(Key(d), out var r) &&
                r?.Status == WorkDayStatus.Holiday;

            bool IsWeekend(DateTime d) =>
                d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday;

            var dates = new List<DateTime>();
            int counted = 0;
            int holidaysSkipped = 0;
            DateTime cur = start;

            while (counted < daysCount)
            {
                bool isWknd = IsWeekend(cur);
                bool isHol = skipCalendarHolidays && IsCalHoliday(cur);

                if (workdaysOnly)
                {
                    if (!isWknd && !isHol)
                    {
                        dates.Add(cur);
                        counted++;
                    }
                    else if (isHol && !isWknd)
                    {
                        holidaysSkipped++;
                    }
                }
                else
                {
                    if (isHol)
                    {
                        holidaysSkipped++;
                    }
                    else
                    {
                        dates.Add(cur);
                        counted++;
                    }
                }
                cur = cur.AddDays(1);
                if ((cur - start).TotalDays > 730) break; // safety guard
            }

            DateTime end = dates.Count > 0 ? dates[^1] : start;

            // Return-to-work date: first non-weekend, non-holiday day after EndDate
            DateTime ret = end.AddDays(1);
            int guard = 0;
            while ((IsWeekend(ret) || (skipCalendarHolidays && IsCalHoliday(ret))) && guard++ < 60)
                ret = ret.AddDays(1);

            int calSpan = (int)(end - start).TotalDays + 1;
            int workDaysInSpan = 0;
            int wkndDaysInSpan = 0;
            for (DateTime d = start; d <= end; d = d.AddDays(1))
            {
                if (IsWeekend(d)) wkndDaysInSpan++;
                else if (!(skipCalendarHolidays && IsCalHoliday(d))) workDaysInSpan++;
            }

            // Count already-marked Vacation days in start.Year (excluding dates that overlap this proposed range so Remaining isn't double-counted)
            var proposedSet = new HashSet<DateTime>(dates);
            int usedOther = 0;
            if (data?.Days != null)
            {
                foreach (var kv in data.Days)
                {
                    if (kv.Value?.Status != WorkDayStatus.Vacation) continue;
                    if (TryParseKey(kv.Key, out var d) && d.Year == start.Year && !proposedSet.Contains(d.Date))
                        usedOther++;
                }
            }

            return new VacationCalcResult
            {
                StartDate = start,
                EndDate = end,
                ReturnToWorkDate = ret,
                RequestedDays = daysCount,
                CalendarDays = calSpan,
                WorkDays = workDaysInSpan,
                WeekendDays = wkndDaysInSpan,
                HolidayDaysSkipped = holidaysSkipped,
                UsedVacationInYear = usedOther,
                AnnualAllowance = data?.AnnualVacationDays > 0 ? data.AnnualVacationDays : 24,
                VacationDates = dates
            };
        }

        public static (string icon, string shortLabel, string bgHex, string borderHex, string fgHex) GetStatusVisual(WorkDayStatus status)
        {
            if (ThemeManager.IsDark)
            {
                return status switch
                {
                    WorkDayStatus.Present => ("✅", Loc.T("cal.st.present.short"), "#14532D", "#16A34A", "#86EFAC"),
                    WorkDayStatus.LeftHalf => ("⏳", Loc.T("cal.st.lefthalf.short"), "#78350F", "#D97706", "#FDE68A"),
                    WorkDayStatus.LeftFull => ("🚪", Loc.T("cal.st.leftfull.short"), "#7C2D12", "#EA580C", "#FDBA74"),
                    WorkDayStatus.Absent => ("❌", Loc.T("cal.st.absent.short"), "#7F1D1D", "#DC2626", "#FCA5A5"),
                    WorkDayStatus.SickLeave => ("🤒", Loc.T("cal.st.sick.short"), "#831843", "#DB2777", "#F9A8D4"),
                    WorkDayStatus.Vacation => ("🏖️", Loc.T("cal.st.vac.short"), "#0C4A6E", "#0284C7", "#7DD3FC"),
                    WorkDayStatus.WeekendFull => ("🛠️", Loc.T("cal.st.wkfull.short"), "#4C1D95", "#7C3AED", "#DDD6FE"),
                    WorkDayStatus.WeekendHalf => ("🔧", Loc.T("cal.st.wkhalf.short"), "#4C1D95", "#7C3AED", "#DDD6FE"),
                    WorkDayStatus.WeekendHours => ("⏱️", Loc.T("cal.st.wkhours.short"), "#4C1D95", "#7C3AED", "#DDD6FE"),
                    WorkDayStatus.BusinessTrip => ("🚗", Loc.T("cal.st.trip.short"), "#134E4A", "#0D9488", "#5EEAD4"),
                    WorkDayStatus.Remote => ("🏠", Loc.T("cal.st.remote.short"), "#1E3A8A", "#2563EB", "#93C5FD"),
                    WorkDayStatus.Holiday => ("🎉", Loc.T("cal.st.holiday.short"), "#334155", "#64748B", "#CBD5E1"),
                    _ => ("", "", "#1E293B", "#334155", "#94A3B8")
                };
            }
            return status switch
            {
                WorkDayStatus.Present => ("✅", Loc.T("cal.st.present.short"), "#DCFCE7", "#86EFAC", "#166534"),
                WorkDayStatus.LeftHalf => ("⏳", Loc.T("cal.st.lefthalf.short"), "#FEF3C7", "#FCD34D", "#92400E"),
                WorkDayStatus.LeftFull => ("🚪", Loc.T("cal.st.leftfull.short"), "#FFEDD5", "#FDBA74", "#9A3412"),
                WorkDayStatus.Absent => ("❌", Loc.T("cal.st.absent.short"), "#FEE2E2", "#FCA5A5", "#991B1B"),
                WorkDayStatus.SickLeave => ("🤒", Loc.T("cal.st.sick.short"), "#FCE7F3", "#F9A8D4", "#9D174D"),
                WorkDayStatus.Vacation => ("🏖️", Loc.T("cal.st.vac.short"), "#E0F2FE", "#7DD3FC", "#075985"),
                WorkDayStatus.WeekendFull => ("🛠️", Loc.T("cal.st.wkfull.short"), "#EDE9FE", "#C4B5FD", "#5B21B6"),
                WorkDayStatus.WeekendHalf => ("🔧", Loc.T("cal.st.wkhalf.short"), "#EDE9FE", "#C4B5FD", "#6D28D9"),
                WorkDayStatus.WeekendHours => ("⏱️", Loc.T("cal.st.wkhours.short"), "#EDE9FE", "#C4B5FD", "#6D28D9"),
                WorkDayStatus.BusinessTrip => ("🚗", Loc.T("cal.st.trip.short"), "#CCFBF1", "#5EEAD4", "#115E59"),
                WorkDayStatus.Remote => ("🏠", Loc.T("cal.st.remote.short"), "#DBEAFE", "#93C5FD", "#1E40AF"),
                WorkDayStatus.Holiday => ("🎉", Loc.T("cal.st.holiday.short"), "#F1F5F9", "#CBD5E1", "#475569"),
                _ => ("", "", "#FFFFFF", "#E2E8F0", "#64748B")
            };
        }

        public static string GetStatusFullName(WorkDayStatus status) => status switch
        {
            WorkDayStatus.Present => Loc.T("cal.st.present"),
            WorkDayStatus.LeftHalf => Loc.T("cal.st.lefthalf"),
            WorkDayStatus.LeftFull => Loc.T("cal.st.leftfull"),
            WorkDayStatus.Absent => Loc.T("cal.st.absent"),
            WorkDayStatus.SickLeave => Loc.T("cal.st.sick"),
            WorkDayStatus.Vacation => Loc.T("cal.st.vac"),
            WorkDayStatus.WeekendFull => Loc.T("cal.st.wkfull"),
            WorkDayStatus.WeekendHalf => Loc.T("cal.st.wkhalf"),
            WorkDayStatus.WeekendHours => Loc.T("cal.st.wkhours"),
            WorkDayStatus.BusinessTrip => Loc.T("cal.st.trip"),
            WorkDayStatus.Remote => Loc.T("cal.st.remote"),
            WorkDayStatus.Holiday => Loc.T("cal.st.holiday"),
            _ => Loc.T("cal.st.none")
        };
    }
}
