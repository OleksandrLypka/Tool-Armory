using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ToolArmory
{
    public class EzdxfRunResult
    {
        public DxfDocument Document { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public string Error { get; set; } = "";
        public bool Success => string.IsNullOrEmpty(Error);
    }

    /// <summary>
    /// Pure-C# Python-subset interpreter tailored for ChatGPT / AI-generated `ezdxf` scripts.
    /// Runs 100% offline inside ToolArmory.exe with ZERO Python installation required.
    /// Supports: variables, expressions, math.*, lists/tuples/comprehensions, for/if/elif/else,
    /// def/return, and ezdxf modelspace calls (add_line, add_circle, add_arc, add_lwpolyline,
    /// add_polyline2d, add_spline, add_ellipse, add_text).
    /// </summary>
    public sealed class EzdxfCodeInterpreter
    {
        private readonly DxfDocument _doc = new();
        private readonly List<string> _warnings = new();
        private readonly Dictionary<string, FuncDef> _functions = new(StringComparer.Ordinal);
        private int _stepBudget = 120_000;

        private sealed class FuncDef
        {
            public List<string> ParamNames { get; set; } = new();
            public List<(int indent, string code, int lineNo)> Body { get; set; } = new();
        }

        private sealed class ReturnSignal : Exception
        {
            public object Value { get; }
            public ReturnSignal(object val) => Value = val;
        }

        public static EzdxfRunResult Execute(string rawCode)
        {
            var runner = new EzdxfCodeInterpreter();
            try
            {
                string cleaned = StripMarkdownFences(rawCode ?? "");
                var lines = PreprocessLines(cleaned);
                var env = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["pi"] = Math.PI,
                    ["tau"] = Math.PI * 2.0,
                    ["e"] = Math.E,
                    ["True"] = true,
                    ["False"] = false,
                    ["None"] = null
                };
                runner.ExecuteBlock(lines, 0, lines.Count, env);
                return new EzdxfRunResult { Document = runner._doc, Warnings = runner._warnings };
            }
            catch (Exception ex)
            {
                return new EzdxfRunResult
                {
                    Document = runner._doc,
                    Warnings = runner._warnings,
                    Error = ex.Message
                };
            }
        }

        private static string StripMarkdownFences(string code)
        {
            var sb = new StringBuilder();
            foreach (var line in code.Replace("\r\n", "\n").Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("```")) continue;
                sb.AppendLine(line);
            }
            return sb.ToString();
        }

        private static List<(int indent, string code, int lineNo)> PreprocessLines(string code)
        {
            var rawLines = code.Replace("\r\n", "\n").Split('\n');
            var result = new List<(int indent, string code, int lineNo)>();

            int i = 0;
            while (i < rawLines.Length)
            {
                string line = rawLines[i].Replace("\t", "    ");
                string noComment = StripComment(line);
                if (string.IsNullOrWhiteSpace(noComment)) { i++; continue; }

                int indent = noComment.TakeWhile(c => c == ' ').Count();
                var merged = new StringBuilder(noComment.Trim());
                int startLine = i + 1;
                int balance = BracketBalance(merged.ToString());
                i++;

                while ((balance > 0 || merged.ToString().EndsWith("\\")) && i < rawLines.Length)
                {
                    if (merged.ToString().EndsWith("\\"))
                        merged.Length -= 1;
                    string next = StripComment(rawLines[i].Replace("\t", "    ")).Trim();
                    if (!string.IsNullOrEmpty(next))
                    {
                        merged.Append(' ').Append(next);
                        balance = BracketBalance(merged.ToString());
                    }
                    i++;
                }

                result.Add((indent, merged.ToString(), startLine));
            }
            return result;
        }

        private static string StripComment(string s)
        {
            bool inS = false, inD = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && (inS || inD)) { i++; continue; }
                if (c == '\'' && !inD) inS = !inS;
                else if (c == '"' && !inS) inD = !inD;
                else if (c == '#' && !inS && !inD) return s.Substring(0, i);
            }
            return s;
        }

        private static int BracketBalance(string s)
        {
            int b = 0;
            bool inS = false, inD = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && (inS || inD)) { i++; continue; }
                if (c == '\'' && !inD) inS = !inS;
                else if (c == '"' && !inS) inD = !inD;
                else if (!inS && !inD)
                {
                    if (c == '(' || c == '[' || c == '{') b++;
                    else if (c == ')' || c == ']' || c == '}') b--;
                }
            }
            return b;
        }

        private void ExecuteBlock(List<(int indent, string code, int lineNo)> lines, int start, int end, Dictionary<string, object> env)
        {
            int i = start;
            while (i < end)
            {
                if (--_stepBudget <= 0)
                    throw new InvalidOperationException(Loc.T("cs.ez.step_limit"));

                var (indent, stmt, lineNo) = lines[i];

                // Ignore imports, pass, ezdxf.new, doc.saveas, layers.add, print
                if (stmt.StartsWith("import ") || stmt.StartsWith("from ") || stmt == "pass" ||
                    stmt.Contains(".saveas(") || stmt.Contains(".layers.add(") || stmt.Contains(".layers.new(") ||
                    stmt.StartsWith("print("))
                {
                    i++;
                    continue;
                }

                // def name(params):
                if (stmt.StartsWith("def ") && stmt.EndsWith(":"))
                {
                    var m = Regex.Match(stmt, @"^def\s+([A-Za-z_]\w*)\s*\((.*)\)\s*:$");
                    if (!m.Success) throw new InvalidOperationException(Loc.T("cs.ez.bad_def", lineNo));
                    string fname = m.Groups[1].Value;
                    var pList = SplitTopLevel(m.Groups[2].Value, ',')
                        .Select(p => p.Split('=')[0].Trim())
                        .Where(p => !string.IsNullOrEmpty(p))
                        .ToList();
                    int bodyEnd = FindBlockEnd(lines, i + 1, end, indent);
                    _functions[fname] = new FuncDef
                    {
                        ParamNames = pList,
                        Body = lines.GetRange(i + 1, bodyEnd - (i + 1))
                    };
                    i = bodyEnd;
                    continue;
                }

                // return expr
                if (stmt == "return" || stmt.StartsWith("return "))
                {
                    object rv = stmt.Length > 7 ? EvalExpr(stmt.Substring(7).Trim(), env, lineNo) : null;
                    throw new ReturnSignal(rv);
                }

                // for target in iterable:
                if (stmt.StartsWith("for ") && stmt.EndsWith(":"))
                {
                    int inIdx = FindTopLevelKeyword(stmt, " in ", 4);
                    if (inIdx < 0) throw new InvalidOperationException(Loc.T("cs.ez.bad_for", lineNo));
                    string target = stmt.Substring(4, inIdx - 4).Trim();
                    string iterExpr = stmt.Substring(inIdx + 4, stmt.Length - (inIdx + 4) - 1).Trim();
                    int bodyEnd = FindBlockEnd(lines, i + 1, end, indent);

                    var seq = ToEnumerable(EvalExpr(iterExpr, env, lineNo));
                    foreach (var item in seq)
                    {
                        AssignTarget(target, item, env);
                        ExecuteBlock(lines, i + 1, bodyEnd, env);
                    }
                    i = bodyEnd;
                    continue;
                }

                // while cond:
                if (stmt.StartsWith("while ") && stmt.EndsWith(":"))
                {
                    string condExpr = stmt.Substring(6, stmt.Length - 7).Trim();
                    int bodyEnd = FindBlockEnd(lines, i + 1, end, indent);
                    while (IsTruthy(EvalExpr(condExpr, env, lineNo)))
                    {
                        if (--_stepBudget <= 0)
                            throw new InvalidOperationException(Loc.T("cs.ez.while_limit"));
                        ExecuteBlock(lines, i + 1, bodyEnd, env);
                    }
                    i = bodyEnd;
                    continue;
                }

                // if / elif / else
                if (stmt.StartsWith("if ") && stmt.EndsWith(":"))
                {
                    bool executedBranch = false;
                    int cur = i;
                    while (cur < end && lines[cur].indent == indent)
                    {
                        string s = lines[cur].code;
                        bool isIf = cur == i && s.StartsWith("if ") && s.EndsWith(":");
                        bool isElif = cur > i && s.StartsWith("elif ") && s.EndsWith(":");
                        bool isElse = cur > i && s == "else:";
                        if (!isIf && !isElif && !isElse) break;

                        int bodyEnd = FindBlockEnd(lines, cur + 1, end, indent);
                        if (!executedBranch)
                        {
                            bool take = isElse;
                            if (!isElse)
                            {
                                string cExpr = isIf ? s.Substring(3, s.Length - 4).Trim() : s.Substring(5, s.Length - 6).Trim();
                                take = IsTruthy(EvalExpr(cExpr, env, lines[cur].lineNo));
                            }
                            if (take)
                            {
                                ExecuteBlock(lines, cur + 1, bodyEnd, env);
                                executedBranch = true;
                            }
                        }
                        cur = bodyEnd;
                    }
                    i = cur;
                    continue;
                }

                // Augmented assignment: +=, -=, *=, /=
                int augIdx = FindTopLevelAugAssign(stmt, out string augOp);
                if (augIdx > 0)
                {
                    string lhs = stmt.Substring(0, augIdx).Trim();
                    string rhs = stmt.Substring(augIdx + augOp.Length).Trim();
                    object curVal = env.TryGetValue(lhs, out var cv) ? cv : 0.0;
                    object rVal = EvalExpr(rhs, env, lineNo);
                    double a = ToDouble(curVal), b = ToDouble(rVal);
                    env[lhs] = augOp switch
                    {
                        "+=" => (curVal is List<object> listA && rVal is List<object> listB) ? (object)listA.Concat(listB).ToList() : a + b,
                        "-=" => a - b,
                        "*=" => a * b,
                        "/=" => b != 0 ? a / b : 0,
                        _ => a
                    };
                    i++;
                    continue;
                }

                // Assignment: lhs = rhs
                int eqIdx = FindTopLevelAssign(stmt);
                if (eqIdx > 0)
                {
                    string lhs = stmt.Substring(0, eqIdx).Trim();
                    string rhs = stmt.Substring(eqIdx + 1).Trim();
                    if (rhs.Contains("ezdxf.new(") || rhs.Contains(".modelspace("))
                    {
                        env[lhs] = "__EZDXF_OBJ__";
                    }
                    else
                    {
                        object val = EvalExpr(rhs, env, lineNo);
                        AssignTarget(lhs, val, env);
                    }
                    i++;
                    continue;
                }

                // Expression statement (e.g., msp.add_line(...), pts.append(...), custom function call)
                EvalExpr(stmt, env, lineNo);
                i++;
            }
        }

        private static int FindBlockEnd(List<(int indent, string code, int lineNo)> lines, int start, int end, int parentIndent)
        {
            int j = start;
            while (j < end && lines[j].indent > parentIndent) j++;
            return j;
        }

        private static void AssignTarget(string target, object val, Dictionary<string, object> env)
        {
            target = target.Trim();
            if (target.StartsWith("(") && target.EndsWith(")"))
                target = target.Substring(1, target.Length - 2).Trim();

            var parts = SplitTopLevel(target, ',');
            if (parts.Count == 1)
            {
                env[parts[0].Trim()] = val;
                return;
            }
            var seq = ToEnumerable(val).ToList();
            for (int k = 0; k < parts.Count; k++)
                env[parts[k].Trim()] = k < seq.Count ? seq[k] : 0.0;
        }

        private object EvalExpr(string expr, Dictionary<string, object> env, int lineNo)
        {
            expr = expr.Trim();
            if (string.IsNullOrEmpty(expr)) return null;

            // Strip outer matching parentheses if they wrap the whole expression
            while (expr.StartsWith("(") && expr.EndsWith(")") && IsWrappedByOuterPair(expr, '(', ')'))
            {
                string inner = expr.Substring(1, expr.Length - 2).Trim();
                // Make sure it's not a tuple like (x, y)
                if (SplitTopLevel(inner, ',').Count > 1) break;
                expr = inner;
            }

            // Unparenthesized tuple literal: a, b (e.g., W, H = 160, 90 or return x, y)
            var topComma = SplitTopLevel(expr, ',');
            if (topComma.Count > 1)
                return topComma.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => EvalExpr(s, env, lineNo)).ToList();

            // Ternary: a if cond else b
            int ifIdx = FindTopLevelKeyword(expr, " if ", 0);
            if (ifIdx > 0 && !expr.StartsWith("["))
            {
                int elseIdx = FindTopLevelKeyword(expr, " else ", ifIdx + 4);
                if (elseIdx > ifIdx)
                {
                    string truePart = expr.Substring(0, ifIdx).Trim();
                    string condPart = expr.Substring(ifIdx + 4, elseIdx - (ifIdx + 4)).Trim();
                    string falsePart = expr.Substring(elseIdx + 6).Trim();
                    return IsTruthy(EvalExpr(condPart, env, lineNo))
                        ? EvalExpr(truePart, env, lineNo)
                        : EvalExpr(falsePart, env, lineNo);
                }
            }

            // Tuple literal: a, b or (a, b)
            if (expr.StartsWith("(") && expr.EndsWith(")") && IsWrappedByOuterPair(expr, '(', ')'))
            {
                var tupItems = SplitTopLevel(expr.Substring(1, expr.Length - 2), ',');
                if (tupItems.Count > 1)
                    return tupItems.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => EvalExpr(s, env, lineNo)).ToList();
            }

            // List literal or List comprehension: [...]
            if (expr.StartsWith("[") && expr.EndsWith("]") && IsWrappedByOuterPair(expr, '[', ']'))
            {
                string inner = expr.Substring(1, expr.Length - 2).Trim();
                if (string.IsNullOrEmpty(inner)) return new List<object>();

                int forIdx = FindTopLevelKeyword(inner, " for ", 0);
                if (forIdx > 0)
                {
                    string elemExpr = inner.Substring(0, forIdx).Trim();
                    string rest = inner.Substring(forIdx + 5).Trim();
                    int inIdx = FindTopLevelKeyword(rest, " in ", 0);
                    if (inIdx > 0)
                    {
                        string varPart = rest.Substring(0, inIdx).Trim();
                        string iterPart = rest.Substring(inIdx + 4).Trim();
                        string filterExpr = null;
                        int fltIdx = FindTopLevelKeyword(iterPart, " if ", 0);
                        if (fltIdx > 0)
                        {
                            filterExpr = iterPart.Substring(fltIdx + 4).Trim();
                            iterPart = iterPart.Substring(0, fltIdx).Trim();
                        }
                        var localEnv = new Dictionary<string, object>(env, StringComparer.Ordinal);
                        var outList = new List<object>();
                        foreach (var item in ToEnumerable(EvalExpr(iterPart, env, lineNo)))
                        {
                            AssignTarget(varPart, item, localEnv);
                            if (filterExpr == null || IsTruthy(EvalExpr(filterExpr, localEnv, lineNo)))
                                outList.Add(EvalExpr(elemExpr, localEnv, lineNo));
                        }
                        return outList;
                    }
                }

                return SplitTopLevel(inner, ',')
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select(s => EvalExpr(s, env, lineNo))
                    .ToList();
            }

            // Dict literal: {'layer': 'CUT', 'color': 1}
            if (expr.StartsWith("{") && expr.EndsWith("}") && IsWrappedByOuterPair(expr, '{', '}'))
            {
                var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                string inner = expr.Substring(1, expr.Length - 2).Trim();
                foreach (var entry in SplitTopLevel(inner, ','))
                {
                    var kv = SplitTopLevel(entry, ':');
                    if (kv.Count == 2)
                    {
                        string k = EvalExpr(kv[0], env, lineNo)?.ToString() ?? "";
                        dict[k] = EvalExpr(kv[1], env, lineNo);
                    }
                }
                return dict;
            }

            // Boolean OR / AND
            int orIdx = FindTopLevelKeyword(expr, " or ", 0);
            if (orIdx > 0)
                return IsTruthy(EvalExpr(expr.Substring(0, orIdx), env, lineNo)) || IsTruthy(EvalExpr(expr.Substring(orIdx + 4), env, lineNo));

            int andIdx = FindTopLevelKeyword(expr, " and ", 0);
            if (andIdx > 0)
                return IsTruthy(EvalExpr(expr.Substring(0, andIdx), env, lineNo)) && IsTruthy(EvalExpr(expr.Substring(andIdx + 5), env, lineNo));

            if (expr.StartsWith("not "))
                return !IsTruthy(EvalExpr(expr.Substring(4), env, lineNo));

            // Comparisons: ==, !=, <=, >=, <, >
            foreach (var op in new[] { "==", "!=", "<=", ">=", "<", ">" })
            {
                int cmpIdx = FindTopLevelOperator(expr, op);
                if (cmpIdx > 0)
                {
                    object lv = EvalExpr(expr.Substring(0, cmpIdx), env, lineNo);
                    object rv = EvalExpr(expr.Substring(cmpIdx + op.Length), env, lineNo);
                    double a = ToDouble(lv), b = ToDouble(rv);
                    return op switch
                    {
                        "==" => (lv is string ls && rv is string rs) ? ls == rs : Math.Abs(a - b) < 1e-9,
                        "!=" => (lv is string ls && rv is string rs) ? ls != rs : Math.Abs(a - b) >= 1e-9,
                        "<=" => a <= b,
                        ">=" => a >= b,
                        "<" => a < b,
                        ">" => a > b,
                        _ => false
                    };
                }
            }

            // Additive: + or - (right-to-left scan for left-associativity)
            int addIdx = FindLastTopLevelAddSub(expr, out char addOp);
            if (addIdx > 0)
            {
                object lv = EvalExpr(expr.Substring(0, addIdx), env, lineNo);
                object rv = EvalExpr(expr.Substring(addIdx + 1), env, lineNo);
                if (addOp == '+')
                {
                    if (lv is List<object> la && rv is List<object> lb) return la.Concat(lb).ToList();
                    if (lv is string || rv is string) return (lv?.ToString() ?? "") + (rv?.ToString() ?? "");
                    return ToDouble(lv) + ToDouble(rv);
                }
                return ToDouble(lv) - ToDouble(rv);
            }

            // Multiplicative: *, /, //, %
            int mulIdx = FindLastTopLevelMulDiv(expr, out string mulOp);
            if (mulIdx > 0)
            {
                double a = ToDouble(EvalExpr(expr.Substring(0, mulIdx), env, lineNo));
                double b = ToDouble(EvalExpr(expr.Substring(mulIdx + mulOp.Length), env, lineNo));
                return mulOp switch
                {
                    "*" => a * b,
                    "/" => Math.Abs(b) < 1e-12 ? 0.0 : a / b,
                    "//" => Math.Abs(b) < 1e-12 ? 0.0 : Math.Floor(a / b),
                    "%" => Math.Abs(b) < 1e-12 ? 0.0 : a % b,
                    _ => 0.0
                };
            }

            // Unary + / -
            if (expr.StartsWith("-")) return -ToDouble(EvalExpr(expr.Substring(1), env, lineNo));
            if (expr.StartsWith("+")) return ToDouble(EvalExpr(expr.Substring(1), env, lineNo));

            // Power: **
            int powIdx = FindTopLevelOperator(expr, "**");
            if (powIdx > 0)
            {
                double a = ToDouble(EvalExpr(expr.Substring(0, powIdx), env, lineNo));
                double b = ToDouble(EvalExpr(expr.Substring(powIdx + 2), env, lineNo));
                return Math.Pow(a, b);
            }

            // String literal
            if ((expr.StartsWith("\"") && expr.EndsWith("\"")) || (expr.StartsWith("'") && expr.EndsWith("'")))
                return expr.Substring(1, expr.Length - 2);

            // Number literal
            if (double.TryParse(expr, NumberStyles.Float, CultureInfo.InvariantCulture, out double num))
                return num;

            // Indexing: obj[idx] or obj[::-1]
            if (expr.EndsWith("]"))
            {
                int openB = FindMatchingOpen(expr, expr.Length - 1, '[', ']');
                if (openB > 0)
                {
                    object target = EvalExpr(expr.Substring(0, openB), env, lineNo);
                    string idxStr = expr.Substring(openB + 1, expr.Length - openB - 2).Trim();
                    if (target is List<object> list)
                    {
                        if (idxStr == "::-1")
                        {
                            var rev = list.ToList();
                            rev.Reverse();
                            return rev;
                        }
                        if (idxStr.Contains(":"))
                        {
                            var parts = idxStr.Split(':');
                            int s = string.IsNullOrWhiteSpace(parts[0]) ? 0 : (int)ToDouble(EvalExpr(parts[0], env, lineNo));
                            int eIdx = (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1])) ? list.Count : (int)ToDouble(EvalExpr(parts[1], env, lineNo));
                            if (s < 0) s = Math.Max(0, list.Count + s);
                            if (eIdx < 0) eIdx = Math.Max(0, list.Count + eIdx);
                            s = Math.Clamp(s, 0, list.Count);
                            eIdx = Math.Clamp(eIdx, s, list.Count);
                            return list.GetRange(s, eIdx - s);
                        }
                        int k = (int)ToDouble(EvalExpr(idxStr, env, lineNo));
                        if (k < 0) k += list.Count;
                        return (k >= 0 && k < list.Count) ? list[k] : 0.0;
                    }
                }
            }

            // Function / Method call: name(args...)
            if (expr.EndsWith(")"))
            {
                int openP = FindMatchingOpen(expr, expr.Length - 1, '(', ')');
                if (openP > 0)
                {
                    string callee = expr.Substring(0, openP).Trim();
                    string argStr = expr.Substring(openP + 1, expr.Length - openP - 2).Trim();
                    return EvalCall(callee, argStr, env, lineNo);
                }
            }

            // Attribute access: math.pi, math.tau
            if (expr == "math.pi" || expr == "np.pi") return Math.PI;
            if (expr == "math.tau") return Math.PI * 2.0;
            if (expr == "math.e") return Math.E;

            // Variable lookup
            if (env.TryGetValue(expr, out var val)) return val;

            return 0.0;
        }

        private object EvalCall(string callee, string argStr, Dictionary<string, object> env, int lineNo)
        {
            var rawArgs = SplitTopLevel(argStr, ',').Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            var posArgs = new List<object>();
            var kwArgs = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            foreach (var raw in rawArgs)
            {
                int eq = FindTopLevelAssign(raw);
                if (eq > 0)
                {
                    string k = raw.Substring(0, eq).Trim();
                    object v = EvalExpr(raw.Substring(eq + 1), env, lineNo);
                    kwArgs[k] = v;
                }
                else
                {
                    posArgs.Add(EvalExpr(raw, env, lineNo));
                }
            }

            // Extract method name if dotted (e.g. msp.add_line, math.sin, pts.append)
            string objName = "";
            string fnName = callee;
            int lastDot = callee.LastIndexOf('.');
            if (lastDot > 0)
            {
                objName = callee.Substring(0, lastDot).Trim();
                fnName = callee.Substring(lastDot + 1).Trim();
            }

            // Extract layer / color from dxfattribs if provided
            string layer = "0";
            int color = 7;
            if (kwArgs.TryGetValue("dxfattribs", out var attrObj) && attrObj is Dictionary<string, object> attrDict)
            {
                if (attrDict.TryGetValue("layer", out var lObj)) layer = lObj?.ToString() ?? "0";
                if (attrDict.TryGetValue("color", out var cObj)) color = (int)ToDouble(cObj);
            }

            // ---- EZDXF DRAWING COMMANDS ----
            switch (fnName)
            {
                case "add_line":
                {
                    var p1 = ToPoint(posArgs.ElementAtOrDefault(0) ?? kwArgs.GetValueOrDefault("start"));
                    var p2 = ToPoint(posArgs.ElementAtOrDefault(1) ?? kwArgs.GetValueOrDefault("end"));
                    _doc.AddLine(p1.X, p1.Y, p2.X, p2.Y, layer, color);
                    return null;
                }
                case "add_circle":
                {
                    var c = ToPoint(posArgs.ElementAtOrDefault(0) ?? kwArgs.GetValueOrDefault("center"));
                    double r = ToDouble(posArgs.ElementAtOrDefault(1) ?? kwArgs.GetValueOrDefault("radius"));
                    _doc.AddCircle(c.X, c.Y, r, layer, color);
                    return null;
                }
                case "add_arc":
                {
                    var c = ToPoint(posArgs.ElementAtOrDefault(0) ?? kwArgs.GetValueOrDefault("center"));
                    double r = ToDouble(posArgs.ElementAtOrDefault(1) ?? kwArgs.GetValueOrDefault("radius"));
                    double sa = ToDouble(posArgs.ElementAtOrDefault(2) ?? kwArgs.GetValueOrDefault("start_angle"));
                    double ea = ToDouble(posArgs.ElementAtOrDefault(3) ?? kwArgs.GetValueOrDefault("end_angle"));
                    _doc.AddArc(c.X, c.Y, r, sa, ea, layer, color);
                    return null;
                }
                case "add_lwpolyline":
                case "add_polyline2d":
                {
                    var pts = ToPointList(posArgs.ElementAtOrDefault(0) ?? kwArgs.GetValueOrDefault("points"));
                    bool close = (kwArgs.TryGetValue("close", out var cl) && IsTruthy(cl)) ||
                                 (kwArgs.TryGetValue("closed", out var cl2) && IsTruthy(cl2));
                    if (pts.Count >= 2)
                        _doc.AddPolyline(pts, close, layer, color);
                    return null;
                }
                case "add_spline":
                case "add_open_spline":
                case "add_closed_spline":
                {
                    var fitPts = ToPointList(posArgs.ElementAtOrDefault(0) ?? kwArgs.GetValueOrDefault("fit_points"));
                    bool closed = fnName == "add_closed_spline" ||
                                  (fitPts.Count >= 3 && double.Hypot(fitPts[0].X - fitPts[^1].X, fitPts[0].Y - fitPts[^1].Y) < 1e-3);
                    var smooth = InterpolateCatmullRom(fitPts, closed, 10);
                    if (smooth.Count >= 2)
                        _doc.AddPolyline(smooth, closed, layer, color);
                    return null;
                }
                case "add_ellipse":
                {
                    var c = ToPoint(posArgs.ElementAtOrDefault(0) ?? kwArgs.GetValueOrDefault("center"));
                    var major = ToPoint(posArgs.ElementAtOrDefault(1) ?? kwArgs.GetValueOrDefault("major_axis") ?? new List<object> { 10.0, 0.0 });
                    double ratio = ToDouble(posArgs.ElementAtOrDefault(2) ?? kwArgs.GetValueOrDefault("ratio") ?? 0.5);
                    double sp = ToDouble(posArgs.ElementAtOrDefault(3) ?? kwArgs.GetValueOrDefault("start_param") ?? 0.0);
                    double ep = ToDouble(posArgs.ElementAtOrDefault(4) ?? kwArgs.GetValueOrDefault("end_param") ?? Math.PI * 2.0);
                    var pts = SampleEllipse(c, major, ratio, sp, ep, 48);
                    _doc.AddPolyline(pts, Math.Abs(ep - sp - Math.PI * 2.0) < 0.05, layer, color);
                    return null;
                }
                case "add_text":
                {
                    string txt = (posArgs.ElementAtOrDefault(0) ?? "").ToString();
                    double h = kwArgs.TryGetValue("height", out var ho) ? ToDouble(ho) : 5.0;
                    var pt = kwArgs.TryGetValue("dxfattribs", out var da) && da is Dictionary<string, object> d && d.TryGetValue("insert", out var ins)
                        ? ToPoint(ins)
                        : new ToolPoint2D(0, 0);
                    _doc.AddText(pt.X, pt.Y, txt, h, layer, color);
                    return null;
                }
                case "set_placement":
                    return null;
            }

            // ---- LIST METHODS ----
            if (!string.IsNullOrEmpty(objName) && env.TryGetValue(objName, out var targetObj) && targetObj is List<object> targetList)
            {
                if (fnName == "append" && posArgs.Count >= 1) { targetList.Add(posArgs[0]); return null; }
                if (fnName == "extend" && posArgs.Count >= 1) { targetList.AddRange(ToEnumerable(posArgs[0])); return null; }
                if (fnName == "reverse") { targetList.Reverse(); return null; }
                if (fnName == "copy") return targetList.ToList();
            }

            // ---- PYTHON BUILTINS & MATH ----
            switch (fnName)
            {
                case "range":
                {
                    int start = 0, stop = 0, step = 1;
                    if (posArgs.Count == 1) stop = (int)ToDouble(posArgs[0]);
                    else if (posArgs.Count >= 2) { start = (int)ToDouble(posArgs[0]); stop = (int)ToDouble(posArgs[1]); }
                    if (posArgs.Count >= 3) step = Math.Max(1, (int)Math.Abs(ToDouble(posArgs[2]))) * (ToDouble(posArgs[2]) < 0 ? -1 : 1);
                    var res = new List<object>();
                    if (step > 0) for (int k = start; k < stop && res.Count < 10000; k += step) res.Add((double)k);
                    else for (int k = start; k > stop && res.Count < 10000; k += step) res.Add((double)k);
                    return res;
                }
                case "linspace":
                {
                    double a = ToDouble(posArgs.ElementAtOrDefault(0));
                    double b = ToDouble(posArgs.ElementAtOrDefault(1));
                    int n = Math.Clamp((int)ToDouble(posArgs.ElementAtOrDefault(2) ?? 50), 2, 5000);
                    var res = new List<object>(n);
                    for (int k = 0; k < n; k++) res.Add(a + (b - a) * k / (n - 1));
                    return res;
                }
                case "len": return (double)ToEnumerable(posArgs.ElementAtOrDefault(0)).Count();
                case "list": return ToEnumerable(posArgs.ElementAtOrDefault(0)).ToList();
                case "reversed": { var l = ToEnumerable(posArgs.ElementAtOrDefault(0)).ToList(); l.Reverse(); return l; }
                case "enumerate":
                    return ToEnumerable(posArgs.ElementAtOrDefault(0)).Select((v, idx) => (object)new List<object> { (double)idx, v }).ToList();
                case "zip":
                {
                    var lists = posArgs.Select(a => ToEnumerable(a).ToList()).ToList();
                    int minLen = lists.Count > 0 ? lists.Min(l => l.Count) : 0;
                    var res = new List<object>();
                    for (int k = 0; k < minLen; k++)
                        res.Add(lists.Select(l => l[k]).ToList());
                    return res;
                }
                case "abs": case "fabs": return Math.Abs(ToDouble(posArgs.ElementAtOrDefault(0)));
                case "min": return posArgs.Count == 1 && posArgs[0] is List<object> ml ? ml.Min(ToDouble) : posArgs.Min(ToDouble);
                case "max": return posArgs.Count == 1 && posArgs[0] is List<object> xl ? xl.Max(ToDouble) : posArgs.Max(ToDouble);
                case "round": return Math.Round(ToDouble(posArgs.ElementAtOrDefault(0)), posArgs.Count > 1 ? (int)ToDouble(posArgs[1]) : 0);
                case "int": return Math.Truncate(ToDouble(posArgs.ElementAtOrDefault(0)));
                case "float": return ToDouble(posArgs.ElementAtOrDefault(0));
                case "sin": return Math.Sin(ToDouble(posArgs.ElementAtOrDefault(0)));
                case "cos": return Math.Cos(ToDouble(posArgs.ElementAtOrDefault(0)));
                case "tan": return Math.Tan(ToDouble(posArgs.ElementAtOrDefault(0)));
                case "asin": return Math.Asin(Math.Clamp(ToDouble(posArgs.ElementAtOrDefault(0)), -1, 1));
                case "acos": return Math.Acos(Math.Clamp(ToDouble(posArgs.ElementAtOrDefault(0)), -1, 1));
                case "atan": return Math.Atan(ToDouble(posArgs.ElementAtOrDefault(0)));
                case "atan2": return Math.Atan2(ToDouble(posArgs.ElementAtOrDefault(0)), ToDouble(posArgs.ElementAtOrDefault(1)));
                case "sqrt": return Math.Sqrt(Math.Max(0, ToDouble(posArgs.ElementAtOrDefault(0))));
                case "pow": return Math.Pow(ToDouble(posArgs.ElementAtOrDefault(0)), ToDouble(posArgs.ElementAtOrDefault(1)));
                case "hypot": return double.Hypot(ToDouble(posArgs.ElementAtOrDefault(0)), ToDouble(posArgs.ElementAtOrDefault(1)));
                case "radians": return ToDouble(posArgs.ElementAtOrDefault(0)) * Math.PI / 180.0;
                case "degrees": return ToDouble(posArgs.ElementAtOrDefault(0)) * 180.0 / Math.PI;
                case "floor": return Math.Floor(ToDouble(posArgs.ElementAtOrDefault(0)));
                case "ceil": return Math.Ceiling(ToDouble(posArgs.ElementAtOrDefault(0)));
                case "exp": return Math.Exp(ToDouble(posArgs.ElementAtOrDefault(0)));
                case "log": return Math.Log(Math.Max(1e-12, ToDouble(posArgs.ElementAtOrDefault(0))));
            }

            // ---- USER-DEFINED FUNCTIONS ----
            if (_functions.TryGetValue(fnName, out var fn))
            {
                var localEnv = new Dictionary<string, object>(env, StringComparer.Ordinal);
                for (int k = 0; k < fn.ParamNames.Count; k++)
                {
                    string pn = fn.ParamNames[k];
                    if (k < posArgs.Count) localEnv[pn] = posArgs[k];
                    else if (kwArgs.TryGetValue(pn, out var kv)) localEnv[pn] = kv;
                    else localEnv[pn] = 0.0;
                }
                try
                {
                    ExecuteBlock(fn.Body, 0, fn.Body.Count, localEnv);
                    return null;
                }
                catch (ReturnSignal ret)
                {
                    return ret.Value;
                }
            }

            return null;
        }

        private static List<ToolPoint2D> InterpolateCatmullRom(List<ToolPoint2D> pts, bool closed, int subdiv)
        {
            if (pts.Count < 3) return pts;
            var res = new List<ToolPoint2D>();
            int n = pts.Count;
            int segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                ToolPoint2D p0 = pts[closed ? (i - 1 + n) % n : Math.Max(0, i - 1)];
                ToolPoint2D p1 = pts[i % n];
                ToolPoint2D p2 = pts[(i + 1) % n];
                ToolPoint2D p3 = pts[closed ? (i + 2) % n : Math.Min(n - 1, i + 2)];

                for (int j = 0; j < subdiv; j++)
                {
                    double t = (double)j / subdiv;
                    double t2 = t * t, t3 = t2 * t;
                    double x = 0.5 * ((2 * p1.X) + (-p0.X + p2.X) * t + (2 * p0.X - 5 * p1.X + 4 * p2.X - p3.X) * t2 + (-p0.X + 3 * p1.X - 3 * p2.X + p3.X) * t3);
                    double y = 0.5 * ((2 * p1.Y) + (-p0.Y + p2.Y) * t + (2 * p0.Y - 5 * p1.Y + 4 * p2.Y - p3.Y) * t2 + (-p0.Y + 3 * p1.Y - 3 * p2.Y + p3.Y) * t3);
                    res.Add(new ToolPoint2D(x, y));
                }
            }
            if (!closed) res.Add(pts[^1]);
            return res;
        }

        private static List<ToolPoint2D> SampleEllipse(ToolPoint2D c, ToolPoint2D major, double ratio, double sp, double ep, int n)
        {
            var pts = new List<ToolPoint2D>();
            double minorX = -major.Y * ratio;
            double minorY = major.X * ratio;
            for (int i = 0; i <= n; i++)
            {
                double t = sp + (ep - sp) * i / n;
                double x = c.X + major.X * Math.Cos(t) + minorX * Math.Sin(t);
                double y = c.Y + major.Y * Math.Cos(t) + minorY * Math.Sin(t);
                pts.Add(new ToolPoint2D(x, y));
            }
            return pts;
        }

        private static ToolPoint2D ToPoint(object obj)
        {
            var list = ToEnumerable(obj).ToList();
            return new ToolPoint2D(
                list.Count > 0 ? ToDouble(list[0]) : 0,
                list.Count > 1 ? ToDouble(list[1]) : 0);
        }

        private static List<ToolPoint2D> ToPointList(object obj)
        {
            var res = new List<ToolPoint2D>();
            foreach (var item in ToEnumerable(obj))
                res.Add(ToPoint(item));
            return res;
        }

        private static IEnumerable<object> ToEnumerable(object obj)
        {
            if (obj is IEnumerable<object> eo) return eo;
            if (obj is IEnumerable e && obj is not string) return e.Cast<object>();
            return Enumerable.Empty<object>();
        }

        private static double ToDouble(object obj) => obj switch
        {
            null => 0.0,
            double d => d,
            int i => i,
            bool b => b ? 1.0 : 0.0,
            string s => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : 0.0,
            _ => 0.0
        };

        private static bool IsTruthy(object obj) => obj switch
        {
            null => false,
            bool b => b,
            double d => Math.Abs(d) > 1e-12,
            string s => !string.IsNullOrEmpty(s),
            ICollection c => c.Count > 0,
            _ => true
        };

        // ---- Parsing helpers (respecting nested brackets and quotes) ----

        private static List<string> SplitTopLevel(string s, char sep)
        {
            var res = new List<string>();
            if (string.IsNullOrEmpty(s)) return res;
            int depth = 0, start = 0;
            bool inS = false, inD = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && (inS || inD)) { i++; continue; }
                if (c == '\'' && !inD) inS = !inS;
                else if (c == '"' && !inS) inD = !inD;
                else if (!inS && !inD)
                {
                    if (c == '(' || c == '[' || c == '{') depth++;
                    else if (c == ')' || c == ']' || c == '}') depth--;
                    else if (c == sep && depth == 0)
                    {
                        res.Add(s.Substring(start, i - start).Trim());
                        start = i + 1;
                    }
                }
            }
            res.Add(s.Substring(start).Trim());
            return res;
        }

        private static bool IsWrappedByOuterPair(string s, char open, char close)
        {
            if (s.Length < 2 || s[0] != open || s[^1] != close) return false;
            int depth = 0;
            bool inS = false, inD = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && (inS || inD)) { i++; continue; }
                if (c == '\'' && !inD) inS = !inS;
                else if (c == '"' && !inS) inD = !inD;
                else if (!inS && !inD)
                {
                    if (c == open) depth++;
                    else if (c == close)
                    {
                        depth--;
                        if (depth == 0 && i < s.Length - 1) return false;
                    }
                }
            }
            return depth == 0;
        }

        private static int FindMatchingOpen(string s, int closeIdx, char open, char close)
        {
            int depth = 0;
            bool inS = false, inD = false;
            for (int i = closeIdx; i >= 0; i--)
            {
                char c = s[i];
                if (c == '\'' && !inD) inS = !inS;
                else if (c == '"' && !inS) inD = !inD;
                else if (!inS && !inD)
                {
                    if (c == close) depth++;
                    else if (c == open)
                    {
                        depth--;
                        if (depth == 0) return i;
                    }
                }
            }
            return -1;
        }

        private static int FindTopLevelKeyword(string s, string kw, int startIdx)
        {
            int depth = 0;
            bool inS = false, inD = false;
            for (int i = 0; i <= s.Length - kw.Length; i++)
            {
                char c = s[i];
                if (c == '\'' && !inD) inS = !inS;
                else if (c == '"' && !inS) inD = !inD;
                else if (!inS && !inD)
                {
                    if (c == '(' || c == '[' || c == '{') depth++;
                    else if (c == ')' || c == ']' || c == '}') depth--;
                    else if (depth == 0 && i >= startIdx && s.Substring(i, kw.Length) == kw) return i;
                }
            }
            return -1;
        }

        private static int FindTopLevelAssign(string s)
        {
            int depth = 0;
            bool inS = false, inD = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\'' && !inD) inS = !inS;
                else if (c == '"' && !inS) inD = !inD;
                else if (!inS && !inD)
                {
                    if (c == '(' || c == '[' || c == '{') depth++;
                    else if (c == ')' || c == ']' || c == '}') depth--;
                    else if (depth == 0 && c == '=')
                    {
                        char prev = i > 0 ? s[i - 1] : '\0';
                        char next = i + 1 < s.Length ? s[i + 1] : '\0';
                        if (prev != '=' && prev != '!' && prev != '<' && prev != '>' && prev != '+' && prev != '-' && prev != '*' && prev != '/' && next != '=')
                            return i;
                    }
                }
            }
            return -1;
        }

        private static int FindTopLevelAugAssign(string s, out string op)
        {
            op = "";
            foreach (var candidate in new[] { "+=", "-=", "*=", "/=" })
            {
                int idx = FindTopLevelOperator(s, candidate);
                if (idx > 0) { op = candidate; return idx; }
            }
            return -1;
        }

        private static int FindTopLevelOperator(string s, string op)
        {
            int depth = 0;
            bool inS = false, inD = false;
            for (int i = 0; i <= s.Length - op.Length; i++)
            {
                char c = s[i];
                if (c == '\'' && !inD) inS = !inS;
                else if (c == '"' && !inS) inD = !inD;
                else if (!inS && !inD)
                {
                    if (c == '(' || c == '[' || c == '{') depth++;
                    else if (c == ')' || c == ']' || c == '}') depth--;
                    else if (depth == 0 && s.Substring(i, op.Length) == op)
                    {
                        if (op.Length == 1 && i + 1 < s.Length && s[i + 1] == '=') continue;
                        if (op.Length == 1 && i > 0 && (s[i - 1] == '=' || s[i - 1] == '!' || s[i - 1] == '<' || s[i - 1] == '>')) continue;
                        return i;
                    }
                }
            }
            return -1;
        }

        private static int FindLastTopLevelAddSub(string s, out char op)
        {
            op = '+';
            int depth = 0;
            bool inS = false, inD = false;
            for (int i = s.Length - 1; i >= 1; i--)
            {
                char c = s[i];
                if (c == '\'' && !inD) inS = !inS;
                else if (c == '"' && !inS) inD = !inD;
                else if (!inS && !inD)
                {
                    if (c == ')' || c == ']' || c == '}') depth++;
                    else if (c == '(' || c == '[' || c == '{') depth--;
                    else if (depth == 0 && (c == '+' || c == '-'))
                    {
                        // Skip scientific notation (1e-5) and unary signs after operators
                        int j = i - 1;
                        while (j >= 0 && s[j] == ' ') j--;
                        if (j < 0) continue;
                        char prev = s[j];
                        if ((prev == 'e' || prev == 'E') && j > 0 && char.IsDigit(s[j - 1])) continue;
                        if (prev == '+' || prev == '-' || prev == '*' || prev == '/' || prev == '%' || prev == '(' || prev == '[' || prev == ',' || prev == '=' || prev == '<' || prev == '>') continue;
                        op = c;
                        return i;
                    }
                }
            }
            return -1;
        }

        private static int FindLastTopLevelMulDiv(string s, out string op)
        {
            op = "*";
            int depth = 0;
            bool inS = false, inD = false;
            for (int i = s.Length - 1; i >= 1; i--)
            {
                char c = s[i];
                if (c == '\'' && !inD) inS = !inS;
                else if (c == '"' && !inS) inD = !inD;
                else if (!inS && !inD)
                {
                    if (c == ')' || c == ']' || c == '}') depth++;
                    else if (c == '(' || c == '[' || c == '{') depth--;
                    else if (depth == 0)
                    {
                        if (c == '/' && i > 0 && s[i - 1] == '/') { op = "//"; return i - 1; }
                        if (c == '*' && i > 0 && s[i - 1] == '*') { i--; continue; } // skip **
                        if (c == '*' || c == '/' || c == '%') { op = c.ToString(); return i; }
                    }
                }
            }
            return -1;
        }
    }
}
