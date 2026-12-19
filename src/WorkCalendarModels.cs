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
        Holiday = 12,      // Holiday / comp day off
        Hired = 13         // Employment start date (hire date)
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
        /// <summary>Optional vacation split specification, e.g. "14+12" or "14+10".</summary>
        public string VacationSplitSpec { get; set; } = "14+10";
        /// <summary>Key = "yyyy-MM-dd"</summary>
        public Dictionary<string, WorkDayRecord> Days { get; set; } = new(StringComparer.Ordinal);
    }

    public sealed class VacationCalcResult
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public DateTime ReturnToWorkDate { get; set; }
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        public bool BasedOnHireDate { get; set; }
        public int WorkingYearNumber { get; set; }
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

    public sealed class VacationBalanceSummary
    {
        public DateTime? HireDate { get; set; }
        public bool BasedOnHireDate => HireDate.HasValue;
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        public int WorkingYearNumber { get; set; }
        public int AnnualAllowance { get; set; }
        public int UsedInPeriod { get; set; }
        public int RemainingInPeriod => AnnualAllowance - UsedInPeriod;
        public List<int> TakenBlocksInPeriod { get; set; } = new();
        public double AccruedSinceHire { get; set; }
        public int UsedTotalSinceHire { get; set; }
        public double RemainingAccrued => AccruedSinceHire - UsedTotalSinceHire;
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
                    case WorkDayStatus.Hired:
                        sum.PresentDays++;
                        sum.RegularWorkedHours += std;
                        break;
                }
            }
            return sum;
        }

        /// <summary>Returns the latest date marked with WorkDayStatus.Hired in the calendar, if any.</summary>
        public static DateTime? GetHireDate(WorkCalendarData data)
        {
            if (data?.Days == null) return null;
            DateTime? latest = null;
            foreach (var kv in data.Days)
            {
                if (kv.Value?.Status != WorkDayStatus.Hired) continue;
                if (TryParseKey(kv.Key, out var dt))
                {
                    if (!latest.HasValue || dt > latest.Value)
                        latest = dt.Date;
                }
            }
            return latest;
        }

        /// <summary>
        /// Resolves the 12-month working year [PeriodStart .. PeriodEnd] containing referenceDate.
        /// Uses the HireDate anniversary when available; falls back to calendar year otherwise.
        /// </summary>
        public static (DateTime PeriodStart, DateTime PeriodEnd, int YearNumber, bool BasedOnHireDate) GetWorkingYearRange(
            DateTime referenceDate,
            DateTime? hireDate)
        {
            DateTime refDay = referenceDate.Date;
            if (hireDate.HasValue && refDay >= hireDate.Value.Date)
            {
                DateTime h = hireDate.Value.Date;
                int years = refDay.Year - h.Year;
                DateTime start = h.AddYears(years);
                if (start > refDay)
                {
                    years--;
                    start = h.AddYears(years);
                }
                DateTime end = h.AddYears(years + 1).AddDays(-1);
                return (start, end, years + 1, true);
            }
            return (new DateTime(refDay.Year, 1, 1), new DateTime(refDay.Year, 12, 31), refDay.Year, false);
        }

        public static List<int> ParseVacationSplit(string spec, int fallbackAnnual)
        {
            var parts = new List<int>();
            if (!string.IsNullOrWhiteSpace(spec))
            {
                string[] tokens = spec.Split(new[] { '+', ',', ';', '/', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string t in tokens)
                {
                    if (int.TryParse(t.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) && v >= 1 && v <= 365)
                        parts.Add(v);
                }
            }
            if (parts.Count == 0 && fallbackAnnual > 0)
            {
                if (fallbackAnnual > 14)
                {
                    parts.Add(14);
                    parts.Add(fallbackAnnual - 14);
                }
                else
                {
                    parts.Add(fallbackAnnual);
                }
            }
            return parts;
        }

        public static string FormatVacationSplitProgress(
            IReadOnlyList<int> chunks,
            int usedInPeriod,
            IReadOnlyList<int> takenBlocks = null)
        {
            if (chunks == null || chunks.Count == 0) return "";

            int n = chunks.Count;
            var takenPerChunk = new int[n];
            var blocks = (takenBlocks != null && takenBlocks.Count > 0)
                ? takenBlocks.Where(b => b > 0).OrderByDescending(b => b).ToList()
                : (usedInPeriod > 0 ? new List<int> { usedInPeriod } : new List<int>());

            // Order-independent matching: exact remaining-size match first (so 12+14 or 14+12 works in any order!)
            foreach (int block in blocks)
            {
                int rem = block;
                int exactIdx = -1;
                for (int i = 0; i < n; i++)
                {
                    if (chunks[i] - takenPerChunk[i] == rem)
                    {
                        exactIdx = i;
                        break;
                    }
                }
                if (exactIdx >= 0)
                {
                    takenPerChunk[exactIdx] += rem;
                    continue;
                }

                // Otherwise fill chunks greedily, preferring the tightest chunk that fits the block
                int bestFitIdx = -1;
                int bestLeft = int.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    int left = chunks[i] - takenPerChunk[i];
                    if (left >= rem && left < bestLeft)
                    {
                        bestLeft = left;
                        bestFitIdx = i;
                    }
                }
                if (bestFitIdx >= 0)
                {
                    takenPerChunk[bestFitIdx] += rem;
                    continue;
                }

                for (int i = 0; i < n && rem > 0; i++)
                {
                    int left = chunks[i] - takenPerChunk[i];
                    if (left <= 0) continue;
                    int take = Math.Min(left, rem);
                    takenPerChunk[i] += take;
                    rem -= take;
                }
            }

            var segs = new List<string>();
            for (int i = 0; i < n; i++)
            {
                int size = chunks[i];
                int takenHere = takenPerChunk[i];
                int leftHere = Math.Max(0, size - takenHere);
                string mark = leftHere == 0 ? "✅" : (takenHere > 0 ? "⏳" : "○");
                segs.Add(Loc.T("cal.vac.split.part", i + 1, mark, takenHere, size, leftHere));
            }
            return string.Join("  •  ", segs);
        }

        public static VacationBalanceSummary ComputeVacationBalance(WorkCalendarData data, DateTime asOfDate)
        {
            DateTime refDay = asOfDate.Date;
            DateTime? hireDate = GetHireDate(data);
            var (periodStart, periodEnd, yearNum, basedOnHire) = GetWorkingYearRange(refDay, hireDate);
            int allowance = data?.AnnualVacationDays > 0 ? data.AnnualVacationDays : 24;

            var periodVacDates = new List<DateTime>();
            int usedTotalSinceHire = 0;
            if (data?.Days != null)
            {
                foreach (var kv in data.Days)
                {
                    if (kv.Value?.Status != WorkDayStatus.Vacation) continue;
                    if (!TryParseKey(kv.Key, out var d)) continue;
                    DateTime day = d.Date;
                    if (day >= periodStart && day <= periodEnd)
                        periodVacDates.Add(day);
                    if (hireDate.HasValue && day >= hireDate.Value.Date)
                        usedTotalSinceHire++;
                }
            }

            // Group vacation dates in the current period into contiguous vacation blocks
            periodVacDates.Sort();
            var blocks = new List<int>();
            int curBlock = 0;
            DateTime? prev = null;
            foreach (var dt in periodVacDates)
            {
                if (!prev.HasValue)
                {
                    curBlock = 1;
                }
                else
                {
                    // Treat gap separated only by weekends or holidays as part of the same vacation trip
                    bool contiguous = true;
                    for (var mid = prev.Value.AddDays(1); mid < dt; mid = mid.AddDays(1))
                    {
                        bool isWknd = mid.DayOfWeek == DayOfWeek.Saturday || mid.DayOfWeek == DayOfWeek.Sunday;
                        bool isHol = data.Days.TryGetValue(Key(mid), out var mr) && mr?.Status == WorkDayStatus.Holiday;
                        if (!isWknd && !isHol)
                        {
                            contiguous = false;
                            break;
                        }
                    }
                    if (contiguous) curBlock++;
                    else
                    {
                        blocks.Add(curBlock);
                        curBlock = 1;
                    }
                }
                prev = dt;
            }
            if (curBlock > 0) blocks.Add(curBlock);

            double accrued = 0;
            if (hireDate.HasValue && refDay >= hireDate.Value.Date)
            {
                double totalDaysWorked = (refDay - hireDate.Value.Date).TotalDays + 1.0;
                accrued = Math.Round(allowance * (totalDaysWorked / 365.25), 1);
            }

            return new VacationBalanceSummary
            {
                HireDate = hireDate,
                PeriodStart = periodStart,
                PeriodEnd = periodEnd,
                WorkingYearNumber = yearNum,
                AnnualAllowance = allowance,
                UsedInPeriod = periodVacDates.Count,
                TakenBlocksInPeriod = blocks,
                AccruedSinceHire = accrued,
                UsedTotalSinceHire = usedTotalSinceHire
            };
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

            // Count already-marked Vacation days in the working year (from HireDate if set, else calendar year)
            DateTime? hireDate = GetHireDate(data);
            var (periodStart, periodEnd, yearNum, basedOnHire) = GetWorkingYearRange(start, hireDate);
            var proposedSet = new HashSet<DateTime>(dates);
            int usedOther = 0;
            if (data?.Days != null)
            {
                foreach (var kv in data.Days)
                {
                    if (kv.Value?.Status != WorkDayStatus.Vacation) continue;
                    if (TryParseKey(kv.Key, out var d) && d.Date >= periodStart && d.Date <= periodEnd && !proposedSet.Contains(d.Date))
                        usedOther++;
                }
            }

            return new VacationCalcResult
            {
                StartDate = start,
                EndDate = end,
                ReturnToWorkDate = ret,
                PeriodStart = periodStart,
                PeriodEnd = periodEnd,
                BasedOnHireDate = basedOnHire,
                WorkingYearNumber = yearNum,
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
                    WorkDayStatus.Hired => ("💼", Loc.T("cal.st.hired.short"), "#064E3B", "#10B981", "#6EE7B7"),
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
                WorkDayStatus.Hired => ("💼", Loc.T("cal.st.hired.short"), "#D1FAE5", "#10B981", "#065F46"),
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
            WorkDayStatus.Hired => Loc.T("cal.st.hired"),
            _ => Loc.T("cal.st.none")
        };
    }
}
