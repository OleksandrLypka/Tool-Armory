using System;
using System.Linq;
using System.Windows;

namespace ToolArmory
{
    /// <summary>
    /// Enforces single-instance behavior for all modeless tool windows across ToolArmory.
    /// When a window of the requested type is already open, it is restored and brought to the foreground
    /// instead of creating a duplicate instance.
    /// </summary>
    public static class WindowManager
    {
        public static T ShowOrFocus<T>() where T : Window, new() =>
            ShowOrFocus(() => new T());

        public static T ShowOrFocus<T>(Func<T> factory, Action<T> onExisting = null) where T : Window
        {
            var existing = FindOpen<T>();
            if (existing != null)
            {
                BringToFront(existing);
                onExisting?.Invoke(existing);
                return existing;
            }

            var win = factory();
            win.Show();
            return win;
        }

        /// <summary>
        /// Replaces an existing open instance of type T with a newly configured window (e.g. when passing
        /// fresh context such as a new DXF document, project folder, or hatch group selection) so only one
        /// window of that type can exist at a time.
        /// </summary>
        public static T ShowOrReplace<T>(Func<T> factory) where T : Window
        {
            var existing = Application.Current?.Windows.OfType<T>().ToList();
            if (existing != null)
            {
                foreach (var w in existing)
                {
                    try { w.Close(); } catch { }
                }
            }

            var win = factory();
            win.Show();
            BringToFront(win);
            return win;
        }

        public static T FindOpen<T>() where T : Window =>
            Application.Current?.Windows.OfType<T>()
                .FirstOrDefault(w => w.IsLoaded || w.IsVisible);

        public static void BringToFront(Window win)
        {
            if (win == null) return;
            if (win.WindowState == WindowState.Minimized)
                win.WindowState = WindowState.Normal;
            if (!win.IsVisible)
                win.Show();
            win.Activate();
            // Briefly toggle Topmost so Windows reliably raises the window above other app windows
            bool wasTopmost = win.Topmost;
            win.Topmost = true;
            win.Topmost = wasTopmost;
            win.Focus();
        }
    }
}
