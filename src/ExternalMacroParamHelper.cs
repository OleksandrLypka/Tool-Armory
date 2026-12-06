using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ToolArmory
{
    /// <summary>
    /// Bridges ToolArmory UI parameters to external SolidWorks macros (.swp / .swb / .dll):
    /// 1) Writes %AppData%\ToolArmory\Macros\active_params.ini (UTF-8 without BOM) before RunMacro2
    ///    so ANY .swp / .swb / .dll macro can read UI parameters via TA_GetParam(...).
    /// 2) Automatically scans Const declarations from .swb / .bas / .txt / .swp files into editable UI rows.
    /// 3) For plain-text .swb macros, creates a temp copy with Const values patched from the UI before RunMacro2.
    /// </summary>
    public static class ExternalMacroParamHelper
    {
        public static readonly string ActiveParamsIniPath = Path.Combine(
            SolidWorksMacroStore.MacrosDirectory, "active_params.ini");

        private static readonly Regex VbaConstRegex = new(
            @"^([ \t]*(?:(?:Public|Private)[ \t]+)?Const[ \t]+)([A-Za-z_][A-Za-z0-9_]*)([ \t]+As[ \t]+([A-Za-z0-9_]+))?([ \t]*=[ \t]*)(.+?)[ \t]*(?:'(.*))?$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static void WriteActiveParamsIni(MacroDefinition macro)
        {
            Directory.CreateDirectory(SolidWorksMacroStore.MacrosDirectory);
            var sb = new StringBuilder();
            sb.AppendLine($"TA_MACRO_NAME={SanitizeIniValue(macro?.Name)}");
            if (macro?.Parameters != null)
            {
                foreach (var p in macro.Parameters)
                {
                    string key = p?.Name?.Trim();
                    if (string.IsNullOrWhiteSpace(key)) continue;
                    sb.AppendLine($"{key}={SanitizeIniValue(p.Value)}");
                }
            }
            // Write UTF-8 without BOM so VBA Line Input reads the first line cleanly
            File.WriteAllText(ActiveParamsIniPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }

        private static string SanitizeIniValue(string val) =>
            (val ?? "").Replace("\r", " ").Replace("\n", " ");

        public static List<MacroParameterItem> ScanParametersFromFile(string filePath)
        {
            var found = new List<MacroParameterItem>();
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return found;

            string text = ReadBestEffortSourceText(filePath);
            if (string.IsNullOrEmpty(text)) return found;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using var reader = new StringReader(text);
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                var m = VbaConstRegex.Match(line);
                if (!m.Success) continue;

                string name = m.Groups[2].Value.Trim();
                // Skip pure math constants like PI
                if (name.Equals("PI", StringComparison.OrdinalIgnoreCase)) continue;
                if (!seen.Add(name)) continue;

                string vbaType = m.Groups[4].Value.Trim();
                string rawVal = m.Groups[6].Value.Trim();
                string comment = m.Groups[7].Success ? m.Groups[7].Value.Trim() : "";

                var pType = InferParamType(name, vbaType, rawVal);
                string cleanVal = CleanVbaLiteral(rawVal, pType);

                found.Add(new MacroParameterItem
                {
                    Name = name,
                    ParamType = pType,
                    Value = cleanVal,
                    Description = comment
                });
            }

            return found;
        }

        private static string ReadBestEffortSourceText(string filePath)
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext is ".swb" or ".bas" or ".txt" or ".vb" or ".cs")
                return File.ReadAllText(filePath, Encoding.UTF8);

            // Best-effort scan of ASCII/UTF-8 text runs inside binary .swp files
            byte[] bytes = File.ReadAllBytes(filePath);
            var sb = new StringBuilder();
            var run = new StringBuilder();
            foreach (byte b in bytes)
            {
                if (b == 10 || b == 13 || b == 9 || (b >= 32 && b <= 126))
                {
                    run.Append((char)b);
                }
                else
                {
                    if (run.Length >= 8)
                    {
                        sb.AppendLine(run.ToString());
                    }
                    run.Clear();
                }
            }
            if (run.Length >= 8) sb.AppendLine(run.ToString());
            return sb.ToString();
        }

        private static MacroParamType InferParamType(string name, string vbaType, string rawVal)
        {
            string t = vbaType.ToLowerInvariant();
            if (t == "boolean" || rawVal.Equals("true", StringComparison.OrdinalIgnoreCase) || rawVal.Equals("false", StringComparison.OrdinalIgnoreCase))
                return MacroParamType.Boolean;
            if (t is "double" or "single" or "long" or "integer" or "currency" or "byte")
                return MacroParamType.Number;

            string u = name.ToUpperInvariant();
            if (u.Contains("FOLDER") || u.Contains("DIR"))
                return MacroParamType.FolderPath;
            if (u.Contains("FILE") || u.Contains("PATH") || u.Contains("BLOCK") || u.Contains("TEMPLATE"))
                return MacroParamType.FilePath;

            if (rawVal.StartsWith("\"") && rawVal.EndsWith("\""))
                return MacroParamType.Text;

            if (double.TryParse(rawVal.TrimEnd('#', '&', '!').Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                return MacroParamType.Number;

            return MacroParamType.Text;
        }

        private static string CleanVbaLiteral(string rawVal, MacroParamType type)
        {
            string s = rawVal.Trim();
            if (s.StartsWith("\"") && s.EndsWith("\"") && s.Length >= 2)
                return s.Substring(1, s.Length - 2).Replace("\"\"", "\"");
            if (type == MacroParamType.Number)
                return s.TrimEnd('#', '&', '!');
            return s;
        }

        /// <summary>
        /// If the macro is a plain-text .swb file and has UI parameters, generates a temp copy
        /// with matching Const declarations replaced by the live UI parameter values.
        /// Returns null if no patching is applicable.
        /// </summary>
        public static string TryCreatePatchedSwbTempCopy(MacroDefinition macro, out int patchedCount)
        {
            patchedCount = 0;
            if (macro == null || !macro.PatchSwbConsts) return null;
            if (macro.Parameters == null || macro.Parameters.Count == 0) return null;
            if (string.IsNullOrWhiteSpace(macro.FilePath) || !File.Exists(macro.FilePath)) return null;
            if (!macro.FilePath.EndsWith(".swb", StringComparison.OrdinalIgnoreCase)) return null;

            var paramMap = new Dictionary<string, MacroParameterItem>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in macro.Parameters)
            {
                string key = p?.Name?.Trim();
                if (!string.IsNullOrEmpty(key)) paramMap[key] = p;
            }
            if (paramMap.Count == 0) return null;

            string[] lines = File.ReadAllLines(macro.FilePath, Encoding.UTF8);
            var outLines = new List<string>(lines.Length);
            foreach (string line in lines)
            {
                var m = VbaConstRegex.Match(line);
                if (m.Success && paramMap.TryGetValue(m.Groups[2].Value.Trim(), out var item))
                {
                    string prefix = m.Groups[1].Value;
                    string name = m.Groups[2].Value;
                    string asClause = m.Groups[3].Value;
                    string eqClause = m.Groups[5].Value;
                    string formattedVal = FormatVbaLiteral(item);
                    string comment = m.Groups[7].Success ? " ' " + m.Groups[7].Value.Trim() : "";
                    outLines.Add($"{prefix}{name}{asClause}{eqClause}{formattedVal}{comment}");
                    patchedCount++;
                }
                else
                {
                    outLines.Add(line);
                }
            }

            if (patchedCount == 0) return null;

            string tempPath = Path.Combine(Path.GetTempPath(), $"ToolArmory_Run_{Guid.NewGuid():N}.swb");
            File.WriteAllLines(tempPath, outLines, Encoding.UTF8);
            return tempPath;
        }

        private static string FormatVbaLiteral(MacroParameterItem item)
        {
            string val = item.Value ?? "";
            return item.ParamType switch
            {
                MacroParamType.Boolean => ParseBool(val) ? "True" : "False",
                MacroParamType.Number => double.TryParse(val.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double d)
                    ? d.ToString("0.######", CultureInfo.InvariantCulture)
                    : "0",
                _ => "\"" + val.Replace("\"", "\"\"") + "\""
            };
        }

        private static bool ParseBool(string val)
        {
            string s = (val ?? "").Trim().ToLowerInvariant();
            return s is "true" or "1" or "yes" or "так" or "tak" or "on";
        }

        public static string GetVbaParamReaderSnippet()
        {
            return
@"' --- ToolArmory UI Parameter Reader (paste into any SOLIDWORKS .swp / .swb macro) ---
' Usage example:
'   Dim scaleVal As Double: scaleVal = Val(Replace(TA_GetParam(""BLOCK_SCALE"", ""1.0""), "","", "".""))
'   Dim outDir   As String: outDir   = TA_GetParam(""EXPORT_DIR"", ""C:\Export"")
'   Dim lockPos  As Boolean: lockPos = (LCase$(TA_GetParam(""LOCK_POSITION"", ""True"")) = ""true"")

Private Function TA_GetParam(ByVal paramName As String, Optional ByVal defaultVal As String = """") As String
    On Error GoTo Fallback
    Dim iniPath As String, fNum As Integer, lineText As String, eqPos As Long
    iniPath = Environ(""APPDATA"") & ""\ToolArmory\Macros\active_params.ini""
    If Dir$(iniPath) = """" Then GoTo Fallback
    fNum = FreeFile
    Open iniPath For Input As #fNum
    Do While Not EOF(fNum)
        Line Input #fNum, lineText
        eqPos = InStr(1, lineText, ""="")
        If eqPos > 1 Then
            If StrComp(Trim$(Left$(lineText, eqPos - 1)), paramName, vbTextCompare) = 0 Then
                TA_GetParam = Mid$(lineText, eqPos + 1)
                Close #fNum
                Exit Function
            End If
        End If
    Loop
    Close #fNum
Fallback:
    TA_GetParam = defaultVal
End Function";
        }
    }
}
