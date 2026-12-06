using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace ToolArmory
{
    public partial class App : Application
    {
        private const string MutexName = @"Local\ToolArmory_SingleInstance_Mutex";
        private const string WakeEventName = @"Local\ToolArmory_ShowWindow_Event";

        private static readonly ConditionalWeakTable<Window, object> _wrappedWindows = new();
        private static readonly ConditionalWeakTable<Window, object> _trackedWindows = new();

        private static Mutex _singleInstanceMutex;
        private static EventWaitHandle _wakeEvent;
        private static bool _isShuttingDown;
        private static bool _suppressAutoShutdownOnce;

        public static TrayReminderService TrayService { get; private set; }

        public App()
        {
            // Last line of defence: show a readable message instead of crashing
            DispatcherUnhandledException += OnUnhandledException;
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnAnyWindowLoaded));
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            bool startInTray = e.Args.Any(a =>
                a.Equals("--tray", StringComparison.OrdinalIgnoreCase) ||
                a.Equals("/tray", StringComparison.OrdinalIgnoreCase));

            bool createdNew;
            try
            {
                _singleInstanceMutex = new Mutex(true, MutexName, out createdNew);
            }
            catch
            {
                createdNew = true;
            }

            if (!createdNew)
            {
                if (!startInTray)
                {
                    try
                    {
                        if (EventWaitHandle.TryOpenExisting(WakeEventName, out var existingWake))
                        {
                            using (existingWake)
                                existingWake.Set();
                        }
                    }
                    catch { }
                }
                _isShuttingDown = true;
                Shutdown();
                return;
            }

            StartWakeListener();

            var settings = SettingsStore.Load();
            Loc.Current = settings.Language;

            TrayService = new TrayReminderService();

            if (startInTray)
            {
                TrayService.ScheduleStartupCheck(delaySeconds: 4);
            }
            else
            {
                var main = new MainWindow();
                main.Show();
                TrayService.ScheduleStartupCheck(delaySeconds: 2);
            }
        }

        private void StartWakeListener()
        {
            try
            {
                _wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, WakeEventName);
                var listener = new Thread(() =>
                {
                    while (!_isShuttingDown)
                    {
                        try
                        {
                            if (_wakeEvent == null || !_wakeEvent.WaitOne()) break;
                            if (_isShuttingDown) break;
                            Current?.Dispatcher.BeginInvoke(new Action(ToolArmory.MainWindow.OpenOrFocusLauncher));
                        }
                        catch
                        {
                            break;
                        }
                    }
                })
                {
                    IsBackground = true,
                    Name = "ToolArmoryWakeListener"
                };
                listener.Start();
            }
            catch { }
        }

        public static void HideAllWindowsToTray()
        {
            if (Current == null) return;
            _suppressAutoShutdownOnce = true;
            var open = Current.Windows.OfType<Window>().ToList();
            foreach (var w in open)
            {
                try { w.Close(); } catch { }
            }
            TrayService?.NotifyHiddenToTrayOnce();
        }

        public static void ShutdownApp()
        {
            if (_isShuttingDown) return;
            _isShuttingDown = true;

            try { TrayService?.Dispose(); } catch { }
            TrayService = null;

            if (Current != null)
            {
                var open = Current.Windows.OfType<Window>().ToList();
                foreach (var w in open)
                {
                    try { w.Close(); } catch { }
                }
                Current.Shutdown();
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _isShuttingDown = true;
            try { TrayService?.Dispose(); } catch { }
            TrayService = null;

            try { _wakeEvent?.Set(); _wakeEvent?.Dispose(); } catch { }
            _wakeEvent = null;

            try { _singleInstanceMutex?.ReleaseMutex(); } catch { }
            try { _singleInstanceMutex?.Dispose(); } catch { }
            _singleInstanceMutex = null;

            base.OnExit(e);
        }

        private static void OnAnyWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is not Window win) return;
            _suppressAutoShutdownOnce = false;

            if (win.Owner == null && win.ShowInTaskbar && !_trackedWindows.TryGetValue(win, out _))
            {
                _trackedWindows.Add(win, new object());
                win.Closed += OnTopLevelWindowClosed;
            }

            if (win is MainWindow || win.Owner != null || !win.ShowInTaskbar) return;
            if (_wrappedWindows.TryGetValue(win, out _)) return;
            if (win.Content is not UIElement origContent) return;

            _wrappedWindows.Add(win, new object());

            var backBtn = new Button
            {
                Content = "🏠 " + Loc.T("home.back"),
                Padding = new Thickness(10, 3, 10, 3),
                FontWeight = FontWeights.SemiBold,
                Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xFF, 0xFF)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x93, 0xC5, 0xFD)),
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x3A, 0x8A)),
                HorizontalAlignment = HorizontalAlignment.Left,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            backBtn.Click += (_, _) => ToolArmory.MainWindow.OpenOrFocusLauncher();

            var topBar = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xEF, 0xF6, 0xFF)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xBF, 0xDB, 0xFE)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(10, 5, 10, 5),
                Child = backBtn
            };
            DockPanel.SetDock(topBar, Dock.Top);

            win.Content = null;
            var dock = new DockPanel { LastChildFill = true };
            dock.Children.Add(topBar);
            dock.Children.Add(origContent);
            win.Content = dock;
        }

        private static void OnTopLevelWindowClosed(object sender, EventArgs e)
        {
            if (_isShuttingDown || Current == null) return;

            Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_isShuttingDown || Current == null) return;

                bool anyVisible = Current.Windows.OfType<Window>()
                    .Any(w => w.IsVisible && w.ShowInTaskbar);

                if (anyVisible) return;

                if (_suppressAutoShutdownOnce)
                {
                    return;
                }

                if (SettingsStore.Load().MinimizeToTray)
                {
                    TrayService?.NotifyHiddenToTrayOnce();
                }
                else
                {
                    ShutdownApp();
                }
            }), DispatcherPriority.Background);
        }

        private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                Loc.T("err.unhandled", e.Exception.Message),
                Loc.T("err.title"), MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
