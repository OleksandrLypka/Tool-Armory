# ToolArmory Engineering & Architecture Rules

These rules are mandatory for all existing and future windows, calculators, and modules in **ToolArmory**.

---

## Rule 1: No Hardcoded Read-Only Reference Libraries or Dropdowns (Editable Persistent Catalogs)
- Never lock workshop tooling (V-dies, punches, press brakes), materials, rolled profiles, print/property presets, or component lists inside immutable `static readonly` arrays or hardcoded XAML `<ComboBoxItem>` lists without user editing.
- All engineering libraries and dropdown catalogs MUST be persisted in JSON under `%AppData%\ToolArmory\` (e.g., `tooling.json`, `catalogs.json` via `EditableCatalogStore`, `property_presets.json`, `settings.json`).
- Users MUST be able to **permanently add, edit, reorder, and delete ANY entry** (including built-in/default ones), while always having a **"Reset to defaults" (↺ Заводські)** action to restore factory presets if needed.
- Every material/profile/preset dropdown MUST provide an obvious inline edit trigger (e.g., `✎` button opening `CatalogEditorDialog` or Save/Delete/Reset buttons) right next to the dropdown.
- Shared libraries (e.g., `ToolingStore`, `EditableCatalogStore`) MUST be reused across every window that needs them.

## Rule 2: Unified Global Settings Export / Import (`SettingsBundleStore`)
- Every window in ToolArmory MUST persist its user-tunable parameters/state via `SettingsStore` (`settings.json`) or a dedicated JSON store under `%AppData%\ToolArmory\`.
- Whenever a new window, tool, or JSON store is added:
  1. Add its persisted fields to `Settings` (in `src/Models.cs`) OR register its JSON file in `SettingsBundleStore` (`src/SettingsBundleStore.cs`) and reload its cache on `ImportAll`.
  2. Ensure the window loads its saved state on startup and saves changes cleanly on edit/close.
  3. Verify that **Settings → Export All Settings / Import All Settings** (`*.tabackup.json`) automatically includes the new window's settings and presets without data loss.

## Rule 3: Dynamic SolidWorks Properties Over Hardcoded Values
- When setting SolidWorks custom properties linked to a file name (e.g., `Найменування` / `Description` / `Позначення`), default to SolidWorks dynamic expressions such as `$PRP:"SW-File Name"` (`{SwFileName}`) so renamed/reused files update automatically.
- Keep static `{FileName}` available only as an explicit option when literal text is intentionally requested.

## Rule 4: Zero External Runtime Dependencies for Core `.exe`
- ToolArmory ships as a self-contained single-file Windows `.exe` (.NET 10 WPF).
- Avoid requiring external Python or third-party desktop runtimes for core features (such as DXF generation/parsing or Word `.docx` reports); prefer pure-C# engines and self-contained helpers.

## Rule 5: Full Light & Dark Theme Compliance (`ThemeManager` + Design Tokens)
- All new and updated XAML UI MUST use semantic theme tokens (`{DynamicResource TaBg}`, `TaSurface`, `TaSurfaceAlt`, `TaBorder`, `TaText`, `TaTextMuted`, `TaAccent`, `TaAccentSoft`, `TaAccentBorder`, `TaAccentText`) rather than hardcoded light-only hex colors (`White`, `#F8FAFC`, `#0F172A`, etc.).
- Any dynamically bound colors computed in C# (e.g., status cards/badges in `ProjectRecord`, calendar tiles) MUST check `ThemeManager.IsDark` (and keep a light-paper override when exporting to Word `.docx` or printing).
- Whenever `App.OnAnyWindowLoaded` wraps a window or creates controls, `ThemeManager.ApplyToWindow(win)` MUST run across both visual and logical trees (including after `DispatcherPriority.Loaded`) so no child container, `DatePicker`, `ComboBox`, `TabItem`, or `ContextMenu` stays un-themed.

## Rule 6: Complete Trilingual Localization (`UK / EN / PL`) & Pre-Release Audit
- Every user-facing string in XAML (`{local:Loc ...}`) and C# (`Loc.T(...)`) MUST have complete translations in **all 3 languages (`UK`, `EN`, `PL`)** in `src/Localization.cs`.
- Before finishing any feature or release, run an automated check verifying **0 missing `Loc.T` / `{local:Loc}` keys** and avoid adding new hardcoded Ukrainian-only strings in XAML or C#.
- Avoid Unicode 13.0+ emojis that render as missing-glyph squares (`□`) on Windows 10 `Segoe UI Emoji`.

## Rule 7: Queue Ergonomics (Collapsible Folder Groups & Inclusive Folder Scans)
- Multi-folder file queues (Print, DXF Export) MUST support collapsing/expanding each folder group into a single summary line plus **Collapse All / Expand All** buttons.
- Folder scanning in Print MUST include all printable formats (`.SLDDRW` and `.PDF`) by default and persist the user's folder-scan checkboxes in `Settings`.

## Rule 8: Professional Engineering Terminology in UI & Presets (No Chat Slang or Personal Data)
- NEVER copy casual chat slang/abbreviations from user messages (e.g. `"IRL"`, `"фіча"`, `"норм"`, etc.) or personal names/phone numbers from uploaded workshop photos/sketches into UI labels, preset buttons, tooltips, or identifiers.
- Every preset name, control label, and report heading MUST use clean, concise, professional mechanical-engineering terminology in all 3 languages (`UK / EN / PL`) unless the user explicitly asks for a specific custom label text.

## Rule 9: English-Only Code & XAML Comments
- All inline comments (`//`), block comments (`/* ... */`), XML doc comments (`///`), `#region` labels, and XAML comments (`<!-- ... -->`) MUST be written strictly in clear, concise **English**.
- User-facing localized text belongs exclusively in `src/Localization.cs`, never in source comments.
