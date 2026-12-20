using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ToolArmory
{
    public partial class App : Application
    {
        private const string MutexName = @"Local\ToolArmory_SingleInstance_Mutex";
        private const string WakeEventName = @"Local\ToolArmory_ShowWindow_Event";

        private static readonly ConditionalWeakTable<Window, object> _wrappedWindows = new();
        private static readonly ConditionalWeakTable<Window, object> _trackedWindows = new();
        private static readonly ConditionalWeakTable<Window, object> _shortcutWiredWindows = new();
        private static readonly string[] SearchBoxNames =
        {
            "QueueSearchBox", "SearchBox", "MacroSearchBox", "ThreadSearchBox", "CutoutSearchBox", "NotesSearchBox"
        };

        private static Mutex _singleInstanceMutex;
        private static EventWaitHandle _wakeEvent;
        private static bool _isShuttingDown;
        private static bool _suppressAutoShutdownOnce;
        private static readonly Lazy<ImageSource> DefaultAppIcon = new(() =>
        {
            try
            {
                var frame = BitmapFrame.Create(new Uri("pack://application:,,,/Resources/ToolArmory.ico", UriKind.Absolute));
                frame.Freeze();
                return frame;
            }
            catch { return null; }
        });

        public static TrayReminderService TrayService { get; private set; }

        public App()
        {
            // Last line of defence: show a readable message instead of crashing
            DispatcherUnhandledException += OnUnhandledException;
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnAnyWindowLoaded));
            MathExpressionHelper.RegisterGlobalTextBoxHook();
            KeyboardLayoutHelper.RegisterGlobalTextBoxHook();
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
            ThemeManager.Apply(settings.Theme);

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

            if (win.Icon == null && DefaultAppIcon.Value != null)
                win.Icon = DefaultAppIcon.Value;

            if (win.Owner == null && win.ShowInTaskbar && !_trackedWindows.TryGetValue(win, out _))
            {
                _trackedWindows.Add(win, new object());
                win.Closed += OnTopLevelWindowClosed;
            }

            if (!_shortcutWiredWindows.TryGetValue(win, out _))
            {
                _shortcutWiredWindows.Add(win, new object());
                win.PreviewKeyDown += OnAnyWindowPreviewKeyDown;
            }

            if (win is MainWindow || win.Owner != null || !win.ShowInTaskbar)
            {
                ThemeManager.ApplyToWindow(win);
                return;
            }
            if (_wrappedWindows.TryGetValue(win, out _))
            {
                ThemeManager.ApplyToWindow(win);
                return;
            }
            if (win.Content is not UIElement origContent)
            {
                ThemeManager.ApplyToWindow(win);
                return;
            }

            _wrappedWindows.Add(win, new object());

            var backBtn = new Button
            {
                Content = "🏠 " + Loc.T("home.back"),
                Padding = new Thickness(10, 4, 10, 4),
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Left,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            backBtn.SetResourceReference(Control.BackgroundProperty, "TaSurface");
            backBtn.SetResourceReference(Control.BorderBrushProperty, "TaAccentBorder");
            backBtn.SetResourceReference(Control.ForegroundProperty, "TaAccentText");
            backBtn.Click += (_, _) => ToolArmory.MainWindow.OpenOrFocusLauncher();

            var topPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            topPanel.Children.Add(backBtn);

            if (UndoRedoManager.TryGet(win, out var undoCtrl))
            {
                var undoBtn = new Button
                {
                    Content = "↶",
                    ToolTip = Loc.T("common.undo_tip"),
                    Padding = new Thickness(9, 4, 9, 4),
                    Margin = new Thickness(8, 0, 0, 0),
                    FontWeight = FontWeights.Bold,
                    Cursor = System.Windows.Input.Cursors.Hand,
                    IsEnabled = undoCtrl.CanUndo
                };
                undoBtn.SetResourceReference(Control.BackgroundProperty, "TaSurface");
                undoBtn.SetResourceReference(Control.BorderBrushProperty, "TaBorder");
                undoBtn.SetResourceReference(Control.ForegroundProperty, "TaText");
                undoBtn.Click += (_, _) => undoCtrl.Undo();

                var redoBtn = new Button
                {
                    Content = "↷",
                    ToolTip = Loc.T("common.redo_tip"),
                    Padding = new Thickness(9, 4, 9, 4),
                    Margin = new Thickness(4, 0, 0, 0),
                    FontWeight = FontWeights.Bold,
                    Cursor = System.Windows.Input.Cursors.Hand,
                    IsEnabled = undoCtrl.CanRedo
                };
                redoBtn.SetResourceReference(Control.BackgroundProperty, "TaSurface");
                redoBtn.SetResourceReference(Control.BorderBrushProperty, "TaBorder");
                redoBtn.SetResourceReference(Control.ForegroundProperty, "TaText");
                redoBtn.Click += (_, _) => undoCtrl.Redo();

                Action syncBtns = () =>
                {
                    undoBtn.IsEnabled = undoCtrl.CanUndo;
                    redoBtn.IsEnabled = undoCtrl.CanRedo;
                };
                undoCtrl.StateChanged += syncBtns;
                win.Closed += (_, _) => undoCtrl.StateChanged -= syncBtns;

                topPanel.Children.Add(undoBtn);
                topPanel.Children.Add(redoBtn);
            }

            var hkBtn = new Button
            {
                Content = "⌨",
                ToolTip = Loc.T("hk.btn_tip"),
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(8, 0, 0, 0),
                FontSize = 12,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            hkBtn.SetResourceReference(Control.BackgroundProperty, "TaSurface");
            hkBtn.SetResourceReference(Control.BorderBrushProperty, "TaBorder");
            hkBtn.SetResourceReference(Control.ForegroundProperty, "TaText");
            hkBtn.Click += (_, _) => ShortcutsWindow.OpenOrFocus(win);
            topPanel.Children.Add(hkBtn);

            var topBar = new Border
            {
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(10, 6, 10, 6),
                Child = topPanel
            };
            topBar.SetResourceReference(Border.BackgroundProperty, "TaAccentSoft");
            topBar.SetResourceReference(Border.BorderBrushProperty, "TaBorderSubtle");
            DockPanel.SetDock(topBar, Dock.Top);

            win.Content = null;
            var dock = new DockPanel { LastChildFill = true };
            dock.Children.Add(topBar);
            dock.Children.Add(origContent);
            win.Content = dock;

            ThemeManager.ApplyToWindow(win);
            win.Dispatcher.BeginInvoke(new Action(() => ThemeManager.ApplyToWindow(win)), DispatcherPriority.Loaded);
        }

        private static void OnAnyWindowPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (sender is not Window win) return;
            var mods = System.Windows.Input.Keyboard.Modifiers;
            var key = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key;

            // F1: Open Shortcuts cheat-sheet
            if (key == System.Windows.Input.Key.F1 && mods == System.Windows.Input.ModifierKeys.None)
            {
                if (win is not ShortcutsWindow)
                {
                    ShortcutsWindow.OpenOrFocus(win);
                    e.Handled = true;
                }
                return;
            }

            // Alt+Home: Return to All Tools launcher
            if (key == System.Windows.Input.Key.Home && mods == System.Windows.Input.ModifierKeys.Alt)
            {
                ToolArmory.MainWindow.OpenOrFocusLauncher();
                e.Handled = true;
                return;
            }

            // Ctrl+F: Focus the first visible search TextBox in the active window
            if (key == System.Windows.Input.Key.F && mods == System.Windows.Input.ModifierKeys.Control)
            {
                foreach (string name in SearchBoxNames)
                {
                    if (win.FindName(name) is TextBox tb && tb.IsVisible && tb.IsEnabled)
                    {
                        tb.Focus();
                        tb.SelectAll();
                        e.Handled = true;
                        return;
                    }
                }
            }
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
