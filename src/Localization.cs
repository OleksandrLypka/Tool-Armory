using System;
using System.Globalization;
using System.Text.Json.Serialization;
using System.Windows.Markup;

namespace ToolArmory
{
    /// <summary>XAML markup extension: {local:Loc key}</summary>
    public class LocExtension : MarkupExtension
    {
        public string Key { get; set; }
        public LocExtension() { }
        public LocExtension(string key) => Key = key;
        public override object ProvideValue(IServiceProvider serviceProvider) => Loc.T(Key ?? "");
    }
    /// <summary>Interface language. The order must match the order of the texts in <see cref="Loc"/> and in the settings combo box.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AppLanguage { Uk, En, Pl }

    /// <summary>
    /// Tiny localisation helper: every user-visible text lives in this table as (Ukrainian, English, Polish).
    /// Use Loc.T("key", args...) - args are inserted with string.Format.
    /// </summary>
    public static class Loc
    {
        public static AppLanguage Current { get; set; } = AppLanguage.En;

        public static string T(string key, params object[] args)
        {
            if (!Map.TryGetValue(key, out var t)) return key; // a missing key is visible, not fatal
            var text = Current switch { AppLanguage.Uk => t.Uk, AppLanguage.Pl => t.Pl, _ => t.En };
            return args.Length == 0 ? text : string.Format(CultureInfo.InvariantCulture, text, args);
        }

