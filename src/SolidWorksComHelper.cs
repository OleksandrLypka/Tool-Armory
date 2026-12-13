using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace ToolArmory
{
    /// <summary>
    /// Shared SolidWorks COM connection & IDispatch late-binding helpers
    /// (avoids .NET 8 DLR TYPE_E_ELEMENTNOTFOUND issues on SolidWorks COM objects).
    /// </summary>
    internal static class SolidWorksComHelper
    {
        private const int SwOpenDocOptionsSilent = 1;

        [DllImport("ole32.dll")]
        private static extern int CLSIDFromProgID([MarshalAs(UnmanagedType.LPWStr)] string lpszProgID, out Guid pclsid);

        [DllImport("oleaut32.dll", PreserveSig = false)]
        private static extern void GetActiveObject(ref Guid rclsid, IntPtr pvReserved, [MarshalAs(UnmanagedType.IUnknown)] out object ppunk);

        public static object TryGetActiveSolidWorks()
        {
            try
            {
                int hr = CLSIDFromProgID("SldWorks.Application", out Guid clsid);
                if (hr != 0) return null;
                GetActiveObject(ref clsid, IntPtr.Zero, out object app);
                return app;
            }
            catch
            {
                return null;
            }
        }

        public static object GetOrLaunchSolidWorks(bool launchIfNotRunning)
        {
            object swApp = TryGetActiveSolidWorks();
            if (swApp != null) return swApp;

            // Never spawn a second parallel SLDWORKS.exe if SolidWorks is already running/starting (or elevated)
            try
            {
                if (Process.GetProcessesByName("SLDWORKS").Length > 0)
                    throw new InvalidOperationException(Loc.T("cs.x0871"));
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch { }

            if (!launchIfNotRunning)
                throw new InvalidOperationException(Loc.T("cs.x0199"));

            Type swType = Type.GetTypeFromProgID("SldWorks.Application");
            if (swType == null)
                throw new InvalidOperationException(Loc.T("cs.x0198"));

            swApp = Activator.CreateInstance(swType);
            if (swApp == null)
                throw new InvalidOperationException(Loc.T("cs.x0702"));

            try { SetProp(swApp, "Visible", true); } catch { }
            try { SetProp(swApp, "UserControl", true); } catch { }
            return swApp;
        }

        public static object Call(object target, string name, params object[] args)
        {
            return target.GetType().InvokeMember(
                name,
                BindingFlags.InvokeMethod | BindingFlags.GetProperty,
                null,
                target,
                args != null && args.Length > 0 ? args : null);
        }

        public static void SetProp(object target, string name, object value)
        {
            target.GetType().InvokeMember(
                name,
                BindingFlags.SetProperty,
                null,
                target,
                new[] { value });
        }

        public static int CallInt(object target, string name, params object[] args)
        {
            object res = Call(target, name, args);
            return res != null ? Convert.ToInt32(res) : 0;
        }

        public static bool CallBool(object target, string name, params object[] args)
        {
            object res = Call(target, name, args);
            return res != null && Convert.ToBoolean(res);
        }

        public static string CallString(object target, string name, params object[] args)
        {
            object res = Call(target, name, args);
            return res as string ?? "";
        }

        public static object OpenDoc6(object swApp, string path, int docType, out int errors)
        {
            object[] args = { path, docType, SwOpenDocOptionsSilent, "", 0, 0 };
            var pmod = new ParameterModifier(6);
            pmod[4] = true;
            pmod[5] = true;
            object doc = swApp.GetType().InvokeMember(
                "OpenDoc6",
                BindingFlags.InvokeMethod,
                null,
                swApp,
                args,
                new[] { pmod },
                null,
                null);
            errors = args[4] != null ? Convert.ToInt32(args[4]) : 0;
            return doc;
        }

        public static void ActivateDoc(object swApp, string title)
        {
            if (string.IsNullOrWhiteSpace(title)) return;
            try
            {
                object[] args = { title, false, 0, 0 };
                var pmod = new ParameterModifier(4);
                pmod[3] = true;
                swApp.GetType().InvokeMember(
                    "ActivateDoc3",
                    BindingFlags.InvokeMethod,
                    null,
                    swApp,
                    args,
                    new[] { pmod },
                    null,
                    null);
            }
            catch
            {
                try
                {
                    object[] args2 = { title, true, 0 };
                    var pmod2 = new ParameterModifier(3);
                    pmod2[2] = true;
                    swApp.GetType().InvokeMember(
                        "ActivateDoc2",
                        BindingFlags.InvokeMethod,
                        null,
                        swApp,
                        args2,
                        new[] { pmod2 },
                        null,
                        null);
                }
                catch { }
            }
        }
    }
}
