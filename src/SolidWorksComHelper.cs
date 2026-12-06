using System;
using System.Reflection;

namespace ToolArmory
{
    /// <summary>
    /// Shared IDispatch COM late-binding helpers for SolidWorks automation
    /// (avoids .NET 8 DLR TYPE_E_ELEMENTNOTFOUND issues on SolidWorks COM objects).
    /// </summary>
    internal static class SolidWorksComHelper
    {
        private const int SwOpenDocOptionsSilent = 1;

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
