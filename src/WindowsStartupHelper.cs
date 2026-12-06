using System;
using Microsoft.Win32;

namespace ToolArmory
{
    /// <summary>
    /// Manages the current-user Windows Startup registry entry (HKCU\...\Run) without requiring administrator privileges.
    /// Launches ToolArmory with the --tray flag so it starts quietly in the system tray and monitors project deadlines.
    /// </summary>
    public static class WindowsStartupHelper
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "ToolArmory";

        public static bool IsEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
                var val = key?.GetValue(ValueName) as string;
                return !string.IsNullOrWhiteSpace(val);
            }
            catch
            {
                return false;
            }
        }

        public static void SetEnabled(bool enable)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                    ?? Registry.CurrentUser.CreateSubKey(RunKeyPath);
                if (key == null) return;

                if (enable)
                {
                    string exePath = Environment.ProcessPath;
                    if (string.IsNullOrWhiteSpace(exePath)) return;
                    key.SetValue(ValueName, $"\"{exePath}\" --tray", RegistryValueKind.String);
                }
                else
                {
                    key.DeleteValue(ValueName, throwOnMissingValue: false);
                }
            }
            catch
            {
                // Non-fatal if policy blocks Run key writes
            }
        }
    }
}
