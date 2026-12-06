using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace ToolArmory
{
    public enum HealedBlockSaveMode
    {
        DoNotOverwrite = 0,
        AskAfterInsert = 1,
        AutoOverwrite = 2
    }

    public class InsertBlockCenterOptions
    {
        public string BlockFilePath { get; set; } = "";
        public double Scale { get; set; } = 1.0;
        public double AngleDegrees { get; set; } = 0.0;
        public bool LinkToFile { get; set; } = false;
        public bool HealInsertionPoint { get; set; } = true;
        public HealedBlockSaveMode SaveHealedMode { get; set; } = HealedBlockSaveMode.AskAfterInsert;
        public bool LockPosition { get; set; } = true;
    }

    /// <summary>
    /// Inserts a SolidWorks sketch block (.SLDBLK) at the exact geometric center of the selected planar face
    /// (or the underlying face of the currently active sketch), using ISketch.ModelToSketchTransform,
    /// optionally heals the block's InsertionPoint to its own geometric center,
    /// and optionally fixes the center point and block instance so it cannot shift accidentally.
    /// Also generates a standalone SolidWorks VBA macro (.bas).
    /// </summary>
    public static class SolidWorksBlockCenterHelper
    {
        private const int SwSelFACES = 2;
        private const int SwSketchLINE = 0;
        private const int SwSketchARC = 1;
        private const int SwSketchELLIPSE = 2;
        private const int SwSketchSPLINE = 3;

        public static void InsertBlockAtFaceCenter(
            InsertBlockCenterOptions opts,
            Action<string> log,
            Func<string, double, double, bool> confirmOverwrite = null)
        {
            if (opts == null) throw new ArgumentNullException(nameof(opts));
            if (string.IsNullOrWhiteSpace(opts.BlockFilePath) || !File.Exists(opts.BlockFilePath))
                throw new InvalidOperationException(Loc.T("swmacro.block.err.nofile"));

            double scale = opts.Scale > 0 ? opts.Scale : 1.0;
            double angleRad = opts.AngleDegrees * Math.PI / 180.0;

            object swApp = SolidWorksDxfExporter.TryGetActiveSolidWorks();
            if (swApp == null)
                throw new InvalidOperationException(Loc.T("swmacro.block.err.nosw"));

            object swModel = SolidWorksComHelper.Call(swApp, "ActiveDoc");
            if (swModel == null)
                throw new InvalidOperationException(Loc.T("swmacro.block.err.nodoc"));

            object swSelMgr = SolidWorksComHelper.Call(swModel, "SelectionManager");
            object swSkMgr = SolidWorksComHelper.Call(swModel, "SketchManager");
            object swActiveSketch = SolidWorksComHelper.Call(swSkMgr, "ActiveSketch");

            object swFace = null;

            // 1. Check whether user selected a planar face
            int selCount = SolidWorksComHelper.CallInt(swSelMgr, "GetSelectedObjectCount2", -1);
            if (selCount > 0)
            {
                int selType = SolidWorksComHelper.CallInt(swSelMgr, "GetSelectedObjectType3", 1, -1);
                if (selType == SwSelFACES)
                {
                    object candidate = SolidWorksComHelper.Call(swSelMgr, "GetSelectedObject6", 1, -1);
                    if (candidate != null && IsPlanarFace(candidate))
                        swFace = candidate;
                    else
                        throw new InvalidOperationException(Loc.T("swmacro.block.err.notplanar"));
                }
            }

            // If a planar face is selected and no sketch is active, open a sketch on that face
            if (swActiveSketch == null)
            {
                if (swFace == null)
                    throw new InvalidOperationException(Loc.T("swmacro.block.err.context"));

                SolidWorksComHelper.Call(swSkMgr, "InsertSketch", true);
                swActiveSketch = SolidWorksComHelper.Call(swSkMgr, "ActiveSketch");
                if (swActiveSketch == null)
                    throw new InvalidOperationException(Loc.T("swmacro.block.err.opensketch"));
                log?.Invoke("[INFO] Opened new sketch on selected planar face.");
            }
            else if (swFace == null)
            {
                // Already editing a sketch with no face selected: try getting its parent planar face
                swFace = TryGetSketchReferenceFace(swActiveSketch);
                if (swFace != null)
                    log?.Invoke("[INFO] Using underlying planar face of active sketch.");
                else
                    log?.Invoke("[INFO] Active sketch is on a reference plane — inserting at sketch origin (0, 0).");
            }

            // 2. Compute face geometric center in Model coordinates -> transform to Sketch coordinates
            double sx = 0.0, sy = 0.0;
            object swMathUtil = SolidWorksComHelper.Call(swApp, "GetMathUtility");

            if (swFace != null)
            {
                object boxObj = SolidWorksComHelper.Call(swFace, "GetBox");
                if (boxObj is Array box && box.Length >= 6)
                {
                    double xMin = Convert.ToDouble(box.GetValue(0));
                    double yMin = Convert.ToDouble(box.GetValue(1));
                    double zMin = Convert.ToDouble(box.GetValue(2));
                    double xMax = Convert.ToDouble(box.GetValue(3));
                    double yMax = Convert.ToDouble(box.GetValue(4));
                    double zMax = Convert.ToDouble(box.GetValue(5));

                    double mx = (xMin + xMax) * 0.5;
                    double my = (yMin + yMax) * 0.5;
                    double mz = (zMin + zMax) * 0.5;

                    // Project midpoint strictly onto the face plane
                    double cx = mx, cy = my, cz = mz;
                    object closestObj = SolidWorksComHelper.Call(swFace, "GetClosestPointOn", mx, my, mz);
                    if (closestObj is Array closest && closest.Length >= 3)
                    {
                        cx = Convert.ToDouble(closest.GetValue(0));
                        cy = Convert.ToDouble(closest.GetValue(1));
                        cz = Convert.ToDouble(closest.GetValue(2));
                    }

                    // Transform Model space -> Sketch space via ISketch.ModelToSketchTransform
                    object modelPt = SolidWorksComHelper.Call(swMathUtil, "CreatePoint", new double[] { cx, cy, cz });
                    object modelToSketch = SolidWorksComHelper.Call(swActiveSketch, "ModelToSketchTransform");
                    if (modelPt != null && modelToSketch != null)
                    {
                        object skPtMath = SolidWorksComHelper.Call(modelPt, "MultiplyTransform", modelToSketch);
                        object arrObj = SolidWorksComHelper.Call(skPtMath, "ArrayData");
                        if (arrObj is Array arr && arr.Length >= 2)
                        {
                            sx = Convert.ToDouble(arr.GetValue(0));
                            sy = Convert.ToDouble(arr.GetValue(1));
                        }
                    }

                    log?.Invoke(string.Format(
                        CultureInfo.InvariantCulture,
                        "[INFO] Face center in sketch: X={0:0.###} mm, Y={1:0.###} mm",
                        sx * 1000.0, sy * 1000.0));
                }
            }

            // 3. Create center sketch point (AddToDB = true prevents unintended auto-snapping)
            bool prevAddToDb = false;
            try { prevAddToDb = SolidWorksComHelper.CallBool(swSkMgr, "AddToDB"); } catch { }

            object swCenterPt = null;
            try
            {
                try { SolidWorksComHelper.SetProp(swSkMgr, "AddToDB", true); } catch { }
                swCenterPt = SolidWorksComHelper.Call(swSkMgr, "CreatePoint", sx, sy, 0.0);
            }
            finally
            {
                try { SolidWorksComHelper.SetProp(swSkMgr, "AddToDB", prevAddToDb); } catch { }
            }

            // 4. Insert sketch block (.SLDBLK) at sketch coordinates (Z = 0)
            object swInsPt = SolidWorksComHelper.Call(swMathUtil, "CreatePoint", new double[] { sx, sy, 0.0 });
            object swBlockDef = SolidWorksComHelper.Call(
                swSkMgr,
                "MakeSketchBlockFromFile",
                swInsPt,
                opts.BlockFilePath,
                opts.LinkToFile,
                scale,
                angleRad);

            if (swBlockDef == null)
                throw new InvalidOperationException(Loc.T("swmacro.block.err.insert"));

            object lastInst = GetLastBlockInstance(swBlockDef);

            // 5. Heal block insertion point to the geometric center of its own sketch geometry
            bool healedDef = false;
            double healedDxMm = 0.0, healedDyMm = 0.0;
            if (opts.HealInsertionPoint)
            {
                healedDef = HealBlockInsertionPointToCenter(
                    swBlockDef, lastInst, swMathUtil, sx, sy, scale, angleRad, log,
                    out healedDxMm, out healedDyMm);
            }

            // 6. Optionally fix center point & inserted block instance so it cannot drift
            if (opts.LockPosition)
            {
                try
                {
                    if (swCenterPt != null)
                    {
                        SolidWorksComHelper.Call(swModel, "ClearSelection2", true);
                        SolidWorksComHelper.Call(swCenterPt, "Select4", false, null);
                        SolidWorksComHelper.Call(swModel, "SketchAddConstraints", "sgFIXED");
                    }

                    if (lastInst != null)
                    {
                        SolidWorksComHelper.Call(swModel, "ClearSelection2", true);
                        SolidWorksComHelper.Call(lastInst, "Select", false, null);
                        SolidWorksComHelper.Call(swModel, "SketchAddConstraints", "sgFIXED");
                    }
                }
                catch (Exception ex)
                {
                    log?.Invoke($"[WARN] Constraint skipped: {ex.Message}");
                }
            }

            // Redraw first so user can visually verify the centered block in SolidWorks before confirming overwrite
            try
            {
                SolidWorksComHelper.Call(swModel, "ClearSelection2", true);
                SolidWorksComHelper.Call(swModel, "GraphicsRedraw2");
            }
            catch { }

            log?.Invoke($"[OK] Inserted block: {Path.GetFileName(opts.BlockFilePath)} (scale={scale}, angle={opts.AngleDegrees}°)");

            // 7. Optionally overwrite original .SLDBLK file with the healed/centered definition
            if (healedDef && opts.SaveHealedMode != HealedBlockSaveMode.DoNotOverwrite)
            {
                bool shouldSave = opts.SaveHealedMode == HealedBlockSaveMode.AutoOverwrite
                    || (confirmOverwrite != null && confirmOverwrite(opts.BlockFilePath, healedDxMm, healedDyMm));

                if (shouldSave)
                {
                    SaveHealedBlockDefinition(swBlockDef, opts.BlockFilePath, log);
                }
            }
        }

        private static void SaveHealedBlockDefinition(object swBlockDef, string blockPath, Action<string> log)
        {
            try
            {
                if (File.Exists(blockPath) && (File.GetAttributes(blockPath) & FileAttributes.ReadOnly) != 0)
                {
                    log?.Invoke($"[WARN] Cannot overwrite read-only block file: {blockPath}");
                    return;
                }

                bool saved = SolidWorksComHelper.CallBool(swBlockDef, "Save", blockPath);
                if (saved)
                    log?.Invoke($"[OK] Overwrote .SLDBLK with healed centered insertion point: {blockPath}");
                else
                    log?.Invoke($"[WARN] SOLIDWORKS returned False when saving healed .SLDBLK (file may be locked): {blockPath}");
            }
            catch (Exception ex)
            {
                log?.Invoke($"[WARN] Failed to overwrite .SLDBLK: {ex.Message}");
            }
        }

        private static object GetLastBlockInstance(object swBlockDef)
        {
            try
            {
                object instObj = SolidWorksComHelper.Call(swBlockDef, "GetInstances");
                if (instObj is Array instArr && instArr.Length > 0)
                    return instArr.GetValue(instArr.Length - 1);
            }
            catch { }
            return null;
        }

        private static bool HealBlockInsertionPointToCenter(
            object swBlockDef,
            object swBlockInst,
            object swMathUtil,
            double targetSx,
            double targetSy,
            double scale,
            double angleRad,
            Action<string> log,
            out double healedDxMm,
            out double healedDyMm)
        {
            healedDxMm = 0.0;
            healedDyMm = 0.0;
            try
            {
                object blkSketch = SolidWorksComHelper.Call(swBlockDef, "GetSketch");
                if (blkSketch == null) return false;

                if (!TryComputeSketchBounds2D(blkSketch, out double minX, out double maxX, out double minY, out double maxY))
                    return false;

                double bxMid = (minX + maxX) * 0.5;
                double byMid = (minY + maxY) * 0.5;

                if (Math.Abs(bxMid) < 1e-6 && Math.Abs(byMid) < 1e-6)
                {
                    log?.Invoke("[INFO] Block insertion point is already centered.");
                    return false;
                }

                bool healedDef = false;
                try
                {
                    object newInsPt = SolidWorksComHelper.Call(swMathUtil, "CreatePoint", new double[] { bxMid, byMid, 0.0 });
                    SolidWorksComHelper.SetProp(swBlockDef, "InsertionPoint", newInsPt);
                    healedDef = true;
                    healedDxMm = bxMid * 1000.0;
                    healedDyMm = byMid * 1000.0;
                }
                catch
                {
                    healedDef = false;
                }

                if (swBlockInst != null)
                {
                    if (healedDef)
                    {
                        // Re-anchor healed instance directly to face center
                        object targetPt = SolidWorksComHelper.Call(swMathUtil, "CreatePoint", new double[] { targetSx, targetSy, 0.0 });
                        SolidWorksComHelper.SetProp(swBlockInst, "InstancePosition", targetPt);
                        log?.Invoke(string.Format(
                            CultureInfo.InvariantCulture,
                            "[INFO] Healed block InsertionPoint by ({0:0.###}, {1:0.###}) mm -> centered on face.",
                            healedDxMm, healedDyMm));
                    }
                    else
                    {
                        // Fallback (e.g. linked/read-only block): compensate offset in sketch space
                        double cosA = Math.Cos(angleRad);
                        double sinA = Math.Sin(angleRad);
                        double dx = (bxMid * cosA - byMid * sinA) * scale;
                        double dy = (bxMid * sinA + byMid * cosA) * scale;
                        object compPt = SolidWorksComHelper.Call(swMathUtil, "CreatePoint", new double[] { targetSx - dx, targetSy - dy, 0.0 });
                        SolidWorksComHelper.SetProp(swBlockInst, "InstancePosition", compPt);
                        log?.Invoke(string.Format(
                            CultureInfo.InvariantCulture,
                            "[INFO] Linked block offset compensated by ({0:0.###}, {1:0.###}) mm -> centered on face.",
                            -dx * 1000.0, -dy * 1000.0));
                    }
                }
                return healedDef;
            }
            catch (Exception ex)
            {
                log?.Invoke($"[WARN] Could not auto-center block insertion point: {ex.Message}");
                return false;
            }
        }

        private static bool TryComputeSketchBounds2D(object swSketch, out double minX, out double maxX, out double minY, out double maxY)
        {
            double loX = double.PositiveInfinity;
            double hiX = double.NegativeInfinity;
            double loY = double.PositiveInfinity;
            double hiY = double.NegativeInfinity;
            bool hasAny = false;

            void Expand(double x, double y)
            {
                if (double.IsNaN(x) || double.IsNaN(y) || double.IsInfinity(x) || double.IsInfinity(y)) return;
                if (x < loX) loX = x;
                if (x > hiX) hiX = x;
                if (y < loY) loY = y;
                if (y > hiY) hiY = y;
                hasAny = true;
            }

            void ExpandSketchPoint(object pt)
            {
                if (pt == null) return;
                try
                {
                    double x = Convert.ToDouble(SolidWorksComHelper.Call(pt, "X"));
                    double y = Convert.ToDouble(SolidWorksComHelper.Call(pt, "Y"));
                    Expand(x, y);
                }
                catch { }
            }

            try
            {
                object segsObj = SolidWorksComHelper.Call(swSketch, "GetSketchSegments");
                if (segsObj is Array segs && segs.Length > 0)
                {
                    // Pass 1: non-construction segments; Pass 2 (only if none found): include construction
                    for (int pass = 0; pass < 2; pass++)
                    {
                        foreach (object seg in segs)
                        {
                            if (seg == null) continue;
                            bool isConstr = false;
                            try { isConstr = SolidWorksComHelper.CallBool(seg, "ConstructionGeometry"); } catch { }
                            if (pass == 0 && isConstr) continue;

                            int segType = -1;
                            try { segType = SolidWorksComHelper.CallInt(seg, "GetType"); } catch { }

                            if (segType == SwSketchLINE)
                            {
                                ExpandSketchPoint(SolidWorksComHelper.Call(seg, "GetStartPoint2"));
                                ExpandSketchPoint(SolidWorksComHelper.Call(seg, "GetEndPoint2"));
                            }
                            else if (segType == SwSketchARC)
                            {
                                object cPt = SolidWorksComHelper.Call(seg, "GetCenterPoint2");
                                double r = Convert.ToDouble(SolidWorksComHelper.Call(seg, "GetRadius"));
                                bool isCircle = SolidWorksComHelper.CallBool(seg, "IsCircle");
                                if (isCircle && cPt != null)
                                {
                                    double cx = Convert.ToDouble(SolidWorksComHelper.Call(cPt, "X"));
                                    double cy = Convert.ToDouble(SolidWorksComHelper.Call(cPt, "Y"));
                                    Expand(cx - r, cy - r);
                                    Expand(cx + r, cy + r);
                                }
                                else
                                {
                                    object sp = SolidWorksComHelper.Call(seg, "GetStartPoint2");
                                    object ep = SolidWorksComHelper.Call(seg, "GetEndPoint2");
                                    ExpandSketchPoint(sp);
                                    ExpandSketchPoint(ep);
                                    if (cPt != null && sp != null && ep != null && r > 0)
                                    {
                                        double cx = Convert.ToDouble(SolidWorksComHelper.Call(cPt, "X"));
                                        double cy = Convert.ToDouble(SolidWorksComHelper.Call(cPt, "Y"));
                                        double sx = Convert.ToDouble(SolidWorksComHelper.Call(sp, "X"));
                                        double sy = Convert.ToDouble(SolidWorksComHelper.Call(sp, "Y"));
                                        double ex = Convert.ToDouble(SolidWorksComHelper.Call(ep, "X"));
                                        double ey = Convert.ToDouble(SolidWorksComHelper.Call(ep, "Y"));
                                        int rotDir = 1;
                                        try { rotDir = SolidWorksComHelper.CallInt(seg, "GetRotationDir"); } catch { }
                                        ExpandArcCardinalPoints(cx, cy, r, sx, sy, ex, ey, rotDir, Expand);
                                    }
                                }
                            }
                            else if (segType == SwSketchELLIPSE)
                            {
                                ExpandSketchPoint(SolidWorksComHelper.Call(seg, "GetStartPoint2"));
                                ExpandSketchPoint(SolidWorksComHelper.Call(seg, "GetEndPoint2"));
                                ExpandSketchPoint(SolidWorksComHelper.Call(seg, "GetMajorPoint2"));
                                ExpandSketchPoint(SolidWorksComHelper.Call(seg, "GetMinorPoint2"));
                            }
                            else if (segType == SwSketchSPLINE)
                            {
                                object ptsObj = SolidWorksComHelper.Call(seg, "GetPoints2");
                                if (ptsObj is Array pts)
                                {
                                    foreach (object pt in pts) ExpandSketchPoint(pt);
                                }
                            }
                        }
                        if (hasAny) break;
                    }
                }
            }
            catch { }

            if (!hasAny)
            {
                try
                {
                    object ptsObj = SolidWorksComHelper.Call(swSketch, "GetSketchPoints2");
                    if (ptsObj is Array pts)
                    {
                        foreach (object pt in pts) ExpandSketchPoint(pt);
                    }
                }
                catch { }
            }

            minX = loX;
            maxX = hiX;
            minY = loY;
            maxY = hiY;
            return hasAny;
        }

        private static void ExpandArcCardinalPoints(
            double cx, double cy, double r,
            double sx, double sy, double ex, double ey,
            int rotDir, Action<double, double> expand)
        {
            double aStart = NormalizeAngle(Math.Atan2(sy - cy, sx - cx));
            double aEnd = NormalizeAngle(Math.Atan2(ey - cy, ex - cx));
            double[] cardinals = { 0.0, Math.PI * 0.5, Math.PI, Math.PI * 1.5 };

            foreach (double a in cardinals)
            {
                bool onArc = rotDir >= 0
                    ? IsAngleInCcwSweep(a, aStart, aEnd)
                    : IsAngleInCcwSweep(a, aEnd, aStart);
                if (onArc)
                    expand(cx + r * Math.Cos(a), cy + r * Math.Sin(a));
            }
        }

        private static double NormalizeAngle(double a)
        {
            double twoPi = Math.PI * 2.0;
            a %= twoPi;
            return a < 0 ? a + twoPi : a;
        }

        private static bool IsAngleInCcwSweep(double angle, double start, double end)
        {
            if (start <= end) return angle >= start && angle <= end;
            return angle >= start || angle <= end;
        }

        private static bool IsPlanarFace(object face)
        {
            try
            {
                object surf = SolidWorksComHelper.Call(face, "GetSurface");
                return surf != null && SolidWorksComHelper.CallBool(surf, "IsPlane");
            }
            catch
            {
                return false;
            }
        }

        private static object TryGetSketchReferenceFace(object sketch)
        {
            try
            {
                object[] args = { 0 };
                var pmod = new ParameterModifier(1);
                pmod[0] = true;
                object ent = sketch.GetType().InvokeMember(
                    "GetReferenceEntity",
                    BindingFlags.InvokeMethod,
                    null,
                    sketch,
                    args,
                    new[] { pmod },
                    null,
                    null);
                int entType = args[0] != null ? Convert.ToInt32(args[0]) : 0;
                if (ent != null && entType == SwSelFACES && IsPlanarFace(ent))
                    return ent;
            }
            catch { }
            return null;
        }

        /// <summary>
        /// Generates a standalone SolidWorks VBA macro (.bas) implementing the exact same algorithm
        /// (including auto-healing the block's InsertionPoint to its geometric center)
        /// with native swApp.GetOpenFileName2 file picker for .SLDBLK blocks.
        /// </summary>
        public static string GenerateVbaMacro(
            double scale = 1.0,
            double angleDeg = 0.0,
            bool linkToFile = false,
            bool healInsertionPoint = true,
            HealedBlockSaveMode saveHealedMode = HealedBlockSaveMode.AskAfterInsert,
            bool lockPosition = true)
        {
            string sScale = (scale > 0 ? scale : 1.0).ToString("0.####", CultureInfo.InvariantCulture);
            string sAngle = angleDeg.ToString("0.####", CultureInfo.InvariantCulture);
            string sLink = linkToFile ? "True" : "False";
            string sHeal = healInsertionPoint ? "True" : "False";
            int iSaveMode = (int)saveHealedMode;
            string sLock = lockPosition ? "True" : "False";

            var sb = new StringBuilder();
            sb.AppendLine("Option Explicit");
            sb.AppendLine();
            sb.AppendLine("' =============================================================================");
            sb.AppendLine("' ToolArmory — Insert Sketch Block (.SLDBLK) at Center of Selected Planar Face");
            sb.AppendLine("' Features:");
            sb.AppendLine("'   1) Selected planar face (auto-opens a new 2D sketch) OR active 2D sketch");
            sb.AppendLine("'   2) Computes face midpoint + GetClosestPointOn + ModelToSketchTransform");
            sb.AppendLine("'   3) Optional: auto-heals block InsertionPoint to its own geometry center");
            sb.AppendLine("'   4) Optional: fixes center point and block instance (sgFIXED)");
            sb.AppendLine("' Note: ISketch.ModelToSketchTransform maps Model Space -> Sketch Space");
            sb.AppendLine("'       (its .Inverse maps Sketch Space -> Model Space).");
            sb.AppendLine("' =============================================================================");
            sb.AppendLine();
            sb.AppendLine("Sub main()");
            sb.AppendLine("    Dim swApp           As SldWorks.SldWorks");
            sb.AppendLine("    Dim swModel         As SldWorks.ModelDoc2");
            sb.AppendLine("    Dim swSelMgr        As SldWorks.SelectionMgr");
            sb.AppendLine("    Dim swSkMgr         As SldWorks.SketchManager");
            sb.AppendLine("    Dim swSketch        As SldWorks.Sketch");
            sb.AppendLine("    Dim swFace          As SldWorks.Face2");
            sb.AppendLine("    Dim swSurf          As SldWorks.Surface");
            sb.AppendLine("    Dim swMathUtil      As SldWorks.MathUtility");
            sb.AppendLine("    Dim swModelToSketch As SldWorks.MathTransform");
            sb.AppendLine("    Dim swModelPt       As SldWorks.MathPoint");
            sb.AppendLine("    Dim swSketchPtMath  As SldWorks.MathPoint");
            sb.AppendLine("    Dim swCenterPt      As SldWorks.SketchPoint");
            sb.AppendLine("    Dim swBlockDef      As SldWorks.SketchBlockDefinition");
            sb.AppendLine("    Dim swBlockInst     As SldWorks.SketchBlockInstance");
            sb.AppendLine("    Dim vBox            As Variant");
            sb.AppendLine("    Dim vClosest        As Variant");
            sb.AppendLine("    Dim vSkCoords       As Variant");
            sb.AppendLine("    Dim vInsts          As Variant");
            sb.AppendLine("    Dim dModelPt(2)     As Double");
            sb.AppendLine("    Dim dInsPt(2)       As Double");
            sb.AppendLine("    Dim sx              As Double");
            sb.AppendLine("    Dim sy              As Double");
            sb.AppendLine("    Dim angleRad        As Double");
            sb.AppendLine("    Dim prevAddToDB     As Boolean");
            sb.AppendLine("    Dim refType         As Long");
            sb.AppendLine("    Dim refObj          As Object");
            sb.AppendLine("    Dim blockPath       As String");
            sb.AppendLine("    Dim fileOpts        As Long");
            sb.AppendLine("    Dim fileCfg         As String");
            sb.AppendLine("    Dim fileDisp        As String");
            sb.AppendLine("    Dim fileDispState   As String");
            sb.AppendLine();
            sb.AppendLine($"    Const BLOCK_PATH    As String = \"\" ' Optional path to .SLDBLK (empty = prompt)");
            sb.AppendLine($"    Const BLOCK_SCALE   As Double = {sScale}");
            sb.AppendLine($"    Const BLOCK_ANGLE_D As Double = {sAngle}");
            sb.AppendLine($"    Const LINK_TO_FILE  As Boolean = {sLink}");
            sb.AppendLine($"    Const HEAL_INS_PT   As Boolean = {sHeal}");
            sb.AppendLine($"    Const SAVE_HEALED   As Long = {iSaveMode} ' 0=No, 1=Ask after redraw, 2=Auto-overwrite .SLDBLK");
            sb.AppendLine($"    Const LOCK_POSITION As Boolean = {sLock}");
            sb.AppendLine("    Const PI            As Double = 3.14159265358979");
            sb.AppendLine();
            sb.AppendLine("    ' Allow ToolArmory UI parameters (active_params.ini) to override defaults when run via ToolArmory");
            sb.AppendLine("    Dim effScale As Double, effAngleD As Double, effLink As Boolean, effHeal As Boolean, effSaveMode As Long, effLock As Boolean");
            sb.AppendLine("    effScale = Val(Replace(TA_GetParam(\"BLOCK_SCALE\", CStr(BLOCK_SCALE)), \",\", \".\"))");
            sb.AppendLine("    If effScale <= 0# Then effScale = BLOCK_SCALE");
            sb.AppendLine("    effAngleD = Val(Replace(TA_GetParam(\"BLOCK_ANGLE_D\", CStr(BLOCK_ANGLE_D)), \",\", \".\"))");
            sb.AppendLine("    effLink = (LCase$(TA_GetParam(\"LINK_TO_FILE\", IIf(LINK_TO_FILE, \"true\", \"false\"))) = \"true\")");
            sb.AppendLine("    effHeal = (LCase$(TA_GetParam(\"HEAL_INS_PT\", IIf(HEAL_INS_PT, \"true\", \"false\"))) = \"true\")");
            sb.AppendLine("    effSaveMode = CLng(Val(TA_GetParam(\"SAVE_HEALED\", CStr(SAVE_HEALED))))");
            sb.AppendLine("    effLock = (LCase$(TA_GetParam(\"LOCK_POSITION\", IIf(LOCK_POSITION, \"true\", \"false\"))) = \"true\")");
            sb.AppendLine("    angleRad = effAngleD * PI / 180#");
            sb.AppendLine("    Set swApp = Application.SldWorks");
            sb.AppendLine("    Set swModel = swApp.ActiveDoc");
            sb.AppendLine("    If swModel Is Nothing Then");
            sb.AppendLine("        MsgBox \"Open a SOLIDWORKS part or assembly first.\", vbExclamation, \"ToolArmory\"");
            sb.AppendLine("        Exit Sub");
            sb.AppendLine("    End If");
            sb.AppendLine();
            sb.AppendLine("    Set swSelMgr = swModel.SelectionManager");
            sb.AppendLine("    Set swSkMgr = swModel.SketchManager");
            sb.AppendLine("    Set swSketch = swSkMgr.ActiveSketch");
            sb.AppendLine();
            sb.AppendLine("    ' 1. Check if a planar face is selected");
            sb.AppendLine("    If swSelMgr.GetSelectedObjectCount2(-1) > 0 Then");
            sb.AppendLine("        If swSelMgr.GetSelectedObjectType3(1, -1) = swSelectType_e.swSelFACES Then");
            sb.AppendLine("            Set swFace = swSelMgr.GetSelectedObject6(1, -1)");
            sb.AppendLine("            Set swSurf = swFace.GetSurface");
            sb.AppendLine("            If swSurf Is Nothing Or Not swSurf.IsPlane Then");
            sb.AppendLine("                MsgBox \"Please select a PLANAR face.\", vbExclamation, \"ToolArmory\"");
            sb.AppendLine("                Exit Sub");
            sb.AppendLine("            End If");
            sb.AppendLine("        End If");
            sb.AppendLine("    End If");
            sb.AppendLine();
            sb.AppendLine("    ' If no active sketch, start one on the selected planar face");
            sb.AppendLine("    If swSketch Is Nothing Then");
            sb.AppendLine("        If swFace Is Nothing Then");
            sb.AppendLine("            MsgBox \"Select a planar face or edit a 2D sketch before running this macro.\", vbExclamation, \"ToolArmory\"");
            sb.AppendLine("            Exit Sub");
            sb.AppendLine("        End If");
            sb.AppendLine("        swSkMgr.InsertSketch True");
            sb.AppendLine("        Set swSketch = swSkMgr.ActiveSketch");
            sb.AppendLine("        If swSketch Is Nothing Then");
            sb.AppendLine("            MsgBox \"Failed to create a sketch on the selected face.\", vbCritical, \"ToolArmory\"");
            sb.AppendLine("            Exit Sub");
            sb.AppendLine("        End If");
            sb.AppendLine("    ElseIf swFace Is Nothing Then");
            sb.AppendLine("        ' Already editing a sketch -> inspect its underlying planar face");
            sb.AppendLine("        Set refObj = swSketch.GetReferenceEntity(refType)");
            sb.AppendLine("        If Not refObj Is Nothing And refType = swSelectType_e.swSelFACES Then");
            sb.AppendLine("            Set swFace = refObj");
            sb.AppendLine("            Set swSurf = swFace.GetSurface");
            sb.AppendLine("            If swSurf Is Nothing Or Not swSurf.IsPlane Then Set swFace = Nothing");
            sb.AppendLine("        End If");
            sb.AppendLine("    End If");
            sb.AppendLine();
            sb.AppendLine("    ' 2. Use UI-exposed BLOCK_PATH if provided, otherwise prompt user for a .SLDBLK file");
            sb.AppendLine("    blockPath = Trim$(TA_GetParam(\"BLOCK_PATH\", BLOCK_PATH))");
            sb.AppendLine("    If Len(blockPath) = 0 Or Dir$(blockPath) = \"\" Then");
            sb.AppendLine("        blockPath = swApp.GetOpenFileName2( _");
            sb.AppendLine("            \"Select Sketch Block (.SLDBLK)\", _");
            sb.AppendLine("            \"\", _");
            sb.AppendLine("            \"SOLIDWORKS Sketch Blocks (*.sldblk)|*.sldblk|All Files (*.*)|*.*\", _");
            sb.AppendLine("            fileOpts, fileCfg, fileDisp, fileDispState)");
            sb.AppendLine("    End If");
            sb.AppendLine("    If Len(Trim$(blockPath)) = 0 Then Exit Sub");
            sb.AppendLine();
            sb.AppendLine("    ' 3. Compute face geometric center in Model Space -> transform to Sketch Space");
            sb.AppendLine("    Set swMathUtil = swApp.GetMathUtility");
            sb.AppendLine("    sx = 0#: sy = 0#");
            sb.AppendLine();
            sb.AppendLine("    If Not swFace Is Nothing Then");
            sb.AppendLine("        vBox = swFace.GetBox");
            sb.AppendLine("        dModelPt(0) = (vBox(0) + vBox(3)) / 2#");
            sb.AppendLine("        dModelPt(1) = (vBox(1) + vBox(4)) / 2#");
            sb.AppendLine("        dModelPt(2) = (vBox(2) + vBox(5)) / 2#");
            sb.AppendLine();
            sb.AppendLine("        ' Project midpoint strictly onto the planar face (handles rotated faces)");
            sb.AppendLine("        vClosest = swFace.GetClosestPointOn(dModelPt(0), dModelPt(1), dModelPt(2))");
            sb.AppendLine("        dModelPt(0) = vClosest(0)");
            sb.AppendLine("        dModelPt(1) = vClosest(1)");
            sb.AppendLine("        dModelPt(2) = vClosest(2)");
            sb.AppendLine();
            sb.AppendLine("        ' Transform Model coordinates -> Sketch 2D coordinates");
            sb.AppendLine("        Set swModelPt = swMathUtil.CreatePoint(dModelPt)");
            sb.AppendLine("        Set swModelToSketch = swSketch.ModelToSketchTransform");
            sb.AppendLine("        Set swSketchPtMath = swModelPt.MultiplyTransform(swModelToSketch)");
            sb.AppendLine("        vSkCoords = swSketchPtMath.ArrayData");
            sb.AppendLine("        sx = vSkCoords(0)");
            sb.AppendLine("        sy = vSkCoords(1)");
            sb.AppendLine("    End If");
            sb.AppendLine();
            sb.AppendLine("    ' 4. Create center sketch point (AddToDB avoids unintended snapping)");
            sb.AppendLine("    prevAddToDB = swSkMgr.AddToDB");
            sb.AppendLine("    swSkMgr.AddToDB = True");
            sb.AppendLine("    Set swCenterPt = swSkMgr.CreatePoint(sx, sy, 0#)");
            sb.AppendLine("    swSkMgr.AddToDB = prevAddToDB");
            sb.AppendLine();
            sb.AppendLine("    ' 5. Insert .SLDBLK at (sx, sy, 0) in sketch coordinates");
            sb.AppendLine("    dInsPt(0) = sx: dInsPt(1) = sy: dInsPt(2) = 0#");
            sb.AppendLine("    Set swSketchPtMath = swMathUtil.CreatePoint(dInsPt)");
            sb.AppendLine("    Set swBlockDef = swSkMgr.MakeSketchBlockFromFile( _");
            sb.AppendLine("        swSketchPtMath, blockPath, effLink, effScale, angleRad)");
            sb.AppendLine();
            sb.AppendLine("    If swBlockDef Is Nothing Then");
            sb.AppendLine("        MsgBox \"Failed to insert sketch block from: \" & blockPath, vbCritical, \"ToolArmory\"");
            sb.AppendLine("        Exit Sub");
            sb.AppendLine("    End If");
            sb.AppendLine();
            sb.AppendLine("    vInsts = swBlockDef.GetInstances");
            sb.AppendLine("    If Not IsEmpty(vInsts) Then Set swBlockInst = vInsts(UBound(vInsts))");
            sb.AppendLine();
            sb.AppendLine("    ' 6. Heal block InsertionPoint to its own geometry center");
            sb.AppendLine("    Dim wasHealed As Boolean");
            sb.AppendLine("    If effHeal Then");
            sb.AppendLine("        wasHealed = HealBlockInsertionPoint(swBlockDef, swBlockInst, swMathUtil, sx, sy, effScale, angleRad)");
            sb.AppendLine("    End If");
            sb.AppendLine();
            sb.AppendLine("    ' 7. Fix center point and block instance so it cannot shift accidentally");
            sb.AppendLine("    If effLock Then");
            sb.AppendLine("        If Not swCenterPt Is Nothing Then");
            sb.AppendLine("            swModel.ClearSelection2 True");
            sb.AppendLine("            swCenterPt.Select4 False, Nothing");
            sb.AppendLine("            swModel.SketchAddConstraints \"sgFIXED\"");
            sb.AppendLine("        End If");
            sb.AppendLine("        If Not swBlockInst Is Nothing Then");
            sb.AppendLine("            swModel.ClearSelection2 True");
            sb.AppendLine("            swBlockInst.Select False, Nothing");
            sb.AppendLine("            swModel.SketchAddConstraints \"sgFIXED\"");
            sb.AppendLine("        End If");
            sb.AppendLine("    End If");
            sb.AppendLine();
            sb.AppendLine("    swModel.ClearSelection2 True");
            sb.AppendLine("    swModel.GraphicsRedraw2");
            sb.AppendLine();
            sb.AppendLine("    ' 8. Optionally overwrite original .SLDBLK with healed/centered block");
            sb.AppendLine("    If wasHealed And effSaveMode > 0 Then");
            sb.AppendLine("        Dim doOverwrite As Boolean");
            sb.AppendLine("        If effSaveMode = 2 Then");
            sb.AppendLine("            doOverwrite = True");
            sb.AppendLine("        Else");
            sb.AppendLine("            doOverwrite = (MsgBox(\"Block insertion point was centered.\" & vbCrLf & \"Overwrite original file?\" & vbCrLf & blockPath, vbYesNo + vbQuestion, \"ToolArmory\") = vbYes)");
            sb.AppendLine("        End If");
            sb.AppendLine("        If doOverwrite Then");
            sb.AppendLine("            If Not swBlockDef.Save(blockPath) Then");
            sb.AppendLine("                MsgBox \"Could not overwrite (file may be locked/read-only): \" & blockPath, vbExclamation, \"ToolArmory\"");
            sb.AppendLine("            End If");
            sb.AppendLine("        End If");
            sb.AppendLine("    End If");
            sb.AppendLine("End Sub");
            sb.AppendLine();
            sb.AppendLine("Private Function HealBlockInsertionPoint( _");
            sb.AppendLine("    ByVal swBlockDef As SldWorks.SketchBlockDefinition, _");
            sb.AppendLine("    ByVal swBlockInst As SldWorks.SketchBlockInstance, _");
            sb.AppendLine("    ByVal swMathUtil As SldWorks.MathUtility, _");
            sb.AppendLine("    ByVal targetSx As Double, ByVal targetSy As Double, _");
            sb.AppendLine("    ByVal blkScale As Double, ByVal angleRad As Double) As Boolean");
            sb.AppendLine();
            sb.AppendLine("    On Error Resume Next");
            sb.AppendLine("    Dim swBlkSketch As SldWorks.Sketch");
            sb.AppendLine("    Dim vSegs As Variant, vPts As Variant");
            sb.AppendLine("    Dim i As Long, pass As Long, segType As Long");
            sb.AppendLine("    Dim swSeg As SldWorks.SketchSegment");
            sb.AppendLine("    Dim swLine As SldWorks.SketchLine");
            sb.AppendLine("    Dim swArc As SldWorks.SketchArc");
            sb.AppendLine("    Dim swEll As SldWorks.SketchEllipse");
            sb.AppendLine("    Dim swSpl As SldWorks.SketchSpline");
            sb.AppendLine("    Dim swPt As SldWorks.SketchPoint");
            sb.AppendLine("    Dim minX As Double, maxX As Double, minY As Double, maxY As Double");
            sb.AppendLine("    Dim hasAny As Boolean");
            sb.AppendLine("    Dim bxMid As Double, byMid As Double");
            sb.AppendLine("    Dim dPt(2) As Double");
            sb.AppendLine("    Dim healedDef As Boolean");
            sb.AppendLine();
            sb.AppendLine("    Set swBlkSketch = swBlockDef.GetSketch");
            sb.AppendLine("    If swBlkSketch Is Nothing Then Exit Function");
            sb.AppendLine();
            sb.AppendLine("    minX = 1E+30: maxX = -1E+30: minY = 1E+30: maxY = -1E+30");
            sb.AppendLine("    vSegs = swBlkSketch.GetSketchSegments");
            sb.AppendLine("    If Not IsEmpty(vSegs) Then");
            sb.AppendLine("        For pass = 0 To 1");
            sb.AppendLine("            For i = LBound(vSegs) To UBound(vSegs)");
            sb.AppendLine("                Set swSeg = vSegs(i)");
            sb.AppendLine("                If Not swSeg Is Nothing Then");
            sb.AppendLine("                    If pass = 0 And swSeg.ConstructionGeometry Then GoTo NextSeg");
            sb.AppendLine("                    segType = swSeg.GetType");
            sb.AppendLine("                    If segType = swSketchSegments_e.swSketchLINE Then");
            sb.AppendLine("                        Set swLine = swSeg");
            sb.AppendLine("                        ExpandPt swLine.GetStartPoint2, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                        ExpandPt swLine.GetEndPoint2, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                    ElseIf segType = swSketchSegments_e.swSketchARC Then");
            sb.AppendLine("                        Set swArc = swSeg");
            sb.AppendLine("                        If swArc.IsCircle Then");
            sb.AppendLine("                            Set swPt = swArc.GetCenterPoint2");
            sb.AppendLine("                            If Not swPt Is Nothing Then");
            sb.AppendLine("                                ExpandXY swPt.X - swArc.GetRadius, swPt.Y - swArc.GetRadius, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                                ExpandXY swPt.X + swArc.GetRadius, swPt.Y + swArc.GetRadius, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                            End If");
            sb.AppendLine("                        Else");
            sb.AppendLine("                            ExpandPt swArc.GetStartPoint2, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                            ExpandPt swArc.GetEndPoint2, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                            ExpandPt swArc.GetCenterPoint2, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                        End If");
            sb.AppendLine("                    ElseIf segType = swSketchSegments_e.swSketchELLIPSE Then");
            sb.AppendLine("                        Set swEll = swSeg");
            sb.AppendLine("                        ExpandPt swEll.GetStartPoint2, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                        ExpandPt swEll.GetEndPoint2, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                        ExpandPt swEll.GetMajorPoint2, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                        ExpandPt swEll.GetMinorPoint2, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                    ElseIf segType = swSketchSegments_e.swSketchSPLINE Then");
            sb.AppendLine("                        Set swSpl = swSeg");
            sb.AppendLine("                        vPts = swSpl.GetPoints2");
            sb.AppendLine("                        If Not IsEmpty(vPts) Then");
            sb.AppendLine("                            Dim k As Long");
            sb.AppendLine("                            For k = LBound(vPts) To UBound(vPts)");
            sb.AppendLine("                                ExpandPt vPts(k), minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("                            Next k");
            sb.AppendLine("                        End If");
            sb.AppendLine("                    End If");
            sb.AppendLine("                End If");
            sb.AppendLine("NextSeg:");
            sb.AppendLine("            Next i");
            sb.AppendLine("            If hasAny Then Exit For");
            sb.AppendLine("        Next pass");
            sb.AppendLine("    End If");
            sb.AppendLine();
            sb.AppendLine("    If Not hasAny Then Exit Function");
            sb.AppendLine("    bxMid = (minX + maxX) / 2#");
            sb.AppendLine("    byMid = (minY + maxY) / 2#");
            sb.AppendLine("    If Abs(bxMid) < 0.000001 And Abs(byMid) < 0.000001 Then Exit Function");
            sb.AppendLine();
            sb.AppendLine("    ' Shift block definition InsertionPoint to (bxMid, byMid, 0)");
            sb.AppendLine("    Err.Clear");
            sb.AppendLine("    dPt(0) = bxMid: dPt(1) = byMid: dPt(2) = 0#");
            sb.AppendLine("    swBlockDef.InsertionPoint = swMathUtil.CreatePoint(dPt)");
            sb.AppendLine("    healedDef = (Err.Number = 0)");
            sb.AppendLine();
            sb.AppendLine("    If Not swBlockInst Is Nothing Then");
            sb.AppendLine("        If healedDef Then");
            sb.AppendLine("            dPt(0) = targetSx: dPt(1) = targetSy: dPt(2) = 0#");
            sb.AppendLine("            swBlockInst.InstancePosition = swMathUtil.CreatePoint(dPt)");
            sb.AppendLine("        Else");
            sb.AppendLine("            ' Fallback for linked/read-only block: compensate rotated+scaled offset");
            sb.AppendLine("            Dim dx As Double, dy As Double");
            sb.AppendLine("            dx = (bxMid * Cos(angleRad) - byMid * Sin(angleRad)) * blkScale");
            sb.AppendLine("            dy = (bxMid * Sin(angleRad) + byMid * Cos(angleRad)) * blkScale");
            sb.AppendLine("            dPt(0) = targetSx - dx: dPt(1) = targetSy - dy: dPt(2) = 0#");
            sb.AppendLine("            swBlockInst.InstancePosition = swMathUtil.CreatePoint(dPt)");
            sb.AppendLine("        End If");
            sb.AppendLine("    End If");
            sb.AppendLine("    HealBlockInsertionPoint = healedDef");
            sb.AppendLine("End Function");
            sb.AppendLine();
            sb.AppendLine("Private Sub ExpandPt(ByVal swPt As Object, ByRef minX As Double, ByRef maxX As Double, ByRef minY As Double, ByRef maxY As Double, ByRef hasAny As Boolean)");
            sb.AppendLine("    If swPt Is Nothing Then Exit Sub");
            sb.AppendLine("    ExpandXY swPt.X, swPt.Y, minX, maxX, minY, maxY, hasAny");
            sb.AppendLine("End Sub");
            sb.AppendLine();
            sb.AppendLine("Private Sub ExpandXY(ByVal x As Double, ByVal y As Double, ByRef minX As Double, ByRef maxX As Double, ByRef minY As Double, ByRef maxY As Double, ByRef hasAny As Boolean)");
            sb.AppendLine("    If x < minX Then minX = x");
            sb.AppendLine("    If x > maxX Then maxX = x");
            sb.AppendLine("    If y < minY Then minY = y");
            sb.AppendLine("    If y > maxY Then maxY = y");
            sb.AppendLine("    hasAny = True");
            sb.AppendLine("End Sub");
            sb.AppendLine();
            sb.AppendLine(ExternalMacroParamHelper.GetVbaParamReaderSnippet());
            return sb.ToString();
        }
    }
}