        private static readonly Dictionary<string, (string Uk, string En, string Pl)> Map = new()
        {
            // units
            ["unit.cm"] = ("см", "cm", "cm"),
            ["unit.mm"] = ("мм", "mm", "mm"),

            // window, labels, buttons
            ["title"] = ("Групування ніш для ревізійних люків", "Grouping of niches for inspection hatches", "Grupowanie nisz na włazy rewizyjne"),
            ["input.label"] = ("Ніші, {0} (Ш x В). Рядок «(2 під’їзд)» перемикає під’їзд. Можна вставляти список з Word.",
                               "Niches, {0} (W x H). A line like \"(2 entrance)\" switches the entrance. You can paste a list from Word.",
                               "Nisze, {0} (Szer. x Wys.). Linia typu \"(2 klatka)\" przełącza klatkę schodową. Można wkleić listę z Worda."),
            ["p.gap"] = ("Зазор, {0}:", "Gap, {0}:", "Luz, {0}:"),
            ["p.trim"] = ("Лиштва, {0}:", "Trim, {0}:", "Listwa, {0}:"),
            ["p.trim.diff"] = ("Лиштва − короб (Ш/В), {0}:", "Trim − box (W/H), {0}:", "Listwa − skrz. (Sz/W), {0}:"),
            ["p.lap"] = ("Мін. напуск, {0}:", "Min. lap, {0}:", "Min. zakład, {0}:"),
            ["p.hatch"] = ("Лиштва − люк (Ш/В), {0}:", "Trim − hatch (W/H), {0}:", "Listwa − właz (Sz/W), {0}:"),
            ["p.depth"] = ("Глибина, {0}:", "Depth, {0}:", "Głębokość, {0}:"),
            ["p.ear"] = ("Вушка, {0}/бік:", "Ears, {0}/side:", "Uszka, {0}/stronę:"),
            ["p.width.prefix"] = ("Ш (боки) —", "W (sides) —", "Szer. (boki) —"),
            ["p.height.prefix"] = ("В (верх/низ) —", "H (top/bottom) —", "Wys. (góra/dół) —"),
            ["name.gap"] = ("Зазор", "Gap", "Luz"),
            ["name.trim"] = ("Лиштва", "Trim", "Listwa"),
            ["name.trim.h"] = ("Лиштва (В)", "Trim (H)", "Listwa (Wys.)"),
            ["name.trim.w"] = ("Лиштва − короб (Ш)", "Trim − box (W)", "Listwa − skrzynka (Sz)"),
            ["name.trim.h.diff"] = ("Лиштва − короб (В)", "Trim − box (H)", "Listwa − skrzynka (Wys.)"),
            ["name.lap"] = ("Мін. напуск", "Min. lap", "Min. zakład"),
            ["name.hatch.w"] = ("Люк менший за лиштву (Ш)", "Hatch smaller than trim (W)", "Właz mniejszy od listwy (Szer.)"),
            ["name.hatch.h"] = ("Люк менший за лиштву (В)", "Hatch smaller than trim (H)", "Właz mniejszy od listwy (Wys.)"),
            ["name.depth"] = ("Глибина короба", "Box depth", "Głębokość skrzynki"),
            ["name.ear"] = ("Плоскі вушка короба", "Box mounting tabs/ears", "Płaskie uszka skrzynki"),
            ["name.gap.h"] = ("Зазор (В)", "Gap (H)", "Luz (Wys.)"),
            ["name.lap.h"] = ("Мін. напуск (В)", "Min. lap (H)", "Min. zakład (Wys.)"),
            ["btn.group"] = ("Групувати", "Group", "Grupuj"),
            ["btn.open"] = ("Відкрити…", "Open…", "Otwórz…"),
            ["btn.save"] = ("Зберегти…", "Save…", "Zapisz…"),
            ["btn.export"] = ("Експорт CSV…", "Export CSV…", "Eksport CSV…"),
            ["btn.settings"] = ("Налаштування…", "Settings…", "Ustawienia…"),
            ["btn.help"] = ("Формули та CAD…", "Formulas & CAD…", "Wzory i CAD…"),
            ["btn.visualize"] = ("Візуалізація…", "Visualization…", "Wizualizacja…"),
            ["btn.extremes"] = ("Крайні випадки…", "Extreme cases…", "Przypadki skrajne…"),
            ["btn.ok"] = ("OK", "OK", "OK"),
            ["btn.cancel"] = ("Скасувати", "Cancel", "Anuluj"),
            ["btn.close"] = ("Закрити", "Close", "Zamknij"),

            // result table
            ["col.no"] = ("№", "No.", "Nr"),
            ["col.count"] = ("шт", "pcs", "szt."),
            ["col.niche"] = ("Ніша, {0}", "Niche, {0}", "Nisza, {0}"),
            ["col.box"] = ("Короб (точний), {0}", "Box (exact), {0}", "Skrzynka (dokł.), {0}"),
            ["col.box.drawing"] = ("Креслення (Ш×В×Г, мм)", "Drawing (W×H×D, mm)", "Rysunek (Sz×W×G, mm)"),
            ["col.trim"] = ("З лиштвою, {0}", "With trim, {0}", "Z listwą, {0}"),
            ["col.hatch"] = ("Люк, {0}", "Hatch, {0}", "Właz, {0}"),
            ["col.maxgap"] = ("Зазор, {0}", "Max gap, {0}", "Maks. luz, {0}"),
            ["col.lap"] = ("Напуск, {0}", "Min. lap, {0}", "Min. zakład, {0}"),
            ["col.note"] = ("Шифр", "Code", "Kod"),
            ["col.comp"] = ("Склад (ніші, {0})", "Composition (niches, {0})", "Skład (nisze, {0})"),
            ["tab.groups"] = ("Зведені групи", "Group summary", "Podsumowanie grup"),
            ["tab.niches"] = ("По нішах (1.1, 1.2...)", "By niches (1.1, 1.2...)", "Wg nisz (1.1, 1.2...)"),
            ["tab.report"] = ("Звіт", "Report", "Raport"),
            ["btn.niches"] = ("По нішах…", "By niches…", "Wg nisz…"),
            ["btn.report"] = ("Звіт…", "Report…", "Raport…"),
            ["btn.cabinet"] = ("🚪 Шафа поверхова…", "🚪 Floor Cabinet…", "🚪 Szafa piętrowa…"),
            ["btn.control.cabinet"] = ("🎛️ Шафа управління…", "🎛️ Control Cabinet…", "🎛️ Szafa sterownicza…"),
            ["btn.welding"] = ("⚡ Зварні катети…", "⚡ Welding Calculator…", "⚡ Spoiny i pachwiny…"),
            ["btn.kfactor"] = ("📏 K-фактор згинання…", "📏 K-Factor Calculator…", "📏 Współczynnik K gięcia…"),
            ["btn.sw.dxf"] = ("📐 SolidWorks DXF…", "📐 SolidWorks DXF…", "📐 SolidWorks DXF…"),
            ["btn.sw.print"] = ("🖨 Друк конвеєром…", "🖨 Batch Print…", "🖨 Druk seryjny…"),
            ["btn.tech.calcs"] = ("🏭 Технологія…", "🏭 Tech Calculators…", "🏭 Obliczenia tech.…"),
            ["btn.countersink"] = ("🔩 Зенковка…", "🔩 Countersink…", "🔩 Pogłębienie…"),
            ["btn.measured.vs"] = ("📏 Наміряв vs Має бути…", "📏 Measured vs Nominal…", "📏 Zmierzono vs Norma…"),
            ["btn.part.code"] = ("🏷 Шифр деталі…", "🏷 Part Code…", "🏷 Kod części…"),
            ["btn.bearing"] = ("⚙ Підшипник…", "⚙ Bearings…", "⚙ Łożyska…"),
            ["btn.anchor"] = ("⚓ Анкер…", "⚓ Anchors…", "⚓ Kotwy…"),
            ["btn.sw.cleaner"] = ("🧹 SW Cleaner…", "🧹 SW Cleaner…", "🧹 SW Cleaner…"),
            ["win.print.title"] = ("SolidWorks: Друк конвеєром та PDF", "SolidWorks: Batch Print & PDF", "SolidWorks: Druk seryjny i PDF"),
            ["win.dxf.title"] = ("SolidWorks: Експорт листового металу в DXF", "SolidWorks: Sheet Metal DXF Export", "SolidWorks: Eksport blach do DXF"),
            ["win.gate.title"] = ("Калькулятор воріт, хвіртки та навісів", "Gate, Wicket & Hinge Calculator", "Kalkulator bram, furtek i zawiasów"),
            ["win.tech.title"] = ("Технологічні калькулятори", "Engineering Tech Calculators", "Kalkulatory technologiczne"),
            ["win.cleaner.title"] = ("SolidWorks: Очищення проєкту (невикористовувані файли)", "SolidWorks: Project Cleaner (Unused Files)", "SolidWorks: Czyszczenie projektu"),
            ["win.hole.title"] = ("Калькулятор розмітки отворів", "Hole Layout Calculator", "Kalkulator rozstawu otworów"),
            ["win.scale.title"] = ("Калькулятор масштабу креслення", "Drawing Scale Calculator", "Kalkulator skali rysunku"),
            ["win.weld.title"] = ("Калькулятор зварювального шва та катета", "Weld Seam & Fillet Leg Calculator", "Kalkulator spoiny i pachwiny"),
            ["win.kfactor.title"] = ("Калькулятор K-фактора та розгортки", "Sheet Metal K-Factor Calculator", "Kalkulator współczynnika K"),
            ["home.title"] = ("ToolArmory — Інженерний арсенал", "ToolArmory — Engineering Armory", "ToolArmory — Zestaw narzędzi"),
            ["home.subtitle"] = ("Оберіть потрібний інструмент. Усі розрахунки та інструменти SolidWorks згруповані за напрямками.", "Choose a tool below. All calculations and SolidWorks tools are organized by category.", "Wybierz narzędzie poniżej. Wszystkie obliczenia i narzędzia SolidWorks są pogrupowane."),
            ["home.back"] = ("← Всі інструменти", "← All Tools", "← Wszystkie narzędzia"),
            ["home.cat.sw"] = ("📐 SolidWorks та Документація", "📐 SolidWorks & Documentation", "📐 SolidWorks i Dokumentacja"),
            ["home.cat.struct"] = ("🚪 Конструкції та Шафи", "🚪 Structures & Cabinets", "🚪 Konstrukcje i Szafy"),
            ["home.cat.tech"] = ("⚙ Технологія та Мехобробка", "⚙ Manufacturing & Machining", "⚙ Technologia i Obróbka"),
            ["home.cat.layout"] = ("📏 Розмітка та Кріплення", "📏 Layout & Fasteners", "📏 Rozmieszczenie i Łączniki"),
            ["home.card.hatch"] = ("📦 Ревізійні люки", "📦 Inspection Hatches", "📦 Włazy rewizyjne"),
            ["home.card.hatch.desc"] = ("Групування ніш, розкрій рамок і люків, таблиці та звіт", "Group niches, hatch & trim sizing, tables & report", "Grupowanie wnęk, wymiary włazów i raport"),
            ["home.card.print.desc"] = ("Конвеєрний друк .SLDDRW / .PDF, пресети, рулон, мініатюри", "Batch print .SLDDRW / .PDF, presets, roll source, previews", "Druk seryjny .SLDDRW / .PDF, presety, rolka, podgląd"),
            ["home.card.dxf.desc"] = ("Масовий експорт розгорток Sheet Metal з папок і збірок", "Batch Sheet Metal flat-pattern DXF export", "Eksport seryjny rozwinięć blach do DXF"),
            ["home.card.cleaner.desc"] = ("Пошук та безпечне прибирання невикористовуваних файлів SW", "Find and safely clean unused SolidWorks files", "Znajdź i bezpiecznie wyczyść nieużywane pliki SW"),
            ["home.card.code.desc"] = ("ЄСКД, заводський шифр, фрезеровані/листові деталі", "ESKD & factory part code builder", "Konstruktor kodów części (ESKD / fabryczne)"),
            ["home.card.gate.desc"] = ("Розпашні/відкатні ворота, хвіртка, навіси Ø10, катет шва", "Swing/sliding gates, wicket, Ø10 ball hinges, weld leg", "Bramy, furtki, zawiasy z kulką Ø10, spoina"),
            ["home.card.floor.desc"] = ("Розрахунок деталей і розкрою напідлогових шаф", "Floor-standing cabinet layout & cut list", "Szafy stojące — wymiary i rozkrój"),
            ["home.card.ctrl.desc"] = ("Компонування та розкрій шаф керування", "Control cabinet layout & cut list", "Szafy sterownicze — wymiary i rozkrój"),
            ["home.card.tech.desc"] = ("Припуски, виливка, поковка, трудомісткість, собівартість", "Machining allowances, casting, forging, labor & cost", "Naddatki, odlewy, odkuwki, pracochłonność, koszt"),
            ["home.card.cs.desc"] = ("Розрахунок зенковки/цековки та залишку тіла", "Countersink/counterbore depth & remaining wall", "Pogłębienia stożkowe/walcowe i grubość ścianki"),
            ["home.card.mvn.desc"] = ("Порівняння заміру з нормою: отвір, різьба, товщина листа", "Measured vs nominal: hole, thread, sheet thickness", "Zmierzono vs norma: otwór, gwint, grubość blachy"),
            ["home.card.kfactor.desc"] = ("K-фактор, припуск на згин BA/BD для листового металу", "Sheet metal K-factor, Bend Allowance & Deduction", "Współczynnik K, naddatek gięcia BA/BD"),
            ["home.card.weld.desc"] = ("Катет шва, витрата дроту/газу, ризик пропалу", "Fillet weld leg, wire/gas usage, burn-through check", "Pachwina spoiny, zużycie drutu/gazu"),
            ["home.card.hole.desc"] = ("Рівномірна розмітка отворів, крок, візуалізація", "Uniform hole pattern layout & pitch visualization", "Rozstaw otworów, podziałka, wizualizacja"),
            ["home.card.bearing.desc"] = ("Підбір підшипника ISO/ГОСТ за d, D, B або номером", "Bearing lookup by ISO/GOST code or d, D, B", "Dobór łożysk ISO/GOST wg d, D, B lub numeru"),
            ["home.card.anchor.desc"] = ("Бур по бетону, отвір у пластині, довжина і момент", "Concrete drill, plate hole, anchor length & torque", "Wiertło do betonu, otwór w blasze, długość i moment"),
            ["home.card.fit.desc"] = ("Посадки вал/отвір (H7/g6 тощо) та перевірка зазорів", "Shaft/hole fits (H7/g6) & clearance check", "Pasowania wałek/otwór i luzy"),
            ["home.card.scale.desc"] = ("Перерахунок масштабу креслення (напр. 1:20, 1:50)", "Drawing scale calculator (e.g. 1:20, 1:50)", "Kalkulator skali rysunku"),

            // SolidWorks Macro Runner (#TASK-style)
            ["btn.sw.macros"] = ("⚡ Пакетні макроси…", "⚡ Batch Macros…", "⚡ Makra seryjne…"),
            ["btn.tol"] = ("📐 Допуск та шорсткість?", "📐 Tolerance & Roughness?", "📐 Tolerancje i chropowatość?"),
            ["home.card.tol.desc"] = ("Який допуск (ISO 2768) і Ra брати, коли невідомо куди виріб", "Recommended ISO 2768 tolerances & Ra when mating is unknown", "Zalecane tolerancje ISO 2768 i Ra dla nieznanego pasowania"),
            ["btn.gear"] = ("⚙ Зубчасті колеса і зірочки", "⚙ Gears & Sprockets", "⚙ Koła zębate i łańcuchowe"),
            ["home.card.gear.desc"] = ("Стандартні модульні шестерні (ГОСТ/ISO) та ланцюгові зірочки", "Standard module spur gears & roller chain sprockets", "Standardowe koła zębate modułowe i koła łańcuchowe"),
            ["btn.bolt"] = ("🔩 Клас міцності болтів", "🔩 Bolt Strength Classes", "🔩 Klasy wytrzymałości śrub"),
            ["home.card.bolt.desc"] = ("ISO 898-1 (4.6–12.9) та A2/A4: навантаження, зріз і момент затяжки", "ISO 898-1 (4.6–12.9) & A2/A4: tension, shear & tightening torque", "ISO 898-1 (4.6–12.9) i A2/A4: obciążenie, ścinanie i moment"),

            // Bolt Strength Window
            ["win.bolt.title"] = ("Клас міцності болтів (ISO 898-1 / ISO 3506)", "Bolt Strength Classes (ISO 898-1 / ISO 3506)", "Klasy wytrzymałości śrub (ISO 898-1 / ISO 3506)"),
            ["bolt.lbl.thread"] = ("Різьба болта:", "Thread size:", "Rozmiar gwintu:"),
            ["bolt.lbl.class"] = ("Клас міцності:", "Strength class:", "Klasa wytrzymałości:"),
            ["bolt.lbl.safety"] = ("Запас n:", "Safety n:", "Wsp. bezp. n:"),
            ["bolt.lbl.qty"] = ("Кількість (шт):", "Qty (pcs):", "Ilość (szt):"),
            ["bolt.tbl.header"] = ("Порівняння всіх класів міцності для {0} (As = {1:0.##} мм², запас n = {2:0.##}):", "All strength classes comparison for {0} (As = {1:0.##} mm², safety n = {2:0.##}):", "Porównanie klas dla {0} (As = {1:0.##} mm², zapas n = {2:0.##}):"),
            ["bolt.col.class"] = ("Клас", "Class", "Klasa"),
            ["bolt.col.fy"] = ("Текучість Fy", "Yield Fy", "Plastyczność Fy"),
            ["bolt.col.fallow"] = ("Доп. розтяг", "Allow. tension", "Dop. rozciąg."),
            ["bolt.col.fshear"] = ("Доп. зріз", "Allow. shear", "Dop. ścinanie"),
            ["bolt.col.torque"] = ("Момент затяжки", "Torque MA", "Moment dokr."),
            ["bolt.col.note"] = ("Типове застосування", "Typical usage", "Typowe zastosowanie"),
            ["bolt.note.46"] = ("Будівельні / малонавантажені конструкції (не для динаміки)", "Structural / light-duty (not for dynamic loads)", "Konstrukcyjne / lekkie obciążenia"),
            ["bolt.note.48"] = ("Загальне кріплення, огорожі, кожухи, меблеві вузли", "General light fastening, covers, guards", "Ogólne mocowania, osłony"),
            ["bolt.note.58"] = ("Стандартне машинобудівне кріплення середнього навантаження", "Standard medium-duty machine fastening", "Standardowe połączenia maszynowe"),
            ["bolt.note.88"] = ("Базовий стандарт для силових вузлів, фланців, рам, верстатів", "Industry standard for structural frames, flanges & machinery", "Podstawowy standard dla ram, kołnierzy i maszyn"),
            ["bolt.note.109"] = ("Високонавантажені та вібронавантажені вузли, відповідальні з'єднання", "Heavy-duty, high-preload & vibration joints", "Wysokoobciążone i wibracyjne złącza"),
            ["bolt.note.129"] = ("Максимальна міцність (гвинти DIN 912), штампи, прес-форми", "Maximum strength (DIN 912 socket cap screws), tooling & dies", "Maksymalna wytrzymałość (DIN 912), formy"),
            ["bolt.note.a270"] = ("Нержавійка AISI 304 (не для агресивних хлоридів; змащувати проти заїдання)", "Stainless AISI 304 (lubricate to prevent galling)", "Nierdzewna AISI 304 (smarować przed zatarciem)"),
            ["bolt.note.a480"] = ("Кислотостійка посилена нержавійка AISI 316 (морське/хім. середовище)", "High-strength acid-resistant AISI 316 (marine/chemical)", "Kwasoodporna wzmocniona AISI 316"),
            ["btn.seal"] = ("🧲 Розрахунок L ущільнення", "🧲 Seal Length L", "🧲 Długość uszczelki L"),
            ["home.card.seal.desc"] = ("Довжина контуру ущільнювача з радіусами R1..R4 і шириною b", "Seal/gasket perimeter length with corner radii R1..R4 & width b", "Długość obwodu uszczelki z promieniami R1..R4 i szerokością b"),
            ["btn.drwcheck"] = ("🧐 А я робив креслення?", "🧐 Did I Make a Drawing?", "🧐 Czy zrobiłem rysunek?"),
            ["home.card.drwcheck.desc"] = ("Перевірка всіх деталей/збірок на наявність файлу .SLDDRW", "Check which parts & assemblies are missing .SLDDRW drawings", "Sprawdza brakujące rysunki .SLDDRW dla części i złożeń"),
            ["btn.proj"] = ("📋 Поточні проєкти і чекліст", "📋 Current Projects & Checklist", "📋 Bieżące projekty i checklista"),
            ["home.card.proj.desc"] = ("Список активних проєктів, чекліст перед здачею («баян, не забудь») та побажання клієнта", "Active projects list, pre-release checklist (don't-forget checks) & custom client wishes", "Lista projektów, checklista przed oddaniem oraz uwagi klienta"),

            // Project Checklist Window
            ["win.proj.title"] = ("Поточні проєкти та чекліст перед здачею", "Current Projects & Pre-Release Checklist", "Bieżące projekty i checklista przed oddaniem"),
            ["proj.list.hdr"] = ("Поточні проєкти", "Current Projects", "Bieżące projekty"),
            ["proj.search.tip"] = ("Пошук за назвою, клієнтом або примітками", "Search by name, client, or notes", "Szukaj wg nazwy, klienta lub uwag"),
            ["proj.hide_done"] = ("Приховати здані проєкти", "Hide completed projects", "Ukryj zakończone projekty"),
            ["proj.btn.new"] = ("➕ Новий", "➕ New", "➕ Nowy"),
            ["proj.btn.duplicate"] = ("📋 Копія", "📋 Copy", "📋 Kopiuj"),
            ["proj.lbl.name"] = ("Назва проєкту:", "Project name:", "Nazwa projektu:"),
            ["proj.lbl.client"] = ("Замовник / Клієнт:", "Client / Customer:", "Klient / Zamawiający:"),
            ["proj.lbl.status"] = ("Статус:", "Status:", "Status:"),
            ["proj.lbl.notes"] = ("Загальні примітки / побажання клієнта:", "General notes / client wishes:", "Ogólne uwagi / wymagania klienta:"),
            ["proj.status.inprogress"] = ("В роботі", "In Progress", "W trakcie"),
            ["proj.status.review"] = ("На перевірці", "In Review", "Do sprawdzenia"),
            ["proj.status.done"] = ("Здано", "Completed", "Zakończony"),
            ["proj.btn.checkdrw"] = ("🧐 Перевірити .SLDDRW", "🧐 Check .SLDDRW", "🧐 Sprawdź .SLDDRW"),
            ["proj.btn.copyreport"] = ("📋 Копіювати звіт", "📋 Copy Summary", "📋 Kopiuj raport"),
            ["proj.btn.resetchecks"] = ("↺ Зняти галочки", "↺ Uncheck All", "↺ Odznacz wszystko"),
            ["proj.sec.default"] = ("🔁 «Баян, не забудь» — стандартний чекліст перед здачею", "🔁 Don't-Forget Standard Pre-Release Checklist", "🔁 Standardowa checklista przed oddaniem"),
            ["proj.sec.custom"] = ("🎯 Індивідуальне — побажання клієнта, правки та особливості", "🎯 Custom — Client Wishes, Revisions & Specifics", "🎯 Indywidualne — życzenia klienta i poprawki"),
            ["proj.tpl.save"] = ("⭐ Зберегти як шаблон", "⭐ Save as Default", "⭐ Zapisz jako szablon"),
            ["proj.tpl.restore"] = ("↺ Базовий список", "↺ Reset Default", "↺ Przywróć bazowy"),
            ["proj.tpl.saved"] = ("Збережено {0} пунктів як стандартний чекліст для всіх нових проєктів.", "Saved {0} item(s) as the default checklist for new projects.", "Zapisano {0} pozycji jako domyślną checklistę dla nowych projektów."),
            ["proj.tpl.restore_confirm"] = ("Замінити стандартні пункти цього проєкту на базовий список?", "Replace this project's standard checklist items with the built-in defaults?", "Zastąpić standardowe punkty tego projektu listą bazową?"),
            ["proj.item.add"] = ("➕ Додати пункт", "➕ Add Item", "➕ Dodaj punkt"),
            ["proj.col.item"] = ("Пункт перевірки перед здачею", "Pre-release check item", "Punkt kontrolny"),
            ["proj.col.custom"] = ("Побажання клієнта / індивідуальна задача", "Client wish / custom task", "Wymaganie klienta / zadanie"),
            ["proj.col.note"] = ("Примітка", "Note", "Uwaga"),
            ["proj.progress"] = ("Готовність: {0} / {1} ({2}%)", "Progress: {0} / {1} ({2}%)", "Postęp: {0} / {1} ({2}%)"),
            ["proj.new_default_name"] = ("Новий проєкт", "New Project", "Nowy projekt"),
            ["proj.sample.name"] = ("Поточний проєкт №1", "Active Project #1", "Bieżący projekt nr 1"),
            ["proj.confirm.delete"] = ("Видалити проєкт «{0}»?", "Delete project \"{0}\"?", "Usunąć projekt \"{0}\"?"),
            ["proj.def.1"] = ("Габаритні та приєднувальні розміри на складальних кресленнях", "Overall & mounting dimensions on assembly drawings", "Wymiary gabarytowe i montażowe na rysunkach złożeniowych"),
            ["proj.def.2"] = ("Усі деталі мають креслення (.SLDDRW) і нічого не пропущено", "All parts & assemblies have drawings (.SLDDRW) — nothing missed", "Wszystkie części mają rysunki (.SLDDRW) — nic nie pominięto"),
            ["proj.def.3"] = ("Вийшли з режиму редагування основного напису на всіх кресленнях", "Exited Edit Sheet Format mode on every drawing", "Zamknięto tryb edycji formatki na wszystkich rysunkach"),
            ["proj.def.4"] = ("Заповнені властивості (Позначення, Найменування, Матеріал, Маса, Розробник)", "Custom properties filled (Code, Title, Material, Weight, Author)", "Uzupełnione właściwości (Oznaczenie, Nazwa, Materiał, Masa, Autor)"),
            ["proj.def.5"] = ("DXF розгортки листового металу перевірені (товщина, лінії згину, без зайвих ескізів)", "Sheet metal DXF flat patterns checked (thickness, bend lines, clean)", "Rozwinięcia DXF blach sprawdzone (grubość, linie gięcia, bez śmieci)"),
            ["proj.def.6"] = ("Позначення зварних швів (катети, 20/50) та допуски / шорсткість (ISO 2768 / Ra)", "Weld symbols (legs, 20/50) and tolerances / roughness (ISO 2768 / Ra)", "Oznaczenia spoin (pachwiny, 20/50) oraz tolerancje / Ra (ISO 2768)"),
            ["proj.def.7"] = ("Кріплення, підшипники, анкери, ущільнення внесені у специфікацію", "Fasteners, bearings, anchors, seals included in BOM", "Łączniki, łożyska, kotwy, uszczelki ujęte w zestawieniu (BOM)"),
            ["proj.def.8"] = ("Перевірка на перетини (Interference Detection) та зазори при відкриванні/монтажі", "Interference detection and opening/assembly clearances verified", "Sprawdzono kolizje (Interference) i luzy otwierania/montażu"),
            ["proj.def.9"] = ("Допоміжні ескізи та площини приховані, моделі перебудовані (Ctrl+Q) і збережені", "Sketches & reference planes hidden, models rebuilt (Ctrl+Q) and saved", "Szkice i płaszczyzny ukryte, modele przebudowane (Ctrl+Q) i zapisane"),
            ["proj.def.10"] = ("Папка проєкту очищена від зайвих/невикористовуваних моделей та ~$ файлів", "Project folder cleaned of unused models and ~$ temporary files", "Folder projektu oczyszczony z nieużywanych modeli i plików ~$"),
            ["proj.lbl.deadline"] = ("Дедлайн:", "Deadline:", "Termin:"),
            ["proj.dl.clear"] = ("Прибрати дедлайн", "Clear deadline", "Usuń termin"),
            ["proj.dl.badge_overdue"] = ("⚠ {0} (-{1} дн.)", "⚠ {0} (-{1}d)", "⚠ {0} (-{1} d.)"),
            ["proj.dl.badge_today"] = ("🔥 Сьогодні ({0})", "🔥 Today ({0})", "🔥 Dziś ({0})"),
            ["proj.dl.badge_tomorrow"] = ("⏰ Завтра ({0})", "⏰ Tomorrow ({0})", "⏰ Jutro ({0})"),
            ["proj.dl.badge_days"] = ("📅 {0} ({1} дн.)", "📅 {0} ({1}d)", "📅 {0} ({1} d.)"),
            ["proj.btn.export"] = ("📤 Експорт…", "📤 Export…", "📤 Eksport…"),
            ["proj.btn.export.tip"] = ("Зберегти всі проєкти, дефолтний шаблон і кастомні пункти у файл JSON", "Export all projects, default checklist template, and custom items to JSON", "Eksportuj wszystkie projekty, szablon i własne punkty do JSON"),
            ["proj.btn.import"] = ("📥 Імпорт…", "📥 Import…", "📥 Import…"),
            ["proj.btn.import.tip"] = ("Завантажити проєкти, дефолтний шаблон і кастомні пункти з файлу JSON", "Import projects, default checklist template, and custom items from JSON", "Importuj projekty, szablon i własne punkty z JSON"),
            ["proj.file.filter"] = ("Проєкти ToolArmory (*.taproj.json)|*.taproj.json|JSON (*.json)|*.json", "ToolArmory Projects (*.taproj.json)|*.taproj.json|JSON (*.json)|*.json", "Projekty ToolArmory (*.taproj.json)|*.taproj.json|JSON (*.json)|*.json"),
            ["proj.export.done"] = ("Експортовано проєктів: {0}, пунктів дефолтного шаблону: {1}.\nФайл: {2}", "Exported {0} project(s) and {1} default template item(s).\nFile: {2}", "Wyeksportowano projektów: {0}, punktów szablonu: {1}.\nPlik: {2}"),
            ["proj.import.mode"] = ("У файлі знайдено проєктів: {0}, пунктів дефолтного шаблону: {1}.\n\n• «Так» — об’єднати з поточним списком (додати нові та оновити збіги)\n• «Ні» — повністю замінити поточний список і шаблон\n• «Скасувати» — нічого не змінювати", "File contains {0} project(s) and {1} default template item(s).\n\n• Yes — Merge with current list (add new & update matching)\n• No — Replace the entire list and default template\n• Cancel — Abort", "Plik zawiera {0} projekt(ów) i {1} pozycji szablonu.\n\n• Tak — Połącz z bieżącą listą (dodaj nowe i zaktualizuj zgodne)\n• Nie — Zastąp całą listę i szablon\n• Anuluj — Przerwij"),
            ["proj.import.merged"] = ("Імпорт (об’єднання) завершено:\n• Додано проєктів: {0}\n• Оновлено проєктів: {1}\n• Додано пунктів у шаблон: {2}", "Merge import complete:\n• Added projects: {0}\n• Updated projects: {1}\n• Added template items: {2}", "Import (łączenie) zakończony:\n• Dodane projekty: {0}\n• Zaktualizowane: {1}\n• Dodane punkty szablonu: {2}"),
            ["proj.import.replaced"] = ("Список повністю замінено.\nЗавантажено проєктів: {0}, пунктів шаблону: {1}.", "List replaced.\nLoaded {0} project(s) and {1} default template item(s).", "Lista zastąpiona.\nWczytano {0} projekt(ów) i {1} punktów szablonu."),
            ["proj.import.err"] = ("Не вдалося прочитати файл проєктів:\n{0}", "Could not import projects file:\n{0}", "Nie udało się wczytać pliku projektów:\n{0}"),
            ["proj.items_short"] = ("п.", "items", "poz."),
            ["proj.task.filter"] = ("Завдання ToolArmory (*.tatask.json)|*.tatask.json|JSON (*.json)|*.json", "ToolArmory Task (*.tatask.json)|*.tatask.json|JSON (*.json)|*.json", "Zadanie ToolArmory (*.tatask.json)|*.tatask.json|JSON (*.json)|*.json"),
            ["proj.import.filter"] = ("Усі файли проєктів ToolArmory (*.tatask.json;*.taproj.json;*.json)|*.tatask.json;*.taproj.json;*.json|Завдання (*.tatask.json)|*.tatask.json|Резервна копія (*.taproj.json)|*.taproj.json", "All ToolArmory Project Files (*.tatask.json;*.taproj.json;*.json)|*.tatask.json;*.taproj.json;*.json|Task Package (*.tatask.json)|*.tatask.json|Full Backup (*.taproj.json)|*.taproj.json", "Wszystkie pliki projektów ToolArmory (*.tatask.json;*.taproj.json;*.json)|*.tatask.json;*.taproj.json;*.json|Zadanie (*.tatask.json)|*.tatask.json|Kopia (*.taproj.json)|*.taproj.json"),

            // Manager Mode & Worker JSON Task Exchange
            ["proj.mgr.mode"] = ("👔 Режим керівника", "👔 Manager Mode", "👔 Tryb kierownika"),
            ["proj.mgr.name"] = ("Керівник:", "Manager:", "Kierownik:"),
            ["proj.mgr.name.tip"] = ("Ваше ім’я — автоматично підставляється у видані завдання JSON", "Your name — automatically stamped onto issued task JSON files", "Twoje imię — automatycznie wpisywane do wydanych zadań JSON"),
            ["proj.mgr.issue_one"] = ("📨 Видати проєкт (JSON)", "📨 Issue Project (JSON)", "📨 Wydaj projekt (JSON)"),
            ["proj.mgr.issue_one.tip"] = ("Сформувати файл завдання (.tatask.json) по поточному проєкту для передачі працівнику", "Export the selected project as a task JSON (.tatask.json) to send to an engineer", "Eksportuj wybrany projekt jako plik zadania JSON (.tatask.json) dla pracownika"),
            ["proj.mgr.issue_all"] = ("📦 Видати все виконавцю", "📦 Issue All for Assignee", "📦 Wydaj wszystko wykonawcy"),
            ["proj.mgr.issue_all.tip"] = ("Експортувати всі активні (нездані) проєкти обраного виконавця одним файлом JSON", "Export all active (non-completed) projects for the selected assignee in one JSON file", "Eksportuj wszystkie aktywne projekty wybranego wykonawcy w jednym pliku JSON"),
            ["proj.mgr.receive_report"] = ("📥 Прийняти звіт (JSON)", "📥 Import Report (JSON)", "📥 Odbierz raport (JSON)"),
            ["proj.mgr.receive_report.tip"] = ("Завантажити файл звіту від працівника та оновити прогрес і статус проєкту", "Import a worker's progress report JSON to update checklist completion and status", "Wczytaj raport JSON od pracownika, aby zaktualizować postęp i status"),
            ["proj.mgr.filter_assignee.tip"] = ("Фільтрувати список проєктів за виконавцем", "Filter projects list by assignee", "Filtruj listę projektów wg wykonawcy"),
            ["proj.mgr.all_assignees"] = ("👥 Усі виконавці", "👥 All Assignees", "👥 Wszyscy wykonawcy"),
            ["proj.lbl.assignee"] = ("Виконавець (працівник):", "Assignee (engineer):", "Wykonawca (pracownik):"),
            ["proj.lbl.priority"] = ("Пріоритет:", "Priority:", "Priorytet:"),
            ["proj.prio.normal"] = ("Звичайний", "Normal", "Normalny"),
            ["proj.prio.high"] = ("Високий", "High", "Wysoki"),
            ["proj.prio.urgent"] = ("Терміново", "Urgent", "Pilny"),
            ["proj.prio.high_badge"] = ("⚡ Високий", "⚡ High", "⚡ Wysoki"),
            ["proj.prio.urgent_badge"] = ("🔥 Терміново", "🔥 Urgent", "🔥 Pilny"),
            ["proj.mgr.issued_info"] = ("Видано ({0}): {1}", "Issued ({0}): {1}", "Wydano ({0}): {1}"),
            ["proj.mgr.not_issued"] = ("Ще не видавалося працівнику", "Not issued to an engineer yet", "Jeszcze nie wydano pracownikowi"),
            ["proj.mgr.err.no_assignee"] = ("Спочатку вкажіть ім’я виконавця у проєкті або оберіть його у фільтрі зліва.", "Enter an assignee name on the project or select one in the filter first.", "Najpierw wpisz imię wykonawcy w projekcie lub wybierz go z filtra po lewej."),
            ["proj.mgr.err.no_active_for"] = ("Немає активних (незданих) проєктів для виконавця «{0}».", "No active (non-completed) projects found for assignee \"{0}\".", "Brak aktywnych projektów dla wykonawcy \"{0}\"."),
            ["proj.mgr.issued_done"] = ("Файл завдання збережено ({0} проєкт(ів)): {1}\n\nСкопіювати готове повідомлення для працівника (Telegram / Viber / Teams) у буфер обміну?", "Task package saved ({0} project(s)): {1}\n\nCopy a ready-to-send message for the engineer to clipboard?", "Plik zadania zapisano ({0} projekt(ów)): {1}\n\nSkopiować gotową wiadomość dla pracownika do schowka?"),
            ["proj.mgr.msg.header"] = ("📋 Нове завдання (ToolArmory)", "📋 New Task Assignment (ToolArmory)", "📋 Nowe zadanie (ToolArmory)"),
            ["proj.mgr.msg.hint"] = ("Відкрити: ToolArmory → Поточні проєкти → «Прийняти завдання (JSON)»", "Open via: ToolArmory → Current Projects → \"Receive Task (JSON)\"", "Otwórz w: ToolArmory → Bieżące projekty → \"Odbierz zadanie (JSON)\""),
            ["proj.mgr.confirm_report"] = ("Прийняти звіт від працівника «{0}» ({1} проєкт(ів))?\n\n{2}\n\nПрогрес, статус та примітки буде оновлено.", "Import progress report from \"{0}\" ({1} project(s))?\n\n{2}\n\nChecklist progress, status, and notes will be updated.", "Zaimportować raport od pracownika \"{0}\" ({1} projekt(ów))?\n\n{2}\n\nPostęp, status i uwagi zostaną zaktualizowane."),
            ["proj.mgr.report_imported"] = ("Звіт прийнято!\n• Додано нових проєктів: {0}\n• Оновлено проєктів: {1}", "Worker report imported!\n• Added projects: {0}\n• Updated projects: {1}", "Raport przyjęty!\n• Dodane projekty: {0}\n• Zaktualizowane: {1}"),
            ["proj.wrk.receive_task"] = ("📥 Прийняти завдання (JSON)", "📥 Receive Task (JSON)", "📥 Odbierz zadanie (JSON)"),
            ["proj.wrk.receive_task.tip"] = ("Відкрити файл завдання (.tatask.json) від керівника або резервну копію проєктів", "Import a task JSON file (.tatask.json) issued by your manager, or a backup file", "Wczytaj plik zadania JSON (.tatask.json) od kierownika lub kopię projektów"),
            ["proj.wrk.send_report"] = ("📤 Звіт керівнику (JSON)", "📤 Send Report (JSON)", "📤 Wyślij raport (JSON)"),
            ["proj.wrk.send_report.tip"] = ("Зберегти поточний проєкт із галочками, примітками та статусом у файл JSON для керівника", "Export the current project with completed checks, notes, and status as JSON for your manager", "Zapisz bieżący projekt z odhaczonymi punktami i statusem jako JSON dla kierownika"),
            ["proj.wrk.from"] = ("👔 Завдання від: {0}", "👔 Assigned by: {0}", "👔 Zlecił: {0}"),
            ["proj.wrk.assignee"] = ("👤 Виконавець: {0}", "👤 Assignee: {0}", "👤 Wykonawca: {0}"),
            ["proj.wrk.priority"] = ("Пріоритет: {0}", "Priority: {0}", "Priorytet: {0}"),
            ["proj.wrk.report_done"] = ("Звіт збережено: {0} ({1}, {2})\nФайл: {3}\n\nСкопіювати коротке повідомлення для керівника у буфер обміну?", "Report saved: {0} ({1}, {2})\nFile: {3}\n\nCopy a short summary message for your manager to clipboard?", "Raport zapisano: {0} ({1}, {2})\nPlik: {3}\n\nSkopiować krótką wiadomość dla kierownika do schowka?"),
            ["proj.wrk.msg.header"] = ("Звіт по проєкту", "Project Progress Report", "Raport postępu projektu"),
            ["proj.wrk.confirm_task"] = ("Прийняти завдання від керівника «{0}» ({1} проєкт(ів))?\n\n{2}\n\nПроєкт(и) буде додано або оновлено у вашому списку.", "Accept task assignment from \"{0}\" ({1} project(s))?\n\n{2}\n\nProject(s) will be added or updated in your list.", "Przyjąć zadanie od kierownika \"{0}\" ({1} projekt(ów))?\n\n{2}\n\nProjekty zostaną dodane lub zaktualizowane na liście."),
            ["proj.wrk.task_imported"] = ("Завдання прийнято в роботу!\n• Додано проєктів: {0}\n• Оновлено проєктів: {1}", "Task assignment accepted!\n• Added projects: {0}\n• Updated projects: {1}", "Zadanie przyjęte!\n• Dodane projekty: {0}\n• Zaktualizowane: {1}"),

            // Project List Word (.docx) Export
            ["proj.btn.docx"] = ("📄 Експорт у Word (.docx)", "📄 Export to Word (.docx)", "📄 Eksport do Word (.docx)"),
            ["proj.btn.docx.tip"] = ("Зберегти поточний (відфільтрований) список проєктів у форматований документ Word (.docx)", "Export the current (filtered) project list into a formatted Word (.docx) report", "Zapisz bieżącą (przefiltrowaną) listę projektów jako dokument Word (.docx)"),
            ["proj.docx.filter"] = ("Документ Word (*.docx)|*.docx", "Word Document (*.docx)|*.docx", "Dokument Word (*.docx)|*.docx"),
            ["proj.docx.empty"] = ("Немає проєктів у поточному списку для експорту.", "There are no projects in the current list to export.", "Brak projektów na bieżącej liście do eksportu."),
            ["proj.docx.mode"] = ("Експорт у Word ({0} проєкт(ів)).\n\n• «Так» — зведена таблиця + детальні чеклісти по кожному проєкту\n• «Ні» — лише компактна зведена таблиця\n• «Скасувати» — відмінити", "Export to Word ({0} project(s)).\n\n• Yes — Summary table + detailed checklists for every project\n• No — Compact summary table only\n• Cancel — Abort", "Eksport do Word ({0} projekt(ów)).\n\n• Tak — Tabela zbiorcza + szczegółowe checklisty dla każdego projektu\n• Nie — Tylko kompaktowa tabela zbiorcza\n• Anuluj — Przerwij"),
            ["proj.docx.done"] = ("Документ Word збережено ({0} проєкт(ів)):\n{1}\n\nВідкрити файл у Word зараз?", "Word document saved ({0} project(s)):\n{1}\n\nOpen the document now?", "Dokument Word zapisany ({0} projekt(ów)):\n{1}\n\nOtworzyć plik teraz?"),
            ["proj.docx.title_mgr"] = ("Звіт по поточних проєктах (Керівник)", "Current Projects Report (Manager)", "Raport bieżących projektów (Kierownik)"),
            ["proj.docx.title_wrk"] = ("Список поточних проєктів та чеклістів", "Current Projects & Checklists", "Lista bieżących projektów i checklist"),
            ["proj.docx.generated"] = ("Сформовано", "Generated", "Wygenerowano"),
            ["proj.docx.kpi.total"] = ("Всього", "Total", "Razem"),
            ["proj.docx.kpi.overdue"] = ("Прострочено", "Overdue", "Po terminie"),
            ["proj.docx.sec.summary"] = ("Зведена таблиця проєктів", "Projects Overview", "Zestawienie projektów"),
            ["proj.docx.sec.details"] = ("Детальні чеклісти по проєктах", "Detailed Project Checklists", "Szczegółowe checklisty projektów"),
            ["proj.docx.col.project"] = ("Проєкт / Замовник", "Project / Client", "Projekt / Klient"),
            ["proj.docx.col.assignee"] = ("Виконавець", "Assignee", "Wykonawca"),
            ["proj.docx.col.manager"] = ("Керівник", "Manager", "Kierownik"),
            ["proj.docx.col.priority"] = ("Пріоритет", "Priority", "Priorytet"),
            ["proj.docx.col.status"] = ("Статус", "Status", "Status"),
            ["proj.docx.col.deadline"] = ("Дедлайн", "Deadline", "Termin"),
            ["proj.docx.col.progress"] = ("Готовність", "Progress", "Postęp"),

            // System Tray, Windows Startup & Deadline Reminders
            ["home.hide_tray"] = ("🗕 В трей", "🗕 To Tray", "🗕 Do zasobnika"),
            ["tray.open"] = ("Відкрити ToolArmory", "Open ToolArmory", "Otwórz ToolArmory"),
            ["tray.projects"] = ("Поточні проєкти та дедлайни", "Current Projects & Deadlines", "Bieżące projekty i terminy"),
            ["tray.check_deadlines"] = ("Перевірити дедлайни зараз", "Check Deadlines Now", "Sprawdź terminy teraz"),
            ["tray.exit"] = ("Вийти повністю", "Exit Completely", "Zamknij całkowicie"),
            ["tray.hidden_notice"] = ("ToolArmory згорнуто в трей. Нагадування про дедлайни працюють у фоні (ПКМ по іконці — вийти).", "ToolArmory is minimized to the system tray. Deadline reminders stay active in the background (right-click icon to exit).", "ToolArmory schowano do zasobnika. Przypomnienia o terminach działają w tle (PPM na ikonie — zamknij)."),
            ["tray.tooltip.urgent"] = ("ToolArmory — {0} термінових дедлайнів", "ToolArmory — {0} urgent deadline(s)", "ToolArmory — {0} pilnych terminów"),
            ["tray.dl.title_overdue"] = ("⚠ Прострочені дедлайни проєктів!", "⚠ Overdue Project Deadlines!", "⚠ Przekroczone terminy projektów!"),
            ["tray.dl.title_today"] = ("🔥 Дедлайн проєкту сьогодні!", "🔥 Project Deadline Today!", "🔥 Termin projektu dzisiaj!"),
            ["tray.dl.title_soon"] = ("⏰ Наближається дедлайн проєкту", "⏰ Upcoming Project Deadline", "⏰ Zbliża się termin projektu"),
            ["tray.dl.title_ok"] = ("✅ Дедлайни проєктів", "✅ Project Deadlines", "✅ Terminy projektów"),
            ["tray.dl.none"] = ("Немає прострочених або найближчих дедлайнів.", "No overdue or upcoming project deadlines.", "Brak przekroczonych lub nadchodzących terminów."),
            ["tray.dl.more"] = ("… та ще {0}", "… and {0} more", "… i jeszcze {0}"),
            ["set.system"] = ("Система, трей та нагадування", "System, Tray & Reminders", "System, zasobnik i przypomnienia"),
            ["set.startup"] = ("Запускати разом із Windows (згорнутим у трей)", "Start with Windows (minimized to tray)", "Uruchamiaj z systemem Windows (w zasobniku)"),
            ["set.tray"] = ("Ховати програму в системний трей при закритті вікон", "Minimize to system tray when closing windows", "Ukrywaj w zasobniku przy zamykaniu okien"),
            ["set.reminders"] = ("Показувати сповіщення про дедлайни проєктів", "Show project deadline notifications", "Pokazuj powiadomienia o terminach projektów"),
            ["set.reminder_days"] = ("Попереджати за:", "Remind ahead:", "Przypomnij wcześniej:"),
            ["set.reminder_days.0"] = ("У день дедлайну (0 дн.)", "On the deadline day (0d)", "W dniu terminu (0 d.)"),
            ["set.reminder_days.1"] = ("За 1 день (завтра)", "1 day before (tomorrow)", "1 dzień wcześniej (jutro)"),
            ["set.reminder_days.2"] = ("За 2 дні", "2 days before", "2 dni wcześniej"),
            ["set.reminder_days.3"] = ("За 3 дні", "3 days before", "3 dni wcześniej"),
            ["set.reminder_days.7"] = ("За 7 днів (тиждень)", "7 days before (1 week)", "7 dni wcześniej (tydzień)"),

            // Drawing Coverage Window
            ["win.drwcheck.title"] = ("А я робив креслення? — Покриття .SLDDRW", "Did I Make a Drawing? — .SLDDRW Coverage", "Czy zrobiłem rysunek? — Pokrycie .SLDDRW"),
            ["drwcheck.folder"] = ("Папка проєкту:", "Project folder:", "Folder projektu:"),
            ["drwcheck.scan_folder"] = ("🔍 Сканувати папку", "🔍 Scan Folder", "🔍 Skanuj folder"),
            ["drwcheck.scan_asm"] = ("🧩 З активної збірки SW", "🧩 From Active SW Assembly", "🧩 Z aktywnego złożenia SW"),
            ["drwcheck.only_missing"] = ("Показувати лише без креслень ❌", "Show only missing drawings ❌", "Pokaż tylko brakujące ❌"),
            ["drwcheck.col.status"] = ("Статус", "Status", "Status"),
            ["drwcheck.col.model"] = ("Деталь / Збірка", "Part / Assembly", "Część / Złożenie"),
            ["drwcheck.col.drawing"] = ("Креслення (.SLDDRW)", "Drawing (.SLDDRW)", "Rysunek (.SLDDRW)"),
            ["drwcheck.status.ok"] = ("✅ Є креслення", "✅ Has drawing", "✅ Jest rysunek"),
            ["drwcheck.status.missing"] = ("❌ Немає креслення", "❌ Missing drawing", "❌ Brak rysunku"),
            ["drwcheck.summary"] = ("Всього моделей: {0}  |  З кресленнями: {1}  |  Без креслень: {2}", "Total models: {0}  |  With drawings: {1}  |  Missing: {2}", "Razem modeli: {0}  |  Z rysunkami: {1}  |  Brak: {2}"),
            ["drwcheck.copy_missing"] = ("📋 Копіювати список без креслень", "📋 Copy Missing List", "📋 Kopiuj listę braków"),
            ["drwcheck.open_sw"] = ("📐 Відкрити в SolidWorks", "📐 Open in SolidWorks", "📐 Otwórz w SolidWorks"),
            ["drwcheck.err.folder"] = ("Оберіть існуючу папку.", "Select an existing folder.", "Wybierz istniejący folder."),

            // Property Conflict Cleaner Window
            ["win.propmerge.title"] = ("Очищення розбіжностей властивостей", "Property Conflict Cleaner", "Czyszczenie rozbieżności właściwości"),
            ["propmerge.header"] = ("Порівняння властивостей обраних файлів — оберіть, яке значення залишити", "Compare properties across selected files — choose which value to keep", "Porównanie właściwości wybranych plików — wybierz wartość do zachowania"),
            ["propmerge.ready"] = ("Обрано файлів: {0}. Натисніть «Сканувати», щоб знайти розбіжності.", "Selected files: {0}. Click Scan to detect conflicting values.", "Wybrano plików: {0}. Kliknij Skanuj, aby znaleźć konflikty."),
            ["propmerge.scan"] = ("🔍 Сканувати властивості", "🔍 Scan Properties", "🔍 Skanuj właściwości"),
            ["propmerge.col.variants"] = ("Знайдені значення у файлах", "Values found across files", "Wartości znalezione w plikach"),
            ["propmerge.col.resolution"] = ("Яке значення залишити", "Value to keep", "Wartość do zachowania"),
            ["propmerge.opt.skip"] = ("[Не чіпати]", "[Skip / Keep as is]", "[Pomiń / Zostaw]"),
            ["propmerge.opt.delete"] = ("[Видалити властивість]", "[Delete property]", "[Usuń właściwość]"),
            ["propmerge.opt.move_cfg"] = ("[Перенести в Конфігурації →]", "[Move to Configurations →]", "[Przenieś do Konfiguracji →]"),
            ["propmerge.opt.move_cust"] = ("[Перенести в Загальні →]", "[Move to Custom →]", "[Przenieś do Ogólnych →]"),
            ["propmerge.show_all"] = ("Показати ВСІ властивості (для зачистки сміття)", "Show ALL properties (for junk cleanup)", "Pokaż WSZYSTKIE właściwości (czyszczenie)"),
            ["propmerge.quick_clean"] = ("Швидка зачистка:", "Quick clean:", "Szybkie czyszczenie:"),
            ["propmerge.btn.del_empty"] = ("🧹 Порожні / биті $PRP", "🧹 Empty / broken $PRP", "🧹 Puste / błędne $PRP"),
            ["propmerge.btn.dup_keep_cfg"] = ("📌 Дублі: залишити в Конф.", "📌 Dups: keep Config", "📌 Duplikaty: zostaw Konf."),
            ["propmerge.btn.dup_keep_cust"] = ("📌 Дублі: залишити в Загальних", "📌 Dups: keep Custom", "📌 Duplikaty: zostaw Ogólne"),
            ["propmerge.btn.reset_actions"] = ("↺ Скинути вибір", "↺ Reset Actions", "↺ Resetuj wybór"),
            ["propmerge.col.issue"] = ("Статус / Діагностика", "Status / Diagnostics", "Status / Diagnostyka"),
            ["propmerge.col.rename"] = ("Перейменувати в…", "Rename to…", "Zmień nazwę na…"),
            ["propmerge.issue.cross_conflict"] = ("⚠ Конфлікт Custom ≠ Конф.", "⚠ Custom ≠ Config conflict", "⚠ Konflikt Ogólne ≠ Konf."),
            ["propmerge.issue.cross_dup"] = ("🔁 Дублікат на 2 вкладках", "🔁 Duplicate in both tabs", "🔁 Duplikat w obu kartach"),
            ["propmerge.issue.file_conflict"] = ("⚡ Різні значення у файлах", "⚡ Differs across files", "⚡ Różne wartości w plikach"),
            ["propmerge.issue.empty_broken"] = ("❌ Порожнє / бите $PRP", "❌ Empty / broken $PRP", "❌ Puste / błędne $PRP"),
            ["propmerge.issue.ok"] = ("✓ Ок", "✓ OK", "✓ OK"),
            ["propmerge.scan_summary"] = ("Знайдено властивостей: {0} (із них проблем/дублів/сміття: {1}). Оберіть дії та натисніть «Застосувати».", "Found {0} propert(ies) ({1} issue/duplicate/broken). Choose actions and click Apply.", "Znaleziono właściwości: {0} (problemów/duplikatów: {1}). Wybierz akcje i kliknij Zastosuj."),
            ["propmerge.marked_count"] = ("Позначено на видалення: {0} рядк(ів). Перевірте таблицю та натисніть «Застосувати».", "Marked {0} row(s) for deletion. Review and click Apply.", "Zaznaczono do usunięcia: {0} wiersz(y). Sprawdź i kliknij Zastosuj."),
            ["propmerge.found"] = ("Знайдено конфліктів: {0}. Оберіть значення та натисніть «Застосувати».", "Conflicts found: {0}. Pick values and click Apply.", "Znaleziono konfliktów: {0}. Wybierz wartości i kliknij Zastosuj."),
            ["propmerge.none"] = ("Конфліктів не знайдено — властивості узгоджені.", "No conflicts found — properties are consistent.", "Brak konfliktów — właściwości są spójne."),
            ["propmerge.apply"] = ("▶ Застосувати до файлів", "▶ Apply to Files", "▶ Zastosuj do plików"),
            ["swmacro.props.merge"] = ("⚖ Розбіжності властивостей…", "⚖ Unify Properties…", "⚖ Ujednolić właściwości…"),
            ["swmacro.builtin.propmerge.name"] = ("Уніфікація властивостей", "Unify Conflicting Properties", "Ujednolicenie właściwości"),
            ["swmacro.builtin.propmerge.desc"] = ("Знаходить властивості з різними значеннями у файлах черги та дозволяє обрати, яке значення залишити.", "Finds properties with differing values across queued files and lets you pick which value to keep.", "Wyszukuje różnice we właściwościach plików i pozwala wybrać właściwą wartość."),

            // Batch Renumber & Relink
            ["win.renum.title"] = ("Пакетна перенумерація та переприв'язка SW", "Batch Renumber & Relink SW", "Seryjna zmiana numeracji i powiązań SW"),
            ["swmacro.builtin.renumber.name"] = ("Перенумерація і зсув деталей (Relink)", "Batch Renumber & Relink", "Zmiana numeracji i powiązań"),
            ["swmacro.builtin.renumber.desc"] = ("Зсуває номери деталей/збірок/креслень та оновлює посилання через ReplaceReferencedDocument.", "Shifts part/assembly/drawing numbers and updates references via ReplaceReferencedDocument.", "Przesuwa numery części/złożeń/rysunków i aktualizuje odniesienia."),
            ["swmacro.builtin.drwcheck.name"] = ("А я робив креслення? (.SLDDRW)", "Did I Make a Drawing? (.SLDDRW)", "Czy zrobiłem rysunek? (.SLDDRW)"),
            ["swmacro.builtin.drwcheck.desc"] = ("Перевіряє папку або активну збірку на відсутні креслення .SLDDRW.", "Scans a folder or active assembly for parts/assemblies missing .SLDDRW drawings.", "Skanuje folder lub złożenie w poszukiwaniu brakujących rysunków."),
            ["renum.folder"] = ("Папка проєкту (без \\ в кінці):", "Project folder:", "Folder projektu:"),
            ["renum.prefix"] = ("Базовий префікс:", "Base prefix:", "Prefiks bazowy:"),
            ["renum.min"] = ("Мін №:", "Min No:", "Min nr:"),
            ["renum.max"] = ("Макс №:", "Max No:", "Max nr:"),
            ["renum.shift"] = ("Зсув (+N):", "Shift (+N):", "Przesunięcie (+N):"),
            ["renum.extra_maps"] = ("Додаткові заміни (суфікс_старий=суфікс_новий, по 1 на рядок):", "Extra replacements (old_suffix=new_suffix, one per line):", "Dodatkowe zamiany (stary=nowy):"),
            ["renum.preview"] = ("👁 Попередній перегляд", "👁 Preview", "👁 Podgląd"),
            ["renum.compact"] = ("🔢 Ущільнити без розривів", "🔢 Compact (No Gaps)", "🔢 Usuń luki w numeracji"),
            ["renum.gaps_warn"] = ("Виявлено розрив нумерації (пропущено): {0}", "Numbering gap detected (missing): {0}", "Wykryto lukę w numeracji (brak): {0}"),
            ["renum.compact.none"] = ("Розривів у нумерації не знайдено.", "No numbering gaps found.", "Nie znaleziono luk w numeracji."),
            ["renum.compact.confirm"] = ("Ущільнити номери ({0} позицій) та оновити посилання в SolidWorks?", "Compact {0} numbered item(s) and update SolidWorks references?", "Zagęścić numerację ({0} pozycji) i zaktualizować odniesienia SW?"),
            ["renum.run"] = ("▶ Виконати перенумерацію", "▶ Run Renumber & Relink", "▶ Wykonaj zmianę numeracji"),
            ["renum.err.numbers"] = ("Перевірте числові поля (Мін, Макс, Зсув).", "Check numeric fields (Min, Max, Shift).", "Sprawdź pola liczbowe."),
            ["renum.none_found"] = ("Файлів для перейменування за заданими правилами не знайдено.", "No matching files found for the given rules.", "Nie znaleziono pasujących plików."),
            ["renum.preview.status"] = ("Знайдено файлів до перейменування: {0}", "Files to rename: {0}", "Pliki do zmiany nazwy: {0}"),
            ["renum.confirm"] = ("Перейменувати файли та оновити посилання в SolidWorks? Рекомендується мати резервну копію.", "Rename files and update SolidWorks references? A backup is recommended.", "Zmienić nazwy plików i zaktualizować odniesienia SolidWorks?"),
            ["renum.done"] = ("Готово! Перейменовано файлів: {0} (посилання оновлено).", "Done! Renamed {0} file(s) and updated references.", "Gotowe! Zmieniono nazw: {0}."),

            // Tolerance & Roughness Advisor
            ["win.tol.title"] = ("Який допуск та шорсткість брати? (ISO 2768 / Ra)", "Which Tolerance & Roughness? (ISO 2768 / Ra)", "Jaką tolerancję i chropowatość wybrać?"),
            ["tol.scenario"] = ("Тип деталі / сценарій (коли невідомо куди виріб):", "Part type / scenario:", "Typ części / scenariusz:"),
            ["tol.nominal"] = ("Розмір (мм):", "Size (mm):", "Wymiar (mm):"),
            ["tol.copy_tt"] = ("📋 Копіювати ТТ для креслення", "📋 Copy Drawing Notes", "📋 Kopiuj wymagania tech."),
            ["tol.lbl.general"] = ("Загальний допуск / посадка", "General tolerance / fit", "Tolerancja ogólna / pasowanie"),
            ["tol.lbl.roughness"] = ("Рекомендована шорсткість", "Recommended roughness", "Zalecana chropowatość"),
            ["tol.lbl.fornominal"] = ("Допуск для вашого розміру", "Tolerance for your size", "Tolerancja dla wymiaru"),
            ["tol.tbl.iso2768"] = ("Довідник неуказаних відхилень ISO 2768-1 (мм)", "ISO 2768-1 General Tolerances (mm)", "ISO 2768-1 Odchyłki ogólne (mm)"),
            ["tol.tbl.ra"] = ("Шпаргалка по шорсткості Ra (мкм)", "Surface Roughness Ra Guide (µm)", "Ściąga chropowatości Ra (µm)"),
            ["tol.col.range"] = ("Діапазон розмірів", "Nominal range", "Zakres wymiarów"),
            ["tol.col.process"] = ("Типове застосування / спосіб обробки", "Typical usage / machining process", "Typowe zastosowanie / obróbka"),
            ["tol.sc.machining"] = ("Універсальна мехобробка (фрезер / токарка, невідомо куди йде)", "General machining (milling/turning, unknown mating)", "Obróbka ogólna (frezowanie/toczenie)"),
            ["tol.sc.machining.desc"] = ("Золотий стандарт для 80% деталей без відомих спряжень: загальний допуск ISO 2768-mK (середній клас) та неуказана шорсткість Ra 6.3 (або Ra 3.2, якщо важлива чистота).", "Best default for 80% of machined parts without known mating: ISO 2768-mK and Ra 6.3 (or Ra 3.2 for cleaner finish).", "Złoty standard dla 80% części: ISO 2768-mK oraz Ra 6.3."),
            ["tol.sc.precision"] = ("Точні деталі / приладобудування", "Precision parts / instrumentation", "Części precyzyjne / aparatura"),
            ["tol.sc.precision.desc"] = ("Коли потрібна підвищена точність бази і геометрії: ISO 2768-fH, загальна Ra 3.2, робочі поверхні Ra 0.8–1.6.", "When tighter geometry accuracy is expected: ISO 2768-fH, general Ra 3.2, functional surfaces Ra 0.8–1.6.", "Dla podwyższonej dokładności: ISO 2768-fH, ogólna Ra 3.2."),
            ["tol.sc.sheet"] = ("Листовий метал (лазер / плазма / гнуття)", "Sheet metal (laser / plasma / bending)", "Blachy (laser / plazma / gięcie)"),
            ["tol.sc.sheet.desc"] = ("Для листових деталей без мехобробки не завищуйте вимоги: лазер зазвичай тримає ±0.15…0.2 мм, гнуття ±0.5…1.0 мм (ISO 2768-cL).", "Avoid over-tolerancing sheet metal: laser holds ~±0.2 mm, bending ~±0.5–1.0 mm (ISO 2768-cL).", "Dla blach: laser ±0.2 mm, gięcie ±0.5–1.0 mm (ISO 2768-cL)."),
            ["tol.sc.welded"] = ("Зварні рами та металоконструкції", "Welded frames & steel structures", "Konstrukcje spawane i ramy"),
            ["tol.sc.welded.desc"] = ("Після зварювання метал веде, тому закладайте ISO 13920-B (±1…3 мм залежно від габариту), а шви зачищайте лише там, де прилягає чи фарбується.", "Welding introduces distortion; specify ISO 13920-B and grind welds only on mating or visible faces.", "Spawanie powoduje odkształcenia: stosuj ISO 13920-B."),
            ["tol.sc.bearing"] = ("Посадка під підшипник (режим навантаження невідомий)", "Bearing seat (load regime unknown)", "Osadzenie łożyska (nieznany tryb)"),
            ["tol.sc.bearing.desc"] = ("Найбезпечніший універсал: вал k6 (перехідна з легким натягом, щоб внутрішнє кільце не проверталось), корпус H7 (легко збирається).", "Safest all-around bearing fit: shaft k6, housing H7 with Ra 0.8–1.6.", "Najbezpieczniejsze pasowanie uniwersalne: wał k6, oprawa H7."),
            ["tol.sc.sliding"] = ("Вал / отвір (палець, втулка, знімне з'єднання)", "Shaft / hole (pin, bushing, sliding fit)", "Wałek / otwór (sworzeń, tuleja)"),
            ["tol.sc.sliding.desc"] = ("Для плавного ковзання без люфту беріть H7/g6; якщо збірка має легко входити навіть з перекосом/фарбою — H8/f7.", "Use H7/g6 for precision sliding; use H8/f7 for easier assembly with clearance.", "Do płynnego przesuwu H7/g6; przy większym luzie H8/f7."),
            ["tol.sc.fastener"] = ("Отвори під болти / гвинти (без штифтів)", "Clearance holes for bolts / screws", "Otwory przelotowe pod śruby"),
            ["tol.sc.fastener.desc"] = ("Вільні отвори під кріплення робіть по H12/H13 (напр., M6→Ø6.6, M8→Ø9.0, M10→Ø11.0, M12→Ø13.5), щоб збірка гарантовано сходилась.", "Use H12/H13 clearance holes (e.g. M8→Ø9.0, M10→Ø11.0) so parts assemble without binding.", "Stosuj otwory H12/H13 (np. M8→Ø9.0, M10→Ø11.0)."),
            ["tol.ra.04"] = ("Дзеркальне шліфування / полірування, прецизійні ущільнення", "Fine grinding / lapping, precision seals", "Szlifowanie dokładne, uszczelnienia"),
            ["tol.ra.08"] = ("Шліфування / чистове точіння, шийки під підшипники та сальники", "Grinding / fine turning, bearing & seal journals", "Szlifowanie, czopy pod łożyska"),
            ["tol.ra.16"] = ("Чистове фрезерування / точіння / розточування, посадки H7", "Finish milling / turning / boring, H7 bores", "Toczenie/frezowanie wykończeniowe, H7"),
            ["tol.ra.32"] = ("Напівчистова мехобробка, привалочні фланці, торці", "Semi-finish machining, mating flanges", "Obróbka półwykończeniowa, kołnierze"),
            ["tol.ra.63"] = ("Стандартна неуказана шорсткість мехобробки, вільні поверхні", "Default general machining roughness, free faces", "Domyślna chropowatość obróbki ogólnej"),
            ["tol.ra.125"] = ("Чорнова обробка, прокат, лазер/плазма, зварні конструкції", "Rough machining, rolled stock, laser/plasma, welds", "Obróbka zgrubna, blacha, spawanie"),

            // Gears & Sprockets
            ["win.gear.title"] = ("Стандартні зубчасті колеса та зірочки", "Standard Gears & Chain Sprockets", "Standardowe koła zębate i łańcuchowe"),
            ["gear.tab.gears"] = ("⚙ Зубчасті колеса (модуль m)", "⚙ Spur Gears (module m)", "⚙ Koła zębate (moduł m)"),
            ["gear.tab.sprockets"] = ("⛓ Зірочки ланцюгові (ГОСТ / ISO 606)", "⛓ Chain Sprockets (ISO 606)", "⛓ Koła łańcuchowe (ISO 606)"),
            ["gear.lbl.module"] = ("Модуль m (мм):", "Module m (mm):", "Moduł m (mm):"),
            ["gear.sec.params"] = ("Параметри передачі", "Gear Pair Parameters", "Parametry przekładni"),
            ["gear.single_wheel"] = ("Одне колесо (без пари)", "Single gear (no mating wheel)", "Pojedyncze koło (bez pary)"),
            ["gear.single_sprocket"] = ("Одна зірочка (без пари)", "Single sprocket (no pair)", "Pojedyncze koło (bez pary)"),
            ["gear.lbl.x1"] = ("Зміщення x₁:", "Shift x₁:", "Przesunięcie x₁:"),
            ["gear.lbl.x2"] = ("Зміщення x₂:", "Shift x₂:", "Przesunięcie x₂:"),
            ["gear.det.hdr"] = ("🔍 Детектор модуля та зміщення (реверс-інжиніринг)", "🔍 Module & Shift Detector (Reverse Engineering)", "🔍 Detektor modułu i przesunięcia (inżynieria odwrotna)"),
            ["gear.det.result"] = ("Стандартний модуль: m = {0} мм (da₀ = {1} мм), зміщення x ≈ {2}", "Standard module: m = {0} mm (da₀ = {1} mm), shift x ≈ {2}", "Standardowy moduł: m = {0} mm (da₀ = {1} mm), x ≈ {2}"),
            ["gear.det.result_ext"] = ("Модуль: m = {0} мм (пріоритет: {1}), зміщення x ≈ {2}", "Module: m = {0} mm (primary: {1}), shift x ≈ {2}", "Moduł: m = {0} mm (priorytet: {1}), x ≈ {2}"),
            ["gear.det.list_tip"] = ("Одне число або список замірів через кому/пробіл, напр.: 78.84, 77.85, 79.38 (береться максимум)", "Single number or comma/space list, e.g. 78.84, 77.85, 79.38 (uses max as least-worn)", "Jedna liczba lub lista pomiarów po przecinku/spacji (brana jest wartość maks.)"),
            ["gear.det.df_tip"] = ("Опційно: діаметр западин df (одне число або список замірів — пріоритет над da при зносі)", "Optional: root diameter df (single or list — prioritized over worn da)", "Opcjonalnie: średnica stóp df (priorytet nad zużytym da)"),
            ["gear.det.w_tip"] = ("Опційно: довжина спільної нормалі W (через k зубів) для точного зворотного розрахунку x", "Optional: base tangent span W (over k teeth) for accurate reverse x", "Opcjonalnie: długość wspólnej normalnej W (przez k zębów)"),
            ["gear.det.wear_spread"] = ("{0}: max = {1:0.###} мм (знос/овальність: {2:0.###} мм по {3} замірах)", "{0}: max = {1:0.###} mm (wear/ovality spread: {2:0.###} mm across {3} readings)", "{0}: maks = {1:0.###} mm (zużycie/owalność: {2:0.###} mm z {3} pomiarów)"),
            ["gear.det.warn_tipwear"] = ("⚠ Ймовірний знос вершин або заниження da: x(da)={0:+0.###;-0.###;0} < x(df)={1:+0.###;-0.###;0} (дефіцит da ≈ {2:0.##} мм)", "⚠ Likely tip wear or shortened da: x(da)={0:+0.###;-0.###;0} < x(df)={1:+0.###;-0.###;0} (da deficit ≈ {2:0.##} mm)", "⚠ Możliwe zużycie wierzchołków da: x(da)={0:+0.###;-0.###;0} < x(df)={1:+0.###;-0.###;0} (ubytek da ≈ {2:0.##} mm)"),
            ["gear.det.warn_tipwear_w"] = ("⚠ Ймовірний знос вершин або заниження da: x(da)={0:+0.###;-0.###;0} < x(W)={1:+0.###;-0.###;0} (дефіцит da ≈ {2:0.##} мм)", "⚠ Likely tip wear or shortened da: x(da)={0:+0.###;-0.###;0} < x(W)={1:+0.###;-0.###;0} (da deficit ≈ {2:0.##} mm)", "⚠ Możliwe zużycie wierzchołków da: x(da)={0:+0.###;-0.###;0} < x(W)={1:+0.###;-0.###;0} (ubytek da ≈ {2:0.##} mm)"),
            ["gear.lbl.aw"] = ("Факт. міжосьова aw (мм):", "Actual center aw (mm):", "Rzeczywista oś aw (mm):"),
            ["gear.lbl.aw.tip"] = ("Опційно: введіть фактичну міжосьову відстань aw, щоб розрахувати сумарне зміщення x₁+x₂", "Optional: enter actual center distance aw to solve required total shift x₁+x₂", "Opcjonalnie: podaj rzeczywistą odległość osi aw, aby obliczyć x₁+x₂"),
            ["gear.btn.apply_aw"] = ("↳ Підставити x₁, x₂", "↳ Apply x₁, x₂", "↳ Wstaw x₁, x₂"),
            ["gear.aw.result"] = ("αw = {0:0.##}° | xΣ = {1:+0.###;-0.###;0} → рек.: x₁={2:+0.###;-0.###;0}, x₂={3:+0.###;-0.###;0}", "αw = {0:0.##}° | xΣ = {1:+0.###;-0.###;0} → rec.: x₁={2:+0.###;-0.###;0}, x₂={3:+0.###;-0.###;0}", "αw = {0:0.##}° | xΣ = {1:+0.###;-0.###;0} → zal.: x₁={2:+0.###;-0.###;0}, x₂={3:+0.###;-0.###;0}"),
            ["gear.aw.outofrange"] = ("⚠ aw поза діапазоном евольвентного зачеплення (ділильна a = {0:0.##} мм)", "⚠ aw outside involute mesh range (reference a = {0:0.##} mm)", "⚠ aw poza zakresem zazębienia ewolwentowego (a = {0:0.##} mm)"),
            ["gear.det.apply"] = ("Підставити m і x₁", "Apply m & x₁", "Zastosuj m i x₁"),
            ["gear.warn.undercut_x"] = ("⚠ z₁ < 17: для уникнення підрізання задайте x₁ ≥ {0}", "⚠ z₁ < 17: set profile shift x₁ ≥ {0} to avoid undercut", "⚠ z₁ < 17: ustaw przesunięcie x₁ ≥ {0}"),
            ["common.copy_result"] = ("📋 Копіювати", "📋 Copy", "📋 Kopiuj"),
            ["hole.copy_summary"] = ("📋 Копіювати крок / відступи", "📋 Copy Pitch / Margins", "📋 Kopiuj podziałkę / marginesy"),
            ["swmacro.builtin.sheetmetal.name"] = ("Листовий метал: заміна товщини та радіуса", "Sheet Metal: Replace Thickness & Radius", "Blachy: zmiana grubości i promienia"),
            ["swmacro.builtin.sheetmetal.desc"] = ("Знаходить елемент SheetMetal у деталях (.SLDPRT) та масово замінює товщину листа й радіус згину.", "Finds SheetMetal feature in parts (.SLDPRT) and batch-replaces sheet thickness & bend radius.", "Znajduje operację SheetMetal w częściach i masowo zmienia grubość oraz promień."),
            ["swmacro.sheetmetal.filter"] = ("Лише якщо поточна S (мм):", "Only if current S (mm):", "Tylko gdy obecna S (mm):"),
            ["swmacro.sheetmetal.newthick"] = ("Нова товщина S (мм):", "New thickness S (mm):", "Nowa grubość S (mm):"),
            ["swmacro.sheetmetal.newradius"] = ("Новий радіус R (мм):", "New bend radius R (mm):", "Nowy promień R (mm):"),
            ["swmacro.sheetmetal.err_empty"] = ("Вкажіть нову товщину або радіус згину.", "Specify new thickness or bend radius.", "Podaj nową grubość lub promień gięcia."),
            ["swmacro.sheetmetal.err_nofeat"] = ("У деталі не знайдено елемент SheetMetal (або товщина не відповідає фільтру).", "No matching SheetMetal feature found in part.", "Nie znaleziono operacji SheetMetal w części."),
            ["gear.lbl.chain"] = ("Ланцюг (ГОСТ / ISO 606):", "Roller chain (ISO 606):", "Łańcuch rolkowy (ISO 606):"),
            ["gear.lbl.center"] = ("Бажана міжосьова C (мм):", "Target center C (mm):", "Odległość osi C (mm):"),
            ["gear.warn.undercut"] = ("⚠ z < 17: можливе підрізання ніжки зуба (потрібне зміщення x > 0)", "⚠ z < 17: tooth undercut risk (add profile shift x > 0)", "⚠ z < 17: ryzyko podcięcia zęba"),

            // Seal Length L Calculator
            ["win.seal.title"] = ("Розрахунок довжини ущільнення L", "Seal / Gasket Length L Calculator", "Kalkulator długości uszczelki L"),
            ["seal.inputs"] = ("Геометрія контуру", "Contour Geometry", "Geometria obwodu"),
            ["seal.mode"] = ("Який контур задано розмірами W × H та R:", "Dimensions W × H & R refer to:", "Wymiary W × H oraz R dotyczą:"),
            ["seal.mode.outer"] = ("Зовнішній контур (як на ескізі)", "Outer contour", "Obwód zewnętrzny"),
            ["seal.mode.center"] = ("Середня лінія профілю", "Centerline", "Linia środkowa"),
            ["seal.mode.inner"] = ("Внутрішній контур", "Inner contour", "Obwód wewnętrzny"),
            ["seal.width_b"] = ("Ширина b (мм):", "Width b (mm):", "Szerokość b (mm):"),
            ["seal.radii"] = ("Радіуси кутів R (мм):", "Corner radii R (mm):", "Promienie naroży R (mm):"),
            ["seal.copy_r1"] = ("Усі = R₁", "All = R₁", "Wszystkie = R₁"),
            ["seal.reserve_pct"] = ("Запас (%):", "Reserve (%):", "Zapas (%):"),
            ["seal.extra_mm"] = ("На стик (мм):", "Joint extra (mm):", "Naddatek na styk (mm):"),
            ["seal.result"] = ("Результат довжини L", "Calculated Length L", "Obliczona długość L"),
            ["home.card.macros.desc"] = ("Пакетна зміна властивостей, перенумерація, експорт, запуск та встановлення .swp макросів", "Batch custom properties, renumbering, export, run & install .swp macros", "Masowa zmiana właściwości, numeracja, eksport i instalacja makr .swp"),
            ["win.swmacro.title"] = ("SolidWorks: Пакетні макроси та властивості", "SolidWorks: Batch Macros & Properties", "SolidWorks: Makra seryjne i właściwości"),
            ["win.swsync.title"] = ("SolidWorks: Конфігурації та властивості люків", "SolidWorks: Hatch Configurations & Properties", "SolidWorks: Konfiguracje i właściwości włazów"),
            ["btn.swsync"] = ("📐 У SolidWorks…", "📐 To SolidWorks…", "📐 Do SolidWorks…"),
            ["swsync.model_hdr"] = ("Цільова модель SolidWorks (.SLDPRT / .SLDASM):", "Target SolidWorks model (.SLDPRT / .SLDASM):", "Docelowy model SolidWorks (.SLDPRT / .SLDASM):"),
            ["swsync.take_active"] = ("📐 Активний у SW", "📐 Active in SW", "📐 Aktywny w SW"),
            ["swsync.read_configs"] = ("🔄 Зчитати конфігурації", "🔄 Read Configs", "🔄 Wczytaj konfiguracje"),
            ["swsync.name_tpl"] = ("Шаблон назви:", "Name template:", "Szablon nazwy:"),
            ["swsync.apply_tpl"] = ("Застосувати шаблон", "Apply Template", "Zastosuj szablon"),
            ["swsync.map_hdr"] = ("Властивості конфігурації та (опційно) розміри моделі:", "Configuration properties & (optional) model dimensions:", "Właściwości konfiguracji i (opcjonalnie) wymiary:"),
            ["swsync.props_sub"] = ("Назви властивостей у SolidWorks (залиште порожнім, щоб не писати):", "SolidWorks property names (leave blank to skip):", "Nazwy właściwości w SolidWorks (puste = pomiń):"),
            ["swsync.dims_sub"] = ("Імена розмірів SW (опційно, для автозміни геометрії):", "SW dimension names (optional, drives geometry):", "Nazwy wymiarów SW (opcjonalnie):"),
            ["swsync.col.existing"] = ("Існуюча (перейменувати)", "Existing (to rename)", "Istniejąca (zmień nazwę)"),
            ["swsync.col.target"] = ("Нова назва конфігурації", "Target Configuration Name", "Docelowa nazwa konfiguracji"),
            ["swsync.col.size"] = ("Короб (Ш×В×Г)", "Box (W×H×D)", "Skrzynka (Sz×W×G)"),
            ["swsync.run"] = ("▶ Створити / Оновити в SW", "▶ Create / Update in SW", "▶ Utwórz / Zaktualizuj w SW"),
            ["swsync.configs_loaded"] = ("Зчитано конфігурацій із моделі: {0}", "Loaded {0} configuration(s) from model.", "Wczytano konfiguracji: {0}"),
            ["swsync.err.nomodel"] = ("Вкажіть існуючий файл .SLDPRT або .SLDASM.", "Select an existing .SLDPRT or .SLDASM file.", "Wybierz istniejący plik .SLDPRT lub .SLDASM."),
            ["swsync.done"] = ("Оброблено конфігурацій: {0} з {1}", "Processed configurations: {0} of {1}", "Przetworzono konfiguracji: {0} z {1}"),
            ["common.browse"] = ("Огляд…", "Browse…", "Przeglądaj…"),
            ["common.cancel"] = ("Скасувати", "Cancel", "Anuluj"),
            ["swmacro.lib.header"] = ("Бібліотека макросів і задач", "Macro & Task Library", "Biblioteka makr i zadań"),
            ["swmacro.lib.search.tip"] = ("Пошук за назвою або категорією", "Search by name or category", "Szukaj wg nazwy lub kategorii"),
            ["swmacro.lib.install"] = ("➕ Встановити…", "➕ Install…", "➕ Zainstaluj…"),
            ["swmacro.lib.delete"] = ("🗑 Видалити", "🗑 Delete", "🗑 Usuń"),
            ["swmacro.lib.openfolder"] = ("📂 Папка", "📂 Folder", "📂 Folder"),
            ["swmacro.badge.builtin"] = ("Вбудований", "Built-in", "Wbudowane"),
            ["swmacro.cat.properties"] = ("Властивості", "Properties", "Właściwości"),
            ["swmacro.cat.general"] = ("Загальні", "General", "Ogólne"),
            ["swmacro.cat.view"] = ("Вигляд", "View", "Widok"),
            ["swmacro.cat.export"] = ("Експорт та Друк", "Export & Print", "Eksport i Druk"),
            ["swmacro.cat.drawings"] = ("Креслення", "Drawings", "Rysunki"),

            // 8 new batch macro tasks
            ["swmacro.builtin.sheetfmt.name"] = ("Заміна форматки креслення (.slddrt)", "Replace Drawing Sheet Format (.slddrt)", "Zmiana formatu arkusza (.slddrt)"),
            ["swmacro.builtin.sheetfmt.desc"] = ("Масово оновлює рамку та основний напис (.slddrt) на аркушах креслень зі збереженням масштабу і формату.", "Batch replaces sheet format (.slddrt) across drawings while preserving paper size and scale.", "Masowo aktualizuje formatkę (.slddrt) na arkuszach rysunków z zachowaniem skali."),
            ["swmacro.sheetfmt.file"] = ("Файл форматки (.slddrt):", "Sheet format (.slddrt):", "Plik formatki (.slddrt):"),
            ["swmacro.sheetfmt.allsheets"] = ("Застосувати до всіх аркушів креслення", "Apply to all sheets in drawing", "Zastosuj do wszystkich arkuszy"),
            ["swmacro.sheetfmt.err_notpl"] = ("Оберіть існуючий файл форматки .slddrt.", "Select an existing .slddrt sheet format file.", "Wybierz istniejący plik formatki .slddrt."),

            ["swmacro.builtin.findnotes.name"] = ("Пошук і заміна тексту в примітках", "Find & Replace Text in Notes", "Znajdź i zamień tekst w notatkach"),
            ["swmacro.builtin.findnotes.desc"] = ("Шукає та замінює текст у примітках, технічних вимогах і штампах на всіх аркушах креслень.", "Finds and replaces text in drawing annotations, notes, and title blocks across all sheets.", "Wyszukuje i zamienia tekst w notatkach i tabelkach na wszystkich arkuszach."),
            ["swmacro.findnotes.find"] = ("Знайти текст:", "Find text:", "Znajdź tekst:"),
            ["swmacro.findnotes.replace"] = ("Замінити на:", "Replace with:", "Zamień na:"),
            ["swmacro.findnotes.matchcase"] = ("Враховувати регістр", "Match case", "Uwzględniaj wielkość liter"),
            ["swmacro.findnotes.includefmt"] = ("Шукати також у форматі аркуша (штампі)", "Also search inside sheet format (title block)", "Szukaj też w formatce (tabelce)"),
            ["swmacro.findnotes.err_empty"] = ("Введіть текст для пошуку.", "Enter text to find.", "Wpisz tekst do wyszukania."),

            ["swmacro.builtin.hideent.name"] = ("Приховати ескізи, площини та осі", "Hide Sketches, Planes & Axes", "Ukryj szkice, płaszczyzny i osie"),
            ["swmacro.builtin.hideent.desc"] = ("Приховує допоміжну геометрію та ескізи в деталях і збірках для чистого вигляду перед здачею.", "Hides reference geometry and sketches in parts and assemblies for clean models.", "Ukrywa geometrię odniesienia i szkice w częściach oraz złożeniach."),
            ["swmacro.hideent.sketches"] = ("Приховати ескізи", "Hide sketches", "Ukryj szkice"),
            ["swmacro.hideent.planes"] = ("Приховати площини", "Hide planes", "Ukryj płaszczyzny"),
            ["swmacro.hideent.axes"] = ("Приховати осі, точки, СК", "Hide axes, points & coord. systems", "Ukryj osie, punkty i układy"),

            ["swmacro.builtin.imgqual.name"] = ("Оптимізація якості зображення", "Optimize Image Quality", "Optymalizacja jakości obrazu"),
            ["swmacro.builtin.imgqual.desc"] = ("Знижує деталізацію сітки відображення та вимикає збереження теселяції — зменшує розмір файлів і прискорює великі збірки.", "Lowers shaded/wireframe mesh quality and disables saved tessellation to shrink files and speed up large assemblies.", "Obniża gęstość siatki wyświetlania i wyłącza zapis teselacji, przyspieszając duże złożenia."),
            ["swmacro.imgqual.level"] = ("Рівень якості:", "Quality level:", "Poziom jakości:"),
            ["swmacro.imgqual.fast"] = ("Швидкий / чернетка (для великих збірок)", "Fast / draft (best for large assemblies)", "Szybki / roboczy (dla dużych złożeń)"),
            ["swmacro.imgqual.balanced"] = ("Збалансований (середній)", "Balanced (medium)", "Zrównoważony (średni)"),
            ["swmacro.imgqual.high"] = ("Високий (для презентацій)", "High (for presentation)", "Wysoki (do prezentacji)"),
            ["swmacro.imgqual.notess"] = ("Не зберігати теселяцію у файлі деталі (менший розмір)", "Disable saving tessellation with part (smaller files)", "Nie zapisuj teselacji w pliku części"),

            ["swmacro.builtin.massbbox.name"] = ("Запис маси та габаритів у властивості", "Write Mass & Bounding Box Properties", "Zapis masy i gabarytów do właściwości"),
            ["swmacro.builtin.massbbox.desc"] = ("Записує масу (формулою або числом) та габарити заготовки (L×W×H) у користувацькі властивості моделі.", "Writes mass (expression or numeric kg) and overall bounding box dimensions (L×W×H) into custom properties.", "Zapisuje masę oraz wymiary gabarytowe (L×W×H) we właściwościach modelu."),
            ["swmacro.massbbox.mass"] = ("Маса:", "Mass:", "Masa:"),
            ["swmacro.massbbox.formula"] = ("Формулою (\"SW-Mass\")", "As expression (\"SW-Mass\")", "Jako formuła (\"SW-Mass\")"),
            ["swmacro.massbbox.bbox"] = ("Габарити:", "Bounding box:", "Gabaryty:"),
            ["swmacro.massbbox.sepdims"] = ("Також окремі поля:", "Also separate fields:", "Również osobne pola:"),

            ["swmacro.builtin.mates.name"] = ("Фіксація / очищення прив'язок збірки", "Assembly Mates & Fix / Float Tool", "Wiązania złożenia (Fix / Float / Błędne)"),
            ["swmacro.builtin.mates.desc"] = ("Фіксує або звільняє компоненти верхнього рівня, або видаляє пошкоджені/підвішені прив'язки у збірці.", "Fixes or floats top-level components, or removes broken/dangling mates in assemblies.", "Utwierdza/uwalnia komponenty lub usuwa uszkodzone wiązania w złożeniu."),
            ["swmacro.mates.mode"] = ("Дія:", "Action:", "Akcja:"),
            ["swmacro.mates.fix"] = ("Зафіксувати всі компоненти (Fix All)", "Fix all components", "Utwierdź wszystkie komponenty (Fix)"),
            ["swmacro.mates.float"] = ("Звільнити всі компоненти (Float All)", "Float all components", "Uwolnij wszystkie komponenty (Float)"),
            ["swmacro.mates.delbroken"] = ("Видалити прив'язки з помилками", "Delete broken / error mates", "Usuń błędne wiązania"),

            ["swmacro.builtin.compcount.name"] = ("Підрахунок компонентів збірки (BOM)", "Assembly Component Count (BOM)", "Zliczanie komponentów złożenia (BOM)"),
            ["swmacro.builtin.compcount.desc"] = ("Підраховує унікальні деталі з урахуванням конфігурацій (пропускаючи погашені), виводить у лог та зберігає CSV-таблицю.", "Counts unique components per configuration (skipping suppressed items), logs summary, and exports CSV BOM.", "Zlicza unikalne części wg konfiguracji (z pominięciem wygaszonych) i eksportuje CSV."),
            ["swmacro.compcount.csv"] = ("Зберегти CSV (опційно):", "Save CSV (optional):", "Zapisz CSV (opcjonalnie):"),
            ["swmacro.compcount.subasm"] = ("Включати підзбірки (.SLDASM) у підрахунок", "Include subassemblies (.SLDASM) in count", "Uwzględnij podzłożenia (.SLDASM)"),

            ["swmacro.builtin.emptyfolders.name"] = ("Очищення порожніх папок", "Delete Empty Folders", "Usuwanie pustych folderów"),
            ["swmacro.builtin.emptyfolders.desc"] = ("Рекурсивно знаходить і видаляє порожні підпапки в проєкті (працює без запуску SolidWorks).", "Recursively finds and deletes empty subfolders in a project tree (works without SolidWorks).", "Rekurencyjnie znajduje i usuwa puste podfoldery w projekcie (bez SolidWorks)."),
            ["swmacro.emptyfolders.folder"] = ("Коренева папка:", "Root folder:", "Folder główny:"),
            ["swmacro.emptyfolders.ignoretemp"] = ("Ігнорувати/видаляти тимчасові ~$ файли SW", "Ignore/clean SolidWorks ~$ temp files", "Ignoruj/usuwaj pliki tymczasowe ~$ SW"),
            ["swmacro.emptyfolders.preview"] = ("Лише перевірка (без видалення)", "Preview only (do not delete)", "Tylko podgląd (bez usuwania)"),

            // Built-in: Insert Sketch Block (.SLDBLK) at Face Center
            ["swmacro.builtin.blockcenter.name"] = ("Вставити блок (.SLDBLK) у центр грані", "Insert Sketch Block (.SLDBLK) at Face Center", "Wstaw blok (.SLDBLK) w środek ściany"),
            ["swmacro.builtin.blockcenter.desc"] = ("Вставляє .SLDBLK точно в геометричний центр виділеної плоскої грані (або активного ескізу) через ModelToSketchTransform, лікує точку вставки блоку по центру його геометрії та фіксує блок. Працює напряму в активному SW + експорт VBA.", "Inserts a .SLDBLK at the geometric center of the selected planar face (or active sketch) via ModelToSketchTransform, heals the block's insertion point to its geometry center, and locks it. Runs live in active SW + VBA export.", "Wstawia blok .SLDBLK dokładnie w środek wybranej płaskiej ściany (lub aktywnego szkicu), centruje punkt wstawienia bloku i blokuje go (sgFIXED). Działa na żywo w SW + eksport VBA."),
            ["swmacro.block.file"] = ("Файл блоку (.SLDBLK):", "Block file (.SLDBLK):", "Plik bloku (.SLDBLK):"),
            ["swmacro.block.file.tip"] = ("Якщо залишити порожнім — при запуску відкриється вікно вибору файлу .SLDBLK", "Leave empty to choose a .SLDBLK file when running", "Pozostaw puste, aby wybrać plik .SLDBLK przy uruchomieniu"),
            ["swmacro.block.scale"] = ("Масштаб:", "Scale:", "Skala:"),
            ["swmacro.block.angle"] = ("Кут (°):", "Angle (°):", "Kąt (°):"),
            ["swmacro.block.heal"] = ("Лікувати точку вставки блоку (по центру геометрії)", "Heal block insertion point (center of geometry)", "Wycentruj punkt wstawienia bloku (środek geometrii)"),
            ["swmacro.block.savehealed"] = ("Перезапис .SLDBLK:", "Overwrite .SLDBLK:", "Nadpisz .SLDBLK:"),
            ["swmacro.block.savehealed.no"] = ("Не перезаписувати вихідний файл", "Do not overwrite original file", "Nie nadpisuj pliku źródłowego"),
            ["swmacro.block.savehealed.ask"] = ("Запитати після вставки (якщо результат влаштовує)", "Ask after insert (if result looks good)", "Zapytaj po wstawieniu (jeśli wynik jest OK)"),
            ["swmacro.block.savehealed.auto"] = ("Перезаписувати .SLDBLK автоматично", "Overwrite .SLDBLK automatically", "Nadpisuj .SLDBLK automatycznie"),
            ["swmacro.block.confirm_overwrite"] = ("Точку вставки блоку «{0}» вилікувано по центру геометрії (зсув ΔX={1:0.##} мм, ΔY={2:0.##} мм).\nПеревірте результат у SOLIDWORKS.\n\nПерезаписати вихідний файл .SLDBLK виправленою версією?\n{3}", "Block \"{0}\" insertion point was centered (shift ΔX={1:0.##} mm, ΔY={2:0.##} mm).\nCheck the result in SOLIDWORKS.\n\nOverwrite the original .SLDBLK file with the healed version?\n{3}", "Punkt wstawienia bloku \"{0}\" wycentrowano (przesunięcie ΔX={1:0.##} mm, ΔY={2:0.##} mm).\nSprawdź wynik w SOLIDWORKS.\n\nNadpisać oryginalny plik .SLDBLK poprawioną wersją?\n{3}"),
            ["swmacro.block.lock"] = ("Зафіксувати центр і блок (sgFIXED)", "Fix center point & block (sgFIXED)", "Zablokuj środek i blok (sgFIXED)"),
            ["swmacro.block.link"] = ("Зв’язати з файлом", "Link to file", "Połącz z plikiem"),
            ["swmacro.block.copyvba"] = ("📋 Копіювати VBA-макрос", "📋 Copy VBA Macro", "📋 Kopiuj makro VBA"),
            ["swmacro.block.savevba"] = ("💾 Зберегти .bas (VBA)", "💾 Save .bas (VBA)", "💾 Zapisz .bas (VBA)"),
            ["swmacro.block.vbacopied"] = ("Код VBA-макроса скопійовано у буфер обміну (вставте в новий макрос SOLIDWORKS: Інструменти → Макрос → Створити).", "VBA macro code copied to clipboard (paste into a new SOLIDWORKS macro: Tools → Macro → New).", "Kod makra VBA skopiowano do schowka (wklej do nowego makra SOLIDWORKS)."),
            ["swmacro.block.vbasaved"] = ("VBA-модуль збережено: {0}\nІмпортуйте його в редакторі макросів SOLIDWORKS (File → Import File).", "VBA module saved: {0}\nImport it in the SOLIDWORKS macro editor (File → Import File).", "Zapisano moduł VBA: {0}\nZaimportuj w edytorze makr SOLIDWORKS."),
            ["swmacro.block.err.nofile"] = ("Оберіть існуючий файл ескізного блоку (.SLDBLK).", "Select an existing sketch block file (.SLDBLK).", "Wybierz istniejący plik bloku szkicu (.SLDBLK)."),
            ["swmacro.block.err.nosw"] = ("Запущений SOLIDWORKS не знайдено. Відкрийте SOLIDWORKS та модель перед запуском.", "Running SOLIDWORKS instance not found. Open SOLIDWORKS and a model first.", "Nie znaleziono uruchomionego SOLIDWORKS. Otwórz SOLIDWORKS i model."),
            ["swmacro.block.err.nodoc"] = ("У SOLIDWORKS немає відкритого документа.", "No active document is open in SOLIDWORKS.", "Brak otwartego dokumentu w SOLIDWORKS."),
            ["swmacro.block.err.notplanar"] = ("Виділена грань не є плоскою. Оберіть плоску грань.", "Selected face is not planar. Please select a planar face.", "Wybrana ściana nie jest płaska. Wybierz płaską ścianę."),
            ["swmacro.block.err.context"] = ("Виділіть плоску грань або перейдіть у режим редагування 2D-ескізу в SOLIDWORKS.", "Select a planar face or enter 2D sketch edit mode in SOLIDWORKS first.", "Wybierz płaską ścianę lub wejdź w edycję szkicu 2D w SOLIDWORKS."),
            ["swmacro.block.err.opensketch"] = ("Не вдалося відкрити ескіз на виділеній грані.", "Could not start a sketch on the selected face.", "Nie udało się otworzyć szkicu na wybranej ścianie."),
            ["swmacro.block.err.insert"] = ("SOLIDWORKS не зміг вставити блок із вибраного файлу .SLDBLK.", "SOLIDWORKS failed to insert the block from the selected .SLDBLK file.", "SOLIDWORKS nie mógł wstawić bloku z wybranego pliku .SLDBLK."),

            // External Macro Exposed Parameters UI
            ["swmacro.ext.patchswb"] = ("Автопідстановка Const у .swb перед запуском", "Auto-override Const values in .swb before run", "Automatycznie podmieniaj Const w .swb przed uruchomieniem"),
            ["swmacro.ext.params.hdr"] = ("Параметри макросу (UI):", "Macro Parameters (UI):", "Parametry makra (UI):"),
            ["swmacro.ext.params.add"] = ("➕ Параметр", "➕ Add Param", "➕ Parametr"),
            ["swmacro.ext.params.browseval"] = ("📂 Файл/папка…", "📂 Pick Path…", "📂 Wybierz ścieżkę…"),
            ["swmacro.ext.params.scan"] = ("🔍 Сканувати Const", "🔍 Scan Consts", "🔍 Skanuj Const"),
            ["swmacro.ext.params.copyvba"] = ("📋 VBA-хелпер TA_GetParam", "📋 VBA Helper TA_GetParam", "📋 Helper VBA TA_GetParam"),
            ["swmacro.ext.col.name"] = ("Назва (Ключ / Const)", "Name (Key / Const)", "Nazwa (Klucz / Const)"),
            ["swmacro.ext.col.type"] = ("Тип", "Type", "Typ"),
            ["swmacro.ext.col.value"] = ("Значення", "Value", "Wartość"),
            ["swmacro.ext.col.desc"] = ("Опис / Підказка", "Description / Hint", "Opis / Podpowiedź"),
            ["swmacro.ext.type.text"] = ("Текст", "Text", "Tekst"),
            ["swmacro.ext.type.number"] = ("Число", "Number", "Liczba"),
            ["swmacro.ext.type.bool"] = ("Так / Ні", "Yes / No", "Tak / Nie"),
            ["swmacro.ext.type.file"] = ("Файл", "File Path", "Plik"),
            ["swmacro.ext.type.folder"] = ("Папка", "Folder Path", "Folder"),
            ["swmacro.ext.params.hint"] = ("Перед запуском усі параметри записуються в %AppData%\\ToolArmory\\Macros\\active_params.ini (читайте у VBA через TA_GetParam), а для .swb значення Const підставляються автоматично.", "Before running, all parameters are written to %AppData%\\ToolArmory\\Macros\\active_params.ini (read in VBA via TA_GetParam), and .swb Const values are overridden automatically.", "Przed uruchomieniem wszystkie parametry trafiają do active_params.ini (odczyt w VBA przez TA_GetParam), a w plikach .swb stałe Const są podmieniane automatycznie."),
            ["swmacro.ext.params.selectrow"] = ("Оберіть рядок параметра в таблиці, щоб підставити шлях.", "Select a parameter row in the table first.", "Wybierz najpierw wiersz parametru w tabeli."),
            ["swmacro.ext.params.scannone"] = ("Оголошень Const у файлі не знайдено. Ви можете додати параметри вручну кнопкою «➕ Параметр».", "No Const declarations found in the file. You can add parameters manually via \"➕ Add Param\".", "Nie znaleziono deklaracji Const w pliku. Możesz dodać parametry ręcznie."),
            ["swmacro.ext.params.scandone"] = ("Знайдено параметрів у файлі: {0} (додано нових: {1}).", "Found {0} parameter(s) in file (added {1} new).", "Znaleziono parametrów w pliku: {0} (dodano nowych: {1})."),
            ["swmacro.ext.params.vbacopied"] = ("Функцію TA_GetParam скопійовано у буфер обміну — вставте її у ваш .swp/.swb макрос для читання параметрів із UI ToolArmory.", "TA_GetParam helper copied to clipboard — paste it into your .swp/.swb macro to read UI parameters from ToolArmory.", "Funkcja TA_GetParam skopiowana do schowka — wklej ją do makra .swp/.swb."),
            ["swmacro.builtin.props.name"] = ("Пакетна зміна властивостей", "Batch Custom Properties", "Masowa zmiana właściwości"),
            ["swmacro.builtin.props.desc"] = ("Масове додавання, оновлення, перейменування або видалення властивостей (Загальні та Конфігурації) для обраних файлів.", "Bulk add, update, rename, or delete custom properties (Document & Configurations) across selected files.", "Masowe dodawanie, aktualizacja, zmiana nazwy lub usuwanie właściwości (Dokument i Konfiguracje)."),
            ["swmacro.builtin.rebuild.name"] = ("Перебудова та збереження (Ctrl+Q)", "Force Rebuild & Save", "Przebuduj i zapisz (Ctrl+Q)"),
            ["swmacro.builtin.rebuild.desc"] = ("Виконує примусову перебудову (ForceRebuild3) та зберігає кожен обраний документ.", "Runs ForceRebuild3 and saves each selected SolidWorks document.", "Wykonuje pełną przebudowę (ForceRebuild3) i zapisuje wybrane pliki."),
            ["swmacro.builtin.isozoom.name"] = ("Ізометрія + Вписати в екран", "Isometric + Zoom to Fit", "Izometria + Dopasuj do ekranu"),
            ["swmacro.builtin.isozoom.desc"] = ("Перемикає модель у стандартну ізометрію, центрує її (Zoom to Fit) і зберігає для красивих прев'ю.", "Switches the model to Isometric view, zooms to fit, and saves for clean thumbnails.", "Ustawia widok izometryczny, dopasowuje do ekranu i zapisuje."),
            ["swmacro.builtin.export.name"] = ("Пакетний експорт PDF / STEP / IGES", "Batch Export PDF / STEP / IGES", "Eksport seryjny PDF / STEP / IGES"),
            ["swmacro.builtin.export.desc"] = ("Експортує креслення у PDF або деталі/збірки у STEP / IGES у вказану папку.", "Exports drawings to PDF or parts/assemblies to STEP / IGES into the target folder.", "Eksportuje rysunki do PDF lub części/złożenia do STEP / IGES."),
            ["swmacro.builtin.print.name"] = ("Друк креслень конвеєром", "Batch Print Drawings", "Druk seryjny rysunków"),
            ["swmacro.builtin.print.desc"] = ("Відкриває спеціалізований конвеєр друку з пресетами принтерів, лотками та PDF.", "Opens the dedicated batch print pipeline with printer presets, paper trays, and PDF.", "Otwiera dedykowany moduł druku seryjnego z presetami i PDF."),
            ["swmacro.builtin.dxf.name"] = ("Експорт DXF (розгортки)", "Batch DXF Export (Sheet Metal)", "Eksport DXF (rozwinięcia blach)"),
            ["swmacro.builtin.dxf.desc"] = ("Відкриває спеціалізований експортер розгорток листового металу в DXF.", "Opens the dedicated Sheet Metal flat-pattern DXF exporter.", "Otwiera dedykowany eksporter rozwinięć blach do DXF."),
            ["swmacro.props.add"] = ("➕ Додати правило", "➕ Add Rule", "➕ Dodaj regułę"),
            ["swmacro.props.remove"] = ("Видалити рядок", "Remove Row", "Usuń wiersz"),
            ["swmacro.props.readsample"] = ("📥 Зчитати з файлу", "📥 Read from File", "📥 Wczytaj z pliku"),
            ["swmacro.props.presets"] = ("Швидко:", "Quick:", "Szybko:"),
            ["swmacro.props.col.action"] = ("Дія", "Action", "Akcja"),
            ["swmacro.props.col.scope"] = ("Область", "Scope", "Zakres"),
            ["swmacro.props.col.name"] = ("Назва властивості", "Property Name", "Nazwa właściwości"),
            ["swmacro.props.col.value"] = ("Значення / Нова назва", "Value / New Name", "Wartość / Nowa nazwa"),
            ["swmacro.props.hint"] = ("Підказка: доступні змінні {FileName}, {FileNameExt}, {Folder}, {Date}, а також вирази SolidWorks на зразок \"SW-Material\", \"SW-Mass\", $PRP:\"...\".", "Tip: supports {FileName}, {FileNameExt}, {Folder}, {Date}, and SolidWorks expressions like \"SW-Material\", \"SW-Mass\", $PRP:\"...\".", "Wskazówka: obsługuje {FileName}, {FileNameExt}, {Folder}, {Date} oraz wyrażenia SolidWorks."),
            ["swmacro.props.preset.lbl"] = ("Пресет:", "Preset:", "Preset:"),
            ["swmacro.props.preset.tip"] = ("Оберіть пресет зі списку або введіть нову назву та натисніть «Зберегти»", "Pick a saved preset or type a new name and click Save", "Wybierz preset z listy lub wpisz nową nazwę i kliknij Zapisz"),
            ["swmacro.props.preset.apply"] = ("▶ Застосувати", "▶ Apply", "▶ Zastosuj"),
            ["swmacro.props.preset.save"] = ("💾 Зберегти", "💾 Save", "💾 Zapisz"),
            ["swmacro.props.preset.del"] = ("Видалити користувацький пресет", "Delete custom preset", "Usuń własny preset"),
            ["swmacro.props.preset.eskd"] = ("Базовий ЄСКД / ISO (повний штамп)", "Standard Title Block (Full)", "Podstawowy (pełna tabelka)"),
            ["swmacro.props.preset.matmass"] = ("Лише Матеріал + Маса (SW-формули)", "Material + Mass only (SW formulas)", "Tylko Materiał + Masa (formuły SW)"),
            ["swmacro.props.preset.codedate"] = ("Позначення + Найменування + Дата", "Part Code + Description + Date", "Oznaczenie + Nazwa + Data"),
            ["swmacro.props.preset.noname"] = ("Введіть назву пресету в полі вибору.", "Enter a preset name in the preset box first.", "Wpisz nazwę presetu."),
            ["swmacro.props.preset.saved"] = ("Пресет «{0}» збережено ({1} правил).", "Preset \"{0}\" saved ({1} rule(s)).", "Preset \"{0}\" zapisany ({1} reguł)."),
            ["swmacro.props.preset.cantdel"] = ("Вбудовані пресети не можна видалити — оберіть власний збережений пресет.", "Built-in presets cannot be deleted — select a custom saved preset.", "Wbudowanych presetów nie można usunąć — wybierz własny preset."),
            ["swmacro.props.json.export"] = ("📤 JSON…", "📤 JSON…", "📤 JSON…"),
            ["swmacro.props.json.import"] = ("📥 JSON…", "📥 JSON…", "📥 JSON…"),
            ["swmacro.props.json.filter"] = ("Пресети властивостей ToolArmory (*.taprops.json)|*.taprops.json|JSON (*.json)|*.json", "ToolArmory Property Presets (*.taprops.json)|*.taprops.json|JSON (*.json)|*.json", "Presety właściwości ToolArmory (*.taprops.json)|*.taprops.json|JSON (*.json)|*.json"),
            ["swmacro.props.json.exported"] = ("Експортовано правил: {0}.\nФайл: {1}", "Exported {0} rule(s).\nFile: {1}", "Wyeksportowano reguł: {0}.\nPlik: {1}"),
            ["swmacro.props.json.imported"] = ("Завантажено «{0}» ({1} правил).\n\nТакож зберегти цей набір у ваш список пресетів?", "Loaded \"{0}\" ({1} rule(s)).\n\nAlso save this set into your presets list?", "Wczytano \"{0}\" ({1} reguł).\n\nZapisać również na liście presetów?"),
            ["swmacro.block.preset.lbl"] = ("Улюблений блок:", "Favorite block:", "Ulubiony blok:"),
            ["swmacro.presets.json.exported"] = ("Експортовано пресетів: {0}.\nФайл: {1}", "Exported {0} preset(s).\nFile: {1}", "Wyeksportowano presetów: {0}.\nPlik: {1}"),
            ["swmacro.presets.json.imported"] = ("Імпортовано та збережено пресетів: {0}.", "Imported and saved {0} preset(s).", "Zaimportowano i zapisano presetów: {0}."),
            ["swmacro.props.empty"] = ("У вибраному файлі не знайдено користувацьких властивостей.", "No custom properties found in the selected file.", "Nie znaleziono właściwości niestandardowych w pliku."),
            ["swmacro.action.set"] = ("Встановити / Додати", "Set / Add", "Ustaw / Dodaj"),
            ["swmacro.action.delete"] = ("Видалити", "Delete", "Usuń"),
            ["swmacro.action.rename"] = ("Перейменувати", "Rename", "Zmień nazwę"),
            ["swmacro.scope.custom"] = ("Загальні (Custom)", "Custom (Document)", "Ogólne (Dokument)"),
            ["swmacro.scope.configs"] = ("Всі конфігурації", "All Configurations", "Wszystkie konfiguracje"),
            ["swmacro.scope.both"] = ("Обидва (Загальні + Конф.)", "Both (Custom + Configs)", "Oba (Ogólne + Konf.)"),
            ["swmacro.export.format"] = ("Формат:", "Format:", "Format:"),
            ["swmacro.export.folder"] = ("Папка виводу:", "Output folder:", "Folder wyjściowy:"),
            ["swmacro.export.overwrite"] = ("Перезаписувати існуючі", "Overwrite existing", "Nadpisuj istniejące"),
            ["swmacro.queue.header"] = ("Черга файлів", "File Queue", "Kolejka plików"),
            ["swmacro.queue.addfiles"] = ("📄 Файли…", "📄 Files…", "📄 Pliki…"),
            ["swmacro.queue.addfolder"] = ("📁 Папка…", "📁 Folder…", "📁 Folder…"),
            ["swmacro.queue.fromasm"] = ("🧩 З активної збірки", "🧩 From Active Assembly", "🧩 Z aktywnego złożenia"),
            ["swmacro.queue.fromopen"] = ("📐 Відкриті в SW", "📐 Open in SW", "📐 Otwarte w SW"),
            ["swmacro.queue.selectall"] = ("☑ Всі", "☑ All", "☑ Wszystkie"),
            ["swmacro.queue.selectnone"] = ("☐ Зняти", "☐ None", "☐ Odznacz"),
            ["swmacro.queue.removeselected"] = ("Видалити", "Remove", "Usuń"),
            ["swmacro.queue.clear"] = ("Очистити", "Clear", "Wyczyść"),
            ["swmacro.queue.col.type"] = ("Тип", "Type", "Typ"),
            ["swmacro.queue.col.file"] = ("Файл", "File", "Plik"),
            ["swmacro.queue.col.folder"] = ("Папка", "Folder", "Folder"),
            ["swmacro.queue.col.status"] = ("Статус", "Status", "Status"),
            ["swmacro.run.start"] = ("▶ Виконати пакет", "▶ Run Batch", "▶ Uruchom pakiet"),
            ["swmacro.run.stop"] = ("⏹ Стоп", "⏹ Stop", "⏹ Stop"),
            ["swmacro.run.summary"] = ("Готово: {0} успішно, {1} пропущено, {2} помилок", "Done: {0} succeeded, {1} skipped, {2} failed", "Gotowe: {0} ok, {1} pominięto, {2} błędów"),
            ["swmacro.opt.launch"] = ("Запустити SolidWorks", "Launch SolidWorks", "Uruchom SolidWorks"),
            ["swmacro.opt.save"] = ("Зберігати файли", "Save modified files", "Zapisuj zmodyfikowane"),
            ["swmacro.opt.close"] = ("Закривати відкриті файли", "Close opened files", "Zamykaj otwarte pliki"),
            ["swmacro.status.pending"] = ("Очікує", "Pending", "Oczekuje"),
            ["swmacro.status.running"] = ("Обробка…", "Running…", "Przetwarzanie…"),
            ["swmacro.status.ok"] = ("Успішно", "Succeeded", "Sukces"),
            ["swmacro.status.skipped"] = ("Пропущено (тип)", "Skipped (type)", "Pominięto (typ)"),
            ["swmacro.status.notfound"] = ("Файл не знайдено", "File not found", "Nie znaleziono pliku"),
            ["swmacro.status.error"] = ("Помилка", "Error", "Błąd"),
            ["swmacro.log.connected"] = ("Підключено до SolidWorks.", "Connected to SolidWorks.", "Połączono z SolidWorks."),
            ["swmacro.confirm.delete"] = ("Видалити встановлений макрос «{0}»?", "Delete installed macro \"{0}\"?", "Usunąć zainstalowane makro \"{0}\"?"),
            ["swmacro.err.noqueue"] = ("Оберіть хоча б один файл у черзі.", "Select at least one file in the queue.", "Wybierz co najmniej jeden plik w kolejce."),
            ["swmacro.err.norules"] = ("Додайте хоча б одне правило властивостей.", "Add at least one property rule.", "Dodaj co najmniej jedną regułę właściwości."),
            ["swmacro.err.noactiveasm"] = ("У SolidWorks немає активної збірки або документа.", "No active assembly or document in SolidWorks.", "Brak aktywnego złożenia w SolidWorks."),
            ["swmacro.err.noopendocs"] = ("У SolidWorks немає відкритих збережених документів.", "No saved open documents in SolidWorks.", "Brak otwartych zapisanych dokumentów w SolidWorks."),
            ["swmacro.err.pdfdrawingonly"] = ("PDF експортується лише з креслень (.SLDDRW).", "PDF export only supports drawings (.SLDDRW).", "PDF obsługuje tylko rysunki (.SLDDRW)."),
            ["swmacro.err.stepmodelonly"] = ("STEP/IGES експортується лише з деталей/збірок.", "STEP/IGES export only supports parts/assemblies.", "STEP/IGES obsługuje tylko części/złożenia."),
            ["swmacro.err.macrofilemissing"] = ("Файл макросу не знайдено.", "Macro file not found.", "Nie znaleziono pliku makra."),
            ["swmacro.install.title"] = ("Встановлення макросу SolidWorks", "Install SolidWorks Macro", "Instalacja makra SolidWorks"),
            ["swmacro.install.header"] = ("Додати макрос (.swp / .swb / .dll)", "Add Macro (.swp / .swb / .dll)", "Dodaj makro (.swp / .swb / .dll)"),
            ["swmacro.install.filepath"] = ("Файл макросу:", "Macro file:", "Plik makra:"),
            ["swmacro.install.name"] = ("Назва:", "Name:", "Nazwa:"),
            ["swmacro.install.category"] = ("Категорія:", "Category:", "Kategoria:"),
            ["swmacro.install.desc"] = ("Опис:", "Description:", "Opis:"),
            ["swmacro.install.module"] = ("Модуль (Module):", "Module Name:", "Nazwa modułu:"),
            ["swmacro.install.proc"] = ("Процедура (Sub):", "Procedure Name:", "Nazwa procedury:"),
            ["swmacro.install.types"] = ("Підтримувані типи документів:", "Supported document types:", "Obsługiwane typy dokumentów:"),
            ["swmacro.install.copy"] = ("Скопіювати файл у бібліотеку програми (%AppData%\\ToolArmory\\Macros)", "Copy file into app macro library (%AppData%\\ToolArmory\\Macros)", "Kopiuj plik do biblioteki makr (%AppData%\\ToolArmory\\Macros)"),
            ["swmacro.install.save"] = ("Встановити макрос", "Install Macro", "Zainstaluj makro"),

            // SolidWorks Print & PDF Window
            ["swp.hdr"] = ("🖨 Друк конвеєром (.SLDDRW / .PDF)", "🖨 Batch Print (.SLDDRW / .PDF)", "🖨 Druk seryjny (.SLDDRW / .PDF)"),
            ["swp.sub"] = ("Кожен файл у черзі може мати власний принтер, формат, джерело, орієнтацію та кількість копій.", "Each file in the queue can have its own printer, paper size, source, orientation, and copies.", "Każdy plik w kolejce może mieć własną drukarkę, format, źródło, orientację i liczbę kopii."),
            ["swp.sec1"] = ("1. Черга креслень (.SLDDRW / .PDF)", "1. Drawing Queue (.SLDDRW / .PDF)", "1. Kolejka rysunków (.SLDDRW / .PDF)"),
            ["swp.btn.files"] = ("📄 Обрати .SLDDRW або .PDF…", "📄 Select .SLDDRW or .PDF…", "📄 Wybierz .SLDDRW lub .PDF…"),
            ["swp.btn.folders"] = ("📁 Додати з папки(ок)…", "📁 Add from Folder(s)…", "📁 Dodaj z folderów…"),
            ["swp.chk.subfolders"] = ("Включати підпапки", "Include subfolders", "Uwzględnij podfoldery"),
            ["swp.chk.pdf_in_folder"] = ("Також включати готові .PDF з папки", "Also include ready .PDF files", "Uwzględnij też gotowe pliki .PDF"),
            ["swp.btn.asm"] = ("🧩 Знайти креслення зі збірки (.SLDASM)…", "🧩 Find Drawings from Assembly (.SLDASM)…", "🧩 Znajdź rysunki ze złożenia (.SLDASM)…"),
            ["swp.btn.open_sw"] = ("📐 Взяти відкриті з SolidWorks", "📐 Take Open from SolidWorks", "📐 Pobierz otwarte z SolidWorks"),
            ["swp.btn.save_q"] = ("💾 Чергу у файл…", "💾 Save Queue…", "💾 Zapisz kolejkę…"),
            ["swp.btn.load_q"] = ("📂 Чергу з файлу…", "📂 Load Queue…", "📂 Wczytaj kolejkę…"),
            ["swp.btn.clear"] = ("🗑 Очистити чергу", "🗑 Clear Queue", "🗑 Wyczyść kolejkę"),
            ["swp.sec2"] = ("2. Пресети налаштувань (збереження)", "2. Print Presets (Saved)", "2. Presety ustawień (zapisane)"),
            ["swp.lbl.choose_preset"] = ("Обрати збережений пресет:", "Select saved preset:", "Wybierz zapisany preset:"),
            ["swp.lbl.preset_name"] = ("Назва пресету:", "Preset name:", "Nazwa presetu:"),
            ["swp.lbl.printer"] = ("Принтер:", "Printer:", "Drukarka:"),
            ["swp.lbl.paper"] = ("Формат:", "Paper:", "Format:"),
            ["swp.lbl.source"] = ("Джерело:", "Source:", "Źródło:"),
            ["swp.lbl.orient"] = ("Орієнтація:", "Orientation:", "Orientacja:"),
            ["swp.chk.fit"] = ("Вписати в аркуш (Fit)", "Scale to Fit", "Dopasuj do arkusza (Fit)"),
            ["swp.lbl.copies"] = ("Копій:", "Copies:", "Kopie:"),
            ["swp.btn.save_preset"] = ("💾 Зберегти пресет", "💾 Save Preset", "💾 Zapisz preset"),
            ["swp.btn.del_preset"] = ("🗑 Видалити", "🗑 Delete", "🗑 Usuń"),
            ["swp.btn.apply_sel"] = ("✅ Застосувати до виділених у черзі", "✅ Apply to Selected Rows", "✅ Zastosuj do zaznaczonych"),
            ["swp.btn.upd_match"] = ("🔄 Оновити рядки з цим пресетом", "🔄 Update Rows Using This Preset", "🔄 Zaktualizuj wiersze z tym presetem"),
            ["swp.btn.apply_all"] = ("📋 Застосувати до всіх у черзі", "📋 Apply to All in Queue", "📋 Zastosuj do wszystkich"),
            ["swp.chk.launch_sw"] = ("Запускати SolidWorks, якщо не відкритий", "Launch SolidWorks if not running", "Uruchom SolidWorks, jeśli nie działa"),
            ["swp.lbl.pdf_dir"] = ("Папка для PDF (порожньо = поруч з кресленням):", "PDF output folder (empty = next to drawing):", "Folder PDF (puste = obok rysunku):"),
            ["swp.btn.print"] = ("▶ Друкувати конвеєром", "▶ Print Queue", "▶ Drukuj kolejkę"),
            ["swp.btn.pdf_all"] = ("📄 Усі увімкнені в PDF", "📄 Export Enabled to PDF", "📄 Eksportuj włączone do PDF"),
            ["swp.btn.stop"] = ("⏹ Стоп", "⏹ Stop", "⏹ Stop"),
            ["swp.btn.en_all"] = ("☑ Увімкнути всі", "☑ Enable All", "☑ Włącz wszystkie"),
            ["swp.btn.dis_all"] = ("☐ Вимкнути всі", "☐ Disable All", "☐ Wyłącz wszystkie"),
            ["swp.btn.find_missing"] = ("🔍 Знайти пропущені", "🔍 Find Missing", "🔍 Znajdź pominięte"),
            ["swp.btn.del_sel"] = ("🗑 Видалити вибрані", "🗑 Remove Selected", "🗑 Usuń zaznaczone"),
            ["swp.chk.thumbs"] = ("🖼 Мініатюри", "🖼 Thumbnails", "🖼 Miniatury"),
            ["swp.chk.group_folders"] = ("📂 Розділяти по папках", "📂 Group by Folder", "📂 Grupuj wg folderów"),

            // SolidWorks DXF Export Window
            ["swd.hdr"] = ("📐 SolidWorks → DXF (Листовий метал)", "📐 SolidWorks → DXF (Sheet Metal)", "📐 SolidWorks → DXF (Blachy)"),
            ["swd.sub"] = ("Автоматичний експорт розгорток Sheet Metal у DXF (назва DXF = назва Part).", "Batch export Sheet Metal flat patterns to DXF (DXF name = Part name).", "Automatyczny eksport rozwinięć blach do DXF."),
            ["swd.sec1"] = ("1. Звідки брати деталі", "1. Part Source", "1. Źródło części"),
            ["swd.mode.open"] = ("З відкритих Part-файлів (усі відкриті .SLDPRT)", "From open Part documents (.SLDPRT)", "Z otwartych plików Part (.SLDPRT)"),
            ["swd.mode.asm"] = ("Зі збірки (.SLDASM) — усі деталі збірки", "From Assembly (.SLDASM) — all parts", "Ze złożenia (.SLDASM) — wszystkie części"),
            ["swd.mode.sel"] = ("З вибраних деталей (виділені компоненти у збірці)", "From selected components in Assembly", "Z zaznaczonych komponentów w złożeniu"),
            ["swd.mode.folder"] = ("З папки — знайти всі .SLDPRT файли", "From folder(s) — find all .SLDPRT files", "Z folderów — znajdź pliki .SLDPRT"),
            ["swd.sec2"] = ("2. Папка збереження DXF", "2. DXF Output Folder", "2. Folder zapisu DXF"),
            ["swd.sec3"] = ("3. Правила експорту", "3. Export Rules", "3. Zasady eksportu"),
            ["swd.chk.skip_ex"] = ("Пропускати деталі, для яких DXF вже існує", "Skip parts with existing DXF", "Pomiń części z istniejącym DXF"),
            ["swd.chk.sm_only"] = ("Тільки листовий метал (Sheet Metal)", "Sheet Metal only", "Tylko blachy (Sheet Metal)"),
            ["swd.sec4"] = ("4. Геометрія розгортки (DXF)", "4. Flat Pattern Geometry (DXF)", "4. Geometria rozwinięcia (DXF)"),
            ["swd.btn.scan"] = ("🔍 Знайти деталі", "🔍 Find Parts", "🔍 Znajdź części"),
            ["swd.btn.export"] = ("▶ Експортувати в DXF", "▶ Export to DXF", "▶ Eksportuj do DXF"),
            ["swd.btn.open_out"] = ("📂 Відкрити папку DXF", "📂 Open DXF Folder", "📂 Otwórz folder DXF"),
            ["swd.btn.clear"] = ("🗑 Очистити", "🗑 Clear", "🗑 Wyczyść"),

            // SolidWorks Project Cleaner Window
            ["swc.hdr"] = ("🧹 SolidWorks Project Cleaner", "🧹 SolidWorks Project Cleaner", "🧹 SolidWorks Project Cleaner"),
            ["swc.sub"] = ("Знаходить у папці проєкту .SLDPRT / .SLDASM / .SLDDRW, які НЕ використовуються в обраній збірці (або кількох збірках).", "Finds .SLDPRT / .SLDASM / .SLDDRW in a project folder that are NOT used by the selected assembly(ies).", "Znajduje w folderze projektu pliki SW nieużywane w wybranym złożeniu."),
            ["swc.sec1"] = ("1. Активні збірки (.SLDASM)", "1. Active Assemblies (.SLDASM)", "1. Aktywne złożenia (.SLDASM)"),
            ["swc.sec2"] = ("2. Папка проєкту для перевірки", "2. Project Folder to Scan", "2. Folder projektu do skanowania"),
            ["swc.sec3"] = ("3. Дія з зайвими файлами", "3. Action for Unused Files", "3. Akcja dla zbędnych plików"),
            ["swc.btn.scan"] = ("🔍 Знайти невикористовувані", "🔍 Find Unused Files", "🔍 Znajdź nieużywane"),
            ["swc.btn.clean"] = ("🧹 Очистити вибрані", "🧹 Clean Selected", "🧹 Wyczyść zaznaczone"),

            // Tech Calculators Tabs
            ["tech.tab.allow"] = ("⚙ Припуск на мехобробку", "⚙ Machining Allowance", "⚙ Naddatek obróbkowy"),
            ["tech.tab.cast"] = ("🔥 Виливка (ГОСТ 26645-85)", "🔥 Casting (GOST 26645-85)", "🔥 Odlew (GOST 26645-85)"),
            ["tech.tab.forge"] = ("🔨 Поковка (ГОСТ 7505-89)", "🔨 Forging (GOST 7505-89)", "🔨 Odkuwka (GOST 7505-89)"),
            ["tech.tab.labor"] = ("⏱ Трудомісткість мехобробки", "⏱ Machining Labor", "⏱ Pracochłonność obróbki"),
            ["tech.tab.cost"] = ("💰 Вартість (Собівартість)", "💰 Cost Comparison", "💰 Koszt własny"),
            ["tech.tab.cs"] = ("🔩 Зенковка / Цековка", "🔩 Countersink / Counterbore", "🔩 Pogłębienie"),
            ["tech.tab.mvn"] = ("📏 Наміряв vs Має бути", "📏 Measured vs Nominal", "📏 Zmierzono vs Norma"),
            ["tech.tab.code"] = ("🏷 Шифр деталі", "🏷 Part Code Builder", "🏷 Konstruktor kodu"),
            ["tech.tab.bear"] = ("⚙ Підшипник", "⚙ Bearings", "⚙ Łożyska"),
            ["tech.tab.anchor"] = ("⚓ Анкер", "⚓ Anchors", "⚓ Kotwy"),

            // Gate Calculator Tabs
            ["gate.tab.elev"] = ("📐 Фасад і План (анімація)", "📐 Elevation & Plan (Animation)", "📐 Widok i Plan (Animacja)"),
            ["gate.tab.hinge"] = ("🔩 Навіси (кулька Ø10, розмітка, катет)", "🔩 Hinges (Ø10 Ball, Layout, Weld Leg)", "🔩 Zawiasy (kulka Ø10, rozstaw, spoina)"),

            // FitCheckWindow
            ["fit.title"] = ("Перевірка габаритів: Вписується чи ні?", "Fit Check: Does It Fit?", "Sprawdzenie gabarytów: Czy się zmieści?"),
            ["fit.hdr"] = ("📦 Вписується чи ні?", "📦 Does It Fit?", "📦 Czy się zmieści?"),
            ["fit.sec1"] = ("1. Габарити об'єкта (який вставляємо), мм", "1. Object Dimensions (Inserted), mm", "1. Wymiary obiektu (wkładanego), mm"),
            ["fit.obj_w"] = ("Ширина об'єкта (W):", "Object Width (W):", "Szerokość obiektu (W):"),
            ["fit.obj_h"] = ("Висота об'єкта (H):", "Object Height (H):", "Wysokość obiektu (H):"),
            ["fit.obj_d"] = ("Глибина об'єкта (D):", "Object Depth (D):", "Głębokość obiektu (D):"),
            ["fit.sec2"] = ("2. Розміри місця (у яке вписуємо), мм", "2. Cavity / Space Dimensions, mm", "2. Wymiary miejsca (wnęki), mm"),
            ["fit.box_w"] = ("Ширина місця (W):", "Space Width (W):", "Szerokość miejsca (W):"),
            ["fit.box_h"] = ("Висота місця (H):", "Space Height (H):", "Wysokość miejsca (H):"),
            ["fit.box_d"] = ("Глибина місця (D):", "Space Depth (D):", "Głębokość miejsca (D):"),
            ["fit.clearance"] = ("Мін. зазор (загальний):", "Min. Clearance (Total):", "Min. luz (całkowity):"),
            ["fit.rotate"] = ("Дозволити поворот об'єкта на 90° (перевірити всі 6 орієнтацій)", "Allow 90° rotation (check all 6 orientations)", "Zezwól na obrót o 90° (sprawdź wszystkie 6 orientacji)"),

            // ScaleCalculatorWindow
            ["scale.sec1"] = ("📏 1. Визначення масштабу креслення (калібрування)", "📏 1. Drawing Scale Calibration", "📏 1. Kalibracja skali rysunku"),
            ["scale.written"] = ("Написаний (реальний) розмір, мм:", "Written (Real) Dimension, mm:", "Wymiar napisany (rzeczywisty), mm:"),
            ["scale.measured"] = ("Виміряний лінійкою на аркуші, мм:", "Measured on Sheet with Ruler, mm:", "Zmierzony linijką na arkuszu, mm:"),
            ["scale.snap"] = ("⚡ Прийняти стандартний", "⚡ Snap to Standard", "⚡ Ustaw standardową"),
            ["scale.sec2"] = ("🔎 2. Перерахунок виміряного лінійкою розміру в реальний", "🔎 2. Convert Ruler Measurement to Real Size", "🔎 2. Przeliczenie wymiaru z linijki na rzeczywisty"),
            ["scale.ruler"] = ("На лінійці, мм:", "On Ruler, mm:", "Na linijce, mm:"),
            ["scale.real"] = ("Правильний (реальний) розмір:", "True (Real) Size:", "Prawidłowy (rzeczywisty) rozmiar:"),
            ["scale.add"] = ("➕ Додати в таблицю", "➕ Add to Log", "➕ Dodaj do tabeli"),
            ["scale.log"] = ("📋 Журнал замірів", "📋 Measurement Log", "📋 Dziennik pomiarów"),
            ["scale.copy_all"] = ("📋 Копіювати все", "📋 Copy All", "📋 Kopiuj wszystko"),
            ["scale.col.ruler"] = ("На лінійці, мм", "Ruler, mm", "Na linijce, mm"),
            ["scale.col.real"] = ("Правильний, мм", "Real, mm", "Rzeczywisty, mm"),
            ["scale.col.cm"] = ("У см", "In cm", "W cm"),
            ["scale.col.scale"] = ("Масштаб", "Scale", "Skala"),
            ["scale.col.note"] = ("Примітка", "Note", "Uwaga"),

            // HoleLayoutWindow
            ["hole.hdr"] = ("🔩 Розташування отворів на довжині", "🔩 Hole Pattern Layout", "🔩 Rozmieszczenie otworów"),
            ["hole.sub"] = ("Розрахунок координат, кроку та відступів від країв (приклад: 493.2 мм на 4 отвори).", "Calculate coordinates, pitch, and edge margins (e.g., 493.2 mm / 4 holes).", "Oblicz współrzędne, podziałkę i marginesy."),
            ["hole.sec_shape"] = ("Фігура деталі (на якій розташовуємо отвори)", "Base Part Shape", "Kształt części"),
            ["hole.mode_lbl"] = ("Режим розрахунку кроку", "Pitch Calculation Mode", "Tryb obliczania podziałki"),
            ["hole.sec_geom"] = ("Геометричні параметри (мм)", "Geometric Parameters (mm)", "Parametry geometryczne (mm)"),
            ["hole.len"] = ("Загальна довжина L, мм:", "Total Length L, mm:", "Długość całkowita L, mm:"),
            ["hole.h"] = ("Висота плити H, мм:", "Plate Height H, mm:", "Wysokość płyty H, mm:"),
            ["hole.cnt"] = ("Кількість отворів N, шт:", "Hole Count N:", "Liczba otworów N:"),
            ["hole.cnt_y"] = ("Кількість по Y (рядів):", "Rows along Y:", "Liczba rzędów Y:"),
            ["hole.a1"] = ("Відступ зліва a1, мм:", "Left Margin a1, mm:", "Margines lewy a1, mm:"),
            ["hole.a2"] = ("Відступ справа a2, мм:", "Right Margin a2, mm:", "Margines prawy a2, mm:"),
            ["hole.pitch"] = ("Крок p, мм:", "Pitch p, mm:", "Podziałka p, mm:"),
            ["hole.shape"] = ("Форма отвору (фігура):", "Hole Shape:", "Kształt otworu:"),
            ["hole.diam"] = ("Діаметр отвору d, мм:", "Hole Diameter d, mm:", "Średnica otworu d, mm:"),
            ["hole.hh"] = ("Висота отвору H, мм:", "Hole Height H, mm:", "Wysokość otworu H, mm:"),
            ["hole.copy"] = ("📋 Копіювати координати", "📋 Copy Coordinates", "📋 Kopiuj współrzędne"),

            // WeldingCalculatorWindow
            ["weld.hdr"] = ("⚡ Параметри з'єднання", "⚡ Joint Parameters", "⚡ Parametry złącza"),
            ["weld.profile1_hdr"] = ("Профіль Деталі 1 (S1):", "Part 1 profile (S1):", "Profil detalu 1 (S1):"),
            ["weld.profile2_hdr"] = ("Профіль Деталі 2 (S2):", "Part 2 profile (S2):", "Profil detalu 2 (S2):"),
            ["weld.prof.manual"] = ("Лист / довільна довжина (вручну)", "Plate / manual length", "Blacha / długość ręczna"),
            ["weld.prof.pipe"] = ("Кругла труба (ØD × s)", "Round pipe (ØD × s)", "Rura okrągła (ØD × s)"),
            ["weld.prof.box"] = ("Профільна труба (A × B × s)", "Box / RHS tube (A × B × s)", "Profil zamknięty (A × B × s)"),
            ["weld.prof.ibeam"] = ("Двотавр (H × B × t)", "I-beam (H × B × t)", "Dwuteownik (H × B × t)"),
            ["weld.prof.channel"] = ("Швелер (H × B × t)", "Channel (H × B × t)", "Ceownik (H × B × t)"),
            ["weld.prof.angle"] = ("Кутник (A × B × s)", "Angle L-profile (A × B × s)", "Kątownik (A × B × s)"),
            ["weld.prof.roundbar"] = ("Круг / пруток (ØD)", "Round bar (ØD)", "Pręt okrągły (ØD)"),
            ["weld.joint_type"] = ("Тип з'єднання", "Joint Type", "Typ złącza"),
            ["weld.method"] = ("Спосіб зварювання", "Welding Process", "Metoda spawania"),
            ["weld.thick_hdr"] = ("Товщини металу деталей", "Plate Thicknesses", "Grubości elementów"),
            ["weld.quick_thick"] = ("Швидкий вибір товщини листа:", "Quick sheet thickness:", "Szybki wybór grubości:"),
            ["weld.s1"] = ("Товщина деталі 1 (S1), мм:", "Part 1 Thickness (S1), mm:", "Grubość 1 (S1), mm:"),
            ["weld.s2"] = ("Товщина деталі 2 (S2), мм:", "Part 2 Thickness (S2), mm:", "Grubość 2 (S2), mm:"),
            ["weld.leg_hdr"] = ("Катет шва (k)", "Fillet Weld Leg (k)", "Pachwina spoiny (k)"),
            ["weld.leg_auto"] = ("Рекомендований за стандартом", "Standard Recommended", "Zalecana wg normy"),
            ["weld.leg_custom"] = ("Задати вручну:", "Custom Leg:", "Własna:"),
            ["weld.leg_k"] = ("Катет k, мм:", "Leg k, mm:", "Pachwina k, mm:"),
            ["weld.seam_hdr"] = ("Довжина та кількість швів", "Seam Length & Count", "Długość i liczba spoin"),
            ["weld.len_m"] = ("Довжина шва, метрів:", "Seam Length, m:", "Długość spoiny, m:"),
            ["weld.len_mm"] = ("Довжина деталі (мм):", "Part length (mm):", "Długość detalu (mm):"),
            ["weld.stitch_mode"] = ("Рахувати прихватками (l / e):", "Stitch / tack mode (l / e):", "Tryb przerywany (l / e):"),
            ["weld.outdoor"] = ("Вулиця / вологе середовище (корозія)", "Outdoor / wet environment (corrosion)", "Na zewnątrz / wilgoć (korozja)"),
            ["weld.cnt"] = ("Кількість швів (шт):", "Seam Count:", "Liczba spoin:"),
            ["weld.gas"] = ("Витрата газу, л/хв:", "Gas Flow Rate, L/min:", "Zużycie gazu, l/min:"),
            ["weld.diagram"] = ("📐 Схема перерізу зварного з'єднання", "📐 Weld Joint Cross-Section", "📐 Przekrój złącza spawanego"),
            ["weld.fit_view"] = ("🔍 Вписати", "🔍 Fit", "🔍 Dopasuj"),
            ["weld.legend"] = ("Зварний шов (катет k)", "Weld Seam (leg k)", "Spoina (pachwina k)"),
            ["btn.hole.layout"] = ("🔩 Отвори на довжині…", "🔩 Hole Layout…", "🔩 Rozmieszczenie otworów…"),
            ["btn.gate"] = ("🚪 Ворота…", "🚪 Gate Calculator…", "🚪 Kalkulator bramy…"),
            ["btn.fit.check"] = ("📦 Вписується чи ні?…", "📦 Fit Check…", "📦 Czy się zmieści?…"),
            ["btn.scale.calc"] = ("📏 Масштаб…", "📏 Scale Calc…", "📏 Skala…"),
            ["btn.copy.niches"] = ("📋 Копіювати список (1.1)", "📋 Copy list (1.1)", "📋 Kopiuj listę (1.1)"),
            ["btn.copy.report"] = ("📋 Копіювати звіт", "📋 Copy report", "📋 Kopiuj raport"),
            ["btn.export.report"] = ("💾 Експорт у TXT…", "💾 Export to TXT…", "💾 Eksportuj do TXT…"),
            ["btn.export.niches"] = ("Експорт списку ніш (CSV)", "Export niche list (CSV)", "Eksportuj listę nisz (CSV)"),
            ["btn.labels"] = ("🏷️ Етикетки для монтажу (Word)…", "🏷️ Installation Labels (Word)…", "🏷️ Etykiety montażowe (Word)…"),
            ["chk.group.by.box"] = ("Однакові короби разом", "Group identical boxes", "Jednakowe skrzynki razem"),
            ["col.spec.id"] = ("№", "No.", "Nr"),
            ["col.spec.niche"] = ("Ніша, {0}", "Niche, {0}", "Nisza, {0}"),
            ["col.spec.box"] = ("Короб (точний), {0}", "Box (exact), {0}", "Skrzynka (dokł.), {0}"),
            ["col.spec.box.drawing"] = ("Креслення (Ш×В×Г, мм)", "Drawing (W×H×D, mm)", "Rysunek (Sz×W×G, mm)"),
            ["col.spec.group"] = ("Група", "Group", "Grupa"),
            ["niche.word"] = ("Ніша", "Niche", "Nisza"),
            ["menu.copy.cell"] = ("📋 Копіювати комірку", "📋 Copy cell", "📋 Kopiuj komórkę"),
            ["menu.copy.row"] = ("Копіювати рядок", "Copy row", "Kopiuj wiersz"),
            ["menu.cabinet.group"] = ("🚪 Створити поверхову шафу для групи…", "🚪 Create floor cabinet for group…", "🚪 Utwórz szafę piętrową dla grupy…"),
            ["menu.cabinet.niche"] = ("🚪 Створити поверхову шафу для ніші…", "🚪 Create floor cabinet for niche…", "🚪 Utwórz szafę piętrową dla niszy…"),
            ["menu.control.cabinet.group"] = ("🎛️ Створити шафу управління для групи…", "🎛️ Create control cabinet for group…", "🎛️ Utwórz szafę sterowniczą dla grupy…"),
            ["menu.control.cabinet.niche"] = ("🎛️ Створити шафу управління для ніші…", "🎛️ Create control cabinet for niche…", "🎛️ Utwórz szafę sterowniczą dla niszy…"),
            ["status.cell.copied"] = ("Скопійовано: «{0}»", "Copied: \"{0}\"", "Skopiowano: \"{0}\""),
            ["status.row.copied"] = ("Рядок скопійовано в буфер обміну.", "Row copied to clipboard.", "Skopiowano wiersz do schowka."),
            ["status.niches.copied"] = ("Список ніш скопійовано в буфер обміну ({0} шт).", "Niche list copied to clipboard ({0} pcs).", "Skopiowano listę nisz do schowka ({0} szt.)."),
            ["status.niches.count"] = ("Ніш у списку: {0} шт.", "Niches in list: {0} pcs.", "Nisz na liście: {0} szt."),
            ["csv.niches.header"] = ("№;Ніша {0};Короб точний {0};Креслення (Ш×В×Г, мм);З лиштвою {0};Люк {0};Група;Шифр / Примітка",
                                     "No.;Niche {0};Box exact {0};Drawing (W×H×D, mm);With trim {0};Hatch {0};Group;Code / Note",
                                     "Nr;Nisza {0};Skrzynka dokł. {0};Rysunek (Sz×W×G, mm);Z listwą {0};Właz {0};Grupa;Kod / Uwaga"),
            ["csv.header"] = ("№;шт;Ніша {0};Короб точний {0};Креслення (Ш×В×Г, мм);З лиштвою {0};Люк {0};Макс. зазор {0};Мін. напуск {0};Шифр / Примітка;Склад",
                              "No.;pcs;Niche {0};Box exact {0};Drawing (W×H×D, mm);With trim {0};Hatch {0};Max gap {0};Min. lap {0};Code / Note;Composition",
                              "Nr;szt.;Nisza {0};Skrzynka dokł. {0};Rysunek (Sz×W×G, mm);Z listwą {0};Właz {0};Maks. luz {0};Min. zakład {0};Kod / Uwaga;Skład"),
            ["comp.entrance"] = ("{0} під’їзд: ", "Entrance {0}: ", "Klatka {0}: "),
            ["comp.lines"] = ("[{0}]", "[{0}]", "[{0}]"),
            ["comp.pcs"] = (" ({0} шт)", " ({0} pcs)", " ({0} szt.)"),
            ["example.entrance"] = ("({0} під’їзд)", "({0} entrance)", "({0} klatka)"),

            // settings dialog
            ["set.title"] = ("Налаштування", "Settings", "Ustawienia"),
            ["set.units"] = ("Одиниці виміру", "Units of measurement", "Jednostki miary"),
            ["set.input"] = ("Розміри ніш у списку:", "Niche sizes in the list:", "Wymiary nisz na liście:"),
            ["set.params"] = ("Параметри (зазор, лиштва, напуск, люк, зазор люка):", "Parameters (gap, trim, lap, hatch offset, clearance):",
                              "Parametry (luz, listwa, zakład, odsunięcie włazu, luz włazu):"),
            ["set.display"] = ("Розміри в таблиці результату:", "Sizes in the result table:", "Wymiary w tabeli wyników:"),
            ["set.tolerance"] = ("Допуск розкиду:", "Spread tolerance:", "Tolerancja rozrzutu:"),
            ["set.tol.sym"] = ("Симетричний (з усіх сторін)", "Symmetric (all sides)", "Symetryczna (ze wszystkich stron)"),
            ["set.tol.sep"] = ("Окремий для ширини і висоти", "Separate for width and height", "Osobna dla szerokości i wysokości"),
            ["set.rounding"] = ("Округлення для креслення:", "Drawing rounding:", "Zaokrąglenie dla rysunku:"),
            ["set.round.nearest"] = ("До найближчого (851.8 → 852, 767.2 → 767)", "To nearest (851.8 → 852, 767.2 → 767)", "Do najbliższego (851.8 → 852, 767.2 → 767)"),
            ["set.round.up"] = ("Завжди вгору (851.8 → 852, 767.2 → 768)", "Always up (851.8 → 852, 767.2 → 768)", "Zawsze w górę (851.8 → 852, 767.2 → 768)"),
            ["set.round.down"] = ("Завжди вниз (851.8 → 851, 767.2 → 767)", "Always down (851.8 → 851, 767.2 → 767)", "Zawsze w dół (851.8 → 851, 767.2 → 767)"),
            ["set.language"] = ("Мова / Language / Język:", "Мова / Language / Język:", "Мова / Language / Język:"),
            ["set.swproplang"] = ("Словник властивостей SW:", "SW properties dictionary:", "Słownik właściwości SW:"),
            ["set.note"] = ("Налаштування зберігаються автоматично.", "Settings are saved automatically.", "Ustawienia są zapisywane automatycznie."),
            ["set.version"] = ("Версія {0}", "Version {0}", "Wersja {0}"),
            ["set.author"] = ("Автор: {0}", "Author: {0}", "Autor: {0}"),
            ["set.clean_legacy"] = ("🧹 Видалити старі збереження (HatchGrouper)", "🧹 Delete legacy saves (HatchGrouper)", "🧹 Usuń stare zapisy (HatchGrouper)"),
            ["set.clean_legacy.confirm"] = ("Видалити стару папку збережень?\n{0}", "Delete legacy save folder?\n{0}", "Usunąć stary folder zapisów?\n{0}"),
            ["set.clean_legacy.done"] = ("Старі збереження видалено.", "Legacy saves deleted.", "Stare zapisy zostały usunięte."),

            // status line
            ["status.result"] = ("Ніш: {0}, груп: {1}. Допуск розкиду: {2} {3} (макс. зазор {4} {3}).",
                                 "Niches: {0}, groups: {1}. Spread tolerance: {2} {3} (max gap {4} {3}).",
                                 "Nisz: {0}, grup: {1}. Tolerancja rozrzutu: {2} {3} (maks. luz {4} {3})."),
            ["status.skipped"] = ("\nУвага: не розпізнано рядків: {0} (наприклад: «{1}»). Вони пропущені.",
                                  "\nWarning: {0} line(s) not recognised (for example: \"{1}\"). They were skipped.",
                                  "\nUwaga: nierozpoznane linie: {0} (np. \"{1}\"). Zostały pominięte."),
            ["status.unusual"] = ("\nУвага: розміри ніш виглядають незвично. Перевірте одиниці введення (зараз: {0}) у «Налаштування…».",
                                  "\nWarning: niche sizes look unusual. Check the input unit (currently: {0}) in \"Settings…\".",
                                  "\nUwaga: wymiary nisz wyglądają nietypowo. Sprawdź jednostkę wprowadzania (teraz: {0}) w \"Ustawienia…\"."),
            ["status.saved"] = ("Збережено: {0}", "Saved: {0}", "Zapisano: {0}"),
            ["status.exported"] = ("Експортовано: {0}", "Exported: {0}", "Wyeksportowano: {0}"),
            ["status.pressgroup"] = ("Спочатку натисніть «Групувати».", "Press \"Group\" first.", "Najpierw naciśnij \"Grupuj\"."),
            ["status.unitchanged"] = ("Одиниці введення змінено. Перевірте список і натисніть «Групувати».",
                                      "The input unit was changed. Check the list and press \"Group\".",
                                      "Zmieniono jednostkę wprowadzania. Sprawdź listę i naciśnij \"Grupuj\"."),

            // errors
            ["err.title"] = ("Помилка", "Error", "Błąd"),
            ["err.prefix"] = ("Помилка: ", "Error: ", "Błąd: "),
            ["err.group"] = ("Не вдалося згрупувати ніші.", "Could not group the niches.", "Nie udało się pogrupować nisz."),
            ["err.save"] = ("Не вдалося зберегти проєкт.", "Could not save the project.", "Nie udało się zapisać projektu."),
            ["err.open"] = ("Не вдалося відкрити проєкт.", "Could not open the project.", "Nie udało się otworzyć projektu."),
            ["err.export"] = ("Не вдалося експортувати CSV.", "Could not export the CSV file.", "Nie udało się wyeksportować pliku CSV."),
            ["err.noniches"] = ("Не знайдено жодної ніші.\nВставте список розмірів, по одній ніші в рядку, наприклад: 84 x 89 (ширина x висота, {0}).",
                                "No niches found.\nPaste a list of sizes, one niche per line, for example: 84 x 89 (width x height, {0}).",
                                "Nie znaleziono żadnej niszy.\nWklej listę wymiarów, jedna nisza w wierszu, na przykład: 84 x 89 (szerokość x wysokość, {0})."),
            ["err.empty"] = ("Список ніш порожній.", "The niche list is empty.", "Lista nisz jest pusta."),
            ["err.emptyfile"] = ("Файл порожній або не є проєктом цієї програми.", "The file is empty or is not a project of this program.",
                                 "Plik jest pusty lub nie jest projektem tego programu."),
            ["err.field.mm"] = ("Поле «{0}» має містити невід’ємне число в мм (з точністю до 0,1 мм, наприклад 6,5 або 10).",
                                "Field \"{0}\" must contain a non-negative number in mm (precision 0.1 mm, e.g. 6.5 or 10).",
                                "Pole \"{0}\" musi zawierać nieujemną liczbę w mm (z dokładnością do 0,1 mm, np. 6,5 lub 10)."),
            ["err.field.cm"] = ("Поле «{0}» має містити невід’ємне число в см (з точністю до 0,01 см, наприклад 0,65).",
                                "Field \"{0}\" must contain a non-negative number in cm (precision 0.01 cm, e.g. 0.65).",
                                "Pole \"{0}\" musi zawierać nieujemną liczbę w cm (z dokładnością do 0,01 cm, np. 0,65)."),
            ["err.field.empty"] = ("Зараз поле порожнє.", "The field is empty now.", "Pole jest teraz puste."),
            ["err.field.now"] = ("Зараз там: «{0}».", "It now contains: \"{0}\".", "Teraz jest tam: \"{0}\"."),
            ["err.tolerance"] = ("Не можна згрупувати: допуск від’ємний (лиштва {0} − мін. напуск {1} = {2} мм, а зазор {3} мм більший).\nЗбільште лиштву або зменшіть мін. напуск чи зазор.",
                                 "Cannot group: the tolerance is negative (trim {0} − min. lap {1} = {2} mm, but the gap is {3} mm, which is larger).\nIncrease the trim or decrease the min. lap or the gap.",
                                 "Nie można pogrupować: tolerancja jest ujemna (listwa {0} − min. zakład {1} = {2} mm, a luz {3} mm jest większy).\nZwiększ listwę albo zmniejsz min. zakład lub luz."),
            ["err.toosmall"] = ("Ніша {0} x {1} {2} надто мала: після віднімання зазору ({3} мм) і відступу люка ({4} мм) розмір люка стає нульовим або від’ємним.\nПеревірте розміри в списку та одиниці введення (зараз: {2}) у «Налаштування…».",
                                "The niche {0} x {1} {2} is too small: after subtracting the gap ({3} mm) and the hatch offset ({4} mm) the hatch size is zero or negative.\nCheck the sizes in the list and the input unit (currently: {2}) in \"Settings…\".",
                                "Nisza {0} x {1} {2} jest za mała: po odjęciu luzu ({3} mm) i odsunięcia włazu ({4} mm) rozmiar włazu jest zerowy lub ujemny.\nSprawdź wymiary na liście i jednostkę wprowadzania (teraz: {2}) w \"Ustawienia…\"."),
            ["err.json"] = ("Файл пошкоджений або не є проєктом цієї програми.", "The file is damaged or is not a project of this program.",
                            "Plik jest uszkodzony lub nie jest projektem tego programu."),
            ["err.access"] = ("Немає доступу до файлу або папки. Оберіть інше місце.", "No access to the file or folder. Choose another location.",
                              "Brak dostępu do pliku lub folderu. Wybierz inne miejsce."),
            ["err.io"] = ("Файл недоступний. Можливо, він відкритий в іншій програмі.\n({0})", "The file is not accessible. It may be open in another program.\n({0})",
                          "Plik jest niedostępny. Być może jest otwarty w innym programie.\n({0})"),
            ["err.unexpected"] = ("Неочікувана помилка: {0}", "Unexpected error: {0}", "Nieoczekiwany błąd: {0}"),
            ["err.unhandled"] = ("Сталася неочікувана помилка. Програма продовжить роботу.\n\n{0}", "An unexpected error occurred. The program will keep running.\n\n{0}",
                                 "Wystąpił nieoczekiwany błąd. Program będzie działał dalej.\n\n{0}"),

            // file dialogs
            ["filter.project"] = ("Проєкт (*.hatch.json)|*.hatch.json", "Project (*.hatch.json)|*.hatch.json", "Projekt (*.hatch.json)|*.hatch.json"),
            ["filter.csv"] = ("CSV (*.csv)|*.csv", "CSV (*.csv)|*.csv", "CSV (*.csv)|*.csv"),
            ["filter.docx"] = ("Документ Word (*.docx)|*.docx", "Word Document (*.docx)|*.docx", "Dokument Word (*.docx)|*.docx"),
            ["filter.txt"] = ("Текстовий файл (*.txt)|*.txt", "Text file (*.txt)|*.txt", "Plik tekstowy (*.txt)|*.txt"),

            // text report
            ["report.header"] = ("(Під’їзд.НомерНіші, 1.1 = 1 під’їзд 1 ніша)", "(Entrance.NicheNumber, 1.1 = 1 entrance 1 niche)", "(Klatka.NumerNiszy, 1.1 = 1 klatka 1 nisza)"),
            ["report.hint"] = ("Звіт згруповано за коробами (креслярські розміри та ніші за під'їздами для копіювання).",
                               "Report grouped by box drawing sizes with niches ordered by entrance.",
                               "Raport pogrupowany wg skrzynek z niszami posortowanymi wg klatek."),
            ["status.report.copied"] = ("Звіт успішно скопійовано в буфер обміну.", "Report successfully copied to clipboard.", "Raport pomyślnie skopiowano do schowka."),

            // labels & stickers window
            ["labels.win.title"] = ("Етикетки для монтажу у під'їздах", "Installation Labels for Hatches", "Etykiety montażowe włazów"),
            ["labels.btn.docx"] = ("📄 Експорт у Word (.docx)", "📄 Export to Word (.docx)", "📄 Eksportuj do Word (.docx)"),
            ["labels.btn.copy"] = ("📋 Копіювати текст", "📋 Copy text", "📋 Kopiuj tekst"),
            ["labels.sort.label"] = ("Порядок:", "Sort order:", "Kolejność:"),
            ["labels.sort.entrance"] = ("За порядком у під'їзді (1.1, 1.2...)", "By entrance & floor (1.1, 1.2...)", "Wg klatki i piętra (1.1, 1.2...)"),
            ["labels.sort.box"] = ("Згрупувати за коробами (однакові разом)", "Group by box size (identical boxes together)", "Grupuj wg skrzynek (jednakowe razem)"),
            ["labels.filter.entrance"] = ("Під'їзд:", "Entrance:", "Klatka:"),
            ["labels.filter.all"] = ("Всі під'їзди", "All entrances", "Wszystkie klatki"),
            ["labels.entrance.item"] = ("Під'їзд {0}", "Entrance {0}", "Klatka {0}"),
            ["labels.total.count"] = ("Етикеток: {0} шт.", "Labels: {0} pcs", "Etykiet: {0} szt."),
            ["labels.bottom.hint"] = ("Формат 1.2 = Під'їзд: 1, Поверх: 2. Включає креслярський розмір короба, нішу та шифр.",
                                      "Format 1.2 = Entrance: 1, Floor: 2. Includes drawing box size, niche, and code.",
                                      "Format 1.2 = Klatka: 1, Piętro: 2. Zawiera wymiar skrzynki, niszę i kod."),
            ["labels.field.entrance"] = ("Під'їзд", "Entrance", "Klatka"),
            ["labels.field.floor"] = ("Поверх", "Floor", "Piętro"),
            ["labels.field.box"] = ("Короб", "Box", "Skrzynka"),
            ["labels.field.exact"] = ("факт", "exact", "dokł."),
            ["labels.field.niche"] = ("Ніша в стіні", "Wall niche", "Nisza w ścianie"),
            ["labels.field.hatch"] = ("Дверцята люка", "Hatch door", "Drzwiczki włazu"),
            ["labels.field.trim"] = ("З лиштвою", "With trim", "Z listwą"),
            ["labels.field.note"] = ("Шифр", "Code", "Kod"),
            ["labels.docx.title"] = ("ToolArmory — Етикетки для монтажу ревізійних люків",
                                     "ToolArmory — Inspection Hatch Installation Labels",
                                     "ToolArmory — Etykiety montażowe włazów rewizyjnych"),
            ["labels.export.success"] = ("Етикетки успішно збережено у файл:\n{0}",
                                         "Labels successfully saved to file:\n{0}",
                                         "Etykiety pomyślnie zapisano do pliku:\n{0}"),
            ["labels.open.prompt"] = ("Відкрити створений файл у Word?", "Open the created file in Word?", "Otworzyć utworzony plik w programie Word?"),
            ["labels.copied.msg"] = ("Скопійовано {0} етикеток у буфер обміну.", "Copied {0} labels to clipboard.", "Skopiowano {0} etykiet do schowka."),

            // visualizer window
            ["vis.title"] = ("Карта розташування ніш за групами", "Niche grouping map", "Mapa grupowania nisz"),
            ["vis.width"] = ("Ширина ({0})", "Width ({0})", "Szerokość ({0})"),
            ["vis.height"] = ("Висота ({0})", "Height ({0})", "Wysokość ({0})"),
            ["vis.legend"] = ("Групи ніш", "Niche groups", "Grupy nisz"),
            ["vis.group.title"] = ("Група {0}", "Group {0}", "Grupa {0}"),
            ["vis.box.label"] = ("Ящик: {0}", "Box: {0}", "Skrzynka: {0}"),
            ["vis.hatch.label"] = ("Люк: {0}", "Hatch: {0}", "Właz: {0}"),
            ["vis.spread.label"] = ("Розкид: {0}", "Spread: {0}", "Rozrzut: {0}"),
            ["vis.niches.label"] = ("Ніші: {0}", "Niches: {0}", "Nisze: {0}"),
            ["vis.showall"] = ("Показати всі групи", "Show all groups", "Pokaż wszystkie grupy"),
            ["vis.zoom.reset"] = ("Скинути вигляд", "Reset view", "Zresetuj widok"),
            ["vis.hint"] = ("Коліщатко миші — масштаб • Затисніть ліву кнопку — переміщення",
                            "Mouse wheel to zoom • Drag to pan",
                            "Kółko myszy — zoom • Przeciągnij myszą — przesuwanie"),
            ["vis.point.tooltip"] = ("Ніша: {0} × {1} {2}\nКількість: {3} шт\nПід'їзд(и): {4}\nГрупа №{5}",
                                     "Niche: {0} × {1} {2}\nCount: {3} pcs\nEntrance(s): {4}\nGroup #{5}",
                                     "Nisza: {0} × {1} {2}\nIlość: {3} szt.\nKlatka(-i): {4}\nGrupa #{5}"),
            ["vis.empty"] = ("Спочатку натисніть «Групувати», щоб побудувати карту груп.",
                             "Please click \"Group\" first to build the groups map.",
                             "Najpierw naciśnij \"Grupuj\", aby zbudować mapę grup."),

            // extreme cases window
            ["ext.title"] = ("Аналіз зазорів та крайні випадки", "Gap analysis and extreme cases", "Analiza luzów i przypadki skrajne"),
            ["ext.group.label"] = ("Група:", "Group:", "Grupa:"),
            ["ext.case.label"] = ("Ніша для перевірки:", "Niche to check:", "Nisza do sprawdzenia:"),
            ["ext.case.smallest"] = ("⭐ Найменша ніша {0} (вхід короба)", "⭐ Smallest niche {0} (box fit)", "⭐ Najmniejsza nisza {0} (wejście skrzynki)"),
            ["ext.case.narrowest"] = ("⭐ Найвужча ніша {0} (вхід по ширині)", "⭐ Narrowest niche {0} (box fit by width)", "⭐ Najwęższa nisza {0} (wejście skrzynki na szerokość)"),
            ["ext.case.lowest"] = ("⭐ Найнижча ніша {0} (вхід по висоті)", "⭐ Lowest niche {0} (box fit by height)", "⭐ Najniższa nisza {0} (wejście skrzynki na wysokość)"),
            ["ext.case.largest"] = ("⭐ Найбільша ніша {0} (напуск лиштви)", "⭐ Largest niche {0} (trim lap)", "⭐ Największa nisza {0} (zakład listwy)"),
            ["ext.case.widest"] = ("⭐ Найширша ніша {0} (напуск по ширині)", "⭐ Widest niche {0} (trim lap by width)", "⭐ Najszersza nisza {0} (zakład listwy na szerokość)"),
            ["ext.case.tallest"] = ("⭐ Найвища ніша {0} (напуск по висоті)", "⭐ Tallest niche {0} (trim lap by height)", "⭐ Najwyższa nisza {0} (zakład listwy na wysokość)"),
            ["ext.case.envelope.min"] = ("📐 Зведений мінімум {0} (Min Ш × Min В)", "📐 Envelope minimum {0} (Min W × Min H)", "📐 Zbiorcze minimum {0} (Min Sz × Min W)"),
            ["ext.case.envelope.max"] = ("📐 Зведений максимум {0} (Max Ш × Max В)", "📐 Envelope maximum {0} (Max W × Max H)", "📐 Zbiorcze maksimum {0} (Max Sz × Max W)"),
            ["ext.case.other"] = ("Ніша {0}", "Niche {0}", "Nisza {0}"),
            ["ext.h.dims"] = ("Розраховані розміри ({0})", "Calculated dimensions ({0})", "Obliczone wymiary ({0})"),
            ["ext.h.gaps"] = ("Зазори та напуски ({0})", "Gaps and laps ({0})", "Luzy i zakłady ({0})"),
            ["ext.h.summary"] = ("Рекомендації та висновок", "Recommendations & summary", "Rekomendacje i podsumowanie"),
            ["ext.lbl.niche"] = ("Ніша в стіні:", "Wall niche:", "Nisza w ścianie:"),
            ["ext.lbl.box"] = ("Короб:", "Box body:", "Skrzynka:"),
            ["ext.lbl.boxears"] = ("Короб з вушками (+{0} {1}/бік):", "Box with ears (+{0} {1}/side):", "Skrzynka z uszkami (+{0} {1}/stronę):"),
            ["ext.lbl.trim"] = ("Розмір з лиштвою:", "Size with trim:", "Rozmiar z listwą:"),
            ["ext.lbl.hatch"] = ("Люк (дверцята):", "Hatch (door):", "Właz (drzwiczki):"),
            ["ext.lbl.gapear"] = ("Зазор до вушка:", "Gap to ear:", "Luz do uszka:"),
            ["ext.lbl.gapbody"] = ("Зазор до стінки короба:", "Gap to box body:", "Luz do ścianki skrzynki:"),
            ["ext.lbl.lap"] = ("Напуск лиштви на стіну:", "Trim lap on wall:", "Zakład listwy na ścianę:"),
            ["ext.lbl.hatchclr"] = ("Люк менший за лиштву:", "Hatch smaller than trim:", "Właz mniejszy od listwy:"),
            ["ext.rec.smallest"] = ("Найменша ніша групи (критичний випадок на вхід короба):\n• Чистий зазор до вушок становить {0} {1} (до стінки короба: {2} {1}).\n• Короб гарантовано вільно входить у нішу без заклинювання.",
                                    "Smallest niche of the group (critical for box fit):\n• Clear gap to ears is {0} {1} (to box body: {2} {1}).\n• The box is guaranteed to fit into the niche without jamming.",
                                    "Najmniejsza nisza w grupie (krytyczna dla wejścia skrzynki):\n• Czysty luz do uszek wynosi {0} {1} (do ścianki skrzynki: {2} {1}).\n• Skrzynka gwarantowanie mieści się w niszy bez klinowania."),
            ["ext.rec.narrowest"] = ("Найвужча ніша групи (критичний випадок на вхід короба по ширині):\n• Чистий зазор до бічних вушок становить {0} {1} (до стінки короба: {2} {1}).\n• Короб гарантовано вільно входить по ширині.",
                                     "Narrowest niche of the group (critical for horizontal box fit):\n• Clear gap to side ears is {0} {1} (to box body: {2} {1}).\n• The box is guaranteed to fit horizontally.",
                                     "Najwęższa nisza w grupie (krytyczna dla wejścia skrzynki na szerokość):\n• Czysty luz do bocznych uszek wynosi {0} {1} (do ścianki skrzynki: {2} {1}).\n• Skrzynka gwarantowanie mieści się na szerokość."),
            ["ext.rec.lowest"] = ("Найнижча ніша групи (критичний випадок на вхід короба по висоті):\n• Чистий зазор до верхнього/нижнього вушка становить {0} {1} (до стінки короба: {2} {1}).\n• Короб гарантовано вільно входить по висоті.",
                                  "Lowest niche of the group (critical for vertical box fit):\n• Clear gap to top/bottom ears is {0} {1} (to box body: {2} {1}).\n• The box is guaranteed to fit vertically.",
                                  "Najniższa nisza w grupie (krytyczna dla wejścia skrzynki na wysokość):\n• Czysty luz do górnego/dolnego uszka wynosi {0} {1} (do ścianki skrzynki: {2} {1}).\n• Skrzynka gwarantowanie mieści się na wysokość."),
            ["ext.rec.largest"] = ("Найбільша ніша групи (критичний випадок на перекриття щілини):\n• Напуск лиштви на стіну становить {0} {1} (норма: від {2} {1}).\n• Декоративна лиштва надійно перекриває монтажний зазор.",
                                   "Largest niche of the group (critical for trim lap):\n• Trim lap on the wall is {0} {1} (required: min {2} {1}).\n• The decorative trim reliably covers the mounting gap.",
                                   "Największa nisza w grupie (krytyczna dla zakładu listwy):\n• Zakład listwy na ścianę wynosi {0} {1} (norma: od {2} {1}).\n• Ozdobna listwa niezawodnie zakrywa szczelinę montażową."),
            ["ext.rec.widest"] = ("Найширша ніша групи (критичний випадок на напуск лиштви по ширині):\n• Напуск бічної лиштви на стіну становить {0} {1} (норма: від {2} {1}).\n• Декоративна лиштва надійно перекриває монтажний зазор по ширині.",
                                  "Widest niche of the group (critical for width trim lap):\n• Side trim lap on the wall is {0} {1} (required: min {2} {1}).\n• The decorative trim reliably covers the horizontal mounting gap.",
                                  "Najszersza nisza w grupie (krytyczna dla zakładu listwy na szerokość):\n• Zakład bocznej listwy na ścianę wynosi {0} {1} (norma: od {2} {1}).\n• Ozdobna listwa niezawodnie zakrywa szczelinę na szerokość."),
            ["ext.rec.tallest"] = ("Найвища ніша групи (критичний випадок на напуск лиштви по висоті):\n• Напуск верхньої/нижньої лиштви на стіну становить {0} {1} (норма: від {2} {1}).\n• Декоративна лиштва надійно перекриває монтажний зазор по висоті.",
                                   "Tallest niche of the group (critical for height trim lap):\n• Top/bottom trim lap on the wall is {0} {1} (required: min {2} {1}).\n• The decorative trim reliably covers the vertical mounting gap.",
                                   "Najwyższa nisza w grupie (krytyczna dla zakładu listwy na wysokość):\n• Zakład górnej/dolnej listwy na ścianę wynosi {0} {1} (norma: od {2} {1}).\n• Ozdobna listwa niezawodnie zakrywa szczelinę na wysokość."),
            ["ext.rec.conclusion"] = ("💡 Висновок: критичні випадки (найвужча, найнижча, найширша та найвища ніші) повністю відповідають вимогам. Усі інші ніші цієї групи гарантовано підходять — тестувати кожну окремо не потрібно.",
                                      "💡 Conclusion: critical cases (narrowest, lowest, widest, and tallest niches) fully meet all requirements. All other niches in this group are guaranteed to fit — testing each one is unnecessary.",
                                      "💡 Wniosek: przypadki krytyczne (najwęższa, najniższa, najszersza i najwyższa nisza) w pełni spełniają wymagania. Wszystkie pozostałe nisze w tej grupie na pewno pasują — nie trzeba testować każdej z osobna."),
            ["ext.legend.wall"] = ("Стіна ніші", "Niche wall", "Ściana niszy"),
            ["ext.legend.trim"] = ("Лиштва", "Trim", "Listwa"),
            ["ext.legend.box"] = ("Короб", "Box body", "Skrzynka"),
            ["ext.legend.ears"] = ("Вушка (+{0} {1})", "Tabs (+{0} {1})", "Uszka (+{0} {1})"),
            ["ext.legend.hatch"] = ("Люк", "Hatch", "Właz"),
            ["ext.empty"] = ("Спочатку натисніть «Групувати», щоб виконати аналіз груп.",
                             "Please click \"Group\" first to perform groups analysis.",
                             "Najpierw naciśnij \"Grupuj\", aby wykonać analizę grup."),

            // help window: formulas and plain explanation
            ["help.title"] = ("Формули та CAD гід", "Formulas & CAD Guide", "Wzory i przewodnik CAD"),
            ["help.tab.formulas"] = ("Формули та розрахунок", "Formulas & Calculation", "Wzory i obliczenia"),
            ["help.tab.cad"] = ("CAD гід: як міряти модель", "CAD Guide: Measuring 3D Model", "Przewodnik CAD: jak mierzyć model"),
            ["img.preview.title"] = ("Перегляд зображення", "Image Preview", "Podgląd obrazu"),
            ["img.click.enlarge"] = ("🔍 Клацніть для збільшення", "🔍 Click to enlarge", "🔍 Kliknij, aby powiększyć"),
            ["img.zoom.in"] = ("Збільшити", "Zoom In", "Powiększ"),
            ["img.zoom.out"] = ("Зменшити", "Zoom Out", "Pomniejsz"),
            ["img.zoom.fit"] = ("За розміром вікна", "Fit to window", "Dopasuj do okna"),
            ["img.zoom.reset"] = ("1:1 (оригінал)", "1:1 (original)", "1:1 (oryginał)"),
            ["img.hint"] = ("Коліщатко миші — масштаб • Затисніть ліву кнопку — переміщення • Двічі клацніть — скинути масштаб • Esc — закрити",
                            "Mouse wheel to zoom • Drag to pan • Double-click to toggle fit • Esc to close",
                            "Kółko myszy — zoom • Przeciągnij — przesuwanie • Dwuklik — dopasuj • Esc — zamknij"),

            // CAD tutorial strings
            ["help.cad.intro.title"] = ("Звідки беруться зміщення для 3D моделі", "Where CAD Model Offsets Come From", "Skąd się biorą przesunięcia dla modelu CAD"),
            ["help.cad.intro.body"] = (
                "У програмі закладено геометрію суцільногнутого виробу, де короб і лиштва утворені з одного розгорнутого листа металу шляхом згинання. " +
                "Через товщину металу, K-фактор і деформацію на лініях згину фактичний внутрішній розмір короба відрізняється від крайнього габариту лиштви на фіксовані зміщення. " +
                "Виконайте 5 простих вимірів у вашій 3D моделі (SolidWorks, Inventor тощо), щоб підставити точні параметри під вашу технологію:",
                "ToolArmory is configured for an integrated single-piece bent sheet metal hatch where the box body and outer trim flange are bent from a single flat sheet. " +
                "Due to sheet thickness, K-factors, and bend deformation, the actual inner box body differs from the outer trim flange by fixed offsets. " +
                "Perform 5 simple measurements in your 3D CAD model (SolidWorks, Inventor, etc.) to configure the exact parameters for your workshop:",
                "Program bazuje na geometrii konstrukcji giętej z jednego arkusza, gdzie skrzynka i listwa tworzą jeden element po gięciu. " +
                "Ze względu na grubość blachy, współczynnik K i odkształcenia na liniach gięcia rzeczywisty wymiar skrzynki różni się od listwy o stałe przesunięcia. " +
                "Wykonaj 5 prostych pomiarów w swoim modelu 3D (SolidWorks, Inventor itp.), aby dopasować parametry do swojej technologii:"),

            ["help.cad.s1.title"] = ("Крок 1. Зовнішній габарит відігнутої лиштви (W_trim × H_trim)",
                                     "Step 1. Outer Trim Flange Dimensions (W_trim × H_trim)",
                                     "Krok 1. Zewnętrzny wymiar listwy (W_trim × H_trim)"),
            ["help.cad.s1.body"] = (
                "Виміряйте крайній габарит лицьової лиштви (фланця). Наприклад, для базової моделі:\n" +
                "• Ширина лиштви = 968.0 мм\n" +
                "• Висота лиштви = 885.0 мм\n" +
                "Це розмір, який перекриває нішу з боку приміщення разом із декоративним напуском на стіну.",
                "Measure the outermost overall dimensions of the front bent trim flange. For example, in the baseline model:\n" +
                "• Trim width = 968.0 mm\n" +
                "• Trim height = 885.0 mm\n" +
                "This is the front dimension that covers the wall niche with decorative wall overlap.",
                "Zmierz zewnętrzny gabaryt przedniej listwy (kołnierza). Na przykład w modelu bazowym:\n" +
                "• Szerokość listwy = 968.0 mm\n" +
                "• Wysokość listwy = 885.0 mm\n" +
                "Jest to wymiar zewnętrzny, który zakrywa niszę od strony pomieszczenia z zakładem na ścianę."),
            ["help.cad.s1.cap1"] = ("Ширина лиштви: 968 мм (зовнішній край)", "Trim width: 968 mm (outer flange edge)", "Szerokość listwy: 968 mm (krawędź zewnętrzna)"),
            ["help.cad.s1.cap2"] = ("Висота лиштви: 885 мм (зовнішній край)", "Trim height: 885 mm (outer flange edge)", "Wysokość listwy: 885 mm (krawędź zewnętrzna)"),

            ["help.cad.s2.title"] = ("Крок 2. Тіло короба після згину листа (W_box × H_box)",
                                     "Step 2. Internal Box Body After Bending (W_box × H_box)",
                                     "Krok 2. Korpus skrzynki po gięciu blachy (W_box × H_box)"),
            ["help.cad.s2.body"] = (
                "За допомогою інструмента Measure (Виміряти) у вашій CAD-системі виберіть дві протилежні паралельні стінки короба. " +
                "У результаті згинання листового металу розмір має десяткові частки:\n" +
                "• Фактична ширина короба = 851.8 мм\n" +
                "• Фактична висота короба = 767.2 мм",
                "Using the Measure tool in your CAD software, select two opposing parallel faces of the box body. " +
                "Due to sheet metal bend radii and deductions, the result has decimal millimetres:\n" +
                "• Actual box width = 851.8 mm\n" +
                "• Actual box height = 767.2 mm",
                "Za pomocą narzędzia Zmierz (Measure) w programie CAD wybierz dwie przeciwległe równoległe ścianki skrzynki. " +
                "W wyniku gięcia wymiary mają wartości dziesiętne:\n" +
                "• Rzeczywista szerokość skrzynki = 851.8 mm\n" +
                "• Rzeczywista wysokość skrzynki = 767.2 mm"),
            ["help.cad.s2.cap1"] = ("Ширина короба: 851.8 мм (SolidWorks Measure)", "Box width: 851.8 mm (SolidWorks Measure)", "Szerokość skrzynki: 851.8 mm (SolidWorks Measure)"),
            ["help.cad.s2.cap2"] = ("Висота короба: 767.2 мм (SolidWorks Measure)", "Box height: 767.2 mm (SolidWorks Measure)", "Wysokość skrzynki: 767.2 mm (SolidWorks Measure)"),

            ["help.cad.s3.title"] = ("Крок 3. Розрахунок дельти «Лиштва − короб» (TrimDiff)",
                                     "Step 3. Calculate \"Trim − Box\" Bend Offsets (TrimDiff)",
                                     "Krok 3. Obliczenie różnicy \"Listwa − skrzynka\" (TrimDiff)"),
            ["help.cad.s3.body"] = (
                "Відніміть розмір стінок короба від повного габариту лиштви:\n" +
                "• По ширині (TrimDiffW): 968.0 − 851.8 = 116.2 мм\n" +
                "• По висоті (TrimDiffH): 885.0 − 767.2 = 117.8 мм\n\n" +
                "Введіть ці значення у полі «Лиштва − короб (Ш/В): 116,2 / 117,8» (або у вікні «Налаштування…»). " +
                "Програма автоматично відніматиме їх від габариту лиштви, забезпечуючи точний розрахунок тіла короба під вашу CAD-збірку.",
                "Subtract the box body size from the outer trim dimensions:\n" +
                "• Width offset (TrimDiffW): 968.0 − 851.8 = 116.2 mm\n" +
                "• Height offset (TrimDiffH): 885.0 − 767.2 = 117.8 mm\n\n" +
                "Enter these values into the \"Trim − box (W/H): 116.2 / 117.8\" field (or in \"Settings…\"). " +
                "The program automatically subtracts them from the trim size, ensuring the box body matches your CAD model.",
                "Odejmij wymiary skrzynki od wymiarów zewnętrznych listwy:\n" +
                "• Szerokość (TrimDiffW): 968.0 − 851.8 = 116.2 mm\n" +
                "• Wysokość (TrimDiffH): 885.0 − 767.2 = 117.8 mm\n\n" +
                "Wpisz te wartości w polu \"Listwa − skrz. (Sz/W): 116,2 / 117,8\" (lub w \"Ustawienia…\"). " +
                "Program automatycznie odejmie je od wymiaru listwy, dopasowując skrzynkę do Twojego modelu CAD."),
            ["help.cad.s3.formula"] = ("TrimDiffW = TrimW − BoxW = 968.0 − 851.8 = 116.2 мм\nTrimDiffH = TrimH − BoxH = 885.0 − 767.2 = 117.8 мм",
                                       "TrimDiffW = TrimW − BoxW = 968.0 − 851.8 = 116.2 mm\nTrimDiffH = TrimH − BoxH = 885.0 − 767.2 = 117.8 mm",
                                       "TrimDiffW = TrimW − BoxW = 968.0 − 851.8 = 116.2 mm\nTrimDiffH = TrimH − BoxH = 885.0 − 767.2 = 117.8 mm"),

            ["help.cad.s4.title"] = ("Крок 4. Світловий отвір та розмір дверцят люка (HatchDiff)",
                                     "Step 4. Clear Opening and Hatch Door Size (HatchDiff)",
                                     "Krok 4. Prześwit i wymiary drzwiczek włazu (HatchDiff)"),
            ["help.cad.s4.body"] = (
                "Виміряйте внутрішній світловий отвір або дверцята люка (на прикладі: 836.4 × 753.8 мм). " +
                "Різниця від зовнішньої лиштви становить:\n" +
                "• По ширині (HatchDiffW): 968.0 − 836.4 = 131.6 мм\n" +
                "• По висоті (HatchDiffH): 885.0 − 753.8 = 131.2 мм\n\n" +
                "Ці значення вказуються в полі «Лиштва − люк (Ш/В): 131,6 / 131,2» і визначають розмір люка для виготовлення.",
                "Measure the clear opening or hatch door in your CAD model (in this example: 836.4 × 753.8 mm). " +
                "The offset from the outer trim is:\n" +
                "• Width offset (HatchDiffW): 968.0 − 836.4 = 131.6 mm\n" +
                "• Height offset (HatchDiffH): 885.0 − 753.8 = 131.2 mm\n\n" +
                "These values are specified in the \"Trim − hatch (W/H): 131.6 / 131.2\" field to compute the manufactured hatch door size.",
                "Zmierz prześwit lub drzwiczki włazu w modelu CAD (na przykładzie: 836.4 × 753.8 mm). " +
                "Różnica względem listwy wynosi:\n" +
                "• Szerokość (HatchDiffW): 968.0 − 836.4 = 131.6 mm\n" +
                "• Wysokość (HatchDiffH): 885.0 − 753.8 = 131.2 mm\n\n" +
                "Wartości te wpisuje się w polu \"Listwa − właz (Sz/W): 131,6 / 131,2\" i określają one wymiar drzwiczek."),
            ["help.cad.s4.cap1"] = ("Світловий отвір люка: 836.4 × 753.8 мм", "Hatch door opening: 836.4 × 753.8 mm", "Prześwit włazu: 836.4 × 753.8 mm"),

            ["help.cad.s5.title"] = ("Крок 5. Монтажні вушка та глибина короба",
                                     "Step 5. Mounting Tabs and Box Depth",
                                     "Krok 5. Uszka montażowe i głębokość skrzynki"),
            ["help.cad.s5.body"] = (
                "• Вушка: плоскі монтажні планки на стінках короба виступають на 1 мм на кожен бік (поле «Вушка, мм/бік: 1»). " +
                "Програма враховує їх при перевірці вільного проходу в найвужчу нішу.\n" +
                "• Глибина: стандартна глибина короба в стіну (за замовчуванням 80 мм). Вона використовується для колонки " +
                "«Креслення (Ш×В×Г, мм)» (наприклад: 852 × 768 × 80 мм) разом із налаштованим округленням.",
                "• Mounting tabs (ears): flat tabs stick out beyond the box body by 1 mm on each side (\"Ears, mm/side: 1\"). " +
                "The program includes them when verifying that the box freely fits into the smallest niche.\n" +
                "• Depth: standard box depth into the wall (default 80 mm). Used for the " +
                "\"Drawing (W×H×D, mm)\" callout column (e.g. 852 × 768 × 80 mm) according to the configured rounding mode.",
                "• Uszka montażowe: płaskie uszka wystają poza ściankę skrzynki o 1 mm z każdej strony (\"Uszka, mm/stronę: 1\"). " +
                "Program uwzględnia je przy sprawdzaniu swobodnego wejścia w najmniejszą niszę.\n" +
                "• Głębokość: standardowa głębokość skrzynki w ścianę (domyślnie 80 mm). Jest używana w kolumnie " +
                "\"Rysunek (Sz×W×G, mm)\" (np. 852 × 768 × 80 mm) zgodnie z wybranym zaokrągleniem."),

            ["help.h.what"] = ("Що робить програма", "What the program does", "Co robi program"),
            ["help.what"] = (
                "У кожній ніші в стіні буде ящик із ревізійним люком. Робити окремий ящик під кожну нішу дорого, бо розміри ніш трохи відрізняються. " +
                "Програма об’єднує ніші зі схожими розмірами в якомога меншу кількість груп, щоб для кожної групи виготовити один стандартний ящик.",
                "A box with an inspection hatch goes into every wall niche. Making a separate box for every niche is expensive because niche sizes differ slightly. " +
                "The program joins niches of similar size into the smallest possible number of groups, so that one standard box can be made for each group.",
                "W każdej niszy w ścianie zostanie zamontowana skrzynka z włazem rewizyjnym. Robienie osobnej skrzynki do każdej niszy jest drogie, bo wymiary nisz nieco się różnią. " +
                "Program łączy nisze o podobnych wymiarach w jak najmniejszą liczbę grup, aby dla każdej grupy wykonać jedną standardową skrzynkę."),

            ["help.h.params"] = ("Параметри простими словами", "Parameters in plain words", "Parametry prostymi słowami"),
            ["help.params"] = (
                "• Зазор — вільний простір між коробом і стінками ніші з кожного боку (щоб короб увійшов у нішу).\n" +
                "• Вушка — плоскі монтажні вушка зверху, знизу і по бокам короба (за замовчуванням 1 мм на сторону, можна 0).\n" +
                "• Лиштва — на скільки декоративна накладка виступає за межі короба з кожного боку.\n" +
                "• Мін. напуск — мінімум, на скільки лиштва має заходити на стіну навколо ніші, щоб закрити щілину.\n" +
                "• Люк менший за лиштву (Ш / В) — на скільки ширина та висота люка менші за зовнішній габарит лиштви (за замовчуванням 131,6 та 131,2 мм, сюди вже входять зазори на відкривання).",
                "• Gap — free space between the box and the niche walls on each side (so that the box fits into the niche).\n" +
                "• Ears — flat mounting tabs on top, bottom and sides of the box (default 1 mm per side, 0 allowed).\n" +
                "• Trim — how far the decorative trim sticks out beyond the box on each side.\n" +
                "• Min. lap — the minimum the trim must overlap the wall around the niche to hide the gap.\n" +
                "• Hatch smaller than trim (W / H) — how much smaller the hatch width and height are than the outer trim dimensions (default 131.6 and 131.2 mm, including opening clearance).",
                "• Luz — wolna przestrzeń między skrzynką a ściankami niszy z każdej strony (aby skrzynka weszła do niszy).\n" +
                "• Uszka — płaskie uszka montażowe na górze, dole i bokach skrzynki (domyślnie 1 mm na stronę, dopuszczalne 0).\n" +
                "• Listwa — o ile ozdobna listwa wystaje poza skrzynkę z każdej strony.\n" +
                "• Min. zakład — minimum, o jakie listwa musi nachodzić na ścianę wokół niszy, aby zakryć szczelinę.\n" +
                "• Właz mniejszy od listwy (Sz / W) — o ile szerokość i wysokość włazu są mniejsze od zewnętrznego wymiaru z listwą (domyślnie 131,6 i 131,2 mm, wraz z luzem na otwieranie)."),

            ["help.h.how"] = ("Як групуються ніші", "How niches are grouped", "Jak grupowane są nisze"),
            ["help.how"] = (
                "Усі розміри рахуються в міліметрах. Одна група — це ніші, у яких і ширина, і висота відрізняються не більше ніж на «допуск розкиду» " +
                "(за замовчуванням він симетричний з усіх сторін, а в «Налаштування…» можна увімкнути окремий допуск для ширини і висоти). " +
                "Ящик робиться під найменшу нішу групи, тож у більші ніші він входить із трохи більшою щілиною, яку ховає лиштва. " +
                "Програма точним перебором шукає найменшу кількість таких груп, що охоплюють усі ніші, а ніші на межі кількох груп відносить туди, де максимальний зазор буде найменшим.",
                "All sizes are calculated in millimetres. One group is a set of niches whose width and height both differ by no more than the \"spread tolerance\" " +
                "(symmetric on all sides by default; separate tolerance for width and height can be enabled in \"Settings…\"). " +
                "The box is made for the smallest niche of the group, so in larger niches it fits with a slightly bigger gap, which the trim hides. " +
                "The program uses an exact search to find the smallest number of such groups that cover all niches, and assigns borderline niches that fit into several groups so that the maximum gap is minimal.",
                "Wszystkie wymiary są liczone w milimetrach. Jedna grupa to nisze, w których zarówno szerokość, jak i wysokość różnią się nie więcej niż o \"tolerancję rozrzutu\" " +
                "(domyślnie symetryczną ze wszystkich stron; w \"Ustawienia…\" można włączyć osobną tolerancję dla szerokości i wysokości). " +
                "Skrzynka jest robiona na najmniejszą niszę w grupie, więc w większych niszach pasuje z nieco większą szczeliną, którą zakrywa listwa. " +
                "Program dokładnym przeszukiwaniem znajduje najmniejszą liczbę takich grup obejmujących wszystkie nisze, a nisze pasujące do kilku grup przypisuje tak, aby maksymalny luz był jak najmniejszy."),

            ["help.h.formulas"] = ("Формули (усі розміри в мм)", "Formulas (all sizes in mm)", "Wzory (wszystkie wymiary w mm)"),
            ["help.formulas"] = (
                "макс. зазор з одного боку  = лиштва − мін. напуск\n" +
                "допуск розкиду (Ш і В)     = 2 × (макс. зазор − (зазор + вушка))\n" +
                "розмір короба              = найменша ніша групи − 2 × (зазор + вушка)\n" +
                "розмір з лиштвою           = розмір короба + 2 × лиштва\n" +
                "розмір люка (Ш × В)        = (ширина з лиштвою − відступ Ш) × (висота з лиштвою − відступ В)\n" +
                "зазор з одного боку        = (зазор + вушка) + (найбільша ніша − найменша ніша) / 2\n" +
                "напуск лиштви на стіну     = лиштва − зазор з одного боку",
                "max gap per side           = trim − min. lap\n" +
                "spread tolerance (W and H) = 2 × (max gap − (gap + ears))\n" +
                "box size                   = smallest niche of the group − 2 × (gap + ears)\n" +
                "size with trim             = box size + 2 × trim\n" +
                "hatch size (W × H)         = (trim width − diff W) × (trim height − diff H)\n" +
                "gap per side               = (gap + ears) + (largest niche − smallest niche) / 2\n" +
                "trim lap on the wall       = trim − gap per side",
                "maks. luz z jednej strony  = listwa − min. zakład\n" +
                "tolerancja rozrzutu (Sz,W) = 2 × (maks. luz − (luz + uszka))\n" +
                "rozmiar skrzynki           = najmniejsza nisza w grupie − 2 × (luz + uszka)\n" +
                "rozmiar z listwą           = rozmiar skrzynki + 2 × listwa\n" +
                "rozmiar włazu (Sz × W)     = (szer. z listwą − różnica Sz) × (wys. z listwą − różnica W)\n" +
                "luz z jednej strony        = (luz + uszka) + (największa nisza − najmniejsza nisza) / 2\n" +
                "zakład listwy na ścianie   = listwa − luz z jednej strony"),

            ["help.h.example"] = ("Приклад з вашими поточними числами (мм)", "Example with your current numbers (mm)", "Przykład z Twoimi aktualnymi liczbami (mm)"),
            ["help.example"] = (
                "Зазор {0}, вушка {11}, лиштва {1}, мін. напуск {2}, люк менший за лиштву на {3} / {10}.\n" +
                "макс. зазор = {1} − {2} = {4}\n" +
                "допуск розкиду = 2 × ({4} − ({0}+{11})) = {5}\n" +
                "Нехай найменша ніша групи 840 × 890:\n" +
                "короб = (840 − 2×({0}+{11})) × (890 − 2×({0}+{11})) = {6} × {7}\n" +
                "з лиштвою = ({6} + 2×{1}) × ({7} + 2×{1}) = {12} × {13}\n" +
                "люк = ({12} − {3}) × ({13} − {10}) = {8} × {9}",
                "Gap {0}, ears {11}, trim {1}, min. lap {2}, hatch smaller than trim by {3} / {10}.\n" +
                "max gap = {1} − {2} = {4}\n" +
                "spread tolerance = 2 × ({4} − ({0}+{11})) = {5}\n" +
                "Let the smallest niche of a group be 840 × 890:\n" +
                "box = (840 − 2×({0}+{11})) × (890 − 2×({0}+{11})) = {6} × {7}\n" +
                "with trim = ({6} + 2×{1}) × ({7} + 2×{1}) = {12} × {13}\n" +
                "hatch = ({12} − {3}) × ({13} − {10}) = {8} × {9}",
                "Luz {0}, uszka {11}, listwa {1}, min. zakład {2}, właz mniejszy od listwy o {3} / {10}.\n" +
                "maks. luz = {1} − {2} = {4}\n" +
                "tolerancja rozrzutu = 2 × ({4} − ({0}+{11})) = {5}\n" +
                "Niech najmniejsza nisza w grupie ma 840 × 890:\n" +
                "skrzynka = (840 − 2×({0}+{11})) × (890 − 2×({0}+{11})) = {6} × {7}\n" +
                "z listwą = ({6} + 2×{1}) × ({7} + 2×{1}) = {12} × {13}\n" +
                "właz = ({12} − {3}) × ({13} − {10}) = {8} × {9}"),
            ["help.example.negative"] = (
                "Увага: з такими числами допуск від’ємний, групування неможливе. Збільште лиштву або зменшіть мін. напуск чи зазор.",
                "Warning: with these numbers the tolerance is negative, so grouping is impossible. Increase the trim or decrease the min. lap or the gap.",
                "Uwaga: przy tych liczbach tolerancja jest ujemna, więc grupowanie jest niemożliwe. Zwiększ listwę albo zmniejsz min. zakład lub luz."),

            ["help.h.table"] = ("Як читати таблицю", "How to read the table", "Jak czytać tabelę"),
            ["help.table"] = (
                "• шт — скільки ніш у групі (усі вони отримають однаковий ящик).\n" +
                "• Ніша — найменша і найбільша ніша групи.\n" +
                "• Ящик і Люк — розміри, які треба виготовити для групи.\n" +
                "• Макс. зазор — найбільша щілина з одного боку серед ніш групи.\n" +
                "• Мін. напуск — найменше перекриття стіни лиштвою в групі (чим більше, тим краще).\n" +
                "• Склад — які саме ніші з яких під’їздів увійшли до групи.",
                "• pcs — how many niches are in the group (all of them get the same box).\n" +
                "• Niche — the smallest and the largest niche of the group.\n" +
                "• Box and Hatch — the sizes to be manufactured for the group.\n" +
                "• Max gap — the largest gap per side among the niches of the group.\n" +
                "• Min. lap — the smallest overlap of the wall by the trim in the group (the bigger, the better).\n" +
                "• Composition — which niches from which entrances belong to the group.",
                "• szt. — ile nisz jest w grupie (wszystkie dostaną taką samą skrzynkę).\n" +
                "• Nisza — najmniejsza i największa nisza w grupie.\n" +
                "• Skrzynka i Właz — wymiary do wykonania dla grupy.\n" +
                "• Maks. luz — największa szczelina z jednej strony wśród nisz w grupie.\n" +
                "• Min. zakład — najmniejsze nachodzenie listwy na ścianę w grupie (im większe, tym lepiej).\n" +
                "• Skład — które nisze z których klatek należą do grupy."),
        };
    }
}
