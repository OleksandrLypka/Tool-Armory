using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ToolArmory
{
    public enum ProjectStatus
    {
        InProgress = 0,
        Review = 1,
        Done = 2,
        OnHold = 3,
        Clarifying = 4,
        Cancelled = 5
    }

    public enum ProjectPriority
    {
        Normal = 0,
        High = 1,
        Urgent = 2
    }

    public class ChecklistEntry : INotifyPropertyChanged
    {
        private bool _isDone;
        private string _text = "";
        private string _note = "";
        private bool _isCustom;

        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        public bool IsDone
        {
            get => _isDone;
            set { if (_isDone != value) { _isDone = value; OnPropertyChanged(); } }
        }

        public string Text
        {
            get => _text;
            set { if (_text != value) { _text = value; OnPropertyChanged(); } }
        }

        public string Note
        {
            get => _note;
            set { if (_note != value) { _note = value; OnPropertyChanged(); } }
        }

        public bool IsCustom
        {
            get => _isCustom;
            set { if (_isCustom != value) { _isCustom = value; OnPropertyChanged(); } }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>One part/assembly inside a project's parts tracker (done / not done).</summary>
    public class ProjectPartItem : INotifyPropertyChanged
    {
        private bool _isDone;
        private string _name = "";
        private int _quantity = 1;
        private string _material = "";
        private bool _hasDrawing;
        private string _note = "";

        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        public bool IsDone
        {
            get => _isDone;
            set { if (_isDone != value) { _isDone = value; OnPropertyChanged(); } }
        }

        public string Name
        {
            get => _name;
            set { if (_name != value) { _name = value; OnPropertyChanged(); } }
        }

        public int Quantity
        {
            get => _quantity;
            set { if (_quantity != value) { _quantity = Math.Max(1, value); OnPropertyChanged(); } }
        }

        public string Material
        {
            get => _material;
            set { if (_material != value) { _material = value; OnPropertyChanged(); } }
        }

        public bool HasDrawing
        {
            get => _hasDrawing;
            set { if (_hasDrawing != value) { _hasDrawing = value; OnPropertyChanged(); } }
        }

        public string Note
        {
            get => _note;
            set { if (_note != value) { _note = value; OnPropertyChanged(); } }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>One logged work session on a project (from live timer or manual entry).</summary>
    public class ProjectTimeEntry : INotifyPropertyChanged
    {
        private DateTime _startedAt = DateTime.Now;
        private double _durationMinutes;
        private string _note = "";

        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        public DateTime StartedAt
        {
            get => _startedAt;
            set { if (_startedAt != value) { _startedAt = value; OnPropertyChanged(); OnPropertyChanged(nameof(DateLabel)); } }
        }

        public double DurationMinutes
        {
            get => _durationMinutes;
            set
            {
                double clamped = Math.Max(0, value);
                if (Math.Abs(_durationMinutes - clamped) > 1e-6)
                {
                    _durationMinutes = clamped;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HoursValue));
                    OnPropertyChanged(nameof(DurationLabel));
                }
            }
        }

        public string Note
        {
            get => _note;
            set { if (_note != value) { _note = value; OnPropertyChanged(); } }
        }

        [JsonIgnore]
        public string DateLabel => StartedAt.ToString("dd.MM.yyyy HH:mm");

        [JsonIgnore]
        public double HoursValue
        {
            get => Math.Round(DurationMinutes / 60.0, 2);
            set => DurationMinutes = Math.Max(0, value) * 60.0;
        }

        [JsonIgnore]
        public string DurationLabel => ProjectRecord.FormatDuration(DurationMinutes);

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class ProjectRecord : INotifyPropertyChanged
    {
        private string _name = "";
        private string _client = "";
        private string _folderPath = "";
        private string _notes = "";
        private string _assignee = "";
        private string _assignedBy = "";
        private ProjectStatus _status = ProjectStatus.InProgress;
        private ProjectPriority _priority = ProjectPriority.Normal;
        private DateTime? _deadline;
        private DateTime? _issuedAt;

        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public string Name
        {
            get => _name;
            set { if (_name != value) { _name = value; OnPropertyChanged(); } }
        }

        public string Client
        {
            get => _client;
            set { if (_client != value) { _client = value; OnPropertyChanged(); } }
        }

        public string FolderPath
        {
            get => _folderPath;
            set { if (_folderPath != value) { _folderPath = value; OnPropertyChanged(); } }
        }

        public string Notes
        {
            get => _notes;
            set { if (_notes != value) { _notes = value; OnPropertyChanged(); } }
        }

        public string Assignee
        {
            get => _assignee;
            set
            {
                if (_assignee != value)
                {
                    _assignee = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasAssignee));
                    OnPropertyChanged(nameof(AssigneeBadge));
                }
            }
        }

        public string AssignedBy
        {
            get => _assignedBy;
            set
            {
                if (_assignedBy != value)
                {
                    _assignedBy = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasAssignedBy));
                }
            }
        }

        public ProjectPriority Priority
        {
            get => _priority;
            set
            {
                if (_priority != value)
                {
                    _priority = value;
                    OnPropertyChanged();
                    NotifyPriorityVisualsChanged();
                }
            }
        }

        public DateTime? IssuedAt
        {
            get => _issuedAt;
            set { if (_issuedAt != value) { _issuedAt = value; OnPropertyChanged(); } }
        }

        public ProjectStatus Status
        {
            get => _status;
            set
            {
                if (_status != value)
                {
                    _status = value;
                    OnPropertyChanged();
                    NotifyStatusVisualsChanged();
                }
            }
        }

        public DateTime? Deadline
        {
            get => _deadline;
            set
            {
                DateTime? normalized = value?.Date;
                if (_deadline != normalized)
                {
                    _deadline = normalized;
                    OnPropertyChanged();
                    NotifyDeadlineVisualsChanged();
                }
            }
        }

        public List<ChecklistEntry> Items { get; set; } = new();
        public List<ProjectPartItem> Parts { get; set; } = new();
        public List<ProjectTimeEntry> TimeEntries { get; set; } = new();

        [JsonIgnore]
        public double TotalTimeMinutes => TimeEntries?.Sum(e => Math.Max(0, e.DurationMinutes)) ?? 0;

        [JsonIgnore]
        public double TotalTimeHours => TotalTimeMinutes / 60.0;

        [JsonIgnore]
        public bool HasTimeLogged => TotalTimeMinutes >= 0.5;

        [JsonIgnore]
        public string TimeBadge => HasTimeLogged ? $"⏱ {FormatDuration(TotalTimeMinutes)}" : "";

        public static string FormatDuration(double totalMinutes)
        {
            int mins = Math.Max(0, (int)Math.Round(totalMinutes));
            int h = mins / 60;
            int m = mins % 60;
            if (h > 0 && m > 0) return Loc.T("proj.time.fmt_hm", h, m);
            if (h > 0) return Loc.T("proj.time.fmt_h", h);
            return Loc.T("proj.time.fmt_m", m);
        }

        public void NotifyTimeChanged()
        {
            OnPropertyChanged(nameof(TotalTimeMinutes));
            OnPropertyChanged(nameof(TotalTimeHours));
            OnPropertyChanged(nameof(HasTimeLogged));
            OnPropertyChanged(nameof(TimeBadge));
        }

        [JsonIgnore]
        public int DonePartsCount => Parts?.Count(x => x.IsDone) ?? 0;

        [JsonIgnore]
        public int TotalPartsCount => Parts?.Count ?? 0;

        [JsonIgnore]
        public string PartsSummaryBadge => TotalPartsCount > 0 ? $"🔩 {DonePartsCount}/{TotalPartsCount}" : "";

        [JsonIgnore]
        public int DoneCount => Items.Count(x => x.IsDone);

        [JsonIgnore]
        public int TotalCount => Items.Count;

        [JsonIgnore]
        public string ProgressBadge => $"{DoneCount}/{TotalCount}";

        [JsonIgnore]
        public bool IsClosedStatus => Status == ProjectStatus.Done || Status == ProjectStatus.Cancelled;

        /// <summary>True when deadline reminders and overdue styling should be suppressed (Done, Cancelled, or already submitted for Review).</summary>
        [JsonIgnore]
        public bool SuppressDeadlineAlerts => IsClosedStatus || Status == ProjectStatus.Review;

        [JsonIgnore]
        public string StatusBadge => Status switch
        {
            ProjectStatus.Review => Loc.T("proj.status.review"),
            ProjectStatus.Done => Loc.T("proj.status.done"),
            ProjectStatus.OnHold => Loc.T("proj.status.onhold"),
            ProjectStatus.Clarifying => Loc.T("proj.status.clarifying"),
            ProjectStatus.Cancelled => Loc.T("proj.status.cancelled"),
            _ => Loc.T("proj.status.inprogress")
        };

        [JsonIgnore]
        internal static bool ForceLightVisuals { get; set; }

        private static bool UseDarkVisuals => ThemeManager.IsDark && !ForceLightVisuals;

        [JsonIgnore]
        public string StatusCardBackground => UseDarkVisuals
            ? Status switch
            {
                ProjectStatus.Review => "#332205",
                ProjectStatus.Done => "#092B18",
                ProjectStatus.OnHold => "#23124A",
                ProjectStatus.Clarifying => "#0A2A36",
                ProjectStatus.Cancelled => "#1E293B",
                _ => "#142343"
            }
            : Status switch
            {
                ProjectStatus.Review => "#FFFBEB",
                ProjectStatus.Done => "#F0FDF4",
                ProjectStatus.OnHold => "#F5F3FF",
                ProjectStatus.Clarifying => "#ECFEFF",
                ProjectStatus.Cancelled => "#F1F5F9",
                _ => "#EFF6FF"
            };

        [JsonIgnore]
        public string StatusCardBorder => UseDarkVisuals
            ? Status switch
            {
                ProjectStatus.Review => "#92400E",
                ProjectStatus.Done => "#166534",
                ProjectStatus.OnHold => "#5B21B6",
                ProjectStatus.Clarifying => "#0E7490",
                ProjectStatus.Cancelled => "#334155",
                _ => "#1E40AF"
            }
            : Status switch
            {
                ProjectStatus.Review => "#FDE68A",
                ProjectStatus.Done => "#BBF7D0",
                ProjectStatus.OnHold => "#DDD6FE",
                ProjectStatus.Clarifying => "#A5F3FC",
                ProjectStatus.Cancelled => "#CBD5E1",
                _ => "#BFDBFE"
            };

        [JsonIgnore]
        public string StatusAccentBrush => Status switch
        {
            ProjectStatus.Review => "#D97706",
            ProjectStatus.Done => "#16A34A",
            ProjectStatus.OnHold => "#7C3AED",
            ProjectStatus.Clarifying => "#0891B2",
            ProjectStatus.Cancelled => "#64748B",
            _ => "#2563EB"
        };

        [JsonIgnore]
        public string StatusBadgeBackground => UseDarkVisuals
            ? Status switch
            {
                ProjectStatus.Review => "#78350F",
                ProjectStatus.Done => "#14532D",
                ProjectStatus.OnHold => "#4C1D95",
                ProjectStatus.Clarifying => "#164E63",
                ProjectStatus.Cancelled => "#334155",
                _ => "#1E3A8A"
            }
            : Status switch
            {
                ProjectStatus.Review => "#FEF3C7",
                ProjectStatus.Done => "#DCFCE7",
                ProjectStatus.OnHold => "#EDE9FE",
                ProjectStatus.Clarifying => "#CFFAFE",
                ProjectStatus.Cancelled => "#E2E8F0",
                _ => "#DBEAFE"
            };

        [JsonIgnore]
        public string StatusBadgeForeground => UseDarkVisuals
            ? Status switch
            {
                ProjectStatus.Review => "#FCD34D",
                ProjectStatus.Done => "#86EFAC",
                ProjectStatus.OnHold => "#C4B5FD",
                ProjectStatus.Clarifying => "#67E8F9",
                ProjectStatus.Cancelled => "#CBD5E1",
                _ => "#93C5FD"
            }
            : Status switch
            {
                ProjectStatus.Review => "#B45309",
                ProjectStatus.Done => "#15803D",
                ProjectStatus.OnHold => "#6D28D9",
                ProjectStatus.Clarifying => "#0E7490",
                ProjectStatus.Cancelled => "#475569",
                _ => "#1D4ED8"
            };

        [JsonIgnore]
        public bool HasDeadlineBadge => Deadline.HasValue;

        [JsonIgnore]
        public int? DeadlineDaysLeft => Deadline.HasValue ? (Deadline.Value.Date - DateTime.Today).Days : null;

        [JsonIgnore]
        public bool IsOverdue => Deadline.HasValue && !SuppressDeadlineAlerts && Deadline.Value.Date < DateTime.Today;

        [JsonIgnore]
        public string DeadlineBadge
        {
            get
            {
                if (!Deadline.HasValue) return "";
                string dStr = Deadline.Value.ToString("dd.MM");
                if (Status == ProjectStatus.Done)
                    return $"✓ {dStr}";
                if (Status == ProjectStatus.Cancelled)
                    return $"✕ {dStr}";
                if (Status == ProjectStatus.Review)
                    return $"👁 {dStr}";
                int days = (Deadline.Value.Date - DateTime.Today).Days;
                if (days < 0) return Loc.T("proj.dl.badge_overdue", dStr, -days);
                if (days == 0) return Loc.T("proj.dl.badge_today", dStr);
                if (days == 1) return Loc.T("proj.dl.badge_tomorrow", dStr);
                return Loc.T("proj.dl.badge_days", dStr, days);
            }
        }

        [JsonIgnore]
        public string DeadlineBadgeBackground
        {
            get
            {
                if (UseDarkVisuals)
                {
                    if (!Deadline.HasValue || Status == ProjectStatus.Cancelled) return "#334155";
                    if (Status == ProjectStatus.Done) return "#14532D";
                    if (Status == ProjectStatus.Review) return "#332205";
                    int d = (Deadline.Value.Date - DateTime.Today).Days;
                    if (d <= 0) return "#7F1D1D";
                    if (d <= 3) return "#78350F";
                    return "#334155";
                }
                if (!Deadline.HasValue || Status == ProjectStatus.Cancelled) return "#F1F5F9";
                if (Status == ProjectStatus.Done) return "#DCFCE7";
                if (Status == ProjectStatus.Review) return "#FFFBEB";
                int days = (Deadline.Value.Date - DateTime.Today).Days;
                if (days <= 0) return "#FEE2E2";
                if (days <= 3) return "#FEF3C7";
                return "#F1F5F9";
            }
        }

        [JsonIgnore]
        public string DeadlineBadgeForeground
        {
            get
            {
                if (UseDarkVisuals)
                {
                    if (!Deadline.HasValue || Status == ProjectStatus.Cancelled) return "#CBD5E1";
                    if (Status == ProjectStatus.Done) return "#86EFAC";
                    if (Status == ProjectStatus.Review) return "#FCD34D";
                    int d = (Deadline.Value.Date - DateTime.Today).Days;
                    if (d <= 0) return "#FCA5A5";
                    if (d <= 3) return "#FCD34D";
                    return "#CBD5E1";
                }
                if (!Deadline.HasValue || Status == ProjectStatus.Cancelled) return "#64748B";
                if (Status == ProjectStatus.Done) return "#15803D";
                if (Status == ProjectStatus.Review) return "#B45309";
                int days = (Deadline.Value.Date - DateTime.Today).Days;
                if (days <= 0) return "#B91C1C";
                if (days <= 3) return "#B45309";
                return "#475569";
            }
        }

        [JsonIgnore]
        public string DeadlineBadgeBorder
        {
            get
            {
                if (UseDarkVisuals)
                {
                    if (!Deadline.HasValue || Status == ProjectStatus.Cancelled) return "#475569";
                    if (Status == ProjectStatus.Done) return "#166534";
                    if (Status == ProjectStatus.Review) return "#92400E";
                    int d = (Deadline.Value.Date - DateTime.Today).Days;
                    if (d <= 0) return "#991B1B";
                    if (d <= 3) return "#B45309";
                    return "#475569";
                }
                if (!Deadline.HasValue || Status == ProjectStatus.Cancelled) return "#CBD5E1";
                if (Status == ProjectStatus.Done) return "#86EFAC";
                if (Status == ProjectStatus.Review) return "#FDE68A";
                int days = (Deadline.Value.Date - DateTime.Today).Days;
                if (days <= 0) return "#FECACA";
                if (days <= 3) return "#FCD34D";
                return "#CBD5E1";
            }
        }

        public void NotifyDeadlineVisualsChanged()
        {
            OnPropertyChanged(nameof(HasDeadlineBadge));
            OnPropertyChanged(nameof(DeadlineDaysLeft));
            OnPropertyChanged(nameof(IsOverdue));
            OnPropertyChanged(nameof(DeadlineBadge));
            OnPropertyChanged(nameof(DeadlineBadgeBackground));
            OnPropertyChanged(nameof(DeadlineBadgeForeground));
            OnPropertyChanged(nameof(DeadlineBadgeBorder));
        }

        [JsonIgnore]
        public bool HasAssignee => !string.IsNullOrWhiteSpace(Assignee);

        [JsonIgnore]
        public string AssigneeBadge => HasAssignee ? $"👤 {Assignee.Trim()}" : "";

        [JsonIgnore]
        public bool HasAssignedBy => !string.IsNullOrWhiteSpace(AssignedBy);

        [JsonIgnore]
        public bool HasPriorityBadge => Priority != ProjectPriority.Normal && !IsClosedStatus;

        [JsonIgnore]
        public string PriorityBadge => Priority switch
        {
            ProjectPriority.Urgent => Loc.T("proj.prio.urgent_badge"),
            ProjectPriority.High => Loc.T("proj.prio.high_badge"),
            _ => Loc.T("proj.prio.normal")
        };

        [JsonIgnore]
        public string PriorityBadgeBackground => UseDarkVisuals
            ? Priority switch
            {
                ProjectPriority.Urgent => "#7F1D1D",
                ProjectPriority.High => "#78350F",
                _ => "#334155"
            }
            : Priority switch
            {
                ProjectPriority.Urgent => "#FEE2E2",
                ProjectPriority.High => "#FEF3C7",
                _ => "#F1F5F9"
            };

        [JsonIgnore]
        public string PriorityBadgeForeground => UseDarkVisuals
            ? Priority switch
            {
                ProjectPriority.Urgent => "#FCA5A5",
                ProjectPriority.High => "#FCD34D",
                _ => "#CBD5E1"
            }
            : Priority switch
            {
                ProjectPriority.Urgent => "#B91C1C",
                ProjectPriority.High => "#B45309",
                _ => "#475569"
            };

        [JsonIgnore]
        public string PriorityBadgeBorder => UseDarkVisuals
            ? Priority switch
            {
                ProjectPriority.Urgent => "#991B1B",
                ProjectPriority.High => "#B45309",
                _ => "#475569"
            }
            : Priority switch
            {
                ProjectPriority.Urgent => "#FECACA",
                ProjectPriority.High => "#FCD34D",
                _ => "#CBD5E1"
            };

        public void NotifyPriorityVisualsChanged()
        {
            OnPropertyChanged(nameof(HasPriorityBadge));
            OnPropertyChanged(nameof(PriorityBadge));
            OnPropertyChanged(nameof(PriorityBadgeBackground));
            OnPropertyChanged(nameof(PriorityBadgeForeground));
            OnPropertyChanged(nameof(PriorityBadgeBorder));
        }

        public void NotifyStatusVisualsChanged()
        {
            OnPropertyChanged(nameof(StatusBadge));
            OnPropertyChanged(nameof(StatusCardBackground));
            OnPropertyChanged(nameof(StatusCardBorder));
            OnPropertyChanged(nameof(StatusAccentBrush));
            OnPropertyChanged(nameof(StatusBadgeBackground));
            OnPropertyChanged(nameof(StatusBadgeForeground));
            NotifyDeadlineVisualsChanged();
            NotifyPriorityVisualsChanged();
        }

        public void NotifySummaryChanged()
        {
            OnPropertyChanged(nameof(DoneCount));
            OnPropertyChanged(nameof(TotalCount));
            OnPropertyChanged(nameof(ProgressBadge));
            NotifyStatusVisualsChanged();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class ProjectChecklistData
    {
        public List<string> DefaultTemplateItems { get; set; } = new();
        public List<ProjectRecord> Projects { get; set; } = new();
    }

    /// <summary>
    /// Portable JSON package issued by a manager/lead to an engineer (or sent back as a progress report).
    /// </summary>
    public class TaskAssignmentPackage
    {
        public const string KindAssignment = "ToolArmoryTaskAssignment";
        public const string KindWorkerReport = "ToolArmoryWorkerReport";

        public string PackageType { get; set; } = KindAssignment;
        public string IssuedBy { get; set; } = "";
        public string Assignee { get; set; } = "";
        public DateTime IssuedAt { get; set; } = DateTime.Now;
        public List<string> DefaultTemplateItems { get; set; } = new();
        public List<ProjectRecord> Projects { get; set; } = new();
    }

    /// <summary>
    /// Persists active engineering projects and default/custom release checklists in %AppData%\ToolArmory\projects.json.
    /// </summary>
    public static class ProjectChecklistStore
    {
        public static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ToolArmory", "projects.json");

        public static List<string> GetBuiltInDefaultChecklist()
        {
            return new List<string>
            {
                Loc.T("proj.def.1"),
                Loc.T("proj.def.2"),
                Loc.T("proj.def.3"),
                Loc.T("proj.def.4"),
                Loc.T("proj.def.5"),
                Loc.T("proj.def.6"),
                Loc.T("proj.def.7"),
                Loc.T("proj.def.8"),
                Loc.T("proj.def.9"),
                Loc.T("proj.def.10")
            };
        }

        public static ProjectChecklistData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath, Encoding.UTF8);
                    var data = JsonSerializer.Deserialize<ProjectChecklistData>(json);
                    if (data != null)
                    {
                        data.DefaultTemplateItems ??= new List<string>();
                        data.Projects ??= new List<ProjectRecord>();
                        foreach (var p in data.Projects)
                        {
                            p.Items ??= new List<ChecklistEntry>();
                            p.Parts ??= new List<ProjectPartItem>();
                            p.TimeEntries ??= new List<ProjectTimeEntry>();
                        }
                        if (data.DefaultTemplateItems.Count == 0)
                            data.DefaultTemplateItems = GetBuiltInDefaultChecklist();
                        return data;
                    }
                }
            }
            catch { }

            return new ProjectChecklistData
            {
                DefaultTemplateItems = GetBuiltInDefaultChecklist(),
                Projects = new List<ProjectRecord>()
            };
        }

        public static void Save(ProjectChecklistData data)
        {
            if (data == null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(FilePath, JsonSerializer.Serialize(data, opts), Encoding.UTF8);
        }

        public static void ExportToFile(string path, ProjectChecklistData data)
        {
            if (string.IsNullOrWhiteSpace(path) || data == null) return;
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(path, JsonSerializer.Serialize(data, opts), Encoding.UTF8);
        }

        public static void ExportTaskPackage(string path, TaskAssignmentPackage pkg)
        {
            if (string.IsNullOrWhiteSpace(path) || pkg == null) return;
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(path, JsonSerializer.Serialize(pkg, opts), Encoding.UTF8);
        }

        public static TaskAssignmentPackage TryReadTaskPackage(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
            string json = File.ReadAllText(path, Encoding.UTF8);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object ||
                !doc.RootElement.TryGetProperty("PackageType", out var typeEl))
                return null;

            string pType = typeEl.GetString();
            if (pType != TaskAssignmentPackage.KindAssignment && pType != TaskAssignmentPackage.KindWorkerReport)
                return null;

            var pkg = JsonSerializer.Deserialize<TaskAssignmentPackage>(json);
            if (pkg == null) return null;

            pkg.DefaultTemplateItems ??= new List<string>();
            pkg.Projects ??= new List<ProjectRecord>();
            foreach (var p in pkg.Projects)
            {
                if (string.IsNullOrWhiteSpace(p.Id)) p.Id = Guid.NewGuid().ToString("N");
                p.Items ??= new List<ChecklistEntry>();
                p.Parts ??= new List<ProjectPartItem>();
                p.TimeEntries ??= new List<ProjectTimeEntry>();
                foreach (var it in p.Items)
                {
                    if (string.IsNullOrWhiteSpace(it.Id)) it.Id = Guid.NewGuid().ToString("N");
                }
            }
            return pkg;
        }

        public static string SanitizeFileNamePart(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Task";
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder();
            foreach (char c in raw.Trim())
            {
                if (Array.IndexOf(invalid, c) >= 0 || c == ' ')
                    sb.Append('_');
                else
                    sb.Append(c);
            }
            string s = sb.ToString().Trim('_');
            if (s.Length > 40) s = s.Substring(0, 40);
            return string.IsNullOrEmpty(s) ? "Task" : s;
        }

        public static ProjectChecklistData ImportFromFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new FileNotFoundException(path);

            string json = File.ReadAllText(path, Encoding.UTF8);
            var data = JsonSerializer.Deserialize<ProjectChecklistData>(json);
            if (data == null)
                throw new InvalidDataException("Invalid project checklist JSON.");

            data.DefaultTemplateItems ??= new List<string>();
            data.Projects ??= new List<ProjectRecord>();
            foreach (var p in data.Projects)
            {
                if (string.IsNullOrWhiteSpace(p.Id)) p.Id = Guid.NewGuid().ToString("N");
                p.Items ??= new List<ChecklistEntry>();
                p.Parts ??= new List<ProjectPartItem>();
                p.TimeEntries ??= new List<ProjectTimeEntry>();
                foreach (var it in p.Items)
                {
                    if (string.IsNullOrWhiteSpace(it.Id)) it.Id = Guid.NewGuid().ToString("N");
                }
            }
            return data;
        }

        public static (int addedProjects, int updatedProjects, int addedTemplateItems) MergeInto(
            ProjectChecklistData target, ProjectChecklistData imported)
        {
            if (target == null || imported == null) return (0, 0, 0);
            target.DefaultTemplateItems ??= new List<string>();
            target.Projects ??= new List<ProjectRecord>();

            int addedTpl = 0;
            var existingTpl = new HashSet<string>(target.DefaultTemplateItems.Select(x => x.Trim()), StringComparer.OrdinalIgnoreCase);
            foreach (var line in imported.DefaultTemplateItems ?? Enumerable.Empty<string>())
            {
                var trimmed = line?.Trim();
                if (!string.IsNullOrEmpty(trimmed) && existingTpl.Add(trimmed))
                {
                    target.DefaultTemplateItems.Add(trimmed);
                    addedTpl++;
                }
            }

            int addedProj = 0, updatedProj = 0;
            foreach (var imp in imported.Projects ?? Enumerable.Empty<ProjectRecord>())
            {
                var existing = target.Projects.FirstOrDefault(p => p.Id == imp.Id);
                if (existing == null)
                {
                    target.Projects.Add(imp);
                    addedProj++;
                }
                else
                {
                    int idx = target.Projects.IndexOf(existing);
                    target.Projects[idx] = imp;
                    updatedProj++;
                }
            }

            return (addedProj, updatedProj, addedTpl);
        }

        public static ProjectRecord CreateNewProject(string name, IEnumerable<string> defaultTemplate)
        {
            var proj = new ProjectRecord
            {
                Name = string.IsNullOrWhiteSpace(name) ? Loc.T("proj.new_default_name") : name.Trim(),
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Status = ProjectStatus.InProgress
            };

            foreach (string line in defaultTemplate ?? GetBuiltInDefaultChecklist())
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                proj.Items.Add(new ChecklistEntry
                {
                    Text = line.Trim(),
                    IsCustom = false,
                    IsDone = false
                });
            }
            return proj;
        }
    }
}
