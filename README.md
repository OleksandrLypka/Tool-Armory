# ToolArmory

An engineering desktop toolkit and SolidWorks batch automation suite for Windows (WPF), built for mechanical designers, sheet-metal fabricators, and manufacturing engineers.

**Version:** 0.6-beta · **Author:** Oleksandr Lypka · **License:** [CC BY-NC 4.0](LICENSE)

---

## Tools & Features

ToolArmory opens on a categorized home launcher where every tool runs in its own independent window with a **🏠 ← All Tools** navigation bar, automatic settings persistence (`%AppData%\ToolArmory\settings.json`), one-click **Global Backup / Restore** (`*.tabackup.json`) of all settings, tooling libraries, presets, and projects, and full trilingual UI (**Ukrainian**, **English**, **Polish**) plus a configurable **SolidWorks Properties Dictionary** (`UK / EN / PL`).

### 📐 SolidWorks & Documentation
- **Batch Print & PDF Pipeline** (`SolidWorksPrintWindow`): queue `.SLDDRW` and `.PDF` files from folders, assemblies, or open SolidWorks documents; per-file printer, paper size, paper source/roll, orientation, and copy presets; queue save/load (`*.taprint` / `*.json`); automatically exits sheet-format edit mode before printing.
- **Sheet Metal DXF Exporter** (`SolidWorksDxfExportWindow`): batch flat-pattern `.dxf` export from open parts, assemblies, selected components, or folders (`*.tadxf`), with bend lines, sketches, forming tools, hidden edges, and bounding-box options plus VBA macro export.
- **Batch Macros & Automation** (`SolidWorksMacroWindow`): unified batch runner for `.SLDPRT`, `.SLDASM`, and `.SLDDRW` files with support for installing and running custom `.swp` / `.swb` / `.dll` macros (`%AppData%\ToolArmory\Macros\`) with **UI-exposed macro parameters** (auto-scanning `Const` declarations, editable parameter table with path pickers, automatic `.swb` Const override, and `%AppData%\ToolArmory\Macros\active_params.ini` + `TA_GetParam` VBA helper), plus built-in tasks:
  - **Batch Custom Properties**: add, update, rename, or delete Document & Configuration properties with dynamic SolidWorks file-name linking (`$PRP:"SW-File Name"` / `{SwFileName}` as default for Description/Part Number so renamed files update automatically), `{FileName}`, `{Folder}`, `{Date}`, and SolidWorks expressions (`"SW-Material"`, `"SW-Mass"`), quick buttons (incl. Title / Description), built-in & custom saved presets (`property_presets.json`), JSON export/import (`*.taprops.json`), plus sample property import.
  - **Unify & Clean Conflicting Properties** (`PropertyConflictWindow`): full property audit across Custom and Configuration tabs — flags cross-tab conflicts (`Custom ≠ Config`), cross-tab duplicates, empty/broken `$PRP:` expressions, and multi-file value mismatches with color-coded diagnostics, Show-All junk cleanup mode, in-place rename, scope move (`Custom ↔ Config`), and one-click cleanup buttons.
  - **Batch Renumber & Relink** (`BatchRenumberWindow`): shifts or compacts numbered SolidWorks parts/drawings while skipping assemblies (`.SLDASM` / `.000`), supports pure cipher-prefix renaming (`Shift = 0`) with zero-padding preservation, auto-detects the folder prefix, launches in 1 double-click from Macros with folder pre-filled, and updates all `.SLDASM` / `.SLDDRW` references via `ReplaceReferencedDocument`.
  - **Sheet Metal Thickness & Bend Radius Replacement**: batch-updates `SheetMetal` thickness and bend radius across `.SLDPRT` files with optional filter by current thickness.
  - **Replace Drawing Sheet Format (`.slddrt`)**: updates title blocks/borders across drawing sheets while preserving sheet size and scale.
  - **Find & Replace in Drawing Notes**: replaces text across annotations, notes, and optionally sheet formats on all sheets.
  - **Hide Sketches, Planes & Axes**: cleans model visibility across parts and assemblies.
  - **Optimize Image Quality**: lowers mesh tessellation and disables saved tessellation in parts to shrink files and speed up large assemblies.
  - **Write Mass & Bounding Box Properties**: writes mass (formula or numeric kg) and overall `L×W×H` dimensions into custom properties.
  - **Assembly Mates Tool**: fix all, float all, or remove broken/error mates in `.SLDASM` assemblies.
  - **Assembly Component Count (BOM)**: counts unique non-suppressed components per configuration and exports UTF-8 CSV.
  - **Insert Sketch Block (`.SLDBLK`) at Face Center**: runs live in the active SolidWorks document on a selected planar face (or active 2D sketch), projects the face midpoint via `GetClosestPointOn` + `ModelToSketchTransform`, auto-heals the block's `InsertionPoint` to the geometric center of its sketch geometry, locks with `sgFIXED`, and exports a standalone VBA macro (`.bas`).
  - **Hole Wizard → New Config Ø1 mm (Engraving)**: creates a dedicated SolidWorks configuration (e.g. `DXF_1mm`) and **only inside that configuration** suppresses Hole Wizard features (countersinks / tapped holes like M16) and inserts Ø1 mm laser engraving/marking cuts or sketches (suppressed in all other configurations so drawings stay untouched).
  - **Batch Export PDF / STEP / IGES**, **Force Rebuild & Save (`Ctrl+Q`)**, **Isometric + Zoom to Fit**, and **Delete Empty Folders** (works without SolidWorks).
- **Did I Make a Drawing?** (`DrawingCoverageWindow`): scans a project folder or active SolidWorks assembly to find parts/assemblies missing `.SLDDRW` drawings, with missing-only filter, clipboard export, and one-click open in SolidWorks.
- **Current Projects & Pre-Release Checklist** (`ProjectChecklistWindow`): track active engineering projects with client, 6 color-coded statuses (**In Progress, Review, Done, On Hold / Stalled, Clarifying Details, Cancelled**), always-available **Priority / Urgency** selector (available to workers offline as well as managers), **live per-project Time Tracker** (`▶ Start / ⏸ Stop` live stopwatch, quick `+30m / +1h / +2h` buttons, manual hours/minutes log tab, card time badge, and time totals in clipboard & Word reports), deadline & urgency badges, folder link, quick `.SLDDRW` check launch, progress bar, **Parts Checklist tab (Done / Not Done)** with per-part checkboxes, cross-list item transfer (`⇄ Move…` between Default / Client / Parts), status/text filters, and automatic folder scanning for `.SLDPRT` / `.SLDASM` / `.SLDDRW` files, customizable **Default pre-release checklist** (e.g. overall & mounting dimensions on assembly drawings, sheet format exit, DXF, properties, BOM, interferences — editable and saveable as the template for new projects), **Custom checklist** for client-specific requirements, **Manager Mode** (assignee, filter by engineer, issue single or per-assignee task packages `*.tatask.json` with ready-to-paste chat message, and import worker progress reports back), formatted **Word (`.docx`) export** (`DocxProjectReportWriter` — KPI strip, summary table, and optional per-project checklists for both Manager and Engineer views), full JSON **Export / Import** (merge or replace), clipboard summary report, automatic JSON persistence (`%AppData%\ToolArmory\projects.json`), plus **system tray background deadline reminders** and optional **Start with Windows** in Settings.
- **Work Calendar & Vacation Calculator** (`WorkCalendarWindow`, `WorkCalendarModels`): lightweight personal attendance calendar (`%AppData%\ToolArmory\work_calendar.json`, auto-included in global `*.tabackup.json`) with **multi-day selection** (`Ctrl` / `Shift` / toggle), present/leave/sick/vacation/weekend-work/overtime tracking, daily notes search, monthly/yearly totals, comp-time balance, Excel CSV export, plus an integrated **Vacation Dates Calculator** tab (calendar vs. Mon–Fri working days, holiday skipping, exact return-to-work date, annual allowance balance, one-click calendar marking, and copyable request text).
- **SolidWorks Doctor & Flat-Pattern Fixer** (`SolidWorksDoctorWindow`, `SolidWorksDoctorHelper`): two-tab diagnostic & repair utility — (1) **Startup & Templates Doctor** (works without SolidWorks: scans/kills hung `SLDWORKS.exe` & background processes, audits `HKCU\Software\SolidWorks` `.prtdot`/`.asmdot`/`.drwdot` paths that cause *"Cannot create new document"* and repairs them with automatic `.reg` backup, cleans `%TEMP%\swx*` & journal files, launches Safe Mode); (2) **Sheet Metal Flat-Pattern Fixer** (diagnoses active `.SLDPRT` for missing `SheetMetal`, multi-body issues, errored `FlatPattern`/bends, runs `Ctrl+Q` + suppression reset + `SetBendState`, verifies flat bbox, and exports DXF directly).
- **AI DXF Studio (`ezdxf` → `.DXF`, No Python Needed)** (`DxfStudioWindow`, `EzdxfCodeInterpreter`, `SimpleDxfEngine`): pure-C# DXF generator and built-in Python `ezdxf` code interpreter with zero external dependencies; includes a one-click **Prompt for AI** generator, built-in geometry examples (tree, carp, mounting plate), interactive Zoom/Pan 2D canvas preview, one-click handoff to **Fast DXF Fixer**, and direct `.dxf` export.
- **Fast DXF Fixer** (`DxfFixerWindow`, `DxfFixerEngine`): standalone pure-C# laser/CNC DXF contour auditor & auto-repair tool with Drag & Drop support; detects open contours/gaps, segment/circle intersections & T-junctions, duplicate/overlapping lines/arcs/circles, micro-segments, and stray texts with click-to-zoom problem markers on a 2D CAD canvas; one-click auto-fix stitches gaps within tolerance, merges overlaps, trims short crossing tails, **converts round holes (including split-arc & concentric countersink holes) into Ø1 mm laser engraving marks** on a dedicated layer (`GRAV`), optionally strips text and shifts to `(0, 0)`, and exports clean `*_fixed.dxf`.
- **SolidWorks Project Cleaner** (`SolidWorksProjectCleanerWindow`): finds unused files in a project folder that are not referenced by the target assembly.
- **Part Code Builder**: ESKD and factory part designation constructor for machined and sheet-metal parts.

### 🚪 Structures & Cabinets
- **Inspection Hatches** (`MainWindow` / `Grouper`): exact set-cover grouping of wall-niche lists (cm or 0.1 mm precision) into minimal standardized box sizes, single-piece bent sheet metal offsets (`TrimDiffWMm`, `TrimDiffHMm`), editable codes/notes, grouped text report with group quantities (`#2) 902 × 780 × 80 (4 pcs)`), 2D visualization (`VisualizerWindow`), extreme-case cross-section analysis (`ExtremeCasesWindow`), Word `.docx` installation sticker sheets (`LabelsWindow` / `DocxLabelWriter`), illustrated **Formulas & CAD Guide** (`HelpWindow`), and **SolidWorks Configurations & Global Variables Sync** (`SolidWorksConfigSyncWindow` — creates/renames configurations, writes properties, and drives SolidWorks Global Variables for width/height/depth or direct dimensions).
- **Gate, Wicket & Hinge Calculator** (`GateCalculatorWindow`): swing/sliding gates, wicket framing, Ø10 ball hinges, weld leg check, and live 2D canvas.
- **Stairs & Railing 2D Configurator** (`StairsRailingWindow`, `StairsRailingModels`): 2-tab configurator for metal stair flights (rise/run, auto step count via Blondel formula `2h+b`, slope angle, stringer length & miter cut angles, material & weight BOM, live 2D side view) and straight/sloped railings (post spacing & coordinates, vertical balusters with ≤120 mm child-safety gap check, horizontal bars, or glass/sheet panels, cut list, and live 2D elevation).
- **Floor Cabinet & Control Cabinet Configurators** (`FloorCabinetWindow`, `ControlCabinetWindow`): 2D parametric diagrams, multi-door layouts, window cutouts, glass sizing, adhesive tape length, and BOM.
- **Wardrobe & Locker Cabinet Configurator** (`WardrobeCabinetWindow`, `WardrobeCabinetModels`): 2D front cutaway + side cross-section blueprint for 1–4 section metal/LDSP lockers & wardrobes with top hat shelf, bottom shoe shelf, adjustable shelves, hanger rod, clothes hooks (back/side/both walls) with exact X/Y mounting coordinates, door ventilation, cut-list BOM, paint area (`m²`), weight (`kg`), and hardware summary.
- **Seal / Gasket Length `L` Calculator** (`SealLengthWindow`): outer/centerline/inner perimeter calculation for rectangular contours `W × H` with strip width `b`, 4 independent corner radii `R₁..R₄`, switchable reserve allowance (**`%`** or fixed **`mm`**), live 2D sketch preview, and automatic settings persistence.

### ⚙ Manufacturing & Machining
- **Fillet & Structural Weld Calculator** (`WeldingCalculatorWindow` / `WeldingModels`): 7 joint profiles (`T1/T3`, `U4/U5`, `N1/N2`, `S2/S8`, `T8`, `P`, `S1`), independent rolled-profile selectors for **Part 1** and **Part 2** (plate, round pipe, box tube, I-beam, channel, angle, round bar) with automatic contact perimeter `L` and wall thickness `S₁/S₂`; burn-through and dissimilar-thickness checks; dynamic intermittent/tack weld mode (`15/50`, `20/50`, `30/100`, `50/150`) with EN 1993-1-8 gap limits and outdoor corrosion warnings; GOST 2.312 / ISO 2553 drawing callouts; wire/electrode, gas, and arc-time estimates with 2D cross-section visualization.
- **Tolerance & Roughness Advisor** (`ToleranceAdvisorWindow`): recommends general tolerances (`ISO 2768-mK/fH/cL`, `ISO 13920-B`), fits (`H7/g6`, `k6/H7`, `H12/H13`), and surface roughness `Ra` for parts without known mating assemblies, with size-based deviation lookup and copyable drawing notes.
- **Sheet Metal K-Factor Calculator** (`KFactorCalculatorWindow`, `ToolingStore`): K-factor, Bend Allowance (`BA`), and Bend Deduction (`BD`) backed by a persistent, user-editable press-brake tooling library (`%AppData%\ToolArmory\tooling.json`, preloaded with factory V-dies `V = 10..80`, `М.686.85`, `М.690.85`, `М.598.80`, `R0.8` punch) — add, edit, or delete any entry (including defaults) and reset to factory defaults anytime.
- **2D Bending Simulator ("Can It Bend?")** (`BendSimulatorWindow`, `BendSimulatorModels`, `ToolingStore`): interactive 2D press-brake bendability & collision simulator sharing `tooling.json` (pre-configured for **UPTEC B-BEND 31220**, 220 t / 3100 mm, Cybelec CybTouch 12 PS, fully user-editable); includes parametric **Punch Creator** (straight, gooseneck, acute) & **Die Creator** with DXF import/export, 2D part-to-tool/ram collision detection, minimum flange `B_min` and press tonnage checks, and automatic bend-sequence solver.
- **Engineering Tech Calculators** (`TechCalculatorsWindow`): machining allowances, casting, forging, labor & cost estimation, countersink/counterbore depth & remaining wall check with GOST 2.318 / ISO 15786 drawing callouts, and measured-vs-nominal checks (holes, threads, sheet thickness).

### 📏 Layout & Fasteners
- **Hole Layout Calculator** (`HoleLayoutWindow`): linear bar (6 modes including **desired exact pitch** reverse mode), circular flange PCD, and 2D rectangular grid; hole shapes (round, square, rectangle, slot, hex); live 2D diagram; copyable coordinates and pitch/margin summaries.
- **Standard Gears & Chain Sprockets** (`GearSprocketWindow`): ISO 53 / GOST 13755 / GOST 16532 spur gears (single wheel or mating pair, module `m`, profile shift `x₁/x₂`, undercut check, **worn-gear reverse-engineering detector** supporting `da`, `df`, and base tangent span `W` with multi-reading lists, wear/ovality spread, and tip-wear warnings; **base tangent length `W` & tooth span `k`**; exact involute operating center distance `aw` and reverse `aw → x₁, x₂` solver; dynamic preferred-number tooth end chamfers `0.4m / 0.6m`; GOST 2.402 callouts) and ISO 606 / GOST 13568 roller chain sprockets (`06B-1`–`24B-1`, even chain links, exact center distance, GOST 2.408 callouts), both with 2D canvas diagrams.
- **Bolt Strength Classes** (`BoltStrengthWindow`): ISO 898-1 (`4.6`–`12.9`) and ISO 3506 (`A2-70`, `A4-80`) for `M4`–`M36`, ultimate & yield force, allowable tension/shear loads with safety factor and bolt count, tightening torque estimates, and full class comparison table.
- **Designer's Reference Handbook** (`ThreadReferenceWindow`, `ThreadReferenceModels`): 5-tab quick reference for mechanical & sheet-metal designers — (1) **Threads (`M`, `G/BSP`, `PG`)** with tap drills, clearance holes, rivet nuts, PEM nuts & wrench sizes; (2) **Rolled Metal Weight & Powder-Coat Paint Area (`m²`)**; (3) **Cable Glands & Standard Cabinet Cutouts**; (4) **Min. Hole-to-Bend-Line Distance**; (5) **Quick ISO 286 Fits**.
- **Bearings, Anchors, Fits & Drawing Scale**: ISO 15 / GOST 8338 bearing lookup, anchor & concrete drill sizing, ISO 286 shaft/hole fits (`FitCheckWindow`), and drawing scale converter (`ScaleCalculatorWindow`).

---

## Requirements

- Windows 10 / 11 (x64)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (for building from source)
- SolidWorks (optional — required only for SolidWorks COM automation windows)

## Build and run

```powershell
dotnet build src\ToolArmory.csproj
dotnet run --project src\ToolArmory.csproj
```

Or open `src\ToolArmory.sln` in Visual Studio and press F5.

## Releases

```powershell
.\publish.ps1                      # interactive: asks to choose Self-Contained or Framework-Dependent
.\publish.ps1 -SelfContained       # single self-contained ToolArmory.exe, works without .NET installed
.\publish.ps1 -FrameworkDependent  # small build, needs the .NET 10 Desktop Runtime
```

The script outputs the build and a `.zip` (including `LICENSE` and `README.md`) into the `releases` folder, named `ToolArmory-v<version>-win-x64`. The version comes from `<Version>` in `src/ToolArmory.csproj`.

---

## Inspection Hatches: Usage & Formulas

1. Open **📦 Inspection Hatches** from the home launcher.
2. Paste the list of niches into the left box (one niche per line, `width x height`, optional localized entrance header such as `(2 entrance)`).
3. Check the parameters at the top and units in **Settings…**.
4. Press **Group**, inspect the table/report/extreme cases, export CSV/TXT/Word labels, or push directly to SolidWorks via **📐 To SolidWorks…**.

All sizes are millimetres internally:

| Parameter | Default | Meaning |
|---|---|---|
| Gap | 5 | gap between box and niche, per side |
| Trim | 60 | nominal trim flange width beyond the nominal box body |
| Min. lap | 25 | minimal trim overlap on the wall |
| Hatch smaller than trim (W / H) | 131.6 / 131.2 | difference between hatch door size and outer trim |
| Ears | 1 | flat mounting tabs/ears per side (0 allowed) |
| Trim to box bend offset (W / H) | 116.2 / 117.8 | difference between outer trim and box body in single-piece bent sheet metal profile |
| Box Depth | 80 | standard box depth callout for drawings |

```
max gap per side       = trim - min. lap
spread tolerance       = 2 * (max gap - (gap + ears))
nominal box size       = smallest niche in the group - 2 * (gap + ears)
size with trim         = nominal box size + 2 * trim
actual CAD box body    = (trim width - 116.2) × (trim height - 117.8)
drawing callout        = rounded(actual box W) × rounded(actual box H) × depth
hatch size (W × H)     = (trim width - 131.6) × (trim height - 131.2)
gap to box body        = (gap + ears) + spread / 2
gap to ear             = gap to box body - ears
lap on the wall        = trim - gap to box body
```

For a step-by-step visual CAD measurement tutorial, see [`docs/CAD_GUIDE.md`](docs/CAD_GUIDE.md) or click **Formulas & CAD…** inside the Inspection Hatches workspace.

---

## Project structure

| File | Purpose |
|---|---|
| `src/App.*`, `src/ThemeManager.cs`, `src/Themes/*` | application entry point, `OnLastWindowClose` lifecycle, shared `🏠 ← All Tools` header bar, and unified WPF Design System (**Light Engineering** & **Dark CAD** themes with live switching & native DWM dark title bar) |
| `src/MainWindow.*` | categorized home launcher + Inspection Hatches workspace, project save/load, CSV & TXT report |
| `src/Models.cs`, `src/Grouper.cs` | data models, settings, `SwPropertyDictionary` (UK/EN/PL), exact set-cover hatch grouping |
| `src/Localization.cs` | all UI texts in Ukrainian / English / Polish |
| `src/SettingsStore.cs`, `src/SettingsBundleStore.cs`, `src/SettingsWindow.*` | persists settings to `%AppData%\ToolArmory\settings.json`, unified global backup/restore (`*.tabackup.json`) of all `%AppData%\ToolArmory\*.json` stores + legacy folder cleaner |
| `src/ToolingStore.cs` | persistent, user-editable press-brake tooling library (`%AppData%\ToolArmory\tooling.json` — V-dies, punches, press brakes) shared by K-Factor & 2D Bending Simulator |
| `src/SimpleDxfEngine.cs`, `src/EzdxfCodeInterpreter.cs`, `src/DxfStudioWindow.*` | native pure-C# DXF engine, Python `ezdxf` interpreter (no Python required), AI prompt generator, 2D Zoom/Pan preview & `.dxf` exporter |
| `src/DxfFixerEngine.cs`, `src/DxfFixerWindow.*` | Fast DXF Fixer — open contour/gap, intersection, duplicate & micro-segment detector, Ø1 mm hole engraving converter, 2D marker preview & 1-click auto-repair |
| `src/WorkCalendarModels.cs`, `src/WorkCalendarWindow.*` | Work Calendar & Timesheet (`%AppData%\ToolArmory\work_calendar.json`) — attendance statuses, overtime, weekend work, comp-time balance, daily notes search & CSV export |
| `src/StairsRailingModels.cs`, `src/StairsRailingWindow.*` | Stairs & Railing 2D configurator — Blondel stair flight calculator, straight/sloped railing post & infill layout, cut list & live 2D elevation canvases |
| `src/BendSimulatorModels.cs`, `src/BendSimulatorWindow.*` | 2D press-brake bending simulator ("Can it bend?"), parametric punch/die creator + DXF import/export, collision check, `B_min`, tonnage & auto bend-sequence solver |
| `src/ThreadReferenceModels.cs`, `src/ThreadReferenceWindow.*` | 5-tab Designer's Reference Handbook (threads `M`/`G`/`PG` + rivet nuts/PEM, metal weight & paint area `m²`, cable glands/cutouts, hole-to-bend distance, ISO 286 fits) |
| `src/SolidWorksComHelper.cs` | shared IDispatch COM late-binding helpers for SolidWorks automation |
| `src/SolidWorksMacro*`, `src/SolidWorksBlockCenterHelper.cs`, `src/ExternalMacroParamHelper.cs`, `src/MacroPresetsStore.cs`, `src/InstallMacroWindow.*` | batch macro runner, macro store (`%AppData%\ToolArmory\Macros\`), built-in SW tasks, favorite presets & JSON export/import, exposed external macro parameters & `.swp` installer |
| `src/PropertyConflictWindow.*` | property conflict unifier across selected SolidWorks files |
| `src/BatchRenumberWindow.*` | batch part renumbering, SolidWorks reference relinking, gap detection & compaction |
| `src/DrawingCoverageWindow.*` | "Did I Make a Drawing?" `.SLDDRW` coverage scanner |
| `src/ProjectChecklistModels.cs`, `src/ProjectChecklistWindow.*`, `src/DocxProjectReportWriter.cs` | current projects tracker, deadlines, parts checklist (`.SLDPRT`/`.SLDASM`/`.SLDDRW` scan), Manager Mode (`*.tatask.json`), Word `.docx` report export, auto-save (`%AppData%\ToolArmory\projects.json`) |
| `src/TrayReminderService.cs`, `src/WindowsStartupHelper.cs` | system tray icon, single-instance wake-up, background deadline balloon reminders, and HKCU Windows startup (`--tray`) |
| `src/SolidWorksConfigSyncWindow.*` | sync hatch groups to SolidWorks configurations, properties, Global Variables & dimensions |
| `src/SolidWorksPrint*`, `src/PdfPrintHelper.cs` | batch `.SLDDRW` / `.PDF` print pipeline, printer presets, paper sources |
| `src/SolidWorksDxf*` | batch Sheet Metal flat-pattern DXF exporter & VBA generator |
| `src/SolidWorksProjectCleanerWindow.*` | unused SolidWorks project file cleaner |
| `src/WeldingModels.cs`, `src/WeldingCalculatorWindow.*` | fillet/structural weld calculator (7 joint profiles, dual rolled profiles, dynamic stitch `20/50`, EN 1993-1-8) |
| `src/ToleranceAdvisorWindow.*` | ISO 2768 / ISO 13920 / `Ra` tolerance & roughness advisor |
| `src/GearSprocketWindow.*` | spur gears (module, shift `x`, reverse detector) & roller chain sprockets with 2D canvas |
| `src/BoltStrengthWindow.*` | ISO 898-1 / ISO 3506 bolt strength classes, loads & tightening torque |
| `src/SealLengthWindow.*` | seal/gasket perimeter `L` calculator with 4 corner radii, `%` / `mm` reserve mode & 2D sketch canvas |
| `src/HoleLayoutWindow.*` | hole pattern calculator (linear, PCD, grid, desired-pitch reverse mode) |
| `src/KFactorCalculatorWindow.*`, `src/KFactorModels.cs` | sheet metal K-factor, bend allowance/deduction calculator & editable V-die manager (`ToolingStore`) |
| `src/TechCalculatorsWindow.*`, `src/Tech*Models.cs` | allowances, casting, forging, labor, cost, countersink/counterbore, bearings, anchors, measured-vs-nominal |
| `src/GateCalculatorWindow.*`, `src/Gate*` | gate, wicket & Ø10 hinge calculator with 2D canvas renderer |
| `src/FloorCabinetWindow.*`, `src/ControlCabinetWindow.*` | floor & control cabinet configurators |
| `src/FitCheckWindow.*`, `src/ScaleCalculatorWindow.*` | ISO 286 fits check and drawing scale calculator |
| `src/VisualizerWindow.*`, `src/ExtremeCasesWindow.*`, `src/LabelsWindow.*`, `src/DocxLabelWriter.cs`, `src/HelpWindow.*` | hatch visualization, extreme-case analysis, Word `.docx` stickers, CAD guide |
| `src/Resources/ToolArmory.ico` | multi-resolution application icon |

---

## Engineering Standards Referenced

ToolArmory's calculators and reference modules implement formulas and tables from the following engineering standards:

- **ISO 2768-1 / GOST 30893** — General linear and angular tolerances (`f`, `m`, `c`) and surface roughness (`Ra`) defaults ([`ToleranceAdvisorWindow.xaml.cs`](src/ToleranceAdvisorWindow.xaml.cs)).
- **ISO 13920** — General tolerances for welded constructions (Class `B`, linear/angular).
- **ISO 286 / GOST 25346 / GOST 25347** — Shaft and hole limits and fits (`H7/g6`, `H8/f7`, `k6`, `H12/H13`, etc.) ([`FitCheckWindow.xaml.cs`](src/FitCheckWindow.xaml.cs)).
- **ISO 898-1 / ISO 3506 / VDI 2230** — Bolt strength classes (`4.6`–`12.9`, `A2-70`, `A4-80`), allowable tension/shear loads, and tightening torques ([`BoltStrengthWindow.xaml.cs`](src/BoltStrengthWindow.xaml.cs)).
- **ISO 15 / GOST 8338 / GOST 520** — Rolling bearing dimensions and seat fit recommendations ([`TechCalculatorsWindow.xaml.cs`](src/TechCalculatorsWindow.xaml.cs)).
- **ISO 53 / GOST 13755 / GOST 16532 / GOST 10948 / GOST 2.402 / ISO 2203** — Standard module cylindrical spur gears (`m`, `d`, `da`, `df`, involute `aw`, profile shift `x`, base tangent length `W` over `k` teeth, preferred tooth end chamfers, drawing parameter tables) ([`GearSprocketWindow.xaml.cs`](src/GearSprocketWindow.xaml.cs)).
- **ISO 606 / GOST 13568 / GOST 2.408** — Short-pitch transmission precision roller chains and sprockets (`06B-1`–`24B-1`) ([`GearSprocketWindow.xaml.cs`](src/GearSprocketWindow.xaml.cs)).
- **ISO 2553 / GOST 2.312 / EN 1993-1-8** — Symbolic representation of welded joints on drawings (fillet leg `k`, throat `a`, intermittent/stitch welds `20/50`, maximum spacing `16×S`, and outdoor corrosion rules) ([`WeldingModels.cs`](src/WeldingModels.cs)).
- **ISO 15786 / GOST 2.318 / DIN 74 / DIN EN 20273** — Countersink, counterbore, fastener clearance holes, and simplified drawing callouts ([`TechCountersinkModels.cs`](src/TechCountersinkModels.cs), [`TechCalculatorsWindow.xaml.cs`](src/TechCalculatorsWindow.xaml.cs)).
- **ISO 68-1 / ISO 261 / ISO 228-1 / DIN 40430** — Metric (`M`), cylindrical pipe (`G/BSP`), and cable conduit (`PG`) threads, tap drills, clearance holes, rivet nuts, and PEM sheet-metal fasteners ([`ThreadReferenceModels.cs`](src/ThreadReferenceModels.cs)).
- **DIN 6935** — Cold bending of sheet metal: bend allowance, bend deduction, K-factor, minimum flange length (`B_min`), tonnage estimation, and minimum hole-to-bend-line distance ([`KFactorModels.cs`](src/KFactorModels.cs), [`BendSimulatorModels.cs`](src/BendSimulatorModels.cs), [`ThreadReferenceModels.cs`](src/ThreadReferenceModels.cs)).
- **GOST 2.104 / ESKD** — Part designation / code construction and drawing scale rules ([`MainWindow.xaml.cs`](src/MainWindow.xaml.cs), [`ScaleCalculatorWindow.xaml.cs`](src/ScaleCalculatorWindow.xaml.cs)).

---

## Adding or fixing a translation

Every text is one line in `src/Localization.cs`: `["key"] = (Ukrainian, English, Polish)`.
To add a language, add a value to `AppLanguage`, one more text to every row of the table (and to `Loc.T`), and an item to the language list in `SettingsWindow`.

---

## License

Copyright (c) Oleksandr Lypka.

This project is licensed under the
[Creative Commons Attribution-NonCommercial 4.0 International](https://creativecommons.org/licenses/by-nc/4.0/) license
(full text in [LICENSE](LICENSE)).

In plain words:

- ✅ You may use, copy, fork, modify and share the project and your modified versions.
- ✅ You must give credit to **Oleksandr Lypka as the author of the original** and indicate if you made changes.
- ❌ You may not use it, or anything based on it, for commercial purposes: selling it, or building a new commercial product or service on top of it.

### Additional permission: use at work

Using ToolArmory as a tool in your daily work, including at a commercial company
(for example to prepare quotations or production sizes), is explicitly allowed and is
**not** considered commercial use under this license. The results you get from the program are yours.
A company may also modify the code to fit its own needs and use that modified version internally;
the credit to the original author (see above) must be kept.
The NonCommercial restriction is about the program itself: selling it, or creating and distributing
a new commercial product based on its code.

For anything beyond that, contact the author to agree on separate terms.

---

## Changelog

### v0.5-beta
- **Rebranded to ToolArmory** with custom multi-resolution icon (`ToolArmory.ico`), categorized Home Launcher, independent tool windows, uniform **🏠 ← All Tools** header bar, single-instance **system tray** with background deadline reminders, optional **Start with Windows** (`--tray`), and clean `%AppData%\ToolArmory\` storage (with optional legacy cleaner in Settings).
- **Global Settings Backup & Editable Tooling Library**: one-click export/import (`*.tabackup.json`) of all `%AppData%\ToolArmory\*.json` stores from Settings (`SettingsBundleStore`), plus a persistent, user-editable press-brake tooling library (`tooling.json` — V-dies, punches, and presses with add/edit/delete/reset) shared between the K-Factor Calculator and 2D Bending Simulator.
- **AI DXF Studio (`ezdxf` → `.DXF` without Python)**: native C# DXF engine and Python `ezdxf` code interpreter, one-click AI prompt generator, built-in examples, Zoom/Pan 2D preview, direct handoff to Fast DXF Fixer, and `.dxf` export.
- **Fast DXF Fixer**: standalone Drag & Drop laser DXF auditor & repairer (open contours/gaps, intersections/self-intersections/T-junctions, duplicate & overlapping segments, micro-segments, short overshoot trimming, gap stitching, optional text strip & origin shift, interactive click-to-zoom problem markers).
- **2D Bending Simulator ("Can It Bend?")**: UPTEC B-BEND 31220 default profile (editable), parametric Punch & Die Creator with DXF import/export, 2D collision detection, `B_min` & tonnage checks, and automatic bend-sequence optimization.
- **Designer's Reference Handbook (5 Tabs)**: `M`/`G`/`PG` threads + rivet nuts/PEM, rolled metal weight & powder-coat paint area (`m²`), cable glands & cabinet cutouts, min. hole-to-bend-line distance, and quick ISO 286 fits.
- **Current Projects & Pre-Release Checklist**: track active engineering projects with color-coded status, deadlines & urgency badges, **Parts Checklist tab (Done / Not Done)** with `.SLDPRT`/`.SLDASM`/`.SLDDRW` folder scanning, customizable default pre-release checklist + per-project client checklist, **Manager Mode** (assignee, priority, engineer filter, single/batch `*.tatask.json` assignment packages with ready-to-paste chat summary, and worker report import), formatted **Word (`.docx`) report export** (KPI summary, overview table, optional detailed checklists), full JSON export/import, and automatic persistence (`projects.json`).
- **SolidWorks Batch Macros & Automation**:
  - **Batch Custom Properties** with dynamic `$PRP:"SW-File Name"` (`{SwFileName}`) linking by default for Description/Part Number, quick buttons (including Description/Title), built-in & custom saved presets (`property_presets.json`), and JSON export/import (`*.taprops.json`).
  - **Property Conflict Cleaner & Auditor**: detects cross-tab conflicts (`Custom ≠ Config`), cross-tab duplicates, empty/broken `$PRP:` expressions, and multi-file mismatches; supports Show-All junk cleanup, in-place rename, scope move (`Custom ↔ Config`), and one-click cleanup.
  - **Insert Sketch Block (`.SLDBLK`) at Face Center**: runs live in the active SolidWorks document on a selected planar face or active 2D sketch (`ModelToSketchTransform`), auto-heals the block's `InsertionPoint` to its geometry center with optional `.SLDBLK` overwrite after visual review, locks with `sgFIXED`, saves favorite block presets, and exports a standalone VBA macro (`.bas`).
  - **External `.swp` / `.swb` / `.dll` Macros with UI-Exposed Parameters**: auto-scans `Const` declarations, editable parameter table with path pickers, automatic `.swb` Const override, and `active_params.ini` + `TA_GetParam` VBA helper.
  - **More Built-in Tasks**: Batch Renumber & Relink (with gap detection/compaction & presets), Sheet Metal thickness & bend radius replacement, Drawing Sheet Format replacement (`.slddrt` + presets), Find & Replace in drawing notes (+ presets), Hide Sketches/Planes/Axes, Image Quality optimization, Mass & Bounding Box properties, Assembly Mates (fix/float/delete broken), Assembly BOM CSV count, PDF/STEP/IGES export, Force Rebuild & Save (`Ctrl+Q`), Isometric + Zoom, and Delete Empty Folders.
- **SolidWorks Tools**: Batch Print & PDF Pipeline (`*.taprint`), Sheet Metal DXF Exporter (`*.tadxf`), "Did I Make a Drawing?" (`.SLDDRW` coverage scanner), Project Cleaner, SolidWorks Configurations & Global Variables Sync for Inspection Hatches, and configurable SolidWorks Properties Dictionary (`UK / EN / PL`).
- **Engineering Calculators**:
  - **Standard Gears & Chain Sprockets**: ISO 53 / GOST 13755 / GOST 16532 spur gears with single/pair 2D canvas, worn-gear reverse-engineering detector (`da`, `df`, `W`, multi-reading lists, wear/ovality spread, tip-wear warnings), base tangent span `W` & tooth count `k`, exact involute `aw` + reverse `aw → x₁, x₂` solver, dynamic preferred-number tooth end chamfers (`0.4m / 0.6m`), GOST 2.402 callouts, and ISO 606 roller chain sprockets.
  - **Upgraded Welding Calculator**: 7 joint profiles, independent rolled profiles for Part 1 & Part 2, dynamic intermittent/stitch weld mode (`15/50`, `20/50`, `30/100`, `50/150`), EN 1993-1-8 spacing & outdoor corrosion checks, and GOST 2.312 / ISO 2553 callouts.
  - **More Calculators**: Tolerance & Roughness Advisor (`ISO 2768` / `ISO 13920` / `Ra`), Bolt Strength Classes (`ISO 898-1` / `ISO 3506`), Seal/Gasket Length `L` (with `%` or fixed `mm` reserve mode, live 2D diagram & auto-save), Hole Layout (6 modes incl. desired-pitch reverse mode & copy buttons), K-Factor (with editable V-die library), Gate/Wicket/Hinge Calculator, Floor & Control Cabinets, Tech Calculators (allowances, casting, forging, labor, cost, countersink/counterbore callouts, bearings, anchors, measured-vs-nominal), Fits, and Drawing Scale.
- **Inspection Hatches Report**: added group quantity in report headers (`#2) 902 × 780 × 80 (4 pcs)`), direct TXT export, and live sync.

### v0.4-beta
- **Worker Installation Labels & Word (.docx) export**: dedicated window for previewing and printing installation sticker sheets for site workers (`Entrance: 1`, `Floor: 2`, `ID: 1.2`, drawing box size, wall niche, hatch door size, trim, group name, code/note).
- **Built-in OpenXML Word Generator (`DocxLabelWriter`)**: exports clean 2-column printable sticker cards to `.docx` formatted for A4 printing without third-party libraries.
- **Labels Filtering & Sorting**: filter by entrance (or show all), sort by entrance/floor or group identical boxes together, and copy plain text summary directly to clipboard.
- **Niches Specification Toggle ("Group identical boxes")**: added a toggle on the "By niches (1.1, 1.2...)" tab to group matching box sizes together in the list, with sorting preserved in clipboard copy and CSV export.
- **Settings persistence & project save fix**: resolved JSON property name collision on `TrimMm` that caused errors when saving projects or settings; added auto-save on field defocus and automatic recovery for damaged config files.
- **Double-click group inspection**: double-clicking any row in the result table opens the Extreme Cases analysis directly for that group.
- Full trilingual localization (Ukrainian, English, Polish) for all new dialogs, labels, and exported documents.

### v0.3-beta
- Support for sheet metal integrated box & trim profile where trim and box body form a single bent part: exact CAD bend difference parameters (`TrimDiffWMm = 116.2`, `TrimDiffHMm = 117.8`).
- Added Box Depth parameter (`DepthMm`, default 80 mm).
- Added dedicated **Drawing size** column (`BoxDrawing`, e.g. `852 × 768 × 80`) alongside exact calculated dimensions.
- Configurable box size rounding in Settings for drawing specifications (To nearest, Always up / Ceiling, Always down / Floor).
- Single-cell and row clipboard copying via right-click ContextMenu and `Ctrl+C`.
- **Formulas & CAD Guide** window with a visual step-by-step tutorial (with 3D CAD screenshots) explaining where and how to measure trim, box body, bend deltas, and hatch opening.
- New offline & online CAD documentation ([`docs/CAD_GUIDE.md`](docs/CAD_GUIDE.md)).

### v0.2-beta
- Ordered niche-by-niche specification tab (`1.1, 1.2...`) in the main window with one-click clipboard copying (`(1.1) Niche - Box size`) and dedicated CSV export.
- Full decimal millimeter support (0.1 mm precision) for niche dimensions in input text as well as box sizes.
- Mounting ears parameter (`EarMm`, default 1 mm per side) with clearance check.
- Exact hatch formula linked directly to outer trim dimensions: HatchW = TrimW - HatchDiffW, HatchH = TrimH - HatchDiffH.
- Editable **Code / Note** column in the main table with CSV export and project file persistence.
- **Size with trim** column added to the result table.
- Source niche identifiers (`[entrance.niche]`) displayed in the compact composition column and in extreme cases.
- **Extreme cases & gap analysis** window (`ExtremeCasesWindow`) with 2D cross-section diagram, critical niches check (narrowest, lowest, widest, tallest, envelope), and dynamic clearance recommendations.

### v0.1
Initial release — a WPF tool for grouping wall-niche sizes into standardized inspection hatch box sizes:
- Paste the niche list straight from the customer's document (Word, Excel, plain text).
- Exact grouping: finds the minimum number of groups that cover all niches, and assigns borderline niches that fit into several groups so that the maximum gap is minimal.
- Per group: box size, hatch size, maximum gap, minimum trim lap, and the list of niches (by entrance).
- Adjustable parameters: gap, trim, minimum lap, hatch offset (symmetric on all sides by default; optional separate parameters/tolerance for width and height in **Settings…**).
- Units of measurement (cm / mm) chosen separately for the input list, the parameter fields, and the result table.
- Interface languages: English (default), Ukrainian, Polish. Switch in **Settings…**.
- **Formulas…** window: plain-language explanation, all formulas, and an example computed from your current numbers.
- **Visualization…** window: interactive 2D map of niches and group bounding boxes with zoom, pan, and group highlighting.
- Settings are saved automatically between runs.
- Save / open a whole project (`*.hatch.json`) and export the result to CSV (opens correctly in Excel).
- Readable error messages instead of crashes.
