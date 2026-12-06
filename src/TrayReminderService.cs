using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using WinForms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace ToolArmory
{
    /// <summary>
    /// Hosts the Windows system tray icon, context menu, and periodic deadline reminder notifications.
    /// </summary>
    public sealed class TrayReminderService : IDisposable
    {
        private WinForms.NotifyIcon _notifyIcon;
        private readonly DispatcherTimer _timer;
        private readonly HashSet<string> _notifiedKeys = new();
        private bool _hasShownHiddenTip;
        private bool _lastBalloonWasDeadline;
        private bool _disposed;

        public TrayReminderService()
        {
            _notifyIcon = new WinForms.NotifyIcon
            {
                Visible = true,
                Text = "ToolArmory",
                Icon = LoadAppIcon()
            };

            _notifyIcon.DoubleClick += (_, _) =>
                Application.Current?.Dispatcher.BeginInvoke(new Action(MainWindow.OpenOrFocusLauncher));

            _notifyIcon.BalloonTipClicked += (_, _) =>
                Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (_lastBalloonWasDeadline)
                        ProjectChecklistWindow.OpenOrFocus();
                    else
                        MainWindow.OpenOrFocusLauncher();
                }));

            RebuildContextMenu();
            UpdateTrayTooltip();

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(15)
            };
            _timer.Tick += (_, _) => CheckDeadlines(manualTrigger: false);
            _timer.Start();
        }

        private static Drawing.Icon LoadAppIcon()
        {
            try
            {
                var uri = new Uri("pack://application:,,,/Resources/ToolArmory.ico");
                var info = Application.GetResourceStream(uri);
                if (info?.Stream != null)
                    return new Drawing.Icon(info.Stream);
            }
            catch { }

            try
            {
                string exe = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exe))
                    return Drawing.Icon.ExtractAssociatedIcon(exe);
            }
            catch { }

            return Drawing.SystemIcons.Application;
        }

        public void RebuildContextMenu()
        {
            if (_disposed || _notifyIcon == null) return;

            var oldMenu = _notifyIcon.ContextMenuStrip;
            var menu = new WinForms.ContextMenuStrip();

            var openItem = new WinForms.ToolStripMenuItem("🏠 " + Loc.T("tray.open"));
            openItem.Font = new Drawing.Font(openItem.Font, Drawing.FontStyle.Bold);
            openItem.Click += (_, _) =>
                Application.Current?.Dispatcher.BeginInvoke(new Action(MainWindow.OpenOrFocusLauncher));

            var projItem = new WinForms.ToolStripMenuItem("📋 " + Loc.T("tray.projects"));
            projItem.Click += (_, _) =>
                Application.Current?.Dispatcher.BeginInvoke(new Action(ProjectChecklistWindow.OpenOrFocus));

            var checkItem = new WinForms.ToolStripMenuItem("🔔 " + Loc.T("tray.check_deadlines"));
            checkItem.Click += (_, _) =>
                Application.Current?.Dispatcher.BeginInvoke(new Action(() => CheckDeadlines(manualTrigger: true)));

            var settingsItem = new WinForms.ToolStripMenuItem("⚙ " + Loc.T("btn.settings"));
            settingsItem.Click += (_, _) =>
                Application.Current?.Dispatcher.BeginInvoke(new Action(MainWindow.OpenLauncherAndSettings));

            var exitItem = new WinForms.ToolStripMenuItem("🚪 " + Loc.T("tray.exit"));
            exitItem.Click += (_, _) =>
                Application.Current?.Dispatcher.BeginInvoke(new Action(App.ShutdownApp));

            menu.Items.Add(openItem);
            menu.Items.Add(projItem);
            menu.Items.Add(checkItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(settingsItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(exitItem);

            _notifyIcon.ContextMenuStrip = menu;
            oldMenu?.Dispose();
        }

        public void OnSettingsChanged()
        {
            RebuildContextMenu();
            UpdateTrayTooltip();
        }

        public void OnProjectsUpdated()
        {
            UpdateTrayTooltip();
        }

        public void ScheduleStartupCheck(int delaySeconds = 3)
        {
            var oneShot = new DispatcherTimer { Interval = TimeSpan.FromSeconds(delaySeconds) };
            oneShot.Tick += (_, _) =>
            {
                oneShot.Stop();
                CheckDeadlines(manualTrigger: false);
            };
            oneShot.Start();
        }

        public void NotifyHiddenToTrayOnce()
        {
            if (_disposed || _notifyIcon == null || _hasShownHiddenTip) return;
            _hasShownHiddenTip = true;
            _lastBalloonWasDeadline = false;
            try
            {
                _notifyIcon.ShowBalloonTip(
                    4000,
                    "ToolArmory",
                    Loc.T("tray.hidden_notice"),
                    WinForms.ToolTipIcon.Info);
            }
            catch { }
        }

        public void CheckDeadlines(bool manualTrigger)
        {
            if (_disposed || _notifyIcon == null) return;

            var settings = SettingsStore.Load();
            int daysAhead = Math.Clamp(settings.DeadlineReminderDaysBefore, 0, 30);
            var data = ProjectChecklistStore.Load();

            var urgent = data.Projects
                .Where(p => p.Status != ProjectStatus.Done && p.Deadline.HasValue)
                .Select(p => new { Project = p, DaysLeft = (p.Deadline.Value.Date - DateTime.Today).Days })
                .Where(x => x.DaysLeft <= daysAhead)
                .OrderBy(x => x.DaysLeft)
                .ToList();

            UpdateTrayTooltip(urgent.Count);

            if (!manualTrigger && !settings.DeadlineRemindersEnabled)
                return;

            if (urgent.Count == 0)
            {
                if (manualTrigger)
                {
                    _lastBalloonWasDeadline = true;
                    ShowBalloonSafe(Loc.T("tray.dl.title_ok"), Loc.T("tray.dl.none"), WinForms.ToolTipIcon.Info);
                }
                return;
            }

            string todayStamp = DateTime.Today.ToString("yyyyMMdd");
            var toAlert = manualTrigger
                ? urgent
                : urgent.Where(x =>
                {
                    string stage = x.DaysLeft < 0 ? "overdue" : (x.DaysLeft == 0 ? "today" : $"d{x.DaysLeft}");
                    string key = $"{todayStamp}|{x.Project.Id}|{stage}";
                    return _notifiedKeys.Add(key);
                }).ToList();

            if (toAlert.Count == 0) return;

            bool hasOverdue = toAlert.Any(x => x.DaysLeft < 0);
            bool hasToday = toAlert.Any(x => x.DaysLeft == 0);

            string title = hasOverdue
                ? Loc.T("tray.dl.title_overdue")
                : (hasToday ? Loc.T("tray.dl.title_today") : Loc.T("tray.dl.title_soon"));

            var sb = new StringBuilder();
            int shown = 0;
            foreach (var item in toAlert.Take(4))
            {
                string name = string.IsNullOrWhiteSpace(item.Project.Name) ? Loc.T("proj.new_default_name") : item.Project.Name;
                sb.AppendLine($"• {name} — {item.Project.DeadlineBadge} ({item.Project.ProgressBadge})");
                shown++;
            }
            if (toAlert.Count > shown)
                sb.AppendLine(Loc.T("tray.dl.more", toAlert.Count - shown));

            var icon = hasOverdue
                ? WinForms.ToolTipIcon.Error
                : (hasToday ? WinForms.ToolTipIcon.Warning : WinForms.ToolTipIcon.Info);

            _lastBalloonWasDeadline = true;
            ShowBalloonSafe(title, sb.ToString().Trim(), icon);
        }

        private void UpdateTrayTooltip(int? urgentCountOverride = null)
        {
            if (_disposed || _notifyIcon == null) return;
            try
            {
                int urgentCount = urgentCountOverride ?? CountUrgentDeadlines();
                string tip = urgentCount > 0
                    ? Loc.T("tray.tooltip.urgent", urgentCount)
                    : "ToolArmory";
                // WinForms NotifyIcon.Text has a hard 63-character limit
                if (tip.Length > 63) tip = tip.Substring(0, 60) + "...";
                _notifyIcon.Text = tip;
            }
            catch { }
        }

        private static int CountUrgentDeadlines()
        {
            try
            {
                var settings = SettingsStore.Load();
                int daysAhead = Math.Clamp(settings.DeadlineReminderDaysBefore, 0, 30);
                var data = ProjectChecklistStore.Load();
                return data.Projects.Count(p =>
                    p.Status != ProjectStatus.Done &&
                    p.Deadline.HasValue &&
                    (p.Deadline.Value.Date - DateTime.Today).Days <= daysAhead);
            }
            catch
            {
                return 0;
            }
        }

        private void ShowBalloonSafe(string title, string body, WinForms.ToolTipIcon icon)
        {
            try
            {
                if (body.Length > 250) body = body.Substring(0, 247) + "...";
                _notifyIcon?.ShowBalloonTip(7000, title, body, icon);
            }
            catch { }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _timer.Stop();
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.ContextMenuStrip?.Dispose();
                _notifyIcon.Icon?.Dispose();
                _notifyIcon.Dispose();
                _notifyIcon = null;
            }
        }
    }
}
