using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class ProjectChecklistWindow : Window
    {
        private ProjectChecklistData _data;
        private ProjectRecord _current;
        private readonly ObservableCollection<ChecklistEntry> _defaultItems = new();
        private readonly ObservableCollection<ChecklistEntry> _customItems = new();
        private readonly ObservableCollection<ProjectPartItem> _visibleParts = new();
        private readonly ObservableCollection<ProjectTimeEntry> _timeEntries = new();
        private readonly DispatcherTimer _workTimer = new() { Interval = TimeSpan.FromSeconds(1) };
        private ProjectRecord _timerProject;
        private DateTime _timerStartedAt;
        private bool _loadingProject;
        private bool _initializingUi;
        private bool _refreshingParts;
        private UndoRedoController _undo;

        public static void OpenOrFocus()
        {
            var existing = Application.Current?.Windows.OfType<ProjectChecklistWindow>().FirstOrDefault();
            if (existing != null)
            {
                if (existing.WindowState == WindowState.Minimized)
                    existing.WindowState = WindowState.Normal;
                existing.Show();
                existing.Activate();
                return;
            }
            var win = new ProjectChecklistWindow();
            win.Show();
            win.Activate();
        }

        public ProjectChecklistWindow()
        {
            InitializeComponent();
            DefaultChecklistGrid.ItemsSource = _defaultItems;
            CustomChecklistGrid.ItemsSource = _customItems;
            PartsGrid.ItemsSource = _visibleParts;
            TimeEntriesGrid.ItemsSource = _timeEntries;
            _workTimer.Tick += WorkTimer_Tick;

            _data = ProjectChecklistStore.Load();
            if (_data.Projects.Count == 0)
            {
                _data.Projects.Add(ProjectChecklistStore.CreateNewProject(Loc.T("proj.sample.name"), _data.DefaultTemplateItems));
                ProjectChecklistStore.Save(_data);
            }

            _initializingUi = true;
            try
            {
                var settings = SettingsStore.Load();
                ManagerNameBox.Text = settings.ManagerName ?? "";
                ManagerModeCheck.IsChecked = settings.ManagerModeEnabled;
                ApplyManagerModeUi(settings.ManagerModeEnabled);
                RebuildAssigneeLists();
            }
            finally
            {
                _initializingUi = false;
            }

            RefreshProjectList(_data.Projects[0].Id);
            _undo = UndoRedoManager.Attach(this, CaptureSnapshot, RestoreSnapshot);
            Action<AppTheme> onTheme = _ =>
            {
                foreach (var p in _data.Projects) p.NotifyStatusVisualsChanged();
                UpdateProgressUi();
            };
            ThemeManager.ThemeChanged += onTheme;
            Closing += (_, _) =>
            {
                ThemeManager.ThemeChanged -= onTheme;
                StopAndCommitActiveTimer();
                Persist();
            };
        }

        private void ApplyManagerModeUi(bool isManager)
        {
            ManagerActionsPanel.Visibility = isManager ? Visibility.Visible : Visibility.Collapsed;
            WorkerActionsPanel.Visibility = isManager ? Visibility.Collapsed : Visibility.Visible;
            ManagerFieldsRow.Visibility = isManager ? Visibility.Visible : Visibility.Collapsed;
            AssigneeFilterCombo.Visibility = isManager ? Visibility.Visible : Visibility.Collapsed;
            UpdateAssignmentBanners();
        }

        private void ManagerMode_Toggled(object sender, RoutedEventArgs e)
        {
            if (_initializingUi) return;
            bool isMgr = ManagerModeCheck.IsChecked == true;
            SettingsStore.Update(s => s.ManagerModeEnabled = isMgr);
            ApplyManagerModeUi(isMgr);
            if (!isMgr && AssigneeFilterCombo.Items.Count > 0)
                AssigneeFilterCombo.SelectedIndex = 0;
            RefreshProjectList(_current?.Id);
        }

        private void ManagerNameBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_initializingUi) return;
            string mgr = ManagerNameBox.Text?.Trim() ?? "";
            SettingsStore.Update(s => s.ManagerName = mgr);
        }

        private void RebuildAssigneeLists()
        {
            string selectedFilter = AssigneeFilterCombo.SelectedIndex > 0
                ? AssigneeFilterCombo.SelectedItem as string
                : null;
            string currentAssignee = _current?.Assignee ?? "";

            var names = _data.Projects
                .Select(p => p.Assignee?.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
                .ToList();

            bool prevInit = _initializingUi;
            _initializingUi = true;
            try
            {
                AssigneeFilterCombo.Items.Clear();
                AssigneeFilterCombo.Items.Add(Loc.T("proj.mgr.all_assignees"));
                foreach (var n in names) AssigneeFilterCombo.Items.Add(n);
                int fIdx = selectedFilter != null
                    ? names.FindIndex(n => n.Equals(selectedFilter, StringComparison.OrdinalIgnoreCase))
                    : -1;
                AssigneeFilterCombo.SelectedIndex = fIdx >= 0 ? fIdx + 1 : 0;

                bool prevLoading = _loadingProject;
                _loadingProject = true;
                try
                {
                    ProjAssigneeCombo.Items.Clear();
                    foreach (var n in names) ProjAssigneeCombo.Items.Add(n);
                    ProjAssigneeCombo.Text = currentAssignee;
                }
                finally
                {
                    _loadingProject = prevLoading;
                }
            }
            finally
            {
                _initializingUi = prevInit;
            }
        }

        private void RefreshProjectList(string selectId = null)
        {
            string q = SearchBox?.Text?.Trim() ?? "";
            bool hideDone = HideDoneCheck?.IsChecked == true;
            string assigneeFilter = (ManagerModeCheck?.IsChecked == true && AssigneeFilterCombo?.SelectedIndex > 0)
                ? AssigneeFilterCombo.SelectedItem as string
                : null;

            var filtered = _data.Projects.Where(p =>
            {
                if (hideDone && p.IsClosedStatus) return false;
                if (!string.IsNullOrEmpty(assigneeFilter) &&
                    !string.Equals(p.Assignee?.Trim(), assigneeFilter, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (string.IsNullOrEmpty(q)) return true;
                return (p.Name?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                       (p.Client?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                       (p.Assignee?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                       (p.Notes?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false);
            }).OrderByDescending(p => p.UpdatedAt).ToList();

            ProjectsListBox.ItemsSource = null;
            ProjectsListBox.ItemsSource = filtered;

            if (filtered.Count > 0)
            {
                var target = !string.IsNullOrEmpty(selectId)
                    ? filtered.FirstOrDefault(p => p.Id == selectId) ?? filtered[0]
                    : filtered[0];
                ProjectsListBox.SelectedItem = target;
            }
            else
            {
                _current = null;
                EditorPanel.IsEnabled = false;
            }
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            if (IsLoaded && !_initializingUi) RefreshProjectList(_current?.Id);
        }

        private void ProjectsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _current = ProjectsListBox.SelectedItem as ProjectRecord;
            EditorPanel.IsEnabled = _current != null;
            if (_current == null) return;

            _loadingProject = true;
            try
            {
                ProjNameBox.Text = _current.Name ?? "";
                ProjClientBox.Text = _current.Client ?? "";
                ProjFolderBox.Text = _current.FolderPath ?? "";
                ProjNotesBox.Text = _current.Notes ?? "";
                ProjStatusCombo.SelectedIndex = (int)_current.Status;
                ProjDeadlinePicker.SelectedDate = _current.Deadline;
                ProjAssigneeCombo.Text = _current.Assignee ?? "";
                ProjPriorityCombo.SelectedIndex = (int)_current.Priority;

                _defaultItems.Clear();
                _customItems.Clear();
                foreach (var it in _current.Items)
                {
                    if (it.IsCustom) _customItems.Add(it);
                    else _defaultItems.Add(it);
                }

                _current.Parts ??= new List<ProjectPartItem>();
                _current.TimeEntries ??= new List<ProjectTimeEntry>();
                RefreshPartsView();
                RefreshTimeEntriesView();

                UpdateProgressUi();
                UpdateTimerUi();
                UpdateAssignmentBanners();
            }
            finally
            {
                _loadingProject = false;
            }
        }

        private void ProjectField_Changed(object sender, TextChangedEventArgs e)
        {
            if (_loadingProject || _current == null) return;
            _current.Name = ProjNameBox.Text ?? "";
            _current.Client = ProjClientBox.Text ?? "";
            _current.FolderPath = ProjFolderBox.Text ?? "";
            _current.Notes = ProjNotesBox.Text ?? "";
            _current.UpdatedAt = DateTime.Now;
            Persist();
        }

        private void ProjectStatus_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loadingProject || _current == null) return;
            _current.Status = (ProjectStatus)Math.Clamp(ProjStatusCombo.SelectedIndex, 0, 5);
            _current.UpdatedAt = DateTime.Now;
            UpdateProgressUi();
            Persist();
        }

        private void ProjDeadlinePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loadingProject || _current == null) return;
            _current.Deadline = ProjDeadlinePicker.SelectedDate?.Date;
            _current.UpdatedAt = DateTime.Now;
            UpdateProgressUi();
            Persist();
        }

        private void ClearDeadline_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            ProjDeadlinePicker.SelectedDate = null;
        }

        private void ProjectAssignee_Changed(object sender, TextChangedEventArgs e)
        {
            if (_loadingProject || _current == null) return;
            _current.Assignee = ProjAssigneeCombo.Text?.Trim() ?? "";
            _current.UpdatedAt = DateTime.Now;
            UpdateAssignmentBanners();
            Persist();
        }

        private void ProjectAssignee_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loadingProject || _current == null) return;
            if (ProjAssigneeCombo.SelectedItem is string picked)
            {
                _current.Assignee = picked.Trim();
                _current.UpdatedAt = DateTime.Now;
                UpdateAssignmentBanners();
                Persist();
            }
        }

        private void ProjectPriority_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loadingProject || _current == null) return;
            _current.Priority = (ProjectPriority)Math.Clamp(ProjPriorityCombo.SelectedIndex, 0, 2);
            _current.UpdatedAt = DateTime.Now;
            UpdateAssignmentBanners();
            Persist();
        }

        private void UpdateAssignmentBanners()
        {
            if (_current == null)
            {
                AssignedTaskBanner.Visibility = Visibility.Collapsed;
                ManagerIssuedInfoText.Text = "";
                return;
            }

            if (_current.IssuedAt.HasValue)
            {
                string who = string.IsNullOrWhiteSpace(_current.AssignedBy) ? "—" : _current.AssignedBy;
                ManagerIssuedInfoText.Text = string.Format(Loc.T("proj.mgr.issued_info"), who, _current.IssuedAt.Value.ToString("dd.MM.yyyy HH:mm"));
            }
            else
            {
                ManagerIssuedInfoText.Text = Loc.T("proj.mgr.not_issued");
            }

            bool isMgr = ManagerModeCheck?.IsChecked == true;
            bool hasMeta = _current.HasAssignedBy || _current.HasAssignee || _current.HasPriorityBadge;
            if (!isMgr && hasMeta)
            {
                var parts = new List<string>();
                if (_current.HasAssignedBy) parts.Add(string.Format(Loc.T("proj.wrk.from"), _current.AssignedBy));
                if (_current.HasAssignee) parts.Add(string.Format(Loc.T("proj.wrk.assignee"), _current.Assignee));
                if (_current.HasPriorityBadge) parts.Add(string.Format(Loc.T("proj.wrk.priority"), _current.PriorityBadge));
                if (_current.IssuedAt.HasValue) parts.Add(_current.IssuedAt.Value.ToString("dd.MM.yyyy HH:mm"));
                AssignedTaskBannerText.Text = string.Join("   |   ", parts);
                AssignedTaskBanner.Visibility = Visibility.Visible;
            }
            else
            {
                AssignedTaskBanner.Visibility = Visibility.Collapsed;
            }
        }

        private void IssueCurrentProjectJson_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            IssueProjectsToWorker(new List<ProjectRecord> { _current }, _current.Assignee);
        }

        private void IssueAssigneeBatchJson_Click(object sender, RoutedEventArgs e)
        {
            string assignee = (AssigneeFilterCombo.SelectedIndex > 0 ? AssigneeFilterCombo.SelectedItem as string : null)
                ?? _current?.Assignee?.Trim();

            if (string.IsNullOrWhiteSpace(assignee))
            {
                MessageBox.Show(this, Loc.T("proj.mgr.err.no_assignee"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var batch = _data.Projects
                .Where(p => !p.IsClosedStatus &&
                            string.Equals(p.Assignee?.Trim(), assignee, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (batch.Count == 0)
            {
                MessageBox.Show(this, string.Format(Loc.T("proj.mgr.err.no_active_for"), assignee), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            IssueProjectsToWorker(batch, assignee);
        }

        private void IssueProjectsToWorker(List<ProjectRecord> projects, string assignee)
        {
            try
            {
                string mgrName = ManagerNameBox.Text?.Trim() ?? "";
                DateTime now = DateTime.Now;
                foreach (var p in projects)
                {
                    if (!string.IsNullOrWhiteSpace(mgrName)) p.AssignedBy = mgrName;
                    p.IssuedAt = now;
                    p.UpdatedAt = now;
                }
                Persist();
                RebuildAssigneeLists();
                UpdateAssignmentBanners();

                string whoPart = string.IsNullOrWhiteSpace(assignee) ? "" : ProjectChecklistStore.SanitizeFileNamePart(assignee) + "_";
                string projPart = projects.Count == 1
                    ? ProjectChecklistStore.SanitizeFileNamePart(projects[0].Name)
                    : $"{projects.Count}_projects";

                var dlg = new SaveFileDialog
                {
                    Title = Loc.T("proj.mgr.issue_one"),
                    Filter = Loc.T("proj.task.filter"),
                    DefaultExt = ".tatask.json",
                    FileName = $"Task_{whoPart}{projPart}_{now:yyyy-MM-dd}.tatask.json"
                };
                if (dlg.ShowDialog(this) != true) return;

                var pkg = new TaskAssignmentPackage
                {
                    PackageType = TaskAssignmentPackage.KindAssignment,
                    IssuedBy = mgrName,
                    Assignee = assignee?.Trim() ?? "",
                    IssuedAt = now,
                    DefaultTemplateItems = _data.DefaultTemplateItems.ToList(),
                    Projects = projects
                };

                ProjectChecklistStore.ExportTaskPackage(dlg.FileName, pkg);

                var copyChoice = MessageBox.Show(
                    this,
                    string.Format(Loc.T("proj.mgr.issued_done"), projects.Count, Path.GetFileName(dlg.FileName)),
                    Title, MessageBoxButton.YesNo, MessageBoxImage.Information);

                if (copyChoice == MessageBoxResult.Yes)
                {
                    var sb = new StringBuilder();
                    sb.AppendLine(Loc.T("proj.mgr.msg.header"));
                    if (!string.IsNullOrWhiteSpace(mgrName)) sb.AppendLine($"👔 {Loc.T("proj.mgr.name")} {mgrName}");
                    if (!string.IsNullOrWhiteSpace(assignee)) sb.AppendLine($"👤 {Loc.T("proj.lbl.assignee")} {assignee}");
                    foreach (var p in projects)
                    {
                        string dl = p.Deadline.HasValue ? $" | 📅 {p.Deadline.Value:dd.MM.yyyy}" : "";
                        string pr = p.HasPriorityBadge ? $" | {p.PriorityBadge}" : "";
                        sb.AppendLine($"• {p.Name}{pr}{dl} ({p.Items.Count} {Loc.T("proj.items_short")})");
                    }
                    sb.AppendLine($"📎 {Path.GetFileName(dlg.FileName)}");
                    sb.AppendLine(Loc.T("proj.mgr.msg.hint"));
                    Clipboard.SetText(sb.ToString().Trim());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportWorkerReportJson_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            try
            {
                _current.UpdatedAt = DateTime.Now;
                Persist();

                string whoPart = string.IsNullOrWhiteSpace(_current.Assignee)
                    ? ""
                    : ProjectChecklistStore.SanitizeFileNamePart(_current.Assignee) + "_";
                string projPart = ProjectChecklistStore.SanitizeFileNamePart(_current.Name);

                var dlg = new SaveFileDialog
                {
                    Title = Loc.T("proj.wrk.send_report"),
                    Filter = Loc.T("proj.task.filter"),
                    DefaultExt = ".tatask.json",
                    FileName = $"Report_{whoPart}{projPart}_{DateTime.Now:yyyy-MM-dd}.tatask.json"
                };
                if (dlg.ShowDialog(this) != true) return;

                var pkg = new TaskAssignmentPackage
                {
                    PackageType = TaskAssignmentPackage.KindWorkerReport,
                    IssuedBy = _current.AssignedBy ?? "",
                    Assignee = _current.Assignee ?? "",
                    IssuedAt = DateTime.Now,
                    Projects = new List<ProjectRecord> { _current }
                };

                ProjectChecklistStore.ExportTaskPackage(dlg.FileName, pkg);

                var copyChoice = MessageBox.Show(
                    this,
                    string.Format(Loc.T("proj.wrk.report_done"), _current.Name, _current.ProgressBadge, _current.StatusBadge, Path.GetFileName(dlg.FileName)),
                    Title, MessageBoxButton.YesNo, MessageBoxImage.Information);

                if (copyChoice == MessageBoxResult.Yes)
                {
                    var sb = new StringBuilder();
                    sb.AppendLine($"✅ {Loc.T("proj.wrk.msg.header")}: {_current.Name}");
                    sb.AppendLine($"📊 {_current.StatusBadge} — {_current.ProgressBadge}");
                    if (!string.IsNullOrWhiteSpace(_current.Assignee))
                        sb.AppendLine($"👤 {_current.Assignee}");
                    sb.AppendLine($"📎 {Path.GetFileName(dlg.FileName)}");
                    Clipboard.SetText(sb.ToString().Trim());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportProjects_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Persist();
                var dlg = new SaveFileDialog
                {
                    Title = Loc.T("proj.btn.export"),
                    Filter = Loc.T("proj.file.filter"),
                    DefaultExt = ".taproj.json",
                    FileName = $"ToolArmory_Projects_{DateTime.Now:yyyy-MM-dd}.taproj.json"
                };
                if (dlg.ShowDialog(this) != true) return;

                ProjectChecklistStore.ExportToFile(dlg.FileName, _data);
                MessageBox.Show(
                    this,
                    string.Format(Loc.T("proj.export.done"), _data.Projects.Count, _data.DefaultTemplateItems.Count, dlg.FileName),
                    Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportWordReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Persist();
                var visible = (ProjectsListBox.ItemsSource as IEnumerable<ProjectRecord>)?.ToList()
                              ?? _data.Projects.ToList();
                if (visible.Count == 0)
                {
                    MessageBox.Show(this, Loc.T("proj.docx.empty"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var detailChoice = MessageBox.Show(
                    this,
                    string.Format(Loc.T("proj.docx.mode"), visible.Count),
                    Title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (detailChoice == MessageBoxResult.Cancel) return;

                bool includeChecklists = detailChoice == MessageBoxResult.Yes;
                bool isMgr = ManagerModeCheck.IsChecked == true;
                string mgrName = ManagerNameBox.Text?.Trim() ?? "";
                string assigneeFilter = (isMgr && AssigneeFilterCombo.SelectedIndex > 0)
                    ? AssigneeFilterCombo.SelectedItem as string
                    : null;

                string suffix = isMgr
                    ? (string.IsNullOrWhiteSpace(assigneeFilter)
                        ? "Manager"
                        : $"Manager_{ProjectChecklistStore.SanitizeFileNamePart(assigneeFilter)}")
                    : "Projects";

                var dlg = new SaveFileDialog
                {
                    Title = Loc.T("proj.btn.docx"),
                    Filter = Loc.T("proj.docx.filter"),
                    DefaultExt = ".docx",
                    FileName = $"ToolArmory_{suffix}_{DateTime.Now:yyyy-MM-dd}.docx"
                };
                if (dlg.ShowDialog(this) != true) return;

                DocxProjectReportWriter.Export(dlg.FileName, visible, isMgr, mgrName, assigneeFilter, includeChecklists);

                var openChoice = MessageBox.Show(
                    this,
                    string.Format(Loc.T("proj.docx.done"), visible.Count, dlg.FileName),
                    Title, MessageBoxButton.YesNo, MessageBoxImage.Information);

                if (openChoice == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo { FileName = dlg.FileName, UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ImportProjects_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new OpenFileDialog
                {
                    Title = Loc.T("proj.btn.import"),
                    Filter = Loc.T("proj.import.filter")
                };
                if (dlg.ShowDialog(this) != true) return;

                var taskPkg = ProjectChecklistStore.TryReadTaskPackage(dlg.FileName);
                if (taskPkg != null)
                {
                    ImportTaskPackage(taskPkg);
                    return;
                }

                var imported = ProjectChecklistStore.ImportFromFile(dlg.FileName);
                var choice = MessageBox.Show(
                    this,
                    string.Format(Loc.T("proj.import.mode"), imported.Projects.Count, imported.DefaultTemplateItems.Count),
                    Title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);

                if (choice == MessageBoxResult.Cancel) return;

                if (choice == MessageBoxResult.Yes)
                {
                    var (added, updated, addedTpl) = ProjectChecklistStore.MergeInto(_data, imported);
                    Persist();
                    RebuildAssigneeLists();
                    RefreshProjectList(_current?.Id ?? _data.Projects.FirstOrDefault()?.Id);
                    MessageBox.Show(
                        this,
                        string.Format(Loc.T("proj.import.merged"), added, updated, addedTpl),
                        Title, MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    if (imported.DefaultTemplateItems.Count == 0)
                        imported.DefaultTemplateItems = ProjectChecklistStore.GetBuiltInDefaultChecklist();
                    _data = imported;
                    Persist();
                    RebuildAssigneeLists();
                    RefreshProjectList(_data.Projects.FirstOrDefault()?.Id);
                    MessageBox.Show(
                        this,
                        string.Format(Loc.T("proj.import.replaced"), _data.Projects.Count, _data.DefaultTemplateItems.Count),
                        Title, MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("proj.import.err", ex.Message), Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ImportTaskPackage(TaskAssignmentPackage pkg)
        {
            bool isReport = pkg.PackageType == TaskAssignmentPackage.KindWorkerReport;
            var previewLines = pkg.Projects.Take(5).Select(p =>
            {
                string dl = p.Deadline.HasValue ? $" ({p.Deadline.Value:dd.MM.yyyy})" : "";
                return isReport
                    ? $"• {p.Name} — {p.StatusBadge}, {p.ProgressBadge}"
                    : $"• {p.Name}{dl} — {p.Items.Count} {Loc.T("proj.items_short")}";
            });

            string who = isReport
                ? (string.IsNullOrWhiteSpace(pkg.Assignee) ? "—" : pkg.Assignee)
                : (string.IsNullOrWhiteSpace(pkg.IssuedBy) ? "—" : pkg.IssuedBy);

            string prompt = isReport
                ? string.Format(Loc.T("proj.mgr.confirm_report"), who, pkg.Projects.Count, string.Join("\n", previewLines))
                : string.Format(Loc.T("proj.wrk.confirm_task"), who, pkg.Projects.Count, string.Join("\n", previewLines));

            if (MessageBox.Show(this, prompt, Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            int added = 0, updated = 0;
            foreach (var imp in pkg.Projects)
            {
                if (!isReport && !string.IsNullOrWhiteSpace(pkg.IssuedBy) && string.IsNullOrWhiteSpace(imp.AssignedBy))
                    imp.AssignedBy = pkg.IssuedBy;
                if (!string.IsNullOrWhiteSpace(pkg.Assignee) && string.IsNullOrWhiteSpace(imp.Assignee))
                    imp.Assignee = pkg.Assignee;
                imp.UpdatedAt = DateTime.Now;

                var existing = _data.Projects.FirstOrDefault(p => p.Id == imp.Id);
                if (existing == null)
                {
                    _data.Projects.Insert(0, imp);
                    added++;
                }
                else
                {
                    // Preserve local folder path if incoming package has empty or other PC's path
                    if (string.IsNullOrWhiteSpace(imp.FolderPath) && !string.IsNullOrWhiteSpace(existing.FolderPath))
                        imp.FolderPath = existing.FolderPath;
                    int idx = _data.Projects.IndexOf(existing);
                    _data.Projects[idx] = imp;
                    updated++;
                }
            }

            Persist();
            RebuildAssigneeLists();
            string focusId = pkg.Projects.FirstOrDefault()?.Id ?? _current?.Id;
            RefreshProjectList(focusId);

            MessageBox.Show(
                this,
                string.Format(isReport ? Loc.T("proj.mgr.report_imported") : Loc.T("proj.wrk.task_imported"), added, updated),
                Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void NewProject_Click(object sender, RoutedEventArgs e)
        {
            var proj = ProjectChecklistStore.CreateNewProject(
                $"{Loc.T("proj.new_default_name")} {_data.Projects.Count + 1}",
                _data.DefaultTemplateItems);
            if (ManagerModeCheck.IsChecked == true)
            {
                proj.AssignedBy = ManagerNameBox.Text?.Trim() ?? "";
                if (AssigneeFilterCombo.SelectedIndex > 0 && AssigneeFilterCombo.SelectedItem is string fName)
                    proj.Assignee = fName;
            }
            _data.Projects.Insert(0, proj);
            Persist();
            RebuildAssigneeLists();
            RefreshProjectList(proj.Id);
            ProjNameBox.Focus();
            ProjNameBox.SelectAll();
        }

        private void DuplicateProject_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            var copy = new ProjectRecord
            {
                Name = _current.Name + " (copy)",
                Client = _current.Client,
                FolderPath = _current.FolderPath,
                Notes = _current.Notes,
                Assignee = _current.Assignee,
                AssignedBy = _current.AssignedBy,
                Priority = _current.Priority,
                Status = ProjectStatus.InProgress,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Items = _current.Items.Select(x => new ChecklistEntry
                {
                    Text = x.Text,
                    Note = x.Note,
                    IsCustom = x.IsCustom,
                    IsDone = false
                }).ToList(),
                Parts = (_current.Parts ?? new List<ProjectPartItem>()).Select(p => new ProjectPartItem
                {
                    Name = p.Name,
                    Quantity = p.Quantity,
                    Material = p.Material,
                    HasDrawing = p.HasDrawing,
                    Note = p.Note,
                    IsDone = false
                }).ToList()
            };
            _data.Projects.Insert(0, copy);
            Persist();
            RebuildAssigneeLists();
            RefreshProjectList(copy.Id);
        }

        private void DeleteProject_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            var res = MessageBox.Show(
                this,
                string.Format(Loc.T("proj.confirm.delete"), _current.Name),
                Title,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (res != MessageBoxResult.Yes) return;

            _data.Projects.Remove(_current);
            _current = null;
            Persist();
            RebuildAssigneeLists();
            RefreshProjectList();
        }

        private void BrowseProjectFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog();
            if (dlg.ShowDialog(this) == true)
                ProjFolderBox.Text = dlg.FolderName;
        }

        private void OpenProjectFolder_Click(object sender, RoutedEventArgs e)
        {
            string dir = ProjFolderBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
            {
                MessageBox.Show(this, Loc.T("drwcheck.err.folder"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
        }

        private void CheckDrawings_Click(object sender, RoutedEventArgs e)
        {
            string dir = ProjFolderBox.Text?.Trim();
            WindowManager.ShowOrReplace(() => new DrawingCoverageWindow(dir));
        }

        private void NewDefaultItemBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) AddDefaultItem_Click(sender, e);
        }

        private void AddDefaultItem_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            string txt = NewDefaultItemBox.Text?.Trim();
            if (string.IsNullOrEmpty(txt)) return;

            var item = new ChecklistEntry { Text = txt, IsCustom = false, IsDone = false };
            _current.Items.Add(item);
            _defaultItems.Add(item);
            NewDefaultItemBox.Clear();
            OnChecklistModified();
        }

        private void RemoveDefaultItem_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null || DefaultChecklistGrid.SelectedItem is not ChecklistEntry item) return;
            _current.Items.Remove(item);
            _defaultItems.Remove(item);
            OnChecklistModified();
        }

        private void NewCustomItemBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) AddCustomItem_Click(sender, e);
        }

        private void AddCustomItem_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            string txt = NewCustomItemBox.Text?.Trim();
            if (string.IsNullOrEmpty(txt)) return;

            var item = new ChecklistEntry { Text = txt, IsCustom = true, IsDone = false };
            _current.Items.Add(item);
            _customItems.Add(item);
            NewCustomItemBox.Clear();
            OnChecklistModified();
        }

        private void RemoveCustomItem_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null || CustomChecklistGrid.SelectedItem is not ChecklistEntry item) return;
            _current.Items.Remove(item);
            _customItems.Remove(item);
            OnChecklistModified();
        }

        private void OpenMoveMenu_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.ContextMenu != null)
            {
                btn.ContextMenu.PlacementTarget = btn;
                btn.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
                btn.ContextMenu.IsOpen = true;
            }
        }

        private void MoveDefaultToCustom_Click(object sender, RoutedEventArgs e)
            => MoveBetweenChecklists(DefaultChecklistGrid, _defaultItems, _customItems, toCustom: true);

        private void MoveCustomToDefault_Click(object sender, RoutedEventArgs e)
            => MoveBetweenChecklists(CustomChecklistGrid, _customItems, _defaultItems, toCustom: false);

        private void MoveDefaultToParts_Click(object sender, RoutedEventArgs e)
            => MoveChecklistItemsToParts(DefaultChecklistGrid, _defaultItems);

        private void MoveCustomToParts_Click(object sender, RoutedEventArgs e)
            => MoveChecklistItemsToParts(CustomChecklistGrid, _customItems);

        private void MovePartsToDefault_Click(object sender, RoutedEventArgs e)
            => MovePartsToChecklist(toCustom: false);

        private void MovePartsToCustom_Click(object sender, RoutedEventArgs e)
            => MovePartsToChecklist(toCustom: true);

        private void MoveBetweenChecklists(
            DataGrid sourceGrid,
            ObservableCollection<ChecklistEntry> sourceCol,
            ObservableCollection<ChecklistEntry> targetCol,
            bool toCustom)
        {
            if (_current == null) return;
            CommitGridEdits(sourceGrid);
            var selected = sourceGrid.SelectedItems.OfType<ChecklistEntry>().ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, Loc.T("proj.move.select_hint"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            foreach (var item in selected)
            {
                item.IsCustom = toCustom;
                sourceCol.Remove(item);
                targetCol.Add(item);
            }
            OnChecklistModified();
        }

        private void MoveChecklistItemsToParts(DataGrid sourceGrid, ObservableCollection<ChecklistEntry> sourceCol)
        {
            if (_current == null) return;
            CommitGridEdits(sourceGrid);
            var selected = sourceGrid.SelectedItems.OfType<ChecklistEntry>().ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, Loc.T("proj.move.select_hint"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _current.Parts ??= new List<ProjectPartItem>();
            foreach (var item in selected)
            {
                _current.Parts.Add(new ProjectPartItem
                {
                    Name = item.Text ?? "",
                    Quantity = 1,
                    Material = "",
                    HasDrawing = false,
                    IsDone = item.IsDone,
                    Note = item.Note ?? ""
                });
                _current.Items.Remove(item);
                sourceCol.Remove(item);
            }
            RefreshPartsView();
            OnChecklistModified();
        }

        private void MovePartsToChecklist(bool toCustom)
        {
            if (_current == null) return;
            CommitGridEdits(PartsGrid);
            var selected = PartsGrid.SelectedItems.OfType<ProjectPartItem>().ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, Loc.T("proj.move.select_hint"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var targetCol = toCustom ? _customItems : _defaultItems;
            foreach (var pt in selected)
            {
                var noteParts = new List<string>();
                if (pt.Quantity > 1) noteParts.Add($"×{pt.Quantity}");
                if (!string.IsNullOrWhiteSpace(pt.Material)) noteParts.Add(pt.Material.Trim());
                if (!string.IsNullOrWhiteSpace(pt.Note)) noteParts.Add(pt.Note.Trim());

                var entry = new ChecklistEntry
                {
                    Text = pt.Name ?? "",
                    Note = string.Join(" · ", noteParts),
                    IsDone = pt.IsDone,
                    IsCustom = toCustom
                };
                _current.Items.Add(entry);
                targetCol.Add(entry);
                _current.Parts?.Remove(pt);
            }
            RefreshPartsView();
            OnChecklistModified();
        }

        private static void CommitGridEdits(DataGrid grid)
        {
            try
            {
                grid.CommitEdit(DataGridEditingUnit.Cell, true);
                grid.CommitEdit(DataGridEditingUnit.Row, true);
            }
            catch { }
        }

        private void SaveAsDefaultTemplate_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            var lines = _defaultItems.Select(x => x.Text?.Trim()).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            if (lines.Count == 0) return;

            _data.DefaultTemplateItems = lines;
            Persist();
            MessageBox.Show(this, string.Format(Loc.T("proj.tpl.saved"), lines.Count), Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void RestoreDefaultItems_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            var res = MessageBox.Show(this, Loc.T("proj.tpl.restore_confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res != MessageBoxResult.Yes) return;

            _data.DefaultTemplateItems = ProjectChecklistStore.GetBuiltInDefaultChecklist();
            foreach (var old in _defaultItems.ToList())
                _current.Items.Remove(old);
            _defaultItems.Clear();

            foreach (string line in _data.DefaultTemplateItems)
            {
                var entry = new ChecklistEntry { Text = line, IsCustom = false, IsDone = false };
                _current.Items.Add(entry);
                _defaultItems.Add(entry);
            }
            OnChecklistModified();
        }

        private void ResetChecks_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            foreach (var it in _current.Items)
                it.IsDone = false;
            OnChecklistModified();
        }

        private void CheckItem_Clicked(object sender, RoutedEventArgs e)
        {
            if (_loadingProject || _current == null) return;
            Dispatcher.BeginInvoke(new Action(OnChecklistModified));
        }

        private void ChecklistGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (_loadingProject || _current == null) return;
            Dispatcher.BeginInvoke(new Action(OnChecklistModified));
        }

        private void OnChecklistModified()
        {
            if (_current == null) return;
            _current.UpdatedAt = DateTime.Now;
            _current.NotifySummaryChanged();
            UpdateProgressUi();
            Persist();
        }

        private void UpdateProgressUi()
        {
            if (_current == null) return;
            int done = _current.DoneCount;
            int total = _current.TotalCount;
            double pct = total > 0 ? (done * 100.0 / total) : 0;
            ProjProgressBar.Value = pct;
            ProjProgressBar.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_current.StatusAccentBrush));
            ProjProgressText.Text = string.Format(Loc.T("proj.progress"), done, total, Math.Round(pct));

            if (_current.HasDeadlineBadge)
            {
                ProjDeadlinePill.Visibility = Visibility.Visible;
                ProjDeadlinePill.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_current.DeadlineBadgeBackground));
                ProjDeadlinePill.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_current.DeadlineBadgeBorder));
                ProjDeadlinePillText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_current.DeadlineBadgeForeground));
                ProjDeadlinePillText.Text = _current.DeadlineBadge;
            }
            else
            {
                ProjDeadlinePill.Visibility = Visibility.Collapsed;
            }
        }

        private void CopyReport_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            var sb = new StringBuilder();
            sb.AppendLine($"{_current.Name} ({_current.StatusBadge}) — {_current.ProgressBadge}");
            if (_current.Deadline.HasValue)
                sb.AppendLine($"{Loc.T("proj.lbl.deadline")} {_current.Deadline.Value:yyyy-MM-dd} ({_current.DeadlineBadge})");
            if (_current.HasTimeLogged)
                sb.AppendLine($"{Loc.T("proj.time.report_lbl")}: {ProjectRecord.FormatDuration(_current.TotalTimeMinutes)} ({_current.TotalTimeHours:0.##} h)");
            if (!string.IsNullOrWhiteSpace(_current.Client))
                sb.AppendLine($"{Loc.T("proj.lbl.client")} {_current.Client}");
            if (!string.IsNullOrWhiteSpace(_current.Notes))
                sb.AppendLine($"{Loc.T("proj.lbl.notes")} {_current.Notes}");
            sb.AppendLine();
            sb.AppendLine(Loc.T("proj.sec.default"));
            foreach (var it in _defaultItems)
                sb.AppendLine($"  [{(it.IsDone ? "x" : " ")}] {it.Text}{(string.IsNullOrWhiteSpace(it.Note) ? "" : $" — {it.Note}")}");
            if (_customItems.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine(Loc.T("proj.sec.custom"));
                foreach (var it in _customItems)
                    sb.AppendLine($"  [{(it.IsDone ? "x" : " ")}] {it.Text}{(string.IsNullOrWhiteSpace(it.Note) ? "" : $" — {it.Note}")}");
            }
            if (_current.Parts != null && _current.Parts.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine($"{Loc.T("proj.parts.hdr")} ({_current.DonePartsCount}/{_current.TotalPartsCount})");
                foreach (var pt in _current.Parts)
                {
                    string mat = string.IsNullOrWhiteSpace(pt.Material) ? "" : $" [{pt.Material}]";
                    string drw = pt.HasDrawing ? " (DRW ✓)" : "";
                    string note = string.IsNullOrWhiteSpace(pt.Note) ? "" : $" — {pt.Note}";
                    sb.AppendLine($"  [{(pt.IsDone ? "x" : " ")}] {pt.Name} ×{pt.Quantity}{mat}{drw}{note}");
                }
            }
            Clipboard.SetText(sb.ToString());
        }

        private void RefreshPartsView()
        {
            if (_refreshingParts) return;
            _refreshingParts = true;
            try
            {
                _visibleParts.Clear();
                if (_current == null)
                {
                    if (PartsSummaryText != null) PartsSummaryText.Text = "";
                    return;
                }
                _current.Parts ??= new List<ProjectPartItem>();

                int filter = PartsFilterCombo?.SelectedIndex ?? 0; // 0 = All, 1 = Not done, 2 = Done
                foreach (var pt in _current.Parts)
                {
                    if (filter == 1 && pt.IsDone) continue;
                    if (filter == 2 && !pt.IsDone) continue;
                    _visibleParts.Add(pt);
                }

                if (PartsSummaryText != null)
                    PartsSummaryText.Text = $"{Loc.T("proj.parts.done_lbl")}: {_current.DonePartsCount}/{_current.TotalPartsCount}";
            }
            finally
            {
                _refreshingParts = false;
            }
        }

        private void PartsFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_loadingProject && IsLoaded) RefreshPartsView();
        }

        private void NewPartNameBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) AddPart_Click(sender, e);
        }

        private void AddPart_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            string name = NewPartNameBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name)) return;

            int qty = int.TryParse(NewPartQtyBox.Text?.Trim(), out int q) && q > 0 ? q : 1;
            string mat = NewPartMatBox.Text?.Trim() ?? "";

            _current.Parts ??= new List<ProjectPartItem>();
            _current.Parts.Add(new ProjectPartItem
            {
                Name = name,
                Quantity = qty,
                Material = mat,
                IsDone = false
            });
            NewPartNameBox.Clear();
            NewPartQtyBox.Text = "1";
            NewPartMatBox.Clear();
            _current.UpdatedAt = DateTime.Now;
            RefreshPartsView();
            Persist();
        }

        private void RemovePart_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null || PartsGrid.SelectedItem is not ProjectPartItem pt) return;
            _current.Parts?.Remove(pt);
            _current.UpdatedAt = DateTime.Now;
            RefreshPartsView();
            Persist();
        }

        private void PartItem_Clicked(object sender, RoutedEventArgs e)
        {
            if (_loadingProject || _refreshingParts || _current == null) return;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_current == null) return;
                _current.UpdatedAt = DateTime.Now;
                if (PartsSummaryText != null)
                    PartsSummaryText.Text = $"{Loc.T("proj.parts.done_lbl")}: {_current.DonePartsCount}/{_current.TotalPartsCount}";
                if ((PartsFilterCombo?.SelectedIndex ?? 0) != 0)
                    RefreshPartsView();
                Persist();
            }));
        }

        private void PartsGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (_loadingProject || _current == null) return;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                _current.UpdatedAt = DateTime.Now;
                if (PartsSummaryText != null)
                    PartsSummaryText.Text = $"{Loc.T("proj.parts.done_lbl")}: {_current.DonePartsCount}/{_current.TotalPartsCount}";
                Persist();
            }));
        }

        private void ScanFolderParts_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            string dir = ProjFolderBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
            {
                MessageBox.Show(this, Loc.T("drwcheck.err.folder"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _current.Parts ??= new List<ProjectPartItem>();
                var existing = new HashSet<string>(_current.Parts.Select(p => p.Name?.Trim() ?? ""), StringComparer.OrdinalIgnoreCase);

                var drwFiles = new HashSet<string>(
                    Directory.EnumerateFiles(dir, "*.slddrw", SearchOption.AllDirectories)
                             .Select(f => Path.GetFileNameWithoutExtension(f)),
                    StringComparer.OrdinalIgnoreCase);

                var modelFiles = Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories)
                    .Where(f =>
                    {
                        string ext = Path.GetExtension(f);
                        string fn = Path.GetFileName(f);
                        return !fn.StartsWith("~$") &&
                               (ext.Equals(".sldprt", StringComparison.OrdinalIgnoreCase) ||
                                ext.Equals(".sldasm", StringComparison.OrdinalIgnoreCase));
                    })
                    .OrderBy(f => Path.GetFileNameWithoutExtension(f), StringComparer.OrdinalIgnoreCase)
                    .ToList();

                int added = 0;
                int updatedDrw = 0;
                foreach (string f in modelFiles)
                {
                    string baseName = Path.GetFileNameWithoutExtension(f);
                    bool hasDrw = drwFiles.Contains(baseName);
                    if (existing.Add(baseName))
                    {
                        _current.Parts.Add(new ProjectPartItem
                        {
                            Name = baseName,
                            Quantity = 1,
                            HasDrawing = hasDrw,
                            IsDone = false,
                            Note = Path.GetExtension(f).ToUpperInvariant().TrimStart('.')
                        });
                        added++;
                    }
                    else
                    {
                        var found = _current.Parts.FirstOrDefault(p => string.Equals(p.Name?.Trim(), baseName, StringComparison.OrdinalIgnoreCase));
                        if (found != null && found.HasDrawing != hasDrw)
                        {
                            found.HasDrawing = hasDrw;
                            updatedDrw++;
                        }
                    }
                }

                _current.UpdatedAt = DateTime.Now;
                RefreshPartsView();
                Persist();
                MessageBox.Show(this, string.Format(Loc.T("proj.parts.scan_ok"), added, updatedDrw), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  PROJECT TIME TRACKER
        // ═══════════════════════════════════════════════════════════════

        private void WorkTimer_Tick(object sender, EventArgs e)
        {
            UpdateTimerUi();
        }

        private void TimerToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;

            if (_timerProject != null)
            {
                bool sameProject = ReferenceEquals(_timerProject, _current);
                StopAndCommitActiveTimer();
                if (!sameProject)
                    StartTimerFor(_current);
            }
            else
            {
                StartTimerFor(_current);
            }
        }

        private void StartTimerFor(ProjectRecord project)
        {
            if (project == null) return;
            _timerProject = project;
            _timerStartedAt = DateTime.Now;
            _workTimer.Start();
            UpdateTimerUi();
        }

        private void StopAndCommitActiveTimer()
        {
            if (_timerProject == null) return;
            _workTimer.Stop();

            var elapsed = DateTime.Now - _timerStartedAt;
            var target = _timerProject;
            _timerProject = null;

            double mins = elapsed.TotalMinutes;
            if (mins >= 0.08) // >= 5 seconds -> log at least 1 minute so short tests / sessions are recorded
            {
                target.TimeEntries ??= new List<ProjectTimeEntry>();
                target.TimeEntries.Insert(0, new ProjectTimeEntry
                {
                    StartedAt = _timerStartedAt,
                    DurationMinutes = Math.Max(1.0, Math.Round(mins, 1)),
                    Note = Loc.T("proj.time.timer_note")
                });
                target.UpdatedAt = DateTime.Now;
                target.NotifyTimeChanged();
                Persist();
                if (ReferenceEquals(target, _current))
                    RefreshTimeEntriesView();
            }
            UpdateTimerUi();
        }

        private void UpdateTimerUi()
        {
            if (TimerToggleBtn == null || TimerLiveClockText == null || ProjTotalTimeText == null) return;

            bool running = _timerProject != null;
            bool runningOnCurrent = running && ReferenceEquals(_timerProject, _current);

            if (running)
            {
                var elapsed = DateTime.Now - _timerStartedAt;
                TimerLiveClockText.Text = $"{(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
                if (runningOnCurrent)
                {
                    TimerToggleBtn.Content = Loc.T("proj.time.stop");
                    TimerToggleBtn.Background = new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26));
                    TimerActiveTargetText.Text = Loc.T("proj.time.running");
                }
                else
                {
                    TimerToggleBtn.Content = Loc.T("proj.time.switch");
                    TimerToggleBtn.Background = new SolidColorBrush(Color.FromRgb(0xD9, 0x77, 0x06));
                    TimerActiveTargetText.Text = Loc.T("proj.time.running_other", _timerProject.Name);
                }
            }
            else
            {
                TimerLiveClockText.Text = "00:00:00";
                TimerToggleBtn.Content = Loc.T("proj.time.start");
                TimerToggleBtn.Background = new SolidColorBrush(Color.FromRgb(0x16, 0xA3, 0x4A));
                TimerActiveTargetText.Text = "";
            }

            if (_current != null)
            {
                double liveExtra = runningOnCurrent ? (DateTime.Now - _timerStartedAt).TotalMinutes : 0;
                double totalMin = _current.TotalTimeMinutes + liveExtra;
                ProjTotalTimeText.Text = Loc.T("proj.time.total_short", ProjectRecord.FormatDuration(totalMin));
                UpdateTimeTabSummary(totalMin);
            }
            else
            {
                ProjTotalTimeText.Text = "";
                if (TimeTabSummaryText != null) TimeTabSummaryText.Text = "";
            }
        }

        private void UpdateTimeTabSummary(double totalMinutes)
        {
            if (TimeTabSummaryText == null) return;
            double stdDay = SettingsStore.Load().StandardWorkdayHours;
            if (stdDay < 1 || stdDay > 24) stdDay = 8.0;
            double hours = totalMinutes / 60.0;
            double days = hours / stdDay;
            TimeTabSummaryText.Text = Loc.T("proj.time.summary",
                ProjectRecord.FormatDuration(totalMinutes),
                $"{hours:0.##}",
                $"{days:0.##}");
        }

        private void RefreshTimeEntriesView()
        {
            _timeEntries.Clear();
            if (_current?.TimeEntries != null)
            {
                foreach (var entry in _current.TimeEntries.OrderByDescending(e => e.StartedAt))
                    _timeEntries.Add(entry);
            }
            UpdateTimerUi();
        }

        private void QuickAddTime_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null || sender is not Button btn || btn.Tag is not string raw) return;
            if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double mins) || mins <= 0) return;

            _current.TimeEntries ??= new List<ProjectTimeEntry>();
            _current.TimeEntries.Insert(0, new ProjectTimeEntry
            {
                StartedAt = DateTime.Now,
                DurationMinutes = mins,
                Note = Loc.T("proj.time.quick_note")
            });
            _current.UpdatedAt = DateTime.Now;
            _current.NotifyTimeChanged();
            RefreshTimeEntriesView();
            Persist();
        }

        private void ManualTimeBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) AddManualTime_Click(sender, e);
        }

        private void AddManualTime_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            double h = ParsePositiveDouble(ManualHoursBox?.Text);
            double m = ParsePositiveDouble(ManualMinutesBox?.Text);
            double totalMins = h * 60.0 + m;
            if (totalMins <= 0) return;

            _current.TimeEntries ??= new List<ProjectTimeEntry>();
            _current.TimeEntries.Insert(0, new ProjectTimeEntry
            {
                StartedAt = DateTime.Now,
                DurationMinutes = Math.Round(totalMins, 1),
                Note = ManualTimeNoteBox?.Text?.Trim() ?? ""
            });
            if (ManualTimeNoteBox != null) ManualTimeNoteBox.Clear();
            _current.UpdatedAt = DateTime.Now;
            _current.NotifyTimeChanged();
            RefreshTimeEntriesView();
            Persist();
        }

        private void RemoveTimeEntry_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null || TimeEntriesGrid?.SelectedItem is not ProjectTimeEntry entry) return;
            _current.TimeEntries?.Remove(entry);
            _current.UpdatedAt = DateTime.Now;
            _current.NotifyTimeChanged();
            RefreshTimeEntriesView();
            Persist();
        }

        private void TimeEntriesGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (_loadingProject || _current == null) return;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_current == null) return;
                _current.UpdatedAt = DateTime.Now;
                _current.NotifyTimeChanged();
                UpdateTimerUi();
                Persist();
            }));
        }

        private static double ParsePositiveDouble(string raw)
        {
            string norm = (raw ?? "").Trim().Replace(',', '.');
            return double.TryParse(norm, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v > 0 ? v : 0;
        }

        private string CaptureSnapshot()
        {
            return JsonSerializer.Serialize(_data);
        }

        private void RestoreSnapshot(string json)
        {
            var restored = JsonSerializer.Deserialize<ProjectChecklistData>(json);
            if (restored == null) return;
            string curId = _current?.Id;
            _data = restored;
            if (_data.Projects.Count == 0)
                _data.Projects.Add(ProjectChecklistStore.CreateNewProject(Loc.T("proj.sample.name"), _data.DefaultTemplateItems));
            string targetId = _data.Projects.Any(p => p.Id == curId) ? curId : _data.Projects[0].Id;
            RefreshProjectList(targetId);
            Persist();
        }

        private void Persist()
        {
            try
            {
                ProjectChecklistStore.Save(_data);
                App.TrayService?.OnProjectsUpdated();
            }
            catch { }
            _undo?.Record();
        }
    }
}
