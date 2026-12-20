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
            ["propmerge.btn.dup_keep_cfg"] = ("📌 Залишити в конфіг. (прибрати з Custom)", "📌 Keep in Configs (remove Custom)", "📌 Zostaw w Konf. (usuń Ogólne)"),
            ["propmerge.btn.dup_keep_cfg.tip"] = ("Для виділених рядків (або всіх дублів): якщо в конфігурації порожньо — спочатку скопіює сире значення з Custom, потім видалить дубль із Custom.", "For selected rows (or all duplicates): copies raw value from Custom if configuration is empty, then removes the shadowed Custom copy.", "Dla zaznaczonych wierszy (lub wszystkich duplikatów): kopiuje surową wartość z Ogólnych, jeśli konfiguracja jest pusta, a następnie usuwa kopię z Ogólnych."),
            ["propmerge.btn.dup_keep_cust"] = ("📌 Перенести в Custom (прибрати з конфіг.)", "📌 Move to Custom (remove Configs)", "📌 Przenieś do Ogólnych (usuń Konf.)"),
            ["propmerge.btn.dup_keep_cust.tip"] = ("Для виділених рядків (або всіх дублів): переносить сире значення з конфігурацій у Custom і видаляє копії з конфігурацій.", "For selected rows (or all duplicates): moves raw value from configurations to Custom and removes configuration copies.", "Dla zaznaczonych wierszy (lub wszystkich duplikatów): przenosi surową wartość z konfiguracji do Ogólnych i usuwa kopie z konfiguracji."),
            ["propmerge.btn.normalize_all"] = ("✓ Нормалізувати все за схемою", "✓ Normalize All by Schema", "✓ Normalizuj wg schematu"),
            ["propmerge.btn.normalize_all.tip"] = ("Автоматично розкладає стандартні поля ЄСКД/ISO по правильних вкладках (Найменування/Позначення/Формат/Маса/Матеріал/Розділ → Конфігурації; Код документа/Розробив/Перевірив/Організація/Літера → Custom) із перейменуванням синонімів.", "Automatically places standard ESKD/ISO fields onto their target tabs (Description/PartNo/Format/Weight/Material/Category → Configs; DocCode/Author/Checker/Company/Revision → Custom) including synonym renames.", "Automatycznie rozkłada standardowe pola na właściwe karty (Nazwa/Oznaczenie/Format/Masa/Materiał/Dział → Konfiguracje; Kod dokumentu/Opracował/Sprawdził/Firma/Rewizja → Ogólne) wraz ze zmianą synonimów."),
            ["propmerge.btn.reset_actions"] = ("↺ Скинути вибір", "↺ Reset Actions", "↺ Resetuj wybór"),
            ["propmerge.col.issue"] = ("Статус / Діагностика", "Status / Diagnostics", "Status / Diagnostyka"),
            ["propmerge.col.shadow"] = ("Перекриття (Shadowing)", "Shadowing (SW Priority)", "Przesłanianie (Priorytet SW)"),
            ["propmerge.shadow.ignored"] = ("⚠ Ігнорується (перекрито)", "⚠ Ignored (shadowed)", "⚠ Ignorowane (przesłonięte)"),
            ["propmerge.shadow.ignored.tip"] = ("Властивість існує одночасно в Custom і в Конфігурації. SolidWorks використовує значення з Конфігурації, а це значення в Custom ігнорується.", "Property exists in both Custom and Configuration tabs. SolidWorks uses the Configuration value and ignores this Custom value.", "Właściwość istnieje w Ogólnych i Konfiguracji. SolidWorks używa wartości z Konfiguracji, a tę wartość w Ogólnych ignoruje."),
            ["propmerge.shadow.active"] = ("★ Діє в SW (перекриває Custom)", "★ Active in SW (shadows Custom)", "★ Aktywne w SW (przesłania Ogólne)"),
            ["propmerge.shadow.active.tip"] = ("У SolidWorks конфігурація має вищий пріоритет над Custom — реально діє саме це значення, а копія в Custom є зайвою.", "In SolidWorks, Configuration properties shadow Custom — this value is the active one and the Custom copy is shadowed.", "W SolidWorks właściwości konfiguracji przesłaniają Ogólne — ta wartość jest aktywna, a kopia w Ogólnych jest nadmiarowa."),
            ["propmerge.col.rename"] = ("Перейменувати в…", "Rename to…", "Zmień nazwę na…"),
            ["propmerge.issue.cross_conflict"] = ("⚠ Конфлікт Custom ≠ Конф.", "⚠ Custom ≠ Config conflict", "⚠ Konflikt Ogólne ≠ Konf."),
            ["propmerge.issue.cross_dup"] = ("🔁 Дублікат на 2 вкладках", "🔁 Duplicate in both tabs", "🔁 Duplikat w obu kartach"),
            ["propmerge.issue.file_conflict"] = ("⚡ Різні значення у файлах", "⚡ Differs across files", "⚡ Różne wartości w plikach"),
            ["propmerge.issue.empty_broken"] = ("❌ Порожнє / бите $PRP", "❌ Empty / broken $PRP", "❌ Puste / błędne $PRP"),
            ["propmerge.issue.ok"] = ("✓ Ок", "✓ OK", "✓ OK"),
            ["propmerge.scan_summary"] = ("Знайдено властивостей: {0} (із них проблем/дублів/сміття: {1}). Оберіть дії та натисніть «Застосувати».", "Found {0} propert(ies) ({1} issue/duplicate/broken). Choose actions and click Apply.", "Znaleziono właściwości: {0} (problemów/duplikatów: {1}). Wybierz akcje i kliknij Zastosuj."),
            ["propmerge.marked_count"] = ("Позначено дій: {0} рядк(ів). Перевірте таблицю та натисніть «Застосувати».", "Marked {0} row(s). Review the table and click Apply.", "Zaznaczono akcji: {0} wiersz(y). Sprawdź tabelę i kliknij Zastosuj."),
            ["propmerge.normalized_count"] = ("Нормалізація за схемою: позначено {0} рядк(ів). Перевірте таблицю та натисніть «Застосувати».", "Schema normalization: marked {0} row(s). Review the table and click Apply.", "Normalizacja wg schematu: zaznaczono {0} wiersz(y). Sprawdź tabelę i kliknij Zastosuj."),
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
            ["gear.det.df_opt"] = ("df (опц.):", "df (opt.):", "df (opc.):"),
            ["gear.det.k_hint"] = ("📏 Оптимальний охват для W: міряти по {0} зубах (k = {0})", "📏 Recommended W span: measure across {0} teeth (k = {0})", "📏 Zalecany pomiar W: mierz przez {0} zębów (k = {0})"),
            ["gear.det.err_df_ge_da"] = ("❌ Помилка вводу: df має бути меншим за da (перевірте цифри заміру).", "❌ Input error: df must be smaller than da (check measured digits).", "❌ Błąd danych: df musi być mniejsze niż da."),
            ["gear.det.warn_height_mismatch"] = ("⚠ Підозра на помилку заміру! da − df = {0:0.##} мм, очікується ≈ 4.5·m = {1:0.##} мм (для m={2}, відхилення {3:0.#}%). Ймовірно, губки штангенциркуля не дістали до дна впадини або помилка у цифрі da / df.", "⚠ Measurement sanity warning! da − df = {0:0.##} mm, expected ≈ 4.5·m = {1:0.##} mm (for m={2}, off by {3:0.#}%). Caliper jaws likely did not reach the tooth root or a digit in da / df is wrong.", "⚠ Podejrzenie błędu pomiaru! da − df = {0:0.##} mm, oczekiwano ≈ 4.5·m = {1:0.##} mm (dla m={2}, odchylenie {3:0.#}%). Szczęki suwmiarki mogły nie sięgnąć dna wrębu lub błędna cyfra w da/df."),
            ["gear.det.w_wear"] = ("Знос по товщині зуба ΔW ≈ {0:+0.###;-0.###;0} мм (відносно {1})", "Tooth thickness delta ΔW ≈ {0:+0.###;-0.###;0} mm (vs {1})", "Różnica grubości zęba ΔW ≈ {0:+0.###;-0.###;0} mm (wzgl. {1})"),
            ["gear.det.btn_rev_w"] = ("🎯 Розрахувати x за W", "🎯 Reverse x from W", "🎯 Oblicz x z W"),
            ["gear.det.btn_rev_w.tip"] = ("Обчислює точний коефіцієнт зміщення x і знос зуба (мм) за фактичним заміром спільної нормалі W.", "Calculates exact profile shift x and tooth wear (mm) from measured base tangent length W.", "Oblicza dokładny współczynnik przesunięcia x i zużycie zęba (mm) z pomiaru W."),
            ["gear.det.err_no_w"] = ("Спершу введіть фактичний замір спільної нормалі W у полі W.", "Enter the measured base tangent length W first.", "Najpierw wpisz zmierzoną długość pomiarową W."),
            ["gear.det.rev_w_msg"] = ("Зворотний розрахунок за W (m = {0}, z = {1}, k = {2}):\n• Фактичний замір W = {3:0.###} мм\n• Коефіцієнт зміщення x(W) = {4:+0.####;-0.####;0}\n• Номінальна W (при x=0) = {5:0.###} мм\n• Різниця / знос зуба (W₀ − W) = {6:+0.###;-0.###;0} мм\n\nЗначення застосовано до калькулятора.", "Reverse calculation from W (m = {0}, z = {1}, k = {2}):\n• Measured W = {3:0.###} mm\n• Profile shift x(W) = {4:+0.####;-0.####;0}\n• Nominal W (at x=0) = {5:0.###} mm\n• Tooth thickness delta (W₀ − W) = {6:+0.###;-0.###;0} mm\n\nValues applied to the calculator.", "Obliczenie odwrotne z W (m = {0}, z = {1}, k = {2}):\n• Zmierzone W = {3:0.###} mm\n• Przesunięcie x(W) = {4:+0.####;-0.####;0}\n• Nominalne W (x=0) = {5:0.###} mm\n• Różnica / zużycie (W₀ − W) = {6:+0.###;-0.###;0} mm\n\nWartości zastosowano w kalkulatorze."),
            ["gear.lbl.aw"] = ("Факт. міжосьова aw (мм):", "Actual center aw (mm):", "Rzeczywista oś aw (mm):"),
            ["gear.lbl.aw.tip"] = ("Опційно: введіть фактичну міжосьову відстань aw, щоб розрахувати сумарне зміщення x₁+x₂", "Optional: enter actual center distance aw to solve required total shift x₁+x₂", "Opcjonalnie: podaj rzeczywistą odległość osi aw, aby obliczyć x₁+x₂"),
            ["gear.btn.apply_aw"] = ("↳ Підставити x₁, x₂", "↳ Apply x₁, x₂", "↳ Wstaw x₁, x₂"),
            ["gear.aw.result"] = ("αw = {0:0.##}° | xΣ = {1:+0.###;-0.###;0} → рек.: x₁={2:+0.###;-0.###;0}, x₂={3:+0.###;-0.###;0}", "αw = {0:0.##}° | xΣ = {1:+0.###;-0.###;0} → rec.: x₁={2:+0.###;-0.###;0}, x₂={3:+0.###;-0.###;0}", "αw = {0:0.##}° | xΣ = {1:+0.###;-0.###;0} → zal.: x₁={2:+0.###;-0.###;0}, x₂={3:+0.###;-0.###;0}"),
            ["gear.aw.outofrange"] = ("⚠ aw поза діапазоном евольвентного зачеплення (ділильна a = {0:0.##} мм)", "⚠ aw outside involute mesh range (reference a = {0:0.##} mm)", "⚠ aw poza zakresem zazębienia ewolwentowego (a = {0:0.##} mm)"),
            ["gear.det.apply"] = ("Підставити m і x₁", "Apply m & x₁", "Zastosuj m i x₁"),
            ["gear.warn.undercut_x"] = ("⚠ z₁ < 17: для уникнення підрізання задайте x₁ ≥ {0}", "⚠ z₁ < 17: set profile shift x₁ ≥ {0} to avoid undercut", "⚠ z₁ < 17: ustaw przesunięcie x₁ ≥ {0}"),
            ["gear.warn.undercut_wheel"] = ("⚠ Колесо {0} (z={1} < 17): ризик підрізання зуба — задайте x ≥ {2}.", "⚠ Gear {0} (z={1} < 17): risk of tooth undercutting — set x ≥ {2}.", "⚠ Koło {0} (z={1} < 17): ryzyko podcięcia zęba — ustaw x ≥ {2}."),
            ["gear.warn.pointing_wheel"] = ("⚠ Колесо {0}: загострення вершини зуба (sa = {1:0.###} мм < 0.25·m = {2:0.###} мм) — зменште x.", "⚠ Gear {0}: tooth tip too sharp/pointed (sa = {1:0.###} mm < 0.25·m = {2:0.###} mm) — reduce x.", "⚠ Koło {0}: zaostrzenie wierzchołka zęba (sa = {1:0.###} mm < 0.25·m = {2:0.###} mm) — zmniejsz x."),
            ["gear.warn.low_contact"] = ("⚠ Малий коефіцієнт перекриття εα = {0:0.##} (< 1.15) — передача працюватиме з ударами.", "⚠ Low contact ratio εα = {0:0.##} (< 1.15) — rough meshing.", "⚠ Niski współczynnik przyporu εα = {0:0.##} (< 1.15)."),
            ["gear.warn.jamming"] = ("❌ ЗАКЛИНЮВАННЯ передачі! Радіальний зазор c = {0:0.###} мм ≤ 0 при aw = {1:0.###} мм — зменште зміщення x або збільште aw.", "❌ MESH JAMMING! Radial clearance c = {0:0.###} mm ≤ 0 at aw = {1:0.###} mm — reduce shift x or increase aw.", "❌ ZAKLESZCZENIE przekładni! Luz wierzchołkowy c = {0:0.###} mm ≤ 0 przy aw = {1:0.###} mm."),
            ["gear.btn.eskd_copy"] = ("📋 Таблиця ЄСКД", "📋 ESKD Table", "📋 Tabela parametrów"),
            ["gear.btn.eskd_copy.tip"] = ("Копіювати готову таблицю параметрів зубчастого колеса (ДСТУ / ЄСКД) для вставки в SolidWorks або Excel.", "Copy formatted gear parameter table (TSV) ready to paste into SolidWorks drawing table or Excel.", "Kopiuj gotową tabelę parametrów koła zębatego do wklejenia w SolidWorks lub Excel."),
            ["gear.btn.eskd_csv"] = ("💾 ЄСКД (.csv)", "💾 Table (.csv)", "💾 Tabela (.csv)"),
            ["gear.btn.sw_eq"] = ("⚙ SW Equations", "⚙ SW Equations", "⚙ SW Equations"),
            ["gear.btn.sw_eq.tip"] = ("Експорт файлу equations.txt для SolidWorks (Інструменти → Рівняння → Імпорт).", "Export equations.txt for SolidWorks (Tools → Equations → Import).", "Eksportuj equations.txt do SolidWorks (Narzędzia → Równania → Importuj)."),
            ["gear.btn.sw_crv"] = ("📐 Евольвента (.sldcrv)", "📐 Involute (.sldcrv)", "📐 Ewolwenta (.sldcrv)"),
            ["gear.btn.sw_crv.tip"] = ("Експорт точного профілю евольвенти зі зміщенням x у форматі XYZ (.sldcrv) для SolidWorks (Вставка → Крива → Крива через точки XYZ).", "Export exact shifted involute flank points (.sldcrv) for SolidWorks (Insert → Curve → Curve Through XYZ Points).", "Eksportuj punkty ewolwenty z przesunięciem x (.sldcrv) dla SolidWorks (Krzywa przez punkty XYZ)."),
            ["gear.eskd.col.param"] = ("Параметр", "Parameter", "Parametr"),
            ["gear.eskd.col.sym"] = ("Позначення", "Symbol", "Oznaczenie"),
            ["gear.eskd.col.val"] = ("Значення", "Value", "Wartość"),
            ["gear.eskd.row.m"] = ("Модуль", "Module", "Moduł"),
            ["gear.eskd.row.z"] = ("Число зубців", "Number of teeth", "Liczba zębów"),
            ["gear.eskd.row.beta"] = ("Кут нахилу", "Helix angle", "Kąt pochylenia linii zęba"),
            ["gear.eskd.row.dir"] = ("Напрямок лінії зуба", "Hand of helix", "Kierunek linii zęba"),
            ["gear.eskd.row.contour"] = ("Вихідний контур", "Basic rack profile", "Zarys odniesienia"),
            ["gear.eskd.row.contour_val"] = ("ДСТУ ГОСТ 13755 (α=20°)", "ISO 53 (α=20°)", "PN-ISO 53 (α=20°)"),
            ["gear.eskd.row.x"] = ("Коефіцієнт зміщення вихідного контуру", "Profile shift coefficient", "Współczynnik przesunięcia zarysu"),
            ["gear.eskd.row.accuracy"] = ("Ступінь точності", "Accuracy grade", "Klasa dokładności"),
            ["gear.eskd.row.accuracy_val"] = ("8-B ГОСТ 1643", "ISO 1328 Grade 8", "ISO 1328 kl. 8"),
            ["gear.eskd.row.w"] = ("Довжина спільної нормалі", "Base tangent length", "Długość pomiarowa przez zęby"),
            ["gear.eskd.row.d"] = ("Ділильний діаметр", "Pitch diameter", "Średnica podziałowa"),
            ["gear.eskd.row.h"] = ("Висота зуба", "Whole tooth depth", "Wysokość zęba"),
            ["gear.eskd.row.aw"] = ("Міжосьова відстань", "Operating center distance", "Odległość osi"),
            ["gear.eskd.copied"] = ("📋 Таблицю параметрів ЄСКД скопійовано в буфер (TSV) — можна вставляти прямо в таблицю SolidWorks або Excel.", "📋 Gear parameter table copied to clipboard (TSV) — paste directly into SolidWorks or Excel.", "📋 Tabela parametrów skopiowana do schowka (TSV) — wklej w SolidWorks lub Excel."),
            ["gear.export.saved"] = ("💾 Таблицю збережено:\n{0}", "💾 Table saved:\n{0}", "💾 Tabela zapisana:\n{0}"),
            ["gear.export.sw_eq_saved"] = ("⚙ Файл рівнянь SolidWorks збережено:\n{0}\n\nУ SolidWorks: Інструменти → Рівняння → Імпорт.", "⚙ SolidWorks equations file saved:\n{0}\n\nIn SolidWorks: Tools → Equations → Import.", "⚙ Plik równań SolidWorks zapisany:\n{0}\n\nW SolidWorks: Narzędzia → Równania → Importuj."),
            ["gear.export.sw_crv_saved"] = ("📐 Профіль евольвенти (.sldcrv) збережено:\n{0}\n\nУ SolidWorks: Вставка → Крива → Крива через точки XYZ (одиниці: мм).", "📐 Involute curve (.sldcrv) saved:\n{0}\n\nIn SolidWorks: Insert → Curve → Curve Through XYZ Points (units: mm).", "📐 Krzywa ewolwenty (.sldcrv) zapisana:\n{0}\n\nW SolidWorks: Wstaw → Krzywa → Krzywa przez punkty XYZ (mm)."),
            ["gear.hub.bore"] = ("Отвір d₀ (мм):", "Bore d₀ (mm):", "Otwór d₀ (mm):"),
            ["gear.hub.bore.tip"] = ("Діаметр посадкового отвору в ступиці (0 = без отвору). Шпонпаз підбирається автоматично за DIN 6885-1 / ГОСТ 23360-78.", "Hub bore diameter (0 = solid / no bore). Keyway is auto-selected per DIN 6885-1 / GOST 23360-78.", "Średnica otworu piasty (0 = bez otworu). Rowek wpustowy dobierany automatycznie wg DIN 6885-1."),
            ["gear.hub.keyway"] = ("Шпонпаз (DIN 6885 / ГОСТ)", "Keyway (DIN 6885)", "Rowek wpustowy (DIN 6885)"),
            ["gear.hub.reset_std"] = ("Повернути стандартні b і t₂ за DIN 6885-1 / ГОСТ 23360-78 для поточного діаметра отвору.", "Reset b and t₂ to standard DIN 6885-1 / GOST 23360-78 values for the current bore diameter.", "Przywróć standardowe wymiary b i t₂ wg DIN 6885-1 dla bieżącej średnicy otworu."),
            ["gear.hub.no_bore"] = ("Без центрального отвору (0 мм) — у DXF буде лише зовнішній зубчастий контур.", "No center bore (0 mm) — DXF will contain only the outer toothed contour.", "Bez otworu centralnego (0 mm) — plik DXF zawiera tylko zewnętrzny zarys zębów."),
            ["gear.hub.custom"] = ("Довільний паз", "Custom keyway", "Własny rowek"),
            ["gear.hub.out_of_std"] = ("Діаметр поза стандартною таблицею DIN 6885 (6..300 мм) — введіть b і t₂ вручну або вимкніть паз.", "Bore outside DIN 6885 standard range (6..300 mm) — enter b and t₂ manually or uncheck keyway.", "Średnica poza tabelą DIN 6885 (6..300 mm) — wpisz b i t₂ ręcznie lub wyłącz rowek."),
            ["gear.hub.info_key"] = ("{0}: b = {1:0.##} мм, t₂ = {2:0.##} мм  •  d₀+t₂ = {3:0.##} мм  •  стінка до df: {4:0.##} мм", "{0}: b = {1:0.##} mm, t₂ = {2:0.##} mm  •  d₀+t₂ = {3:0.##} mm  •  wall to df: {4:0.##} mm", "{0}: b = {1:0.##} mm, t₂ = {2:0.##} mm  •  d₀+t₂ = {3:0.##} mm  •  ścianka do df: {4:0.##} mm"),
            ["gear.hub.info_bore"] = ("Отвір Ø{0:0.##} мм без шпонпаза  •  стінка до df: {1:0.##} мм", "Bore Ø{0:0.##} mm without keyway  •  wall to df: {1:0.##} mm", "Otwór Ø{0:0.##} mm bez rowka  •  ścianka do df: {1:0.##} mm"),
            ["gear.hub.warn_thin"] = ("занадто тонка стінка або проріз у впадину!", "hub wall too thin or breaks into tooth root!", "zbyt cienka ścianka lub przebicie do wrębu!"),
            ["gear.hub.summary_key"] = ("Отвір ступиці: Ø{0:0.##} мм  |  Шпонпаз: b={1:0.##} мм, t₂={2:0.##} мм (розмір d₀+t₂ = {3:0.##} мм)", "Hub bore: Ø{0:0.##} mm  |  Keyway: b={1:0.##} mm, t₂={2:0.##} mm (d₀+t₂ = {3:0.##} mm)", "Otwór piasty: Ø{0:0.##} mm  |  Rowek: b={1:0.##} mm, t₂={2:0.##} mm (d₀+t₂ = {3:0.##} mm)"),
            ["gear.hub.summary_bore"] = ("Отвір ступиці: Ø{0:0.##} мм (без шпонпаза)", "Hub bore: Ø{0:0.##} mm (no keyway)", "Otwór piasty: Ø{0:0.##} mm (bez rowka)"),
            ["gear.btn.dxf_z1"] = ("📐 Контур DXF", "📐 Contour DXF", "📐 Zarys DXF"),
            ["gear.btn.dxf_z2"] = ("📐 DXF (z₂)", "📐 DXF (z₂)", "📐 DXF (z₂)"),
            ["gear.btn.dxf.tip"] = ("Експорт повного замкненого контуру колеса в DXF R12 (евольвенти + галтелі + дуги вершин/впадин + отвір/шпонпаз + ділильне коло PITCH) для SolidWorks або лазера.", "Export complete closed spur gear contour to DXF R12 (involutes + root fillets + true tip/root arcs + optional bore/keyway + PITCH circle) for SolidWorks or laser cutting.", "Eksportuj pełny zamknięty zarys koła zębatego do DXF R12 (ewolwenty + zaokrąglenia + łuki + opcjonalny otwór/rowek + koło PITCH)."),
            ["gear.btn.dxf_spr.tip"] = ("Експорт повного дугового контуру зірочки (ISO 606 / ГОСТ 591) в DXF R12 (роликові дуги + робочі дуги зубців + отвір/шпонпаз + ділильне коло PITCH).", "Export complete all-arc chain sprocket contour (ISO 606) to DXF R12 (roller seating arcs + working flank arcs + optional bore/keyway + PITCH circle).", "Eksportuj pełny zarys koła łańcuchowego (ISO 606) do DXF R12 (łuki pod rolki + zarys zębów + otwór/rowek + koło PITCH)."),
            ["gear.export.dxf_saved"] = ("📐 Повний контур DXF (z={1}) збережено:\n{0}\n\nШар 0 — замкнений контур для різання/витягування; шар PITCH — ділильне коло (довідкове).", "📐 Complete DXF contour (z={1}) saved:\n{0}\n\nLayer 0 — closed cutting/extrusion contour; Layer PITCH — reference pitch circle.", "📐 Pełny zarys DXF (z={1}) zapisany:\n{0}\n\nWarstwa 0 — zamknięty kontur; Warstwa PITCH — okrąg podziałowy."),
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
            ["swmacro.builtin.prevver.name"] = ("Пакетний експорт під старий SolidWorks", "Batch Save As Previous SolidWorks Version", "Eksport seryjny do starszej wersji SolidWorks"),
            ["swmacro.builtin.prevver.desc"] = ("Зберігає креслення (.SLDDRW), збірки (.SLDASM) і деталі (.SLDPRT) у попередню версію SOLIDWORKS (до −2 релізів) зі збереженням дерева побудови та посилань.", "Saves drawings (.SLDDRW), assemblies (.SLDASM), and parts (.SLDPRT) to a previous SOLIDWORKS release (up to 2 versions back) with feature tree and references intact.", "Zapisuje rysunki (.SLDDRW), złożenia (.SLDASM) i części (.SLDPRT) do starszej wersji SOLIDWORKS (do 2 wersji wstecz) z zachowaniem drzewa operacji i odniesień."),
            ["swmacro.prevver.target"] = ("Цільова версія:", "Target version:", "Wersja docelowa:"),
            ["swmacro.prevver.fmode.sub"] = ("📁 Підпапка \\SW_<версія> (у корені проєкту)", "📁 Subfolder \\SW_<year> (in project root)", "📁 Podfolder \\SW_<rok> (w folderze projektu)"),
            ["swmacro.prevver.fmode.custom"] = ("📂 Обрана папка…", "📂 Custom folder…", "📂 Wybrany folder…"),
            ["swmacro.prevver.open_tip"] = ("Відкрити папку виводу у Провіднику", "Open output folder in Explorer", "Otwórz folder wyjściowy w Eksploratorze"),
            ["swmacro.prevver.preview_auto"] = ("→ <папка проєкту>\\SW_<версія>", "→ <project folder>\\SW_<year>", "→ <folder projektu>\\SW_<rok>"),
            ["swmacro.flt.prt"] = ("Лише деталі (.SLDPRT)", "Parts only (.SLDPRT)", "Tylko części (.SLDPRT)"),
            ["swmacro.flt.asm"] = ("Лише збірки (.SLDASM)", "Assemblies only (.SLDASM)", "Tylko złożenia (.SLDASM)"),
            ["swmacro.flt.drw"] = ("Лише креслення (.SLDDRW)", "Drawings only (.SLDDRW)", "Tylko rysunki (.SLDDRW)"),
            ["swmacro.prevver.mode.minus1"] = ("Попередня версія (−1 рік, авто)", "Previous release (−1 year, auto)", "Poprzednia wersja (−1 rok, auto)"),
            ["swmacro.prevver.mode.minus2"] = ("На 2 версії назад (−2 роки, авто)", "2 releases back (−2 years, auto)", "2 wersje wstecz (−2 lata, auto)"),
            ["swmacro.prevver.prefix"] = ("Префікс:", "Prefix:", "Prefiks:"),
            ["swmacro.prevver.suffix"] = ("Суфікс:", "Suffix:", "Sufiks:"),
            ["swmacro.prevver.suffix.tip"] = ("Необов'язково, напр. _SW2024. Залиште порожнім, щоб зберегти оригінальні імена файлів у новій папці.", "Optional, e.g. _SW2024. Leave blank to keep original filenames inside the output folder.", "Opcjonalnie, np. _SW2024. Zostaw puste, aby zachować oryginalne nazwy plików w folderze wyjściowym."),
            ["swmacro.prevver.include_refs"] = ("Зберігати посилання (деталі/збірки разом із кресленнями)", "Save references (parts/assemblies with drawings)", "Zapisuj odniesienia (części/złożenia z rysunkami)"),
            ["swmacro.prevver.include_toolbox"] = ("Включати Toolbox", "Include Toolbox", "Uwzględnij Toolbox"),
            ["swmacro.prevver.preserve_sub"] = ("Зберігати структуру підпапок", "Preserve subfolder tree", "Zachowaj strukturę podfolderów"),
            ["swmacro.prevver.skip_existing"] = ("Пропускати вже експортовані файли", "Skip already exported files", "Pomiń już wyeksportowane pliki"),
            ["swmacro.prevver.skip_existing.tip"] = ("Порядок експорту: спершу креслення, потім збірки, потім деталі. Пропуск вже створених файлів уникає повторного збереження деталей, що вже пішли разом із кресленням/збіркою.", "Export order: drawings first, then assemblies, then parts. Skipping existing files avoids re-saving parts already exported alongside a drawing or assembly.", "Kolejność: najpierw rysunki, potem złożenia, potem części. Pomijanie istniejących plików zapobiega ponownemu zapisowi już wyeksportowanych części."),
            ["swmacro.prevver.hint"] = ("Потрібен SOLIDWORKS 2024+ (нативно підтримує до 2 попередніх релізів, напр. SW 2026 → 2025 / 2024). Порядок пакету: спочатку .SLDDRW, далі .SLDASM, далі .SLDPRT. Оригінали не змінюються.", "Requires SOLIDWORKS 2024+ (natively supports up to 2 prior releases, e.g. SW 2026 → 2025 / 2024). Batch order: .SLDDRW first, then .SLDASM, then .SLDPRT. Originals stay untouched.", "Wymaga SOLIDWORKS 2024+ (obsługuje natywnie do 2 poprzednich wydań). Kolejność: .SLDDRW, .SLDASM, .SLDPRT. Oryginały pozostają nienaruszone."),
            ["swmacro.prevver.status_exists"] = ("Пропущено (вже є)", "Skipped (exists)", "Pominięto (istnieje)"),
            ["swmacro.prevver.err_oldsw"] = ("Збереження у попередню версію підтримується лише починаючи з SOLIDWORKS 2024 (виявлено SW {0}).", "Saving to a previous version requires SOLIDWORKS 2024 or newer (detected SW {0}).", "Zapis do starszej wersji wymaga SOLIDWORKS 2024 lub nowszego (wykryto SW {0})."),
            ["swmacro.prevver.err_target"] = ("Цільова версія (SW {0}) має бути старішою за поточний SOLIDWORKS {1}.", "Target version (SW {0}) must be older than the running SOLIDWORKS {1}.", "Wersja docelowa (SW {0}) musi być starsza niż uruchomiony SOLIDWORKS {1}."),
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
            ["swmacro.props.hint"] = ("Змінні: {SwFileName}, {FileName}, {FileNameExt}, {Folder}, {Date}, {ConfigName}, {SwMassFormula}, {SwMaterialFormula}. Для перенесення поле «Значення» — опціональна нова назва.", "Variables: {SwFileName}, {FileName}, {FileNameExt}, {Folder}, {Date}, {ConfigName}, {SwMassFormula}, {SwMaterialFormula}. For Move actions, Value is an optional new name.", "Zmienne: {SwFileName}, {FileName}, {FileNameExt}, {Folder}, {Date}, {ConfigName}, {SwMassFormula}, {SwMaterialFormula}. Dla przeniesienia pole Wartość to opcjonalna nowa nazwa."),
            ["swmacro.props.hint.tip"] = ("{ConfigName} — ім'я поточної конфігурації (лише для конфігурацій)\n{SwMassFormula} → \"SW-Mass@@{ConfigName}@{FileNameExt}\"\n{SwMaterialFormula} → \"SW-Material@@{ConfigName}@{FileNameExt}\"\n{SwFileName} → $PRP:\"SW-File Name\"\n{FileName}, {FileNameExt}, {Folder}, {Date}", "{ConfigName} — current configuration name (configuration scopes only)\n{SwMassFormula} → \"SW-Mass@@{ConfigName}@{FileNameExt}\"\n{SwMaterialFormula} → \"SW-Material@@{ConfigName}@{FileNameExt}\"\n{SwFileName} → $PRP:\"SW-File Name\"\n{FileName}, {FileNameExt}, {Folder}, {Date}", "{ConfigName} — nazwa bieżącej konfiguracji (tylko dla konfiguracji)\n{SwMassFormula} → \"SW-Mass@@{ConfigName}@{FileNameExt}\"\n{SwMaterialFormula} → \"SW-Material@@{ConfigName}@{FileNameExt}\"\n{SwFileName} → $PRP:\"SW-File Name\"\n{FileName}, {FileNameExt}, {Folder}, {Date}"),
            ["swmacro.props.overwrite_target"] = ("Перезаписувати ціль при міграції", "Overwrite target on migration", "Nadpisuj cel przy migracji"),
            ["swmacro.props.overwrite_target.tip"] = ("Вимкнено за замовчуванням (безпечний режим): не затирає непорожнє значення в цільовій вкладці (при перенесенні в конфігурації просто видаляє перекритий дубль із Custom).", "Off by default (safe mode): preserves non-empty values in the target tab (on Move to Configs, simply removes the shadowed Custom duplicate).", "Domyślnie wyłączone (tryb bezpieczny): nie nadpisuje niepustej wartości w docelowej karcie (przy przeniesieniu do konfiguracji usuwa przesłonięty duplikat z Ogólnych)."),
            ["swmacro.props.dryrun"] = ("👁 Попередній перегляд (Dry-Run)", "👁 Preview (Dry-Run)", "👁 Podgląd (Dry-Run)"),
            ["swmacro.props.dryrun.tip"] = ("Перевірити заплановані зміни властивостей без модифікації та збереження файлів SolidWorks.", "Simulate planned property changes without modifying or saving any SolidWorks files.", "Zasymuluj planowane zmiany właściwości bez modyfikacji i zapisywania plików SolidWorks."),
            ["swmacro.props.preset.lbl"] = ("Пресет:", "Preset:", "Preset:"),
            ["swmacro.props.preset.tip"] = ("Оберіть пресет зі списку або введіть нову назву та натисніть «Зберегти»", "Pick a saved preset or type a new name and click Save", "Wybierz preset z listy lub wpisz nową nazwę i kliknij Zapisz"),
            ["swmacro.props.preset.apply"] = ("▶ Застосувати", "▶ Apply", "▶ Zastosuj"),
            ["swmacro.props.preset.save"] = ("💾 Зберегти", "💾 Save", "💾 Zapisz"),
            ["swmacro.props.preset.del"] = ("Видалити користувацький пресет", "Delete custom preset", "Usuń własny preset"),
            ["swmacro.props.create_missing"] = ("Створювати відсутні поля при міграції", "Create missing fields on migration", "Twórz brakujące pola przy migracji"),
            ["swmacro.props.create_missing.tip"] = ("Якщо властивості ще немає в порожньому документі, створить її на цільовій вкладці (Custom або Конфігурації) під час MoveToConfigs / MoveToCustom.", "If a property does not yet exist in an empty document, creates it on the target tab (Custom or Configurations) during MoveToConfigs / MoveToCustom.", "Jeśli właściwość nie istnieje w pustym dokumencie, utworzy ją w docelowej karcie (Ogólne lub Konfiguracje) podczas migracji."),
            ["swmacro.props.preset.eskd_norm"] = ("Нормалізація ЄСКД (Custom / Конфігурації)", "ESKD / ISO Normalization (Custom / Configs)", "Normalizacja (Ogólne / Konfiguracje)"),
            ["swmacro.props.preset.eskd_init"] = ("Ініціалізація порожньої моделі ЄСКД (Custom + Конфігурації)", "Empty Model Init — ESKD / ISO (Custom + Configs)", "Inicjalizacja pustego modelu (Ogólne + Konfiguracje)"),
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
            ["swmacro.action.setifempty"] = ("Записати, якщо порожньо", "Set If Empty", "Ustaw, jeśli puste"),
            ["swmacro.action.movetoconfigs"] = ("Перенести в Конфігурації", "Move to Configurations", "Przenieś do Konfiguracji"),
            ["swmacro.action.movetocustom"] = ("Перенести в Загальні (Custom)", "Move to Custom", "Przenieś do Ogólnych"),
            ["swmacro.action.delete"] = ("Видалити", "Delete", "Usuń"),
            ["swmacro.action.rename"] = ("Перейменувати", "Rename", "Zmień nazwę"),
            ["swmacro.scope.custom"] = ("Загальні (Custom)", "Custom (Document)", "Ogólne (Dokument)"),
            ["swmacro.scope.configs"] = ("Всі конфігурації", "All Configurations", "Wszystkie konfiguracje"),
            ["swmacro.scope.activeconfig"] = ("Лише активна конфігурація", "Active Configuration Only", "Tylko aktywna konfiguracja"),
            ["swmacro.scope.both"] = ("Обидва (Загальні + Конф.)", "Both (Custom + Configs)", "Oba (Ogólne + Konf.)"),
            ["swmacro.dryrun.title"] = ("Попередній перегляд змін властивостей (Dry-Run)", "Property Changes Preview (Dry-Run)", "Podgląd zmian właściwości (Dry-Run)"),
            ["swmacro.dryrun.header"] = ("Заплановані зміни властивостей — файли ще НЕ змінені", "Planned Property Changes — files have NOT been modified", "Planowane zmiany właściwości — pliki NIE zostały zmodyfikowane"),
            ["swmacro.dryrun.desc"] = ("Перевірте список нижче перед реальним записом у моделі SolidWorks.", "Review the planned changes below before writing to SolidWorks documents.", "Sprawdź poniższą listę przed zapisem zmian w dokumentach SolidWorks."),
            ["swmacro.dryrun.summary"] = ("Змін: {0}  •  Файлів: {1}  •  Попереджень: {2}", "Changes: {0}  •  Files: {1}  •  Warnings: {2}", "Zmian: {0}  •  Plików: {1}  •  Ostrzeżeń: {2}"),
            ["swmacro.dryrun.col.file"] = ("Файл", "File", "Plik"),
            ["swmacro.dryrun.col.scope"] = ("Область", "Scope", "Zakres"),
            ["swmacro.dryrun.col.prop"] = ("Властивість", "Property", "Właściwość"),
            ["swmacro.dryrun.col.before"] = ("Було", "Before", "Było"),
            ["swmacro.dryrun.col.after"] = ("Стане", "After", "Będzie"),
            ["swmacro.dryrun.col.action"] = ("Дія", "Action", "Akcja"),
            ["swmacro.dryrun.col.note"] = ("Примітка", "Note", "Uwaga"),
            ["swmacro.dryrun.copy"] = ("📋 Копіювати таблицю (TSV)", "📋 Copy Table (TSV)", "📋 Kopiuj tabelę (TSV)"),
            ["swmacro.dryrun.apply"] = ("▶ Застосувати ці зміни зараз", "▶ Apply Changes Now", "▶ Zastosuj zmiany teraz"),
            ["swmacro.dryrun.running"] = ("Попередній перегляд…", "Running dry-run preview…", "Podgląd zmian…"),
            ["swmacro.dryrun.done"] = ("Dry-Run: заплановано {0} запис(ів)", "Dry-Run: {0} planned entr(ies)", "Dry-Run: zaplanowano {0} wpis(ów)"),
            ["swmacro.dryrun.nochanges"] = ("Жодних змін не заплановано — властивості вже відповідають заданим правилам.", "No changes planned — properties already match the configured rules.", "Brak planowanych zmian — właściwości już spełniają reguły."),
            ["swmacro.dryrun.absent"] = ("(відсутня)", "(absent)", "(brak)"),
            ["swmacro.dryrun.deleted"] = ("(буде видалено)", "(will be deleted)", "(do usunięcia)"),
            ["swmacro.dryrun.skip_drw"] = ("Пропущено: креслення (.SLDDRW) не мають конфігурацій", "Skipped: drawings (.SLDDRW) have no configurations", "Pominięto: rysunki (.SLDDRW) nie mają konfiguracji"),
            ["swmacro.dryrun.from_custom"] = ("Перенесено з Custom", "Moved from Custom", "Przeniesiono z Ogólnych"),
            ["swmacro.dryrun.moved_to_cfg"] = ("Перенесено в конфігурації", "Moved to configurations", "Przeniesiono do konfiguracji"),
            ["swmacro.dryrun.from_cfg"] = ("Перенесено з конфігурацій", "Moved from configurations", "Przeniesiono z konfiguracji"),
            ["swmacro.dryrun.moved_to_custom"] = ("Перенесено в Custom", "Moved to Custom", "Przeniesiono do Ogólnych"),
            ["swmacro.dryrun.was_empty"] = ("Заповнено (було порожньо)", "Filled (was empty)", "Uzupełniono (było puste)"),
            ["swmacro.dryrun.diverged"] = ("Розбіжність між конфігураціями — взято з «{0}» ({1})", "Configs differ — used value from '{0}' ({1})", "Różnice między konfiguracjami — użyto z '{0}' ({1})"),
            ["swmacro.dryrun.created_missing"] = ("Створено відсутнє поле", "Created missing field", "Utworzono brakujące pole"),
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
            ["swmacro.queue.removeselected"] = ("🗑 Видалити вибрані", "🗑 Remove Selected", "🗑 Usuń zaznaczone"),
            ["swmacro.queue.clear"] = ("🗑 Очистити чергу", "🗑 Clear Queue", "🗑 Wyczyść kolejkę"),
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
            ["swp.btn.folders"] = ("📁 Додати папку…", "📁 Add Folder…", "📁 Dodaj folder…"),
            ["swp.chk.subfolders"] = ("Включати підпапки", "Include subfolders", "Uwzględnij podfoldery"),
            ["swp.chk.pdf_in_folder"] = ("Також включати готові .PDF з папки", "Also include ready .PDF files", "Uwzględnij też gotowe pliki .PDF"),
            ["swp.btn.asm"] = ("🧩 Знайти креслення зі збірки (.SLDASM)…", "🧩 Find Drawings from Assembly (.SLDASM)…", "🧩 Znajdź rysunki ze złożenia (.SLDASM)…"),
            ["swp.btn.open_sw"] = ("📐 Взяти відкриті з SolidWorks", "📐 Take Open from SolidWorks", "📐 Pobierz otwarte z SolidWorks"),
            ["swp.btn.save_q"] = ("💾 Зберегти чергу…", "💾 Save Queue…", "💾 Zapisz kolejkę…"),
            ["swp.btn.load_q"] = ("📂 Відкрити чергу…", "📂 Load Queue…", "📂 Wczytaj kolejkę…"),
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
            ["swp.lbl.pdf_dir"] = ("Куди зберігати PDF:", "PDF output location:", "Gdzie zapisywać PDF:"),
            ["swp.pdf.mode.subfolder"] = ("📁 Підпапка \\PDF (у корені проєкту)", "📁 Subfolder \\PDF (in project root)", "📁 Podfolder \\PDF (w folderze projektu)"),
            ["swp.pdf.mode.nextto"] = ("📄 Поруч із кожним кресленням", "📄 Next to each drawing", "📄 Obok każdego rysunku"),
            ["swp.pdf.mode.custom"] = ("📂 Обрана папка…", "📂 Custom folder…", "📂 Wybrany folder…"),
            ["swp.pdf.preserve_sub"] = ("Зберігати структуру підпапок", "Preserve subfolder structure", "Zachowaj strukturę podfolderów"),
            ["swp.pdf.open_tip"] = ("Відкрити папку виводу PDF у Провіднику", "Open PDF output folder in Explorer", "Otwórz folder wyjściowy PDF w Eksploratorze"),
            ["swp.pdf.preview.nextto"] = ("→ Кожен .pdf зберігається в папці свого креслення", "→ Each .pdf is saved in its drawing's folder", "→ Każdy .pdf zapisywany jest w folderze swojego rysunku"),
            ["swp.pdf.preview.auto"] = ("→ <папка креслень>\\PDF", "→ <drawings folder>\\PDF", "→ <folder rysunków>\\PDF"),
            ["swp.btn.print"] = ("▶ Друкувати конвеєром", "▶ Print Queue", "▶ Drukuj kolejkę"),
            ["swp.btn.pdf_all"] = ("📄 Усі увімкнені в PDF", "📄 Export Enabled to PDF", "📄 Eksportuj włączone do PDF"),
            ["swp.btn.blank_sheet"] = ("📃 Пустий аркуш (A1/A2…)", "📃 Blank Sheet (A1/A2…)", "📃 Pusty arkusz (A1/A2…)"),
            ["swp.btn.blank_sheet.tip"] = ("Друк пустих аркушів A4..A0 або рулонного формату (зокрема для HP T120 із обходом автообрізки пустоти).", "Print blank sheets (A4..A0 or custom roll size) with automatic blank-area trim bypass for roll plotters like HP T120.", "Drukuj puste arkusze (A4..A0 lub własny rozmiar z roli) z obejściem automatycznego przycinania pustych obszarów (np. HP T120)."),
            ["swp.blank.title"] = ("Друк пустого аркуша (A1 / A2 / Рулон)", "Print Blank Sheet (A1 / A2 / Roll)", "Druk pustego arkusza (A1 / A2 / Rola)"),
            ["swp.blank.header"] = ("📃 Друк пустих аркушів та заготовок на плоттер / принтер", "📃 Print Blank Sheets on Plotter / Printer", "📃 Druk pustych arkuszy na ploterze / drukarce"),
            ["swp.blank.sub"] = ("Швидка подача та відрізка чистого паперу A1, A2, A3, A4, A0 або довільної довжини з рулону. За замовчуванням ставляться ледь помітні мікро-мітки по кутах — плоттер (HP DesignJet T120 тощо) видасть точний формат, навіть якщо в драйвері увімкнено «Видаляти порожні області».", "Quickly feed and cut clean A1, A2, A3, A4, A0, or custom roll sheets. Default faint corner micro-marks guarantee exact sheet dimensions on roll plotters (e.g. HP DesignJet T120) even when 'Remove blank areas' is enabled in the driver.", "Szybkie podawanie i cięcie czystych arkuszy A1, A2, A3, A4, A0 lub własnej długości z roli. Domyślne mikro-znaczniki w rogach gwarantują dokładny format na ploterach (np. HP DesignJet T120) nawet przy włączonym usuwaniu pustych obszarów."),
            ["swp.blank.format"] = ("Формат аркуша:", "Sheet format:", "Format arkusza:"),
            ["swp.blank.format.custom"] = ("Довільний розмір (рулон, мм)", "Custom roll size (mm)", "Własny rozmiar z roli (mm)"),
            ["swp.blank.format.custom_short"] = ("Рулон", "Custom", "Własny"),
            ["swp.blank.custom_w"] = ("Ширина (мм):", "Width (mm):", "Szerokość (mm):"),
            ["swp.blank.custom_h"] = ("Довжина / висота (мм):", "Length / Height (mm):", "Długość / Wysokość (mm):"),
            ["swp.blank.orient.portrait"] = ("Книжкова (Portrait)", "Portrait", "Pionowa (Portrait)"),
            ["swp.blank.orient.landscape"] = ("Альбомна (Landscape)", "Landscape", "Pozioma (Landscape)"),
            ["swp.blank.copies"] = ("Кількість:", "Copies:", "Kopie:"),
            ["swp.blank.mode"] = ("Режим заповнення / обхід автообрізки пустоти:", "Fill mode / blank-area trim bypass:", "Tryb wypełnienia / obejście przycinania pustki:"),
            ["swp.blank.mode.corners"] = ("Мікро-мітки по 4 кутах (рекомендовано для HP T120)", "Micro corner marks (recommended for HP T120)", "Mikro-znaczniki w 4 rogach (zalecane dla HP T120)"),
            ["swp.blank.mode.border"] = ("Тонка світла рамка по периметру", "Thin light perimeter cut border", "Cienka jasna ramka po obwodzie"),
            ["swp.blank.mode.grid"] = ("Світла сітка 10×10 мм (для ескізів)", "Light 10×10 mm engineering sketch grid", "Jasna siatka 10×10 mm (do szkiców)"),
            ["swp.blank.mode.pure"] = ("Абсолютно пустий (0 чорнил, без міток)", "Strictly blank (zero ink, no marks)", "Całkowicie pusty (0 tuszu, bez znaczników)"),
            ["swp.blank.hint.corners"] = ("У 4 кутах друкуються світло-сірі кутники 3.5 мм (майже непомітні, мінімум чорнил). Завдяки їм драйвер плоттера НЕ обріже пустий аркуш, навіть якщо опція «Не друкувати пустоту / Remove blank areas» увімкнена.", "Prints tiny 3.5 mm faint light-gray corner ticks (virtually invisible, negligible ink). Prevents plotter drivers from trimming the blank page even if 'Remove blank areas' is enabled.", "Drukuje delikatne jasnoszare znaczniki 3,5 mm w 4 rogach (prawie niewidoczne, minimalne zużycie tuszu). Zapobiega przycięciu pustego arkusza przez sterownik plotera."),
            ["swp.blank.hint.border"] = ("Тонка світло-сіра рамка по межі області друку — зручно для рівного підрізання або оформлення креслень від руки.", "Thin light-gray frame along the printable perimeter — handy for clean trimming or hand drafting.", "Cienka jasnoszara ramka wzdłuż obszaru druku — wygodna do przycinania lub ręcznego szkicowania."),
            ["swp.blank.hint.grid"] = ("Легка конструкторська сітка 10×10 мм із виділенням кожних 50 мм — зручно для швидких ескізів та замірів у цеху.", "Faint 10×10 mm drafting grid with 50 mm major lines — handy for shop-floor sketches and measurements.", "Lekka siatka konstrukcyjna 10×10 mm z liniami co 50 mm — przydatna do szybkich szkiców na warsztacie."),
            ["swp.blank.hint.pure"] = ("⚠ На аркуш нічого не виводиться. Якщо в драйвері HP T120 увімкнено «Видаляти порожні області / Remove blank areas», плоттер може пропустити або обрізати аркуш — у такому разі оберіть «Мікро-мітки по 4 кутах».", "⚠ Nothing is drawn on the page. If 'Remove blank areas / Trim white space' is ON in the HP T120 driver, the plotter may skip or crop the sheet — use 'Micro corner marks' instead.", "⚠ Nic nie jest drukowane. Jeśli w sterowniku HP T120 włączono usuwanie pustych obszarów, ploter może przyciąć lub pominąć stronę — wybierz tryb mikro-znaczników."),
            ["swp.blank.roll.can_rotate"] = ("💡 Рулон 610 мм (HP T120): аркуш {0}×{1} мм поміститься, але в Альбомній орієнтації витрата рулону буде меншою ({0} мм замість {1} мм).", "💡 24\" (610 mm) roll tip: {0}×{1} mm fits, but Landscape feeds less paper ({0} mm instead of {1} mm).", "💡 Rola 610 mm (HP T120): arkusz {0}×{1} mm się zmieści, ale w orientacji poziomej zużyjesz mniej papieru ({0} mm zamiast {1} mm)."),
            ["swp.blank.roll.optimal"] = ("✓ Рулон 610 мм (HP T120): ширина {0} мм оптимально лягає поперек рулону, витрата в довжину — {1} мм.", "✓ 24\" (610 mm) roll: {0} mm width fits optimally across the roll, feeding {1} mm length.", "✓ Rola 610 mm (HP T120): szerokość {0} mm optymalnie mieści się na roli, długość wysuwu — {1} mm."),
            ["swp.blank.roll.fits"] = ("✓ Рулон 610 мм (HP T120): ширина {0} мм ідеально вміщується на рулоні 24\", відріз по довжині — {1} мм.", "✓ 24\" (610 mm) roll: {0} mm width fits cleanly across the 24\" roll, cutting at {1} mm.", "✓ Rola 610 mm (HP T120): szerokość {0} mm idealnie pasuje na rolę 24\", cięcie na {1} mm."),
            ["swp.blank.roll.rotate_needed"] = ("⚠ Рулон 610 мм (HP T120): ширина {0} мм більша за рулон 610 мм — перемкніть на Книжкову (або увімкніть автоповорот у драйвері), тоді ширина стане {1} мм.", "⚠ 24\" (610 mm) roll: {0} mm width exceeds a 610 mm roll — switch orientation (or enable autorotate in driver) so width becomes {1} mm.", "⚠ Rola 610 mm (HP T120): szerokość {0} mm przekracza rolę 610 mm — zmień orientację (lub włącz autoobrót w sterowniku), aby szerokość wyniosła {1} mm."),
            ["swp.blank.roll.too_wide"] = ("⚠ Розмір {0}×{1} мм перевищує ширину рулону 610 мм (24\") — для такого формату потрібен плоттер 36\" (914 мм / A0).", "⚠ {0}×{1} mm exceeds a 24\" (610 mm) roll in both directions — requires a 36\" (914 mm / A0) plotter.", "⚠ Rozmiar {0}×{1} mm przekracza szerokość roli 610 mm (24\") — wymagany ploter 36\" (914 mm / A0)."),
            ["swp.blank.preview"] = ("Попередній перегляд аркуша", "Sheet Preview", "Podgląd arkusza"),
            ["swp.blank.btn_print"] = ("🖨 Друкувати аркуш", "🖨 Print Blank Sheet", "🖨 Drukuj arkusz"),
            ["swp.blank.err.noprinter"] = ("Оберіть фізичний принтер або плоттер зі списку.", "Please select a physical printer or plotter from the list.", "Wybierz fizyczną drukarkę lub ploter z listy."),
            ["swp.blank.err.invalid_printer"] = ("Принтер «{0}» недоступний або не встановлений у Windows.", "Printer '{0}' is unavailable or not installed in Windows.", "Drukarka „{0}” jest niedostępna lub nie jest zainstalowana w systemie Windows."),
            ["swp.blank.status.sending"] = ("Надсилання {0} на «{1}»…", "Sending {0} to '{1}'…", "Wysyłanie {0} do „{1}”…"),
            ["swp.blank.status.done"] = ("✓ Надіслано: {0} ({1}×{2} мм) × {3} шт. → {4}", "✓ Sent: {0} ({1}×{2} mm) × {3} copy(ies) → {4}", "✓ Wysłano: {0} ({1}×{2} mm) × {3} szt. → {4}"),
            ["swp.blank.status.err"] = ("Помилка друку: {0}", "Print error: {0}", "Błąd druku: {0}"),
            ["swp.btn.stop"] = ("⏹ Стоп", "⏹ Stop", "⏹ Stop"),
            ["swp.btn.en_all"] = ("☑ Увімкнути всі", "☑ Enable All", "☑ Włącz wszystkie"),
            ["swp.btn.dis_all"] = ("☐ Вимкнути всі", "☐ Disable All", "☐ Wyłącz wszystkie"),
            ["swp.btn.find_missing"] = ("🔍 Знайти пропущені", "🔍 Find Missing", "🔍 Znajdź pominięte"),
            ["swp.btn.relink"] = ("🔧 Відновити шляхи…", "🔧 Relink Paths…", "🔧 Napraw ścieżki…"),
            ["swp.btn.relink.tip"] = ("Відновити шляхи після перейменування папки чи файлів без втрати налаштувань принтера, формату й копій.", "Repair broken paths after renaming folders or files while keeping printer, paper size, and copy settings.", "Napraw uszkodzone ścieżki po zmianie nazw folderów lub plików z zachowaniem ustawień druku."),
            ["swp.relink.title"] = ("Відновлення шляхів черги друку", "Relink Print Queue Paths", "Naprawa ścieżek kolejki druku"),
            ["swp.relink.header"] = ("Відновлення черги після перейменування папки або файлів", "Recover queue after renaming a folder or files", "Przywracanie kolejki po zmianie nazwy folderu lub plików"),
            ["swp.relink.desc"] = ("Усі налаштування друку (принтер, формат, орієнтація, копії) зберігаються. Оберіть нову папку або вкажіть заміну старого тексту/префікса на новий.", "All print settings (printer, paper size, orientation, copies) are preserved. Pick the relocated folder or replace old path/filename prefix.", "Wszystkie ustawienia druku (drukarka, format, orientacja, kopie) zostaną zachowane. Wybierz nowy folder lub zamień stary tekst/prefiks."),
            ["swp.relink.new_folder"] = ("Нова папка:", "New folder:", "Nowy folder:"),
            ["swp.relink.find"] = ("Знайти в шляху/імені:", "Find in path/name:", "Znajdź w ścieżce/nazwie:"),
            ["swp.relink.find.tip"] = ("Частина старого шляху або старий префікс шифру (напр. стара назва папки чи ХЗБ.О.23.10.)", "Part of the old path or old filename prefix (e.g. old folder name or part code prefix)", "Fragment starej ścieżki lub starego prefiksu nazwy pliku"),
            ["swp.relink.replace"] = ("Замінити на:", "Replace with:", "Zamień na:"),
            ["swp.relink.replace.tip"] = ("Нова назва папки або новий префікс шифру", "New folder name or new filename prefix", "Nowa nazwa folderu lub nowy prefiks nazwy pliku"),
            ["swp.relink.smart_num"] = ("Зіставляти за номером у кінці імені", "Match by trailing number", "Dopasuj po numerze na końcu"),
            ["swp.relink.smart_num.tip"] = ("Якщо змінився шифр/префікс, знаходить файл у новій папці за тим самим номером у кінці імені (напр. ...001.SLDDRW).", "When the prefix changed, matches an unambiguous file in the new folder with the same trailing number and extension.", "Gdy zmienił się prefiks, dopasowuje jednoznaczny plik w nowym folderze o tym samym numerze na końcu."),
            ["swp.relink.dblclick_hint"] = ("Подвійний клік по рядку — обрати файл вручну", "Double-click a row to pick a file manually", "Dwuklik na wierszu — wybierz plik ręcznie"),
            ["swp.relink.col.status"] = ("Статус", "Status", "Status"),
            ["swp.relink.col.old"] = ("Старий шлях", "Old Path", "Stara ścieżka"),
            ["swp.relink.col.new"] = ("Новий знайдений шлях", "Resolved New Path", "Nowa ścieżka"),
            ["swp.relink.col.method"] = ("Спосіб підбору", "Match Method", "Metoda dopasowania"),
            ["swp.relink.btn_apply"] = ("✓ Застосувати знайдені", "✓ Apply Resolved", "✓ Zastosuj znalezione"),
            ["swp.relink.btn_remove_missing"] = ("🧹 Видалити неіснуючі з черги", "🧹 Remove Still Missing", "🧹 Usuń nadal brakujące"),
            ["swp.relink.browse_title"] = ("Оберіть перейменовану або переміщену папку з кресленнями", "Select the renamed or moved drawings folder", "Wybierz przeniesiony lub przemianowany folder z rysunkami"),
            ["swp.relink.not_found"] = ("(не знайдено)", "(not found)", "(nie znaleziono)"),
            ["swp.relink.st_found"] = ("✓ Знайдено", "✓ Found", "✓ Znaleziono"),
            ["swp.relink.st_missing"] = ("⚠ Не знайдено", "⚠ Missing", "⚠ Brak"),
            ["swp.relink.m_exists"] = ("Існує на диску", "Exists on disk", "Istnieje na dysku"),
            ["swp.relink.m_replace"] = ("Заміна шляху", "Path replace", "Zamiana ścieżki"),
            ["swp.relink.m_folder_exact"] = ("Точне ім'я в папці", "Exact name in folder", "Dokładna nazwa"),
            ["swp.relink.m_folder_rename"] = ("Заміна імені в папці", "Renamed in folder", "Zmiana nazwy"),
            ["swp.relink.m_smart_num"] = ("За номером файлу", "By trailing number", "Wg numeru pliku"),
            ["swp.relink.m_manual"] = ("Обрано вручну", "Manual pick", "Wybrano ręcznie"),
            ["swp.relink.summary"] = ("Знайдено: {0} із {1}  •  Ще не знайдено: {2}", "Resolved: {0} of {1}  •  Still missing: {2}", "Znaleziono: {0} z {1}  •  Nadal brak: {2}"),
            ["swp.relink.pick_single"] = ("Оберіть новий файл замість {0}", "Pick replacement file for {0}", "Wybierz nowy plik zamiast {0}"),
            ["swp.relink.confirm_remove"] = ("Видалити {0} неіснуючих файл(ів) із черги друку? (Знайдені файли при цьому будуть оновлені.)", "Remove {0} still-missing item(s) from the print queue? (Resolved items will still be updated.)", "Usunąć {0} brakujących pozycji z kolejki druku? (Znalezione pozycje zostaną zaktualizowane.)"),
            ["swp.relink.all_ok"] = ("Усі файли в черзі існують на диску. Щоб змінити шлях окремих рядків, виділіть їх у таблиці та натисніть «Відновити шляхи…».", "All files in the queue exist on disk. Select specific rows first if you want to relocate them.", "Wszystkie pliki w kolejce istnieją na dysku. Zaznacz wybrane wiersze, jeśli chcesz zmienić ich ścieżkę."),
            ["swp.relink.done"] = ("Чергу оновлено: відновлено шляхів — {0}, видалено неіснуючих — {1}.", "Queue repaired: {0} path(s) relinked, {1} missing removed.", "Kolejka naprawiona: zaktualizowano ścieżek — {0}, usunięto brakujących — {1}."),
            ["swp.relink.banner"] = ("⚠ У черзі є {0} файл(ів), не знайдених на диску (перейменовано папку/файли?). Натисніть «🔧 Відновити шляхи…».", "⚠ {0} queued file(s) not found on disk (renamed folder/files?). Click '🔧 Relink Paths…' to repair.", "⚠ {0} plik(ów) w kolejce nie znaleziono na dysku. Kliknij «🔧 Napraw ścieżki…»."),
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

            // ---- Global Settings Export/Import (Rule 2) ----
            ["set.backup.hdr"] = (
                "Загальний бекап налаштувань усіх вікон",
                "Global settings backup (all windows)",
                "Pełna kopia ustawień wszystkich okien"),
            ["set.backup.include_proj"] = (
                "Включити поточні проєкти та чек-листи (projects.json)",
                "Include current projects & checklists (projects.json)",
                "Dołącz bieżące projekty i listy kontrolne (projects.json)"),
            ["set.backup.export"] = (
                "📤 Експорт усіх налаштувань…",
                "📤 Export all settings…",
                "📤 Eksportuj wszystkie ustawienia…"),
            ["set.backup.import"] = (
                "📥 Імпорт налаштувань…",
                "📥 Import settings…",
                "📥 Importuj ustawienia…"),
            ["set.backup.export_ok"] = (
                "Експортовано {0} файл(ів) налаштувань, пресетів і баз інструменту у:\n{1}",
                "Exported {0} settings, preset, and tooling files to:\n{1}",
                "Wyeksportowano {0} plików ustawień, presetów i narzędzi do:\n{1}"),
            ["set.backup.import_confirm"] = (
                "Імпорт замінить поточні налаштування, пресети та базу матриць на дані з файлу. Продовжити?",
                "Importing will overwrite current settings, presets, and tooling library with the backup file. Continue?",
                "Import zastąpi bieżące ustawienia, presety i bazę matryc danymi z pliku. Kontynuować?"),
            ["set.backup.import_ok"] = (
                "Успішно відновлено {0} файл(ів) налаштувань усіх вікон!",
                "Successfully restored {0} settings files across all windows!",
                "Pomyślnie przywrócono {0} plików ustawień wszystkich okien!"),

            // ---- Seal Length Reserve Mode ----
            ["seal.reserve_mode"] = (
                "Режим запасу ущільнювача:",
                "Seal reserve mode:",
                "Tryb zapasu uszczelki:"),
            ["seal.reserve_mode.pct"] = (
                "У відсотках (%)",
                "In percent (%)",
                "W procentach (%)"),
            ["seal.reserve_mode.mm"] = (
                "У фіксованому розмірі (мм)",
                "Fixed length (mm)",
                "Stały rozmiar (mm)"),

            // ---- SolidWorks Dynamic FileName Preset ----
            ["swmacro.props.preset.dynname"] = (
                "Динамічне Найменування ($PRP:\"SW-File Name\")",
                "Dynamic Title ($PRP:\"SW-File Name\")",
                "Dynamiczna Nazwa ($PRP:\"SW-File Name\")"),

            // ---- Current Projects: Parts List ----
            ["proj.tab.checklists"] = (
                "✅ Чек-листи (Баян / Клієнт)",
                "✅ Checklists (Default / Client)",
                "✅ Listy kontrolne (Domyślne / Klient)"),
            ["proj.tab.parts"] = (
                "🔩 Деталі проєкту (робив / не робив)",
                "🔩 Project Parts (Done / Todo)",
                "🔩 Części projektu (Zrobione / Do zrobienia)"),
            ["proj.parts.hdr"] = (
                "Список деталей та вузлів у проєкті",
                "Project parts & assemblies tracker",
                "Lista części i zespołów w projekcie"),
            ["proj.parts.done_lbl"] = ("Зроблено", "Done", "Gotowe"),
            ["proj.parts.filter.all"] = ("Усі деталі", "All parts", "Wszystkie części"),
            ["proj.parts.filter.todo"] = ("Тільки не зроблені", "Not done only", "Tylko niezrobione"),
            ["proj.parts.filter.done"] = ("Тільки зроблені", "Done only", "Tylko zrobione"),
            ["proj.parts.scan"] = ("📂 Сканувати папку SW", "📂 Scan SW Folder", "📂 Skanuj folder SW"),
            ["proj.parts.scan.tip"] = (
                "Знайти всі .SLDPRT та .SLDASM у папці проєкту і додати в список деталей (з перевіркою наявності .SLDDRW)",
                "Scan project folder for .SLDPRT / .SLDASM files and add missing parts (with .SLDDRW check)",
                "Skanuj folder projektu pod kątem .SLDPRT / .SLDASM i dodaj brakujące części (ze sprawdzeniem .SLDDRW)"),
            ["proj.parts.scan_ok"] = (
                "Сканування завершено: додано {0} нових деталей, оновлено статус креслень для {1}.",
                "Scan complete: added {0} new parts, updated drawing status for {1}.",
                "Skanowanie zakończone: dodano {0} nowych części, zaktualizowano status rysunków dla {1}."),
            ["proj.parts.col.done"] = ("Готово", "Done", "Gotowe"),
            ["proj.parts.col.name"] = ("Позначення / Назва деталі", "Part Name / Code", "Nazwa / Oznaczenie części"),
            ["proj.parts.col.qty"] = ("К-сть", "Qty", "Ilość"),
            ["proj.parts.col.mat"] = ("Матеріал / S", "Material / S", "Materiał / S"),
            ["proj.move.btn"] = ("⇄ Перенести…", "⇄ Move…", "⇄ Przenieś…"),
            ["proj.move.tip"] = (
                "Перенести виділені пункти в інший список (якщо внесли не туди)",
                "Move selected items to another list (in case entered in the wrong tab)",
                "Przenieś zaznaczone pozycje do innej listy (w razie pomyłki)"),
            ["proj.move.to_default"] = (
                "🔁 Перенести в «Баян, не забудь»",
                "🔁 Move to Default Checklist",
                "🔁 Przenieś do domyślnej listy"),
            ["proj.move.to_custom"] = (
                "🎯 Перенести в «Побажання клієнта»",
                "🎯 Move to Client Wishes",
                "🎯 Przenieś do życzeń klienta"),
            ["proj.move.to_parts"] = (
                "🔩 Перенести в «Деталі проєкту»",
                "🔩 Move to Project Parts",
                "🔩 Przenieś do części projektu"),
            ["proj.move.select_hint"] = (
                "Спочатку виділіть один або кілька рядків у таблиці.",
                "Select one or more rows in the table first.",
                "Najpierw zaznacz jeden lub więcej wierszy w tabeli."),

            // ---- New Tools: AI DXF Studio, Bend Simulator, Threads & Reference ----
            ["win.dxfstudio.title"] = (
                "AI DXF Studio — ezdxf код від ШІ → DXF (без Python)",
                "AI DXF Studio — AI ezdxf Code to DXF (No Python Required)",
                "AI DXF Studio — kod ezdxf z AI → DXF (bez Pythona)"),
            ["btn.dxfstudio"] = (
                "🎨 AI DXF Studio (ezdxf → DXF)",
                "🎨 AI DXF Studio (ezdxf → DXF)",
                "🎨 AI DXF Studio (ezdxf → DXF)"),
            ["home.card.dxfstudio.desc"] = (
                "Вставляйте Python-код ezdxf від ШІ (ялинка, короп, деталі) — миттєве прев'ю та експорт у .DXF без встановлення Python",
                "Paste AI-generated ezdxf Python code — instant 2D preview and clean .DXF export with zero Python required",
                "Wklej kod Python ezdxf od AI — natychmiastowy podgląd 2D i eksport .DXF bez instalacji Pythona"),

            ["win.bendsim.title"] = (
                "Симуляція гнуття 2D — «Зігне чи не зігне?» (UPTEC / CybTouch / DXF)",
                "2D Press Brake Bend Simulator — Collision & Tonnage Check",
                "Symulator gięcia 2D — sprawdzenie kolizji i nacisku"),
            ["btn.bendsim"] = (
                "🧲 Симуляція гнуття 2D («Зігне чи ні?»)",
                "🧲 2D Bend Simulator (Collision Check)",
                "🧲 Symulator gięcia 2D (Kolizje)"),
            ["home.card.bendsim.desc"] = (
                "Перевірка колізій з пуансоном/гусячою шиєю/матрицею, B_min, зусилля UPTEC 220 т, авто-підбір порядку згинів та імпорт DXF",
                "Check punch/gooseneck/die collisions, B_min, press tonnage, auto bend sequence finder & DXF profiles",
                "Kontrola kolizji ze stemplem/gęsią szyją/matrycą, B_min, nacisk prasy, auto-kolejność gięć i profile DXF"),

            ["win.threads.title"] = (
                "Довідник конструктора: Різьби, Вага/Фарба, Вводи, Відстань до згину, Посадки",
                "Engineering Reference: Threads, Weight/Paint, Glands, Bend Clearance, Fits",
                "Poradnik konstruktora: Gwinty, Waga/Farba, Dławnice, Odległość od gięcia"),
            ["btn.threads"] = (
                "🔩 Різьби, вага/фарба, вводи та згин",
                "🔩 Threads, Weight/Paint, Glands & Bend",
                "🔩 Gwinty, Waga/Farba, Dławnice i Gięcie"),
            ["home.card.threads.desc"] = (
                "Різьби M/G/PG, свердла, бонки/PEM, вага прокату і площа фарбування (м²), кабельні вводи, мін. відстань отвору до згину, посадки",
                "M/G/PG threads, tap drills, rivet nuts/PEM, metal weight & paint area (m²), cable glands, min hole-to-bend distance & ISO fits",
                "Gwinty M/G/PG, wiertła, nitonakrętki/PEM, waga i powierzchnia malowania (m²), dławnice, odległość otworu od gięcia i pasowania"),

            // ---- Fast DXF Fixer ----
            ["win.dxffixer.title"] = (
                "Fast DXF Fixer — перевірка та лікування DXF для лазера (розриви, перетини, дублікати)",
                "Fast DXF Fixer — Laser DXF Audit & Auto-Repair (Gaps, Intersections, Duplicates)",
                "Fast DXF Fixer — analiza i naprawa DXF pod laser (przerwy, przecięcia, duplikaty)"),
            ["btn.dxffixer"] = (
                "🔧 Fast DXF Fixer (лікування DXF)",
                "🔧 Fast DXF Fixer (Contour Repair)",
                "🔧 Fast DXF Fixer (Naprawa DXF)"),
            ["home.card.dxffixer.desc"] = (
                "Пошук розривів контуру, перетинів, дублікатів і мікровідрізків; авто-зшивання, обрізання хвостів і експорт чистого .DXF для лазера",
                "Detect open contours, intersections, duplicates & micro-segments; auto-stitch gaps, trim overshoots & export laser-ready .DXF",
                "Wykrywanie przerw konturu, przecięć, duplikatów i mikro-odcinków; auto-łączenie, przycinanie końcówek i eksport .DXF pod laser"),
            ["dxffix.hdr.title"] = (
                "🔧 Fast DXF Fixer — швидка перевірка та лікування контурів для лазера",
                "🔧 Fast DXF Fixer — Fast Contour Audit & Laser-Ready Repair",
                "🔧 Fast DXF Fixer — szybka kontrola i naprawa konturów pod laser"),
            ["dxffix.drop_hint"] = (
                "Перетягніть .DXF файл сюди (Drag & Drop) або натисніть «Відкрити .DXF…»",
                "Drag & drop a .DXF file here or click \"Open .DXF…\"",
                "Przeciągnij plik .DXF tutaj lub kliknij „Otwórz .DXF…”"),
            ["dxffix.btn.open"] = ("📂 Відкрити .DXF…", "📂 Open .DXF…", "📂 Otwórz .DXF…"),
            ["dxffix.btn.sample"] = ("🧪 Тест (битий DXF)", "🧪 Broken Demo DXF", "🧪 Test (uszkodzony DXF)"),
            ["dxffix.btn.sample.tip"] = (
                "Завантажити тестовий фланець із розривом 0.18 мм, перехльостом, дублікатом і перетином",
                "Load a sample flange with a 0.18 mm gap, overshoot tail, duplicate lines & crossing",
                "Wczytaj przykładowy kołnierz z przerwą 0,18 mm, nadmiarem, duplikatami i przecięciem"),
            ["dxffix.btn.analyze"] = ("🔍 Перевірити", "🔍 Analyze", "🔍 Sprawdź"),
            ["dxffix.btn.fix"] = ("🔧 Авто-виправити DXF", "🔧 Auto-Fix DXF", "🔧 Auto-napraw DXF"),
            ["dxffix.btn.reset"] = ("↩️ Оригінал", "↩️ Original", "↩️ Oryginał"),
            ["dxffix.btn.save"] = ("💾 Зберегти .DXF…", "💾 Save .DXF…", "💾 Zapisz .DXF…"),
            ["dxffix.btn.fit"] = ("🔍 Вписати", "🔍 Fit", "🔍 Dopasuj"),
            ["dxffix.btn.open_from_studio"] = ("🔧 Перевірити / Виправити…", "🔧 Audit / Fix DXF…", "🔧 Sprawdź / Napraw…"),
            ["dxffix.sec.options"] = ("Параметри перевірки та авто-виправлення", "Audit & Auto-Fix Settings", "Ustawienia sprawdzania i auto-naprawy"),
            ["dxffix.opt.stitch_tol"] = ("Зшивання щілин (мм):", "Gap stitch tol (mm):", "Tolerancja łączenia (mm):"),
            ["dxffix.opt.micro_tol"] = ("Мікровідрізок (< мм):", "Micro-segment (< mm):", "Mikro-odcinek (< mm):"),
            ["dxffix.opt.dup_tol"] = ("Допуск дублікатів (мм):", "Duplicate tol (mm):", "Tolerancja duplikatów (mm):"),
            ["dxffix.opt.trim_tol"] = ("Хвости перехльосту (≤ мм):", "Trim overshoot (≤ mm):", "Przytnij ogony (≤ mm):"),
            ["dxffix.opt.stitch"] = ("Зшивати й замикати контури", "Stitch & close open contours", "Łącz i zamykaj kontury"),
            ["dxffix.opt.dedup"] = ("Видалити дублікати / накладення", "Remove duplicates / overlaps", "Usuń duplikaty / nakładki"),
            ["dxffix.opt.micro"] = ("Видалити мікровідрізки", "Remove micro-segments", "Usuń mikro-odcinki"),
            ["dxffix.opt.trim"] = ("Обрізати дрібні перехльости", "Trim short crossing tails", "Przytnij krótkie ogony"),
            ["dxffix.opt.rmtext"] = ("Видалити текст (TEXT/MTEXT)", "Remove text (TEXT/MTEXT)", "Usuń tekst (TEXT/MTEXT)"),
            ["dxffix.opt.origin"] = ("Перенести деталь у (0, 0)", "Move part to origin (0, 0)", "Przenieś detal do (0, 0)"),
            ["dxffix.sec.issues"] = ("Знайдені проблеми (клік — наблизити)", "Detected Issues (click to zoom)", "Wykryte problemy (kliknij, aby zbliżyć)"),
            ["dxffix.filter.all"] = ("Усі проблеми", "All issues", "Wszystkie problemy"),
            ["dxffix.filter.open"] = ("🔴 Розриви контуру", "🔴 Open contours", "🔴 Przerwy konturu"),
            ["dxffix.filter.intersect"] = ("🟠 Перетини", "🟠 Intersections", "🟠 Przecięcia"),
            ["dxffix.filter.dup"] = ("🟡 Дублікати / мікро", "🟡 Duplicates / micro", "🟡 Duplikaty / mikro"),
            ["dxffix.col.type"] = ("Тип", "Type", "Typ"),
            ["dxffix.col.desc"] = ("Опис", "Details", "Opis"),
            ["dxffix.chk.markers"] = ("Маркери проблем", "Issue markers", "Znaczniki problemów"),
            ["dxffix.chk.grid"] = ("Осі", "Axes", "Osie"),
            ["dxffix.legend.hint"] = ("Клік по рядку → фокус на проблемному місці", "Click issue row → zoom to spot", "Kliknij wiersz → zbliż na problem"),
            ["dxffix.issue.open"] = ("Розрив контуру", "Open contour", "Przerwa konturu"),
            ["dxffix.issue.intersect"] = ("Перетин", "Intersection", "Przecięcie"),
            ["dxffix.issue.duplicate"] = ("Дублікат", "Duplicate", "Duplikat"),
            ["dxffix.issue.micro"] = ("Мікровідрізок", "Micro-entity", "Mikro-obiekt"),
            ["dxffix.issue.text"] = ("Текст", "Text", "Tekst"),
            ["dxffix.desc.micro_line"] = ("Нульовий/короткий відрізок ({0} мм)", "Micro line segment ({0} mm)", "Mikro-odcinek ({0} mm)"),
            ["dxffix.desc.micro_circle"] = ("Надмале коло (Ø{0} мм)", "Micro circle (Ø{0} mm)", "Mikro-okrąg (Ø{0} mm)"),
            ["dxffix.desc.micro_arc"] = ("Надкоротка дуга ({0} мм)", "Micro arc ({0} mm)", "Mikro-łuk ({0} mm)"),
            ["dxffix.desc.micro_poly"] = ("Короткий сегмент полілінії ({0} мм)", "Micro polyline segment ({0} mm)", "Mikro-segment polilinii ({0} mm)"),
            ["dxffix.desc.text"] = ("Текст у DXF: \"{0}\"", "Text annotation: \"{0}\"", "Tekst w DXF: \"{0}\""),
            ["dxffix.desc.dup_line"] = ("Накладення/дублікат лінії ({0} мм)", "Duplicate/overlapping line ({0} mm)", "Duplikat/nakładanie linii ({0} mm)"),
            ["dxffix.desc.dup_circle"] = ("Дублікат кола Ø{0} мм", "Duplicate circle Ø{0} mm", "Duplikat okręgu Ø{0} mm"),
            ["dxffix.desc.dup_arc"] = ("Дублікат дуги R{0} мм", "Duplicate arc R{0} mm", "Duplikat łuku R{0} mm"),
            ["dxffix.desc.open_single"] = ("Незамкнений кінець контуру", "Open dangling endpoint", "Otwarty koniec konturu"),
            ["dxffix.desc.open_fixable"] = ("Щілина {0} мм — у межах допуску (можна зшити)", "Gap {0} mm — within tolerance (auto-fixable)", "Szczelina {0} mm — w tolerancji (do zszycia)"),
            ["dxffix.desc.open_gap"] = ("Відкритий кінець (найближчий край за {0} мм)", "Open end (nearest open end {0} mm away)", "Otwarty koniec (najbliższy za {0} mm)"),
            ["dxffix.desc.intersect"] = ("Перетин двох контурів / ліній", "Crossing intersection of two lines", "Przecięcie dwóch linii / konturów"),
            ["dxffix.desc.self_intersect"] = ("Самоперетин контуру (вісімка / петля)", "Contour self-intersection", "Samoprzecięcie konturu"),
            ["dxffix.desc.tjunction"] = ("Т-подібний стик (кінець впирається в середину лінії)", "T-junction (endpoint meets line interior)", "Styk typu T (koniec dotyka środka linii)"),
            ["dxffix.desc.intersect_circle"] = ("Перетин із колом / отвором", "Intersection with circle / hole", "Przecięcie z okręgiem / otworem"),
            ["dxffix.status.empty"] = ("Відкрийте .DXF файл або натисніть «🧪 Тест (битий DXF)».", "Open a .DXF file or click \"🧪 Broken Demo DXF\".", "Otwórz plik .DXF lub kliknij „🧪 Test (uszkodzony DXF)”."),
            ["dxffix.status.clean"] = ("✅ Контур чистий і готовий до лазера! Замкнених контурів: {0} | Примітивів: {1}", "✅ Laser-ready! Closed contours: {0} | Entities: {1}", "✅ Gotowe pod laser! Zamknięte kontury: {0} | Obiekty: {1}"),
            ["dxffix.status.issues"] = ("⚠️ Знайдено проблем: {0} (розривів: {1}, перетинів: {2}, дублікатів: {3})", "⚠️ Found {0} issues (gaps: {1}, intersections: {2}, duplicates: {3})", "⚠️ Wykryto problemy: {0} (przerwy: {1}, przecięcia: {2}, duplikaty: {3})"),
            ["dxffix.stat.prefix"] = ("Виправлено", "Fixed", "Naprawiono"),
            ["dxffix.stat.gaps"] = ("зшито щілин: {0}", "gaps closed: {0}", "zszyto przerw: {0}"),
            ["dxffix.stat.stitched"] = ("зібрано поліліній: {0}", "stitched contours: {0}", "połączono konturów: {0}"),
            ["dxffix.stat.dups"] = ("прибрано дублів: {0}", "duplicates removed: {0}", "usunięto duplikatów: {0}"),
            ["dxffix.stat.trimmed"] = ("обрізано хвостів: {0}", "tails trimmed: {0}", "przycięto ogonów: {0}"),
            ["dxffix.stat.micro"] = ("прибрано мікро: {0}", "micro removed: {0}", "usunięto mikro: {0}"),
            ["dxffix.stat.texts"] = ("прибрано текстів: {0}", "texts removed: {0}", "usunięto tekstów: {0}"),
            ["dxffix.stat.origin"] = ("перенесено в (0, 0)", "shifted to (0, 0)", "przeniesiono do (0, 0)"),
            ["dxffix.stat.nothing"] = ("Авто-змін не знадобилось (перевірте допуск або великі перетини вручну).", "No automatic fixes applied (check tolerance or inspect large crossings manually).", "Nie zastosowano auto-poprawek (sprawdź tolerancję lub duże przecięcia ręcznie)."),
            ["dxffix.bounds.empty"] = ("Немає відкритого DXF", "No DXF loaded", "Brak otwartego DXF"),
            ["dxffix.bounds.ents"] = ("Примітивів", "Entities", "Obiekty"),
            ["dxffix.tag.fixed"] = ("ВИПРАВЛЕНО", "FIXED", "NAPRAWIONO"),
            ["dxffix.saved"] = ("💾 Збережено виправлений DXF: {0}", "💾 Saved fixed DXF: {0}", "💾 Zapisano naprawiony DXF: {0}"),
            ["dxffix.err.nodxf"] = ("Спочатку відкрийте .DXF файл або завантажте тестовий приклад.", "Open a .DXF file or load the broken demo first.", "Najpierw otwórz plik .DXF lub wczytaj przykład testowy."),

            // ---- Fast DXF Fixer: Holes -> Ø1 mm engraving ----
            ["dxffix.holes.hdr"] = ("🎯 Отвори → Ø1 мм (гравіювання / накернення)", "🎯 Holes → Ø1 mm (Laser Engraving Mark)", "🎯 Otwory → Ø1 mm (Grawerowanie laserem)"),
            ["dxffix.holes.btn"] = ("🎯 Зробити Ø1 мм", "🎯 Make Ø1 mm", "🎯 Zmień na Ø1 mm"),
            ["dxffix.holes.target"] = ("Діаметр (мм):", "Target Ø:", "Średnica:"),
            ["dxffix.holes.max"] = ("До Ø (мм):", "Max Ø:", "Do Ø:"),
            ["dxffix.holes.layer"] = ("Шар:", "Layer:", "Warstwa:"),
            ["dxffix.holes.merge_cs"] = ("Об'єднувати концентричні кола зенківки в 1 мітку", "Merge concentric countersink circles into 1 mark", "Scal koncentryczne okręgi pogłębień w 1 znak"),
            ["dxffix.holes.done"] = ("🎯 Перетворено отворів у Ø{1} мм: {0} (об'єднано зенківок/дублів: {2}).", "🎯 Converted {0} hole(s) to Ø{1} mm (merged concentric: {2}).", "🎯 Zamieniono {0} otworów na Ø{1} mm (scalono pogłębień: {2})."),
            ["dxffix.holes.none"] = ("Круглих отворів ({0}) не знайдено.", "No round holes ({0}) found.", "Nie znaleziono okrągłych otworów ({0})."),

            // ---- SolidWorks Macro: Hole Wizard -> New Config Ø2 mm ----
            ["swmacro.builtin.holewzd.name"] = ("Отвір під кріплення → Нова конфігурація Ø2 мм", "Hole Wizard → New Config Ø2 mm (Engraving)", "Kreator otworów → Nowa konfiguracja Ø2 mm"),
            ["swmacro.builtin.holewzd.desc"] = (
                "Створює нову конфігурацію (напр. DXF_2mm) і ТІЛЬКИ в ній гасить «Отвір під кріплення» (зенківки / різьбові М16) та ставить отвори Ø2 мм (діаметр налаштовується). Основна конфігурація для креслення лишається недоторканою!",
                "Creates a new configuration (e.g. DXF_2mm) and ONLY inside it suppresses Hole Wizard features (countersinks/tapped holes) and replaces them with Ø2 mm holes (editable). Drawing configuration stays untouched!",
                "Tworzy nową konfigurację (np. DXF_2mm) i TYLKO w niej wygasza Kreator otworów (pogłębienia/gwinty) oraz wstawia otwory Ø2 mm. Konfiguracja rysunkowa pozostaje nietknięta!"),
            ["swmacro.holewzd.mode"] = ("Дія:", "Action:", "Akcja:"),
            ["swmacro.holewzd.mode.engrave"] = ("Нова конф.: погасити Hole Wizard + отвори Ø2 мм", "New config: suppress Hole Wizard + Ø2 mm holes", "Nowa konf.: wygaś Hole Wizard + otwory Ø2 mm"),
            ["swmacro.holewzd.mode.suppress"] = ("Нова конф.: тільки погасити Hole Wizard", "New config: suppress Hole Wizard only", "Nowa konf.: tylko wygaś Hole Wizard"),
            ["swmacro.holewzd.mode.restore"] = ("Поточна конф.: розгасити Hole Wizard назад", "Active config: unsuppress Hole Wizard back", "Bieżąca konf.: przywróć Hole Wizard"),
            ["swmacro.holewzd.cfgname"] = ("Нова конфігурація:", "New config name:", "Nowa konfiguracja:"),
            ["swmacro.holewzd.dia"] = ("Діаметр (мм):", "Ø (mm):", "Ø (mm):"),
            ["swmacro.holewzd.filter"] = ("Фільтр назви (необов.):", "Name filter (opt.):", "Filtr nazwy (opc.):"),
            ["swmacro.holewzd.filter.tip"] = ("Залиште порожнім для всіх «Отворів під кріплення» або введіть, напр., M16 чи Зенк", "Leave empty for all Hole Wizard features, or enter e.g. M16", "Zostaw puste dla wszystkich lub wpisz np. M16"),
            ["swmacro.holewzd.cut"] = ("Вирізати наскрізь (Cut-Extrude — для розгортки DXF)", "Cut-Extrude through-all (unfolds in Sheet Metal DXF)", "Wytnij na wylot (rozkłada się w DXF)"),
            ["swmacro.holewzd.return_orig"] = ("Повернути активною початкову конфігурацію", "Switch back to original configuration when done", "Wróć do oryginalnej konfiguracji po zakończeniu"),
            ["swmacro.holewzd.hint"] = (
                "Зміни виконуються ТІЛЬКИ у новій конфігурації (напр. DXF_2mm): усі створені вирізи/ескізи автоматично гасяться в Default та інших конфігураціях.",
                "Changes apply ONLY in the new configuration (e.g. DXF_2mm): created cuts/sketches are automatically suppressed in Default and all other configurations.",
                "Zmiany dotyczą TYLKO nowej konfiguracji (np. DXF_2mm): utworzone otwory/szkice są automatycznie wygaszane w pozostałych konfiguracjach."),

            // ---- Project Checklist: Extra Statuses ----
            ["proj.status.onhold"] = ("Завис / На паузі", "On Hold / Stalled", "Wstrzymany / Zawieszony"),
            ["proj.status.clarifying"] = ("Деталі з'ясовують", "Clarifying Details", "Ustalanie szczegółów"),
            ["proj.status.cancelled"] = ("Скасовано", "Cancelled", "Anulowany"),

            // ---- Work Calendar / Timesheet ----
            ["win.cal.title"] = ("Робочий календар — табель, переробіток, вихідні та нотатки", "Work Calendar — Attendance, Overtime, Weekends & Notes", "Kalendarz pracy — obecność, nadgodziny, weekendy i notatki"),
            ["btn.cal"] = ("📅 Робочий календар / Табель", "📅 Work Calendar / Timesheet", "📅 Kalendarz pracy / Ewidencja"),
            ["home.card.cal.desc"] = (
                "Облік робочих днів, відпрошувань (півдня/день), лікарняних, відпусток, виходів у вихідні, переробітку (+ год) та щоденних нотаток",
                "Track workdays, half/full-day leave, sick leave, vacation, weekend work, daily overtime (+h), comp-time balance & notes",
                "Ewidencja dni pracy, zwolnień (pół/cały dzień), L4, urlopów, pracy w weekendy, nadgodzin (+h) i codziennych notatek"),
            ["cal.std_hours"] = ("Норма дня (год):", "Day norm (h):", "Norma dnia (h):"),
            ["cal.btn.today"] = ("Сьогодні", "Today", "Dzisiaj"),
            ["cal.btn.fill"] = ("✅ Заповнити робочі дні", "✅ Fill Workdays", "✅ Wypełnij dni robocze"),
            ["cal.btn.fill.tip"] = ("Позначити всі порожні будні (Пн–Пт) до сьогоднішнього дня як «Був на роботі»", "Mark all empty weekdays (Mon–Fri) up to today as Present", "Oznacz puste dni robocze (Pn–Pt) do dziś jako Obecny"),
            ["cal.btn.copy"] = ("📋 Звіт за місяць", "📋 Copy Month", "📋 Raport miesięczny"),
            ["cal.btn.csv"] = ("💾 Експорт CSV", "💾 Export CSV", "💾 Eksport CSV"),
            ["cal.btn.clear"] = ("Очистити день", "Clear day", "Wyczyść dzień"),
            ["cal.weekdays"] = ("Пн|Вт|Ср|Чт|Пт|Сб|Нд", "Mon|Tue|Wed|Thu|Fri|Sat|Sun", "Pn|Wt|Śr|Cz|Pt|Sb|Nd"),
            ["cal.months"] = ("Січень|Лютий|Березень|Квітень|Травень|Червень|Липень|Серпень|Вересень|Жовтень|Листопад|Грудень", "January|February|March|April|May|June|July|August|September|October|November|December", "Styczeń|Luty|Marzec|Kwiecień|Maj|Czerwiec|Lipiec|Sierpień|Wrzesień|Październik|Listopad|Grudzień"),
            ["cal.lbl.status"] = ("Статус дня:", "Day status:", "Status dnia:"),
            ["cal.lbl.hours"] = ("Години:", "Hours:", "Godziny:"),
            ["cal.lbl.hours_worked_half"] = ("Відпрацьовано год (півдня):", "Worked hours (half-day):", "Przepracowano godz.:"),
            ["cal.lbl.hours_wknd"] = ("Годин у вихідний:", "Weekend hours:", "Godziny w weekend:"),
            ["cal.lbl.overtime"] = ("Плюс до робочого дня (+ год):", "Overtime (+ hours):", "Nadgodziny (+ godz.):"),
            ["cal.lbl.note"] = ("Нотатка до дня (проєкти, домовленості, причина):", "Day note (tasks, agreements, reason):", "Notatka do dnia (zadania, ustalenia):"),
            ["cal.notes.hdr"] = ("📝 Нотатки та події (пошук)", "📝 Notes & Events (Search)", "📝 Notatki i zdarzenia (Szukaj)"),
            ["cal.notes.search_tip"] = ("Пошук за датою, статусом або текстом нотатки…", "Search by date, status or note text…", "Szukaj po dacie, statusie lub treści notatki…"),
            ["cal.q.present"] = ("✅ Був", "✅ Present", "✅ Obecny"),
            ["cal.q.lefthalf"] = ("⏳ Півдня", "⏳ Half-day", "⏳ Pół dnia"),
            ["cal.q.leftfull"] = ("🚪 Відпросився", "🚪 Day off", "🚪 Zwolnienie"),
            ["cal.q.sick"] = ("🤒 Лікарняний", "🤒 Sick", "🤒 L4"),
            ["cal.q.vac"] = ("🏖️ Відпустка", "🏖️ Vacation", "🏖️ Urlop"),
            ["cal.q.wkfull"] = ("🛠️ Вихідний (весь)", "🛠️ Wknd (full)", "🛠️ Weekend (cały)"),
            ["cal.q.wkhalf"] = ("🔧 Вихідний (пів)", "🔧 Wknd (half)", "🔧 Weekend (pół)"),
            ["cal.q.wkhours"] = ("⏱️ Вихідний (год)", "⏱️ Wknd (hours)", "⏱️ Weekend (godz.)"),
            ["cal.q.hired"] = ("💼 Найм", "💼 Hired", "💼 Zatrud."),
            ["cal.q.hired.tip"] = ("Позначити день прийняття на роботу — від цієї дати рахуватиметься робочий рік для залишку відпустки.", "Mark employment start (hire) date — used as the working-year anchor for vacation balance.", "Oznacz dzień zatrudnienia — od tej daty liczony będzie rok roboczy dla salda urlopu."),
            ["cal.st.none"] = ("— Не вказано —", "— Not set —", "— Nie ustawiono —"),
            ["cal.st.present"] = ("Був на роботі (повний день)", "Present (full day)", "Obecny (cały dzień)"),
            ["cal.st.lefthalf"] = ("Відпросився (півдня / години)", "Left early / half-day", "Zwolnienie (pół dnia / godz.)"),
            ["cal.st.leftfull"] = ("Відпросився (весь день)", "Personal leave (full day)", "Zwolnienie (cały dzień)"),
            ["cal.st.absent"] = ("Не був", "Absent", "Nieobecny"),
            ["cal.st.sick"] = ("Лікарняний", "Sick leave", "Zwolnienie lekarskie (L4)"),
            ["cal.st.vac"] = ("Відпустка", "Vacation", "Urlop"),
            ["cal.st.wkfull"] = ("Вийшов у вихідний (повний день)", "Weekend work (full day)", "Praca w weekend (cały dzień)"),
            ["cal.st.wkhalf"] = ("Вийшов у вихідний (півдня)", "Weekend work (half day)", "Praca w weekend (pół dnia)"),
            ["cal.st.wkhours"] = ("Вийшов у вихідний (години)", "Weekend work (custom hours)", "Praca w weekend (godziny)"),
            ["cal.st.trip"] = ("Відрядження / Монтаж", "Business trip / Site", "Delegacja / Montaż"),
            ["cal.st.remote"] = ("Віддалена робота", "Remote work", "Praca zdalna"),
            ["cal.st.holiday"] = ("Святковий / Відгул", "Holiday / Comp-off", "Święto / Dzień wolny"),
            ["cal.st.hired"] = ("Прийняття на роботу", "Hire Date (Start of Employment)", "Data zatrudnienia"),
            ["cal.st.present.short"] = ("Був", "Present", "Obecny"),
            ["cal.st.lefthalf.short"] = ("Півдня", "Half-day", "Pół dnia"),
            ["cal.st.leftfull.short"] = ("Відпрос.", "Leave", "Zwoln."),
            ["cal.st.absent.short"] = ("Не був", "Absent", "Nieob."),
            ["cal.st.sick.short"] = ("Лікарн.", "Sick", "L4"),
            ["cal.st.vac.short"] = ("Відпустка", "Vacation", "Urlop"),
            ["cal.st.wkfull.short"] = ("Вихідн.", "Wknd full", "Wknd"),
            ["cal.st.wkhalf.short"] = ("Вих. ½", "Wknd ½", "Wknd ½"),
            ["cal.st.wkhours.short"] = ("Вих. год", "Wknd h", "Wknd h"),
            ["cal.st.trip.short"] = ("Відрядж.", "Trip", "Deleg."),
            ["cal.st.remote.short"] = ("Дім", "Remote", "Zdalnie"),
            ["cal.st.holiday.short"] = ("Свято", "Holiday", "Święto"),
            ["cal.st.hired.short"] = ("Найм", "Hired", "Zatrud."),
            ["cal.sum.month"] = ("Підсумок за місяць", "Monthly Summary", "Podsumowanie miesiąca"),
            ["cal.sum.year"] = ("Підсумок за рік", "Yearly Summary", "Podsumowanie roku"),
            ["cal.sum.line1"] = ("Робочих днів: {0}  |  Усього відпрацьовано: {1} год  |  Переробіток: +{2} год", "Workdays: {0}  |  Total worked: {1} h  |  Overtime: +{2} h", "Dni robocze: {0}  |  Łącznie: {1} h  |  Nadgodziny: +{2} h"),
            ["cal.sum.line2"] = ("Вихід у вихідні: {0} дн. ({1} год)  |  Відпрошувався: {2} дн. (-{3} год)", "Weekend work: {0} d ({1} h)  |  Time off: {2} d (-{3} h)", "Praca w weekend: {0} d ({1} h)  |  Zwolnienia: {2} d (-{3} h)"),
            ["cal.sum.line3"] = ("Лікарняний: {0}  |  Відпустка: {1}  |  Не був: {2}  |  Баланс відгулів: {3} год", "Sick: {0}  |  Vacation: {1}  |  Absent: {2}  |  Comp balance: {3} h", "L4: {0}  |  Urlop: {1}  |  Nieob.: {2}  |  Bilans godz.: {3} h"),
            ["cal.sum.vac_workyear"] = ("🏖️ Залишок відпустки (роб. рік {2}–{3}): {0} із {1} дн.", "🏖️ Vacation left (work year {2}–{3}): {0} of {1} d", "🏖️ Pozostały urlop (rok rob. {2}–{3}): {0} z {1} dni"),
            ["cal.sum.vac_calyear"] = ("🏖️ Залишок відпустки ({2} р.): {0} із {1} дн. (позначте день «💼 Найм» для робочого року)", "🏖️ Vacation left ({2}): {0} of {1} d (mark '💼 Hired' day for working year)", "🏖️ Pozostały urlop ({2}): {0} z {1} dni (oznacz dzień «💼 Zatrud.»)"),
            ["cal.fill.done"] = ("Заповнено робочих днів: {0}.", "Filled {0} workday(s).", "Wypełniono dni roboczych: {0}."),
            ["cal.copied"] = ("📋 Звіт за місяць скопійовано в буфер обміну.", "📋 Monthly report copied to clipboard.", "📋 Raport miesięczny skopiowano do schowka."),
            ["cal.csv_ok"] = ("💾 Табель збережено: {0}", "💾 Timesheet exported: {0}", "💾 Zapisano ewidencję: {0}"),
            ["cal.multi.chk"] = ("☑ Мультивибір", "☑ Multi-select", "☑ Wybór wielu"),
            ["cal.multi.tip"] = ("Дозволяє виділяти кілька днів кліками без Ctrl (також працюють Ctrl+клік і Shift+клік для діапазону)", "Click multiple days without holding Ctrl (Ctrl+click and Shift+click range also work)", "Zaznaczaj wiele dni kliknięciami bez Ctrl (działa też Ctrl+klik i Shift+klik)"),
            ["cal.multi.reset"] = ("1 день", "1 day", "1 dzień"),
            ["cal.multi.title"] = ("Вибрано днів: {0} ({1} — {2})", "Selected: {0} days ({1} — {2})", "Wybrano: {0} dni ({1} — {2})"),
            ["cal.multi.hint"] = ("Порада: Ctrl+клік — кілька днів, Shift+клік — діапазон (відпустка, лікарняний тощо).", "Tip: Ctrl+click for multiple days, Shift+click for a date range (vacation, sick leave, etc.).", "Wskazówka: Ctrl+klik — wiele dni, Shift+klik — zakres dat (urlop, L4 itd.)."),
            ["cal.multi.note_hint"] = ("Групове редагування: статус і години зміняться для всіх обраних днів; існуючі нотатки збережуться, поки ви не введете нову.", "Batch edit: status & hours apply to all selected days; existing notes stay intact unless you type a new note.", "Edycja grupowa: status i godziny zmienią się dla wszystkich dni; istniejące notatki zostaną zachowane."),

            // ---- Stairs & Railing Configurator ----
            ["win.stairs.title"] = ("Сходи та перила — 2D-розрахунок, Блондель, кроки стійок і специфікація", "Stairs & Railing — 2D Calculator, Blondel Formula, Post Layout & Cut List", "Schody i balustrady — kalkulator 2D, wzór Blondela i specyfikacja"),
            ["btn.stairs"] = ("🏗️ Сходи та перила (2D)", "🏗️ Stairs & Railing (2D)", "🏗️ Schody i balustrady (2D)"),
            ["home.card.stairs.desc"] = (
                "Розрахунок маршу (h, b, Блондель, кут, косоури, вага) та прямих/похилих перил (стійки, балясини ≤120 мм, леєри, скло) з 2D-схемою",
                "Stair flight calculator (rise/run, Blondel, angle, stringers, weight) & straight/sloped railings (posts, balusters, bars, glass) with 2D view",
                "Kalkulator schodów (stopnie, Blondel, kąt, policzki, waga) oraz balustrad prostych i skośnych (słupki, tralki, relingi, szkło) z widokiem 2D"),
            ["stairs.tab.stairs"] = ("📐 Сходи (марш і косоури)", "📐 Stairs (Flight & Stringers)", "📐 Schody (Bieg i policzki)"),
            ["stairs.tab.railing"] = ("🚧 Перила та огородження", "🚧 Railing & Balustrade", "🚧 Balustrady i poręcze"),
            ["stairs.sec.dims"] = ("Геометрія маршу (мм)", "Stair Flight Geometry (mm)", "Geometria biegu (mm)"),
            ["stairs.sec.mat"] = ("Профіль косоура та сходинки", "Stringer Profile & Treads", "Profil policzka i stopnie"),
            ["stairs.lbl.H"] = ("Висота підйому H (мм):", "Total rise H (mm):", "Wysokość H (mm):"),
            ["stairs.lbl.L"] = ("Довжина проєкції L (мм):", "Total run L (mm):", "Długość rzutu L (mm):"),
            ["stairs.lbl.W"] = ("Ширина маршу W (мм):", "Flight width W (mm):", "Szerokość biegu W (mm):"),
            ["stairs.lbl.N"] = ("Кількість підйомів N:", "Riser count N:", "Liczba podstopnic N:"),
            ["stairs.btn.auto"] = ("✨ Підібрати", "✨ Auto N", "✨ Dobierz N"),
            ["stairs.lbl.overhang"] = ("Навіс (носик) сходинки (мм):", "Tread nosing overhang (mm):", "Nosek stopnia (mm):"),
            ["stairs.lbl.topflush"] = ("Верхня сходинка врівень із площадкою (N−1 проступів)", "Top step flush with upper landing (N−1 treads)", "Górny stopień równo ze stropem (N−1 stopni)"),
            ["stairs.lbl.stringer"] = ("Профіль косоура:", "Stringer profile:", "Profil policzka:"),
            ["stairs.lbl.stringer_cnt"] = ("Кількість косоурів (шт):", "Stringer count:", "Liczba policzków:"),
            ["stairs.lbl.tread_mat"] = ("Матеріал сходинок:", "Tread material:", "Materiał stopni:"),
            ["stairs.btn.to_rail"] = ("➡️ Передати в Перила", "➡️ Send to Railing", "➡️ Przekaż do Balustrad"),
            ["stairs.canvas.hdr"] = ("2D-схема сходового маршу (вид збоку)", "2D Stair Flight Elevation (Side View)", "Schemat 2D biegu schodowego (widok z boku)"),
            ["stairs.verdict.optimal"] = ("✅ Комфортні сходи (в нормі за Блонделем)", "✅ Comfortable stairs (Blondel optimal)", "✅ Wygodne schody (norma Blondela)"),
            ["stairs.verdict.ok"] = ("⚠️ Прийнятні сходи (на межі норми)", "⚠️ Acceptable stairs (borderline comfort)", "⚠️ Akceptowalne schody (na granicy normy)"),
            ["stairs.verdict.steep"] = ("⚠️ Круті / технічні сходи (> 45°)", "⚠️ Steep / technical stairs (> 45°)", "⚠️ Strome / techniczne schody (> 45°)"),
            ["stairs.verdict.check"] = ("⚠️ Нестандартний крок — перевірте N або L", "⚠️ Unusual step ratio — adjust N or L", "⚠️ Nietypowy krok — sprawdź N lub L"),
            ["rail.sec.dims"] = ("Параметри секції перил (мм)", "Railing Section Parameters (mm)", "Parametry sekcji balustrady (mm)"),
            ["rail.sec.infill"] = ("Заповнення та профілі", "Infill & Profiles", "Wypełnienie i profile"),
            ["rail.lbl.mode"] = ("Тип секції:", "Section type:", "Typ sekcji:"),
            ["rail.mode.straight"] = ("Прямі (балкон / площадка)", "Straight (balcony / landing)", "Prosta (balkon / podest)"),
            ["rail.mode.sloped"] = ("Похилі (на сходовий марш)", "Sloped (along stair flight)", "Skośna (na bieg schodowy)"),
            ["rail.lbl.L"] = ("Довжина по горизонталі L (мм):", "Horizontal length L (mm):", "Długość pozioma L (mm):"),
            ["rail.lbl.angle"] = ("Кут нахилу α (°):", "Slope angle α (°):", "Kąt nachylenia α (°):"),
            ["rail.lbl.H"] = ("Висота поручня H (мм):", "Handrail height H (mm):", "Wysokość poręczy H (mm):"),
            ["rail.lbl.post_step"] = ("Макс. крок стійок (мм):", "Max post spacing (mm):", "Maks. rozstaw słupków (mm):"),
            ["rail.lbl.infill"] = ("Тип заповнення:", "Infill type:", "Typ wypełnienia:"),
            ["rail.infill.balusters"] = ("Вертикальні балясини", "Vertical balusters", "Tralki pionowe"),
            ["rail.infill.horizontal"] = ("Горизонтальні ригелі (леєри)", "Horizontal bars / rails", "Relingi poziome"),
            ["rail.infill.glass"] = ("Скло / Листові панелі", "Glass / Sheet panels", "Panele szklane / blacha"),
            ["rail.lbl.maxgap"] = ("Макс. просвіт балясин (мм):", "Max baluster gap (mm):", "Maks. prześwit tralek (mm):"),
            ["rail.lbl.hrows"] = ("Кількість рядів ригелів:", "Horizontal bar rows:", "Liczba rzędów relingów:"),
            ["rail.lbl.handrail"] = ("Профіль поручня:", "Handrail profile:", "Profil poręczy:"),
            ["rail.lbl.post"] = ("Профіль стійки:", "Post profile:", "Profil słupka:"),
            ["rail.canvas.hdr"] = ("2D-схема перил (стійки, крок та заповнення)", "2D Railing Elevation (Posts, Spacing & Infill)", "Schemat 2D balustrady (słupki i wypełnienie)"),
            ["rail.warn.gap"] = ("Просвіт між балясинами ({0} мм) перевищує безпечну норму 120 мм!", "Baluster gap ({0} mm) exceeds 120 mm safety limit!", "Prześwit między tralkami ({0} mm) przekracza normę 120 mm!"),
            ["rail.warn.height"] = ("Висота поручня ({0} мм) менша за стандартні 900 мм!", "Handrail height ({0} mm) is below standard 900 mm!", "Wysokość poręczy ({0} mm) jest poniżej normy 900 mm!"),

            // ---- UI Design System / Themes ----
            ["set.theme"] = ("Тема інтерфейсу:", "UI Theme:", "Motyw interfejsu:"),
            ["set.workday_hours"] = ("Робочий день (год):", "Workday duration (h):", "Czas pracy (godz.):"),
            ["set.theme.light"] = ("☀️ Світла інженерна", "☀️ Light Engineering", "☀️ Jasny inżynierski"),
            ["set.theme.dark"] = ("🌙 Темна (CAD Dark)", "🌙 Dark (CAD Dark)", "🌙 Ciemny (CAD Dark)"),
            ["btn.theme.dark"] = ("🌙 Темна тема", "🌙 Dark Theme", "🌙 Ciemny motyw"),
            ["btn.theme.light"] = ("☀️ Світла тема", "☀️ Light Theme", "☀️ Jasny motyw"),

            // ---- Batch Renumber enhancements ----
            ["renum.autodetect"] = ("🔍 Авто", "🔍 Auto", "🔍 Auto"),
            ["renum.new_prefix"] = ("Новий префікс (замінити початок шифру):", "New prefix (rename cipher start):", "Nowy prefiks (zmień początek kodu):"),
            ["renum.new_prefix.tip"] = ("Залиште порожнім, щоб зберегти поточний префікс. Якщо вказати новий префікс і Зсув = 0, зміниться лише початок шифру без зсуву номерів!", "Leave empty to keep current prefix. If set with Shift = 0, only the prefix changes without shifting part numbers!", "Pozostaw puste, aby zachować prefiks. Z Przesunięciem = 0 zmieni tylko początek kodu bez zmiany numerów!"),
            ["renum.skip_asm"] = ("Не чіпати складання (.SLDASM / .000) при зсуві та ущільненні", "Do not renumber assemblies (.SLDASM / .000) on shift/compact", "Nie zmieniaj numerów złożeń (.SLDASM / .000) przy przesunięciu/kompakcji"),
            ["renum.detected"] = ("Автовизначено префікс «{0}» (діапазон номерів: {1}..{2}).", "Auto-detected prefix '{0}' (numbers: {1}..{2}).", "Wykryto prefiks '{0}' (numery: {1}..{2})."),

            // ---- Work Calendar: Vacation Dates Calculator ----
            ["cal.tab.day"] = ("✏️ День і нотатки", "✏️ Day & Notes", "✏️ Dzień i notatki"),
            ["cal.tab.vac"] = ("🏖️ Відпустка", "🏖️ Vacation", "🏖️ Urlop"),
            ["cal.vac.title"] = ("🏖️ Калькулятор дат відпустки", "🏖️ Vacation Dates Calculator", "🏖️ Kalkulator dat urlopu"),
            ["cal.vac.start"] = ("Перший день відпустки:", "Vacation start date:", "Pierwszy dzień urlopu:"),
            ["cal.vac.from_sel"] = ("З календаря", "From Selected", "Z kalendarza"),
            ["cal.vac.days"] = ("Кількість днів:", "Number of days:", "Liczba dni:"),
            ["cal.vac.annual"] = ("Річний ліміт (дн):", "Annual limit (days):", "Limit roczny (dni):"),
            ["cal.vac.mode"] = ("Спосіб підрахунку:", "Counting mode:", "Sposób liczenia:"),
            ["cal.vac.mode.cal"] = ("Календарні дні (стандарт КЗпП)", "Calendar days", "Dni kalendarzowe"),
            ["cal.vac.mode.work"] = ("Тільки робочі дні (Пн–Пт)", "Working days only (Mon–Fri)", "Tylko dni robocze (Pn–Pt)"),
            ["cal.vac.skip_hol"] = ("Пропускати святкові дні, позначені в календарі", "Skip holiday days marked in calendar", "Pomijaj dni świąteczne z kalendarza"),
            ["cal.vac.end_pick"] = ("Або виберіть кінцеву дату (автопідрахунок днів):", "Or pick end date (auto-calculate days):", "Lub wybierz datę końcową (auto-liczenie):"),
            ["cal.vac.btn_mark"] = ("✅ Позначити ці дні в календарі як Відпустка", "✅ Mark These Days as Vacation in Calendar", "✅ Oznacz te dni jako Urlop w kalendarzu"),
            ["cal.vac.btn_copy"] = ("📋 Копіювати текст для заяви / повідомлення", "📋 Copy Vacation Request Text", "📋 Kopiuj treść wniosku urlopowego"),
            ["cal.vac.res.range"] = ("Відпустка: {0}  →  {1}", "Vacation: {0}  →  {1}", "Urlop: {0}  →  {1}"),
            ["cal.vac.res.return"] = ("Вихід на роботу: {0}", "Return to work: {0}", "Powrót do pracy: {0}"),
            ["cal.vac.res.counts"] = ("Всього в періоді: {0} кал. дн. (робочих: {1}, вихідних: {2})", "Span total: {0} cal. days (workdays: {1}, weekends: {2})", "Łącznie: {0} dni kal. (robocze: {1}, weekendy: {2})"),
            ["cal.vac.res.hol"] = ("Пропущено святкових днів: {0}", "Holidays skipped: {0}", "Pominięte święta: {0}"),
            ["cal.vac.res.balance"] = ("Баланс ({0}): вже використано {1} + ця {2} → {3}", "Balance ({0}): used {1} + this {2} → {3}", "Bilans ({0}): wykorzystano {1} + ten {2} → {3}"),
            ["cal.vac.bal.hdr_hire"] = ("💼 Робочий рік #{0}: {1} — {2}", "💼 Working Year #{0}: {1} — {2}", "💼 Rok roboczy #{0}: {1} — {2}"),
            ["cal.vac.bal.hdr_cal"] = ("📅 Календарний рік {0} (дата найму не вказана)", "📅 Calendar Year {0} (hire date not marked)", "📅 Rok kalendarzowy {0} (brak daty zatrudnienia)"),
            ["cal.vac.bal.goto_hire"] = ("→ До дати найму", "→ Go to Hire Date", "→ Do daty zatrud."),
            ["cal.vac.bal.rem_ok"] = ("Залишилось відпустки: {0} із {1} дн.", "Vacation remaining: {0} of {1} days", "Pozostało urlopu: {0} z {1} dni"),
            ["cal.vac.bal.rem_over"] = ("Перевищення ліміту відпустки на {0} дн. (норма {1})", "Vacation exceeded by {0} days (allowance {1})", "Przekroczono limit urlopu o {0} dni (norma {1})"),
            ["cal.vac.bal.det_hire"] = ("Прийнято на роботу: {0}  •  Використано в цьому році: {1} дн.\nЗа весь стаж накопичено: ~{2} дн.  •  Взято всього: {3} дн.  •  Накопичений залишок: ~{4} дн.", "Hire date: {0}  •  Used in current year: {1} d\nAccrued since hire: ~{2} d  •  Total taken: {3} d  •  Accrued remaining: ~{4} d", "Zatrudnienie: {0}  •  Wykorzystano w tym roku: {1} dni\nNabyte od zatrudnienia: ~{2} dni  •  Wzięto łącznie: {3} dni  •  Saldo nabyte: ~{4} dni"),
            ["cal.vac.bal.det_nohire"] = ("Використано в році: {0} дн. Позначте день статусом «💼 Прийняття на роботу» у календарі, щоб рахувати робочий рік від дати найму.", "Used this year: {0} d. Mark your hire date with '💼 Hire Date' in the calendar to track working years from employment start.", "Wykorzystano w roku: {0} dni. Oznacz datę zatrudnienia statusem «💼 Data zatrudnienia», aby liczyć rok roboczy od zatrudnienia."),
            ["cal.vac.split_lbl"] = ("Розподіл (напр. 14+12):", "Split (e.g. 14+12):", "Podział (np. 14+12):"),
            ["cal.vac.split_tip"] = ("Введіть частини відпустки через «+», наприклад 14+12 або 14+10. Сума автоматично оновить норму днів на рік.", "Enter vacation chunks separated by '+', e.g. 14+12 or 14+10. The sum automatically updates annual allowance.", "Wpisz części urlopu przez '+', np. 14+12 lub 14+10. Suma zaktualizuje roczną normę."),
            ["cal.vac.split.btn"] = ("Част. {0}: {1} дн.", "Part {0}: {1} d", "Cz. {0}: {1} d"),
            ["cal.vac.split.swap"] = ("⇄ Поміняти", "⇄ Swap", "⇄ Zamień"),
            ["cal.vac.split.swap.tip"] = ("Поміняти порядок частин місцями (напр. 14+12 ⇄ 12+14)", "Reverse split chunk order (e.g. 14+12 ⇄ 12+14)", "Zamień kolejność części (np. 14+12 ⇄ 12+14)"),
            ["cal.vac.split.part"] = ("Ч.{0} {1} {2}/{3} дн. (залиш. {4})", "P{0} {1} {2}/{3}d (left {4})", "Cz.{0} {1} {2}/{3}d (zost. {4})"),
            ["cal.vac.half1"] = ("📅 Початок міс. (з 1-го)", "📅 Start of month (from 1st)", "📅 Początek mies. (od 1.)"),
            ["cal.vac.half1.tip"] = ("Ставить початок відпустки на 1-ше число місяця для обраної кількості днів (12 або 14).", "Starts vacation on the 1st of the month keeping the currently selected day count (e.g. 12 or 14).", "Ustawia początek urlopu na 1. dzień miesiąca dla wybranej liczby dni (np. 12 lub 14)."),
            ["cal.vac.half2"] = ("📅 Кінець міс. (до останнього)", "📅 End of month (to last day)", "📅 Koniec mies. (do ostatniego)"),
            ["cal.vac.half2.tip"] = ("Підбирає дату старту так, щоб обрана кількість днів (12 або 14) завершилась рівно в останній день місяця.", "Calculates start date so the currently selected day count (e.g. 12 or 14) ends on the last day of the month.", "Dobiera datę startu tak, aby wybrana liczba dni (np. 12 lub 14) kończyła się ostatniego dnia miesiąca."),
            ["cal.vac.btn_12d"] = ("12 дн.", "12 d", "12 dni"),
            ["cal.vac.res.rem_ok"] = ("залишиться {0} із {1} дн.", "{0} of {1} days left", "zostanie {0} z {1} dni"),
            ["cal.vac.res.rem_over"] = ("перевищення на {0} дн. (ліміт {1})", "over limit by {0} days (limit {1})", "przekroczenie o {0} dni (limit {1})"),
            ["cal.vac.marked"] = ("Позначено {0} дн. відпустки ({1} — {2}) у календарі.", "Marked {0} vacation days ({1} — {2}) in calendar.", "Oznaczono {0} dni urlopu ({1} — {2}) w kalendarzu."),
            ["cal.vac.unit.cal"] = ("календарних днів", "calendar days", "dni kalendarzowych"),
            ["cal.vac.unit.work"] = ("робочих днів", "working days", "dni roboczych"),
            ["cal.vac.copy_tpl"] = ("Відпустка з {0} по {1} ({2} {3}). Вихід на роботу: {4}.", "Vacation from {0} to {1} ({2} {3}). Return to work: {4}.", "Urlop od {0} do {1} ({2} {3}). Powrót do pracy: {4}."),

            // ---- Project Checklist: Per-Project Time Tracker ----
            ["proj.tab.time"] = ("⏱️ Витрачений час", "⏱️ Time Spent", "⏱️ Czas pracy"),
            ["proj.time.start"] = ("▶ Старт", "▶ Start", "▶ Start"),
            ["proj.time.stop"] = ("⏸ Стоп і зберегти", "⏸ Stop & Save", "⏸ Stop i zapisz"),
            ["proj.time.switch"] = ("▶ Перемкнути сюди", "▶ Switch Here", "▶ Przełącz tu"),
            ["proj.time.running"] = ("● Йде облік часу...", "● Tracking time...", "● Pomiar czasu..."),
            ["proj.time.running_other"] = ("● Таймер іде в: {0}", "● Running on: {0}", "● Timer działa w: {0}"),
            ["proj.time.total_short"] = ("⏱ Всього: {0}", "⏱ Total: {0}", "⏱ Łącznie: {0}"),
            ["proj.time.summary"] = ("Всього витрачено: {0} ({1} год ≈ {2} роб. дн.)", "Total spent: {0} ({1} h ≈ {2} workdays)", "Łącznie: {0} ({1} godz. ≈ {2} dni rob.)"),
            ["proj.time.hdr"] = ("Журнал витраченого часу по проєкту", "Project Time Sessions Log", "Dziennik czasu pracy nad projektem"),
            ["proj.time.lbl_h"] = ("Год:", "Hrs:", "Godz:"),
            ["proj.time.lbl_m"] = ("Хв:", "Min:", "Min:"),
            ["proj.time.add"] = ("+ Додати час", "+ Log Time", "+ Dodaj czas"),
            ["proj.time.col.date"] = ("Дата і час", "Date & Time", "Data i czas"),
            ["proj.time.col.dur"] = ("Тривалість", "Duration", "Czas trwania"),
            ["proj.time.col.hours"] = ("Годин", "Hours", "Godziny"),
            ["proj.time.fmt_hm"] = ("{0} г {1} хв", "{0}h {1}m", "{0} g {1} min"),
            ["proj.time.fmt_h"] = ("{0} г", "{0}h", "{0} g"),
            ["proj.time.fmt_m"] = ("{0} хв", "{0}m", "{0} min"),
            ["proj.time.timer_note"] = ("Таймер", "Timer session", "Sesja timera"),
            ["proj.time.quick_note"] = ("Швидке додавання", "Quick add", "Szybkie dodanie"),
            ["proj.time.report_lbl"] = ("Витрачений час", "Time spent", "Czas pracy"),

            // ---- Wardrobe / Locker Cabinet Configurator ----
            ["btn.ward"] = ("👔 Шафа (полиці й гачки)", "👔 Wardrobe & Locker", "👔 Szafa z półkami i hakami"),
            ["home.card.ward.desc"] = ("2D-конфігуратор шафи з поличками, штангою, гачками на одяг, координатами кріплення та розкроєм", "2D locker/wardrobe configurator with shelves, hanger rod, clothes hooks, coordinates & BOM", "Konfigurator 2D szafy z półkami, drążkiem, haczykami, współrzędnymi i rozkrojem"),
            ["win.ward.title"] = ("Конфігуратор шафи з поличками та гачками", "Wardrobe & Locker Cabinet Configurator", "Konfigurator szafy z półkami i haczykami"),
            ["ward.sec.presets"] = ("Швидкі шаблони:", "Quick presets:", "Szybkie szablony:"),
            ["ward.pre.l1"] = ("1-секц. 400×1800", "1-Sec 400×1800", "1-sekc. 400×1800"),
            ["ward.pre.l2"] = ("2-секц. 800×1800", "2-Sec 800×1800", "2-sekc. 800×1800"),
            ["ward.pre.combo"] = ("Полиці + Одяг 900×1900", "Shelves + Clothes 900×1900", "Półki + Odzież 900×1900"),
            ["ward.pre.shelves"] = ("Тільки полиці 800×1800", "Shelves Only 800×1800", "Tylko półki 800×1800"),
            ["ward.sec.dims"] = ("Габарити та корпус (мм)", "Dimensions & Carcass (mm)", "Wymiary i korpus (mm)"),
            ["ward.lbl.W"] = ("Ширина W:", "Width W:", "Szerokość W:"),
            ["ward.lbl.H"] = ("Висота H:", "Height H:", "Wysokość H:"),
            ["ward.lbl.D"] = ("Глибина D:", "Depth D:", "Głębokość D:"),
            ["ward.lbl.plinth"] = ("Цоколь:", "Plinth:", "Cokół:"),
            ["ward.lbl.thick"] = ("Товщина t:", "Thick t:", "Grubość t:"),
            ["ward.lbl.flange"] = ("Відгин (мм):", "Flange (mm):", "Zagięcie (mm):"),
            ["ward.lbl.flange.tip"] = ("Припуск на відгин кромки листового металу по периметру розкрою (0 для ЛДСП)", "Sheet metal edge bend allowance per side for flat cut sizing (0 for MDF/LDSP)", "Naddatek na zagięcie krawędzi blachy na stronę (0 dla płyty)"),
            ["ward.lbl.mat"] = ("Матеріал (кг/м³):", "Material (kg/m³):", "Materiał (kg/m³):"),
            ["ward.lbl.sections"] = ("Секцій:", "Sections:", "Sekcji:"),
            ["ward.lbl.layout"] = ("Компонування секцій:", "Section layout:", "Układ sekcji:"),
            ["ward.lay.all"] = ("Усі секції: одяг + полиці (роздягальня)", "All sections: clothes + shelves (locker)", "Wszystkie sekcje: odzież + półki"),
            ["ward.lay.split"] = ("Ліва секція: полиці / Праві: одяг і гачки", "Left section: shelves / Right: clothes & hooks", "Lewa sekcja: półki / Prawe: odzież i haki"),
            ["ward.lay.shelves"] = ("Тільки полиці в усіх секціях (господарська)", "Shelves only in all sections (storage)", "Tylko półki we wszystkich sekcjach"),
            ["ward.sec.shelves"] = ("Полички", "Shelves", "Półki"),
            ["ward.lbl.top_shelf"] = ("Верхня полиця (шапка), відступ зверху:", "Top hat shelf, drop from top:", "Górna półka, odstęp od góry:"),
            ["ward.lbl.top_drop.tip"] = ("Відстань від стелі шафи до верхньої полиці (мм)", "Distance from cabinet top to hat shelf (mm)", "Odległość od góry szafy do półki (mm)"),
            ["ward.lbl.bot_shelf"] = ("Нижня полиця (взуття), висота знизу:", "Bottom shoe shelf, height from bottom:", "Dolna półka (buty), wysokość od dołu:"),
            ["ward.lbl.bot_lift.tip"] = ("Висота нижньої полиці від дна шафи (мм)", "Bottom shelf height above cabinet floor (mm)", "Wysokość dolnej półki od dna (mm)"),
            ["ward.lbl.extra_shelves"] = ("Додаткових поличок (у секцію полиць):", "Extra adjustable shelves:", "Dodatkowe półki:"),
            ["ward.sec.clothes"] = ("Штанга та гачки для одягу", "Hanger Rod & Clothes Hooks", "Drążek i haczyki na odzież"),
            ["ward.lbl.rod"] = ("Штанга Ø25 під верхньою полицею (мм):", "Rod Ø25 below top shelf (mm):", "Drążek Ø25 pod półką (mm):"),
            ["ward.lbl.rod_drop.tip"] = ("Відступ осі штанги вниз від верхньої полиці (мм)", "Rod drop below top shelf (mm)", "Odstęp drążka pod górną półką (mm)"),
            ["ward.lbl.hooks_cnt"] = ("Гачків на секцію / відступ вниз:", "Hooks per section / drop:", "Haczyków na sekcję / odstęp:"),
            ["ward.lbl.hook_drop.tip"] = ("Відступ кріплення гачків вниз від верхньої полиці (мм)", "Hook mount drop below top shelf (mm)", "Odstęp haczyków pod górną półką (mm)"),
            ["ward.lbl.hook_place"] = ("Розташування гачків:", "Hook placement:", "Rozmieszczenie haczyków:"),
            ["ward.hook.back"] = ("На задній стінці", "Back wall", "Na ścianie tylnej"),
            ["ward.hook.sides"] = ("На бокових стінках", "Side walls", "Na ścianach bocznych"),
            ["ward.hook.both"] = ("Задня + бокові стінки", "Back + Side walls", "Tył + boki"),
            ["ward.lbl.vent"] = ("Перфорація / вентиляція на дверях", "Door ventilation louvers/slots", "Wentylacja na drzwiach"),
            ["ward.canvas.hdr"] = ("2D-креслення: Спереду (в розрізі) + Вид збоку (переріз)", "2D Blueprint: Front Cutaway + Side Cross-Section", "Rysunek 2D: Przód (przekrój) + Bok"),
            ["ward.view.front"] = ("ВИД СПЕРЕДУ (БЕЗ ДВЕРЕЙ)", "FRONT VIEW (INTERIOR)", "WIDOK Z PRZODU (WNĘTRZE)"),
            ["ward.view.side"] = ("РОЗРІЗ ЗБОКУ", "SIDE SECTION", "PRZEKRÓJ BOCZNY"),
            ["ward.tab.bom"] = ("📋 Специфікація деталей (Розкрій)", "📋 Cut List / BOM", "📋 Specyfikacja / Rozkrój"),
            ["ward.tab.coords"] = ("📐 Координати поличок, гачків і звіт", "📐 Shelf & Hook Coordinates + Report", "📐 Współrzędne półek, haków i raport"),
            ["ward.col.part"] = ("Деталь", "Part", "Element"),
            ["ward.col.len"] = ("Довж. (мм)", "Len (mm)", "Dł. (mm)"),
            ["ward.col.wid"] = ("Шир. (мм)", "Wid (mm)", "Szer. (mm)"),
            ["ward.col.qty"] = ("К-сть", "Qty", "Ilość"),
            ["ward.col.area"] = ("Площа (м²)", "Area (m²)", "Pow. (m²)"),
            ["ward.sum.inner"] = ("Секція всередині: {0} × {1} × {2} мм", "Section inner: {0} × {1} × {2} mm", "Sekcja wewnątrz: {0} × {1} × {2} mm"),
            ["ward.sum.door"] = ("Двері ({0} шт): {1} × {2} мм", "Doors ({0} pcs): {1} × {2} mm", "Drzwi ({0} szt): {1} × {2} mm"),
            ["ward.rep.outer"] = ("Габарити", "Outer size", "Wymiary zewn."),
            ["ward.rep.sections"] = ("Секції", "Sections", "Sekcje"),
            ["ward.rep.door"] = ("Двері", "Door", "Drzwi"),
            ["ward.rep.sec_hdr"] = ("Секція #{0} (внутр. шир. {1} мм):", "Section #{0} (inner W = {1} mm):", "Sekcja #{0} (szer. wewn. {1} mm):"),
            ["ward.rep.shelves"] = ("Полички (висота від підлоги)", "Shelves (height from floor)", "Półki (wys. od podłogi)"),
            ["ward.rep.rod"] = ("Штанга", "Hanger rod", "Drążek"),
            ["ward.rep.hooks"] = ("Гачки", "Hooks", "Haczyki"),
            ["ward.rep.bom"] = ("Розкрій деталей", "Panel Cut List", "Rozkrój elementów"),
            ["ward.rep.totals"] = ("Площа листа: {0} м² | Фарбування (2 ст.): {1} м² | Маса: ≈ {2} кг", "Sheet area: {0} m² | Paint (2 sides): {1} m² | Weight: ≈ {2} kg", "Blacha: {0} m² | Malowanie (2 str.): {1} m² | Masa: ≈ {2} kg"),
            ["ward.rep.hw"] = ("Фурнітура: штанги {0} | гачки {1} | петлі {2} | замки {3} | полкотримачі {4}", "Hardware: rods {0} | hooks {1} | hinges {2} | locks {3} | shelf pins {4}", "Okucia: drążki {0} | haki {1} | zawiasy {2} | zamki {3} | podpórki {4}"),
            ["ward.bom.sides"] = ("Бокова стінка (ліва/права)", "Side Panel (L/R)", "Ściana boczna (L/P)"),
            ["ward.bom.topbot"] = ("Дах / Дно корпусу", "Top / Bottom Panel", "Wieniec górny / dolny"),
            ["ward.bom.back"] = ("Задня стінка", "Back Panel", "Ściana tylna"),
            ["ward.bom.part"] = ("Внутрішня перегородка", "Internal Divider", "Przegroda wewnętrzna"),
            ["ward.bom.doors"] = ("Двері", "Door Leaf", "Skrzydło drzwi"),
            ["ward.bom.shelves"] = ("Полиця", "Shelf", "Półka"),
            ["ward.bom.plinth"] = ("Цоколь (перед/зад)", "Plinth Strip (F/B)", "Cokół (przód/tył)"),
            ["ward.warn.tight_shelves"] = ("Секція #{0}: замало місця для додаткових поличок із зоною одягу.", "Section #{0}: not enough height for extra shelves with clothes zone.", "Sekcja #{0}: za mało miejsca na dodatkowe półki ze strefą odzieży."),
            ["ward.warn.shallow_rod"] = ("Глибина {0} мм замала для поперечної штанги (треба ≥450–500 мм для вішаків).", "Depth {0} mm is tight for hanger rod (recommend ≥450–500 mm).", "Głębokość {0} mm jest mała dla drążka (zalecane ≥450–500 mm)."),
            ["ward.warn.short_hang"] = ("Секція #{0}: висота для одягу ({1} мм) менша за 950 мм (куртка/спецівка може торкатись дна).", "Section #{0}: hanging clear height ({1} mm) is below 950 mm.", "Sekcja #{0}: wysokość na odzież ({1} mm) jest poniżej 950 mm."),
            ["ward.warn.narrow_sec"] = ("Внутрішня ширина секції ({0} мм) вузька — рекомендовано ≥280–300 мм.", "Inner section width ({0} mm) is narrow — recommend ≥280–300 mm.", "Szerokość wewnętrzna sekcji ({0} mm) jest wąska — zalecane ≥280–300 mm."),

            // ---- SolidWorks Doctor & Flat-Pattern Fixer ----
            ["btn.swdoc"] = ("🔧 SW Doctor & Розгортка", "🔧 SW Doctor & Flat-Pattern", "🔧 SW Doctor & Rozwinięcie"),
            ["home.card.swdoc.desc"] = ("Фіксер запуску SW, зламаних шаблонів («не створює документ»), завислих процесів і розгортки Sheet Metal", "Fix SW launch, broken templates ('cannot create new doc'), hung processes & Sheet Metal flat-pattern bugs", "Naprawa uruchamiania SW, szablonów (nowy dokument), zawieszonych procesów i rozwinięć blachy"),
            ["win.swdoc.title"] = ("SolidWorks Doctor — Запуск, шаблони та фіксер розгортки", "SolidWorks Doctor — Startup, Templates & Flat-Pattern Fixer", "SolidWorks Doctor — Start, szablony i naprawa rozwinięć"),
            ["swdoc.tab.startup"] = ("🩺 Запуск SW і «Не створює новий документ»", "🩺 SW Startup & New Doc Templates", "🩺 Start SW i szablony dokumentów"),
            ["swdoc.tab.flat"] = ("📐 Фіксер розгортки (Sheet Metal DXF)", "📐 Sheet Metal Flat-Pattern Fixer", "📐 Naprawa rozwinięcia blachy (DXF)"),
            ["swdoc.btn.scan"] = ("🔄 Перевірити ПК", "🔄 Re-Scan PC", "🔄 Skanuj ponownie"),
            ["swdoc.btn.kill"] = ("☠ Завершити завислі SW", "☠ Kill Hung SW Processes", "☠ Zabij zawieszone SW"),
            ["swdoc.btn.fix_tpl"] = ("✅ Полагодити шаблони (+бекап .reg)", "✅ Repair Templates (+ .reg backup)", "✅ Napraw szablony (+kopia .reg)"),
            ["swdoc.btn.clean"] = ("🧹 Очистити Temp / Journal", "🧹 Clean Temp & Journals", "🧹 Wyczyść Temp i dzienniki"),
            ["swdoc.btn.safemode"] = ("🚀 Запуск SW (Safe Mode)", "🚀 Launch SW (Safe Mode)", "🚀 Uruchom SW (Safe Mode)"),
            ["swdoc.btn.backup"] = ("💾 Бекап реєстру SW (.reg)", "💾 Backup SW Registry (.reg)", "💾 Kopia rejestru SW (.reg)"),
            ["swdoc.sec.proc"] = ("Активні / завислі процеси SolidWorks", "Running / Hung SolidWorks Processes", "Aktywne / zawieszone procesy SolidWorks"),
            ["swdoc.col.proc"] = ("Процес", "Process", "Proces"),
            ["swdoc.sec.tpl"] = ("Аудит шаблонів у реєстрі HKCU (причина «не створює новий документ»)", "Registry Templates Audit HKCU (fixes 'cannot create new document')", "Audyt szablonów w rejestrze HKCU (naprawia brak nowego dokumentu)"),
            ["swdoc.sec.tpl_hint"] = ("Якщо шлях до .prtdot/.asmdot/.drwdot позначений ❌ BROKEN, SolidWorks видає помилку при натисканні «Новий документ». Натисніть «Полагодити шаблони» — програма автоматично зробить .reg бекап і пропише робочі шляхи.", "If any .prtdot/.asmdot/.drwdot path shows ❌ BROKEN, SolidWorks fails when creating a new document. Click 'Repair Templates' to auto-backup .reg and write valid paths.", "Jeśli ścieżka .prtdot/.asmdot/.drwdot ma ❌ BROKEN, SolidWorks nie utworzy nowego dokumentu. Kliknij 'Napraw szablony', aby zapisać kopię .reg i poprawne ścieżki."),
            ["swdoc.col.ver"] = ("Версія SW", "SW Version", "Wersja SW"),
            ["swdoc.col.kind"] = ("Тип", "Type", "Typ"),
            ["swdoc.col.cur"] = ("Поточний шлях у реєстрі", "Current Registry Path", "Obecna ścieżka w rejestrze"),
            ["swdoc.col.fix"] = ("Знайдений робочий шаблон", "Detected Valid Template", "Wykryty poprawny szablon"),
            ["swdoc.exe_not_found"] = ("SLDWORKS.exe не знайдено", "SLDWORKS.exe not found", "Nie znaleziono SLDWORKS.exe"),
            ["swdoc.scan.summary"] = ("Знайдено процесів SW: {0} | Перевірено записів шаблонів: {1} (зламаних: {2}).", "SW processes found: {0} | Template entries audited: {1} (broken: {2}).", "Procesy SW: {0} | Szablony: {1} (uszkodzone: {2})."),
            ["swdoc.kill.none"] = ("Процесів SolidWorks у пам'яті немає.", "No SolidWorks processes running.", "Brak uruchomionych procesów SolidWorks."),
            ["swdoc.kill.confirm"] = ("Примусово завершити всі процеси SolidWorks ({0} шт.)? Незбережені дані у SW будуть втрачені.", "Force-kill all {0} SolidWorks processes? Unsaved work in SW will be lost.", "Wymusić zakończenie {0} procesów SolidWorks? Niezapisane dane zostaną utracone."),
            ["swdoc.kill.done"] = ("Завершено процесів SW: {0}. Тепер можна запускати SolidWorks начисто.", "Killed {0} SW processes. You can now launch SolidWorks cleanly.", "Zakończono procesów SW: {0}. Można teraz uruchomić SolidWorks."),
            ["swdoc.tpl.all_ok"] = ("Усі шляхи шаблонів SolidWorks у реєстрі валідні!", "All SolidWorks template paths in registry are valid!", "Wszystkie ścieżki szablonów SolidWorks są poprawne!"),
            ["swdoc.tpl.no_local"] = ("Зламані шаблони знайдено, але локальні файли .prtdot/.asmdot/.drwdot у ProgramData / Program Files не виявлено. Перевірте встановлення SolidWorks.", "Broken entries found, but no local .prtdot/.asmdot/.drwdot files were detected in ProgramData / Program Files.", "Znaleziono błędne wpisy, ale brak lokalnych plików szablonów na dysku."),
            ["swdoc.tpl.confirm"] = ("Виправити {0} зламаних шляхів шаблонів у реєстрі HKCU? Перед змінами буде автоматично створено бекап .reg.", "Repair {0} broken template registry entries? A .reg backup will be created automatically first.", "Naprawić {0} uszkodzonych wpisów szablonów w rejestrze? Najpierw powstanie kopia .reg."),
            ["swdoc.tpl.done"] = ("Виправлено записів: {0}. Бекап реєстру збережено: {1}. Перезапустіть SolidWorks.", "Repaired {0} entries. Registry backup saved: {1}. Restart SolidWorks.", "Naprawiono wpisów: {0}. Kopia rejestru: {1}. Uruchom ponownie SolidWorks."),
            ["swdoc.clean.done"] = ("Очищено {0} тимчасових файлів / журналів SW ({1} МБ звільнено).", "Cleaned {0} SW temp/journal files ({1} MB freed).", "Usunięto {0} plików tymczasowych/dzienników SW ({1} MB)."),
            ["swdoc.safe.launched"] = ("Запущено SolidWorks у Safe Mode: {0}", "Launched SolidWorks Safe Mode: {0}", "Uruchomiono SolidWorks w trybie Safe Mode: {0}"),
            ["swdoc.backup.ok"] = ("Бекап реєстру SolidWorks збережено: {0}", "SolidWorks registry backup saved: {0}", "Kopia rejestru SolidWorks zapisana: {0}"),
            ["swdoc.fp.btn_diag"] = ("🔍 Діагностувати активну деталь", "🔍 Diagnose Active Part", "🔍 Diagnozuj aktywną część"),
            ["swdoc.fp.btn_fix"] = ("🔧 Авто-фікс розгортки (Ctrl+Q + Reset FlatPattern)", "🔧 Auto-Fix Flat Pattern (Ctrl+Q + Reset)", "🔧 Auto-naprawa rozwinięcia (Ctrl+Q + Reset)"),
            ["swdoc.fp.btn_dxf"] = ("💾 Експортувати DXF зараз", "💾 Export DXF Now", "💾 Eksportuj DXF teraz"),
            ["swdoc.fp.leave_flat"] = ("Залишити розгорнутою після фіксу", "Leave flattened after fix", "Pozostaw rozwiniętą po naprawie"),
            ["swdoc.fp.bend_lines"] = ("Лінії згину в DXF", "Include bend lines in DXF", "Linie gięcia w DXF"),
            ["swdoc.fp.ready"] = ("Відкрийте листову деталь (.SLDPRT) у SolidWorks та натисніть «Діагностувати» або «Авто-фікс».", "Open a sheet-metal part (.SLDPRT) in SolidWorks and click 'Diagnose' or 'Auto-Fix'.", "Otwórz część z blachy (.SLDPRT) w SolidWorks i kliknij 'Diagnozuj' lub 'Auto-naprawa'."),
            ["swdoc.fp.log_hdr"] = ("Журнал діагностики та ремонту розгортки:", "Flat-Pattern Diagnostic & Repair Log:", "Dziennik diagnostyki i naprawy rozwinięcia:"),
            ["swdoc.fp.disconnected"] = ("Немає підключення до активної деталі SolidWorks", "Not connected to an active SolidWorks part", "Brak połączenia z aktywną częścią SolidWorks"),
            ["swdoc.fp.metrics"] = ("Тіл: {0} | Листовий метал: {1} | FlatPattern: {2} | Стан: {3} | Габарит: {4}", "Bodies: {0} | SheetMetal: {1} | FlatPattern: {2} | State: {3} | BBox: {4}", "Bryły: {0} | Blacha: {1} | FlatPattern: {2} | Stan: {3} | Gabaryt: {4}"),
            ["swdoc.fp.no_sw"] = ("SolidWorks не запущено (або запущено від імені адміністратора).", "SolidWorks is not running (or running as Administrator).", "SolidWorks nie jest uruchomiony (lub działa jako Administrator)."),
            ["swdoc.fp.no_doc"] = ("У SolidWorks не відкрито жодного документа.", "No active document open in SolidWorks.", "Brak otwartego dokumentu w SolidWorks."),
            ["swdoc.fp.not_part"] = ("Активний документ не є деталлю (.SLDPRT). Відкрийте листову деталь.", "Active document is not a Part (.SLDPRT). Open a sheet-metal part.", "Aktywny dokument nie jest częścią (.SLDPRT). Otwórz część z blachy."),
            ["swdoc.fp.save_first"] = ("Спочатку збережіть деталь (.SLDPRT) на диск, а потім експортуйте DXF.", "Save the part (.SLDPRT) to disk first before exporting DXF.", "Najpierw zapisz część (.SLDPRT) na dysku przed eksportem DXF."),
            ["swdoc.fp.dxf_fail"] = ("SolidWorks не зміг експортувати DXF. Перевірте помилки в дереві побудови (самоперетин фланців / нульова товщина).", "SolidWorks failed to export DXF. Check feature tree errors (intersecting flanges / zero-thickness).", "SolidWorks nie wyeksportował DXF. Sprawdź błędy w drzewie operacji."),
            ["swdoc.fp.dxf_ok"] = ("DXF успішно експортовано:\n{0}", "DXF exported successfully:\n{0}", "DXF wyeksportowano pomyślnie:\n{0}"),
            ["swdoc.fp.find.no_sm"] = ("❌ Відсутня операція Sheet Metal — деталь не є листовим металом (виконайте «Перетворити в листовий метал»).", "❌ No SheetMetal feature found — part is not sheet metal (use Convert to Sheet Metal).", "❌ Brak operacji Arkusz blachy — część nie jest blachą."),
            ["swdoc.fp.find.multibody"] = ("⚠ Багатотільна деталь ({0} тіл) — при експорті розгортки SolidWorks може не знати, яке тіло розгортати, або збій через нелистове тіло.", "⚠ Multi-body part ({0} bodies) — flat pattern export may fail or pick the wrong body.", "⚠ Część wielobryłowa ({0} brył) — rozwinięcie może nie zadziałać automatycznie."),
            ["swdoc.fp.find.no_fp"] = ("❌ Відсутня операція FlatPattern (Розгортка) у дереві побудови.", "❌ Missing FlatPattern feature in the feature tree.", "❌ Brak operacji Rozwinięcie (FlatPattern) w drzewie."),
            ["swdoc.fp.find.fp_err"] = ("❌ Операція FlatPattern містить помилку (код SW={0}). Натисніть «Авто-фікс» або перевірте перетин згинів.", "❌ FlatPattern has an error (SW code={0}). Click Auto-Fix or check intersecting bends.", "❌ Operacja FlatPattern ma błąd (kod SW={0}). Kliknij Auto-naprawa."),
            ["swdoc.fp.find.feat_err"] = ("⚠ Помилки в дереві побудови: {0}", "⚠ Errored features in tree: {0}", "⚠ Błędy w drzewie operacji: {0}"),
            ["swdoc.fp.find.supp_bends"] = ("ℹ Погашені операції згинів: {0}", "ℹ Suppressed bend features: {0}", "ℹ Wygaszone operacje gięcia: {0}"),
            ["swdoc.fp.find.ok"] = ("✅ Дерево Sheet Metal і FlatPattern без помилок — готово до експорту DXF.", "✅ Sheet Metal & FlatPattern tree is healthy — ready for DXF export.", "✅ Drzewo Arkusza blachy i FlatPattern bez błędów — gotowe do DXF."),

            // ---- Collapsible Folder Groups (Print / DXF) & Editable Dropdown Catalogs ----
            ["common.confirm_del"] = ("Підтвердження видалення", "Confirm Deletion", "Potwierdzenie usunięcia"),
            ["swp.btn.collapse_all"] = ("⊟ Згорнути всі", "⊟ Collapse All", "⊟ Zwiń wszystkie"),
            ["swp.btn.expand_all"] = ("⊞ Розгорнути всі", "⊞ Expand All", "⊞ Rozwiń wszystkie"),
            ["swp.btn.reset_presets"] = ("↺", "↺", "↺"),
            ["swp.grp.up"] = ("Перемістити папку вгору", "Move folder up", "Przenieś folder w górę"),
            ["swp.grp.down"] = ("Перемістити папку вниз", "Move folder down", "Przenieś folder w dół"),
            ["swp.grp.enable"] = ("☑ Увімкнути", "☑ Enable", "☑ Włącz"),
            ["swp.grp.disable"] = ("☐ Вимкнути", "☐ Disable", "☐ Wyłącz"),
            ["swp.grp.relink"] = ("📂 Папка…", "📂 Relocate…", "📂 Folder…"),
            ["swp.grp.relink.tip"] = ("Вказати нову папку або заміну префікса для всіх файлів цієї групи", "Relocate folder or replace prefix for all files in this folder group", "Wskaż nowy folder lub zamianę prefiksu dla plików tej grupy"),
            ["swp.grp.remove"] = ("🗑 Видалити папку", "🗑 Remove Folder", "🗑 Usuń folder"),

            ["cat.win.title"] = ("Редактор списку", "List Editor", "Edytor listy"),
            ["cat.win.hint"] = ("Додавайте власні позиції, редагуйте значення прямо в таблиці або видаляйте будь-які стандартні пункти. Кнопка «Заводські» завжди повертає початковий список.", "Add custom entries, edit values directly in the table, or delete any built-in items. 'Defaults' restores the factory list anytime.", "Dodawaj własne pozycje, edytuj wartości w tabeli lub usuwaj dowolne domyślne pozycje. 'Domyślne' przywraca listę fabryczną."),
            ["cat.btn.edit_tip"] = ("Редагувати список (додати власні / видалити стандартні)", "Edit list (add custom / delete built-in)", "Edytuj listę (dodaj własne / usuń domyślne)"),
            ["cat.btn.add"] = ("+ Додати", "+ Add", "+ Dodaj"),
            ["cat.btn.del"] = ("🗑 Видалити", "🗑 Delete", "🗑 Usuń"),
            ["cat.btn.reset"] = ("↺ Заводські", "↺ Defaults", "↺ Domyślne"),
            ["cat.col.name"] = ("Назва (відображається в списку)", "Display Name", "Nazwa wyświetlana"),
            ["cat.new_item"] = ("Нова позиція", "New Item", "Nowa pozycja"),
            ["cat.reset.confirm"] = ("Скинути цей список до заводських значень?", "Reset this list to factory defaults?", "Przywrócić tę listę do wartości domyślnych?"),
            ["cat.reset.done"] = ("Список відновлено до заводських значень.", "List restored to factory defaults.", "Lista przywrócona do wartości domyślnych."),
            ["cat.err.empty"] = ("Список повинен містити хоча б один непорожній пункт.", "The list must contain at least one non-empty item.", "Lista musi zawierać przynajmniej jedną niepustą pozycję."),
            ["cat.kfactor_mat"] = ("Матеріали листового металу (K-Factor)", "Sheet Metal Materials (K-Factor)", "Materiały blach (K-Factor)"),
            ["cat.metal_mat"] = ("Матеріали прокату (щільність)", "Rolled Metal Materials (Density)", "Materiały hutnicze (gęstość)"),
            ["cat.gate_profiles"] = ("Профілі рами / хвіртки / розкосів воріт", "Gate Frame / Wicket / Brace Profiles", "Profile ramy / furtki / zastrzałów bramy"),
            ["cat.gate_posts"] = ("Профілі стовпчиків воріт", "Gate Post Profiles", "Profile słupków bramy"),
            ["common.save_txt_short"] = ("💾 У TXT…", "💾 Save TXT…", "💾 Do TXT…"),
            ["swd.vba.hint"] = ("Цей VBA-макрос автоматично згенеровано під ваші поточні налаштування. Збережіть як .bas або скопіюйте в SolidWorks: Tools → Macro → New… / Run…", "This VBA macro is auto-generated for your current settings. Save as .bas or copy into SolidWorks: Tools → Macro → New… / Run…", "To makro VBA zostało wygenerowane automatycznie dla obecnych ustawień. Zapisz jako .bas lub wklej w SolidWorks: Tools → Macro → New… / Run…"),

            // ---- Nested ternary interpolated C# strings ----
            ["cs.n.right"] = ("праворуч", "right", "po prawej"),
            ["cs.n.left"] = ("ліворуч", "left", "po lewej"),
            ["cs.n.auto_p"] = ("(авто)", "(auto)", "(auto)"),
            ["cs.n.manual_p"] = ("(ручний)", "(manual)", "(ręczny)"),
            ["cs.n.post"] = ("Стовп", "Post", "Słupek"),
            ["cs.n.opt1"] = ("Варіант 1", "Option 1", "Wariant 1"),
            ["cs.n.opt2"] = ("Варіант 2", "Option 2", "Wariant 2"),
            ["cs.n.twosided"] = ("двосторонній", "two-sided", "dwustronny"),
            ["cs.n.onesided"] = ("односторонній", "one-sided", "jednostronny"),
            ["cs.n.outer"] = ("зовнішній", "external", "zewnętrzny"),
            ["cs.n.inner"] = ("внутрішній", "internal", "wewnętrzny"),
            ["cs.n.bothsides"] = ("на дві сторони", "both sides", "na dwie strony"),
            ["cs.n.oneside"] = ("на одну сторону", "one side", "na jedną stronę"),
            ["cs.n.sheetmetal_p"] = ("(листовий метал)", "(sheet metal)", "(blacha)"),
            ["cs.n.enabled"] = ("УВІМКНЕНО", "ENABLED", "WŁĄCZONO"),
            ["cs.n.recommended"] = ("рекомендовано", "recommended", "zalecane"),
            ["cs.n.riser_door"] = ("3. Стоякові дверцята (слабкострумка): {0} × {1} мм (розташування: {2})", "3. Riser door (low-voltage): {0} × {1} mm (side: {2})", "3. Drzwiczki pionu (teletechnika): {0} × {1} mm (strona: {2})"),
            ["cs.n.gap_x"] = ("• Зазор між отворами по горизонталі: {0} мм {1}", "• Horizontal cutout gap: {0} mm {1}", "• Odstęp poziomy otworów: {0} mm {1}"),
            ["cs.n.gap_y"] = ("• Зазор між рядами по вертикалі: {0} мм {1}", "• Vertical row gap: {0} mm {1}", "• Odstęp pionowy rzędów: {0} mm {1}"),
            ["cs.n.ctrl_hinges"] = ("• Завіси (петлі): {0}, {1} шт.", "• Hinges: {0}, {1} pcs.", "• Zawiasy: {0}, {1} szt."),
            ["cs.n.ctrl_locks"] = ("• {0} замки (відступ {1} мм, завіси {2})", "• {0} locks (margin {1} mm, hinges {2})", "• {0} zamki (odstęp {1} mm, zawiasy {2})"),
            ["cs.n.floor_gaps"] = ("• Зазори: {0} мм (Г) × {1} мм (В) {2}", "• Gaps: {0} mm (H) × {1} mm (V) {2}", "• Odstępy: {0} mm (poz.) × {1} mm (pion.) {2}"),
            ["cs.n.gate_post_weld"] = ("• До стовпа ({0}, стінка {1} мм):  катет K = {2} мм (2 шви по {3} мм)\n", "• To post ({0}, wall {1} mm):  leg K = {2} mm (2 welds × {3} mm)\n", "• Do słupka ({0}, ścianka {1} mm):  katet K = {2} mm (2 spoiny × {3} mm)\n"),
            ["cs.n.cost_diff"] = ("• Різниця: {0} грн/шт (вигідніший {1})\n", "• Difference: {0} /pc (better: {1})\n", "• Różnica: {0} /szt (korzystniejszy: {1})\n"),
            ["cs.n.cs_gost_cb"] = ("• Позначення ГОСТ 2.318:    Ø{0}; цек. Ø{1} глиб. {2}\n", "• GOST 2.318 callout:       Ø{0}; c'bore Ø{1} depth {2}\n", "• Oznaczenie GOST 2.318:    Ø{0}; pogł. Ø{1} głęb. {2}\n"),
            ["cs.n.cs_gost_cs"] = ("• Позначення ГОСТ 2.318:    Ø{0}; зенк. Ø{1}×{2}°\n", "• GOST 2.318 callout:       Ø{0}; c'sink Ø{1}×{2}°\n", "• Oznaczenie GOST 2.318:    Ø{0}; stoż. Ø{1}×{2}°\n"),
            ["cs.n.cast_allow"] = ("8. Припуск на сторону: {0} мм | Загальний припуск ({1}): {2} мм\n", "8. Per-side allowance: {0} mm | Total allowance ({1}): {2} mm\n", "8. Naddatek na stronę: {0} mm | Całkowity naddatek ({1}): {2} mm\n"),
            ["cs.n.cast_dim"] = ("9. Розмір виливка ({0}): {1} мм", "9. Casting dimension ({0}): {1} mm", "9. Wymiar odlewu ({0}): {1} mm"),
            ["cs.n.forg_allow"] = ("• Загальний припуск ({0}): {1} мм\n", "• Total allowance ({0}): {1} mm\n", "• Całkowity naddatek ({0}): {1} mm\n"),
            ["cs.n.forg_dim"] = ("• Розмір поковки ({0}): {1} (+{2} / -{3}) мм", "• Forging dimension ({0}): {1} (+{2} / -{3}) mm", "• Wymiar odkuwki ({0}): {1} (+{2} / -{3}) mm"),
            ["cs.n.weld_thick"] = ("• Товщини деталей: S1 = {0} мм, S2 = {1} мм {2}", "• Part thicknesses: S1 = {0} mm, S2 = {1} mm {2}", "• Grubości detali: S1 = {0} mm, S2 = {1} mm {2}"),
            ["cs.n.weld_stitch"] = ("• Крок прихваток ({0}): {1} мм → {2} прихваток (провар {3} м з {4} м, тепло -{5}%)", "• Stitch pitch ({0}): {1} mm → {2} tacks (weld {3} m of {4} m, heat -{5}%)", "• Skok spoiny ({0}): {1} mm → {2} odcinków (spaw {3} m z {4} m, ciepło -{5}%)"),

            // ---- Localized legacy XAML labels (auto-extracted & translated UK/EN/PL) ----
            ["ui.x001"] = (" (кут 90°, лист 0.8 мм)", " (90°, 0.8 mm sheet)", " (kąt 90°, blacha 0.8 mm)"),
            ["ui.x002"] = (" (масштабування за розміром)", " (auto-scaled)", " (skalowanie auto)"),
            ["ui.x003"] = ("➕ Додати", "➕ Add", "➕ Dodaj"),
            ["ui.x004"] = ("➕ Додати .SLDASM…", "➕ Add .SLDASM…", "➕ Dodaj .SLDASM…"),
            ["ui.x005"] = ("➕ Наступний (+1)", "➕ Next (+1)", "➕ Następny (+1)"),
            ["ui.x006"] = ("➕ Полиця", "➕ Flange", "➕ Półka"),
            ["ui.x007"] = ("(49.00 см | 0.490 м)", "(49.00 cm | 0.490 m)", "(49.00 cm | 0.490 m)"),
            ["ui.x008"] = ("⬜ Квадрат (a × a)", "⬜ Square (a × a)", "⬜ Kwadrat (a × a)"),
            ["ui.x009"] = ("⬜ Плита / Прямокутник (сітка X × Y)", "⬜ Plate / Rectangle (X × Y grid)", "⬜ Płyta / Prostokąt (siatka X × Y)"),
            ["ui.x010"] = ("⬛ Профіль рами воріт (основний):", "⬛ Gate frame profile (main):", "⬛ Profil ramy bramy (główny):"),
            ["ui.x011"] = ("⏱️ Час та витрата газу", "⏱️ Arc Time & Gas Consumption", "⏱️ Czas łuku i zużycie gazu"),
            ["ui.x012"] = ("⬅ Вліво (від хвіртки)", "⬅ Left (away from wicket)", "⬅ W lewo (od furtki)"),
            ["ui.x013"] = ("▭ Прямокутник (W × H)", "▭ Rectangle (W × H)", "▭ Prostokąt (W × H)"),
            ["ui.x014"] = ("▶ Анімація", "▶ Animate", "▶ Animacja"),
            ["ui.x015"] = ("▶ Експорт у DXF", "▶ Export DXF", "▶ Eksport do DXF"),
            ["ui.x016"] = ("▶ Побудувати DXF (F5)", "▶ Build DXF (F5)", "▶ Zbuduj DXF (F5)"),
            ["ui.x017"] = ("▶ Розрахувати припуски", "▶ Calculate Allowances", "▶ Oblicz naddatki"),
            ["ui.x018"] = ("◀ Попередній", "◀ Previous", "◀ Poprzedni"),
            ["ui.x019"] = ("➡ Вправо", "➡ Right", "➡ W prawo"),
            ["ui.x020"] = ("↺ Стандартні", "↺ Defaults", "↺ Domyślne"),
            ["ui.x021"] = ("✔ ВПИСУЄТЬСЯ", "✔ FITS", "✔ MIEŚCI SIĘ"),
            ["ui.x022"] = ("✔ Зіткнень не виявлено", "✔ No collisions detected", "✔ Brak kolizji"),
            ["ui.x023"] = ("✅ Застосувати K-фактор до шафи", "✅ Apply K-Factor to Cabinet", "✅ Zastosuj K-Factor do szafy"),
            ["ui.x024"] = ("✅ ЗІГНЕ!", "✅ CAN BEND!", "✅ ZAGNIE SIĘ!"),
            ["ui.x025"] = ("✅ Отвір не потягне", "✅ Hole will not distort", "✅ Otwór nie odkształci się"),
            ["ui.x026"] = ("⚠️ Елементи виходять за межі дверей!", "⚠️ Elements exceed door bounds!", "⚠️ Elementy wykraczają poza drzwi!"),
            ["ui.x027"] = ("⚠️ Сітка віконець перевищує розмір дверцят!", "⚠️ Window grid exceeds door size!", "⚠️ Siatka okienek przekracza rozmiar drzwi!"),
            ["ui.x028"] = ("⚠️ Скла або лічильники перекривають одне одного!", "⚠️ Glass panels or meters overlap!", "⚠️ Szyby lub liczniki nakładają się!"),
            ["ui.x029"] = ("⚡ Вписати зазори у розмір дверей", "⚡ Fit Gaps to Door Size", "⚡ Dopasuj odstępy do drzwi"),
            ["ui.x030"] = ("⚡ Встановити цей K-фактор як основний", "⚡ Use This K-Factor as Main", "⚡ Ustaw ten K-Factor jako główny"),
            ["ui.x031"] = ("⚡ Калькулятор K-фактора (згинання)…", "⚡ K-Factor Calculator…", "⚡ Kalkulator K-Factor…"),
            ["ui.x032"] = ("⚡ Підібрати порядок згинів", "⚡ Auto Bend Sequence", "⚡ Dobierz kolejność gięć"),
            ["ui.x033"] = ("⚡ Пресет: Щиток 900×1300 (4 відсіки)", "⚡ Preset: Panel 900×1300 (4 bays)", "⚡ Preset: Rozdzielnica 900×1300 (4 przedziały)"),
            ["ui.x034"] = ("⚡ Рекомендувати K-фактор за DIN 6935", "⚡ Recommend K-Factor (DIN 6935)", "⚡ Zalecany K-Factor wg DIN 6935"),
            ["ui.x035"] = ("⚡ Розмістити під приладами (авто Y)", "⚡ Place below meters (auto Y)", "⚡ Umieść pod miernikami (auto Y)"),
            ["ui.x036"] = ("• 2 кулачкові замки (відступ 25 мм)", "• 2 cam locks (margin 25 mm)", "• 2 zamki krzywkowe (odstęp 25 mm)"),
            ["ui.x037"] = ("• 4 прилади 91×91 (зазор 40 мм, Y = 70 мм)", "• 4 meters 91×91 (gap 40 mm, Y = 70 mm)", "• 4 mierniki 91×91 (odstęp 40 mm, Y = 70 mm)"),
            ["ui.x038"] = ("• 9 кнопок ⌀22.5 з пазом (Y = 241 мм)", "• 9 buttons ⌀22.5 + keyway (Y = 241 mm)", "• 9 przycisków ⌀22.5 z wpustem (Y = 241 mm)"),
            ["ui.x039"] = ("• K-фактор: 0.38 | BA = 2.05 мм | BD = 1.55 мм", "• K-Factor: 0.38 | BA = 2.05 mm | BD = 1.55 mm", "• K-Factor: 0.38 | BA = 2.05 mm | BD = 1.55 mm"),
            ["ui.x040"] = ("• Вага 1 шафи: двері ~8.5 кг, корпус ~16.2 кг, разом ~24.7 кг", "• 1 cabinet weight: doors ~8.5 kg, body ~16.2 kg, total ~24.7 kg", "• Masa 1 szafy: drzwi ~8.5 kg, korpus ~16.2 kg, razem ~24.7 kg"),
            ["ui.x041"] = ("• Верхні: 715 × 255 мм", "• Top: 715 × 255 mm", "• Górne: 715 × 255 mm"),
            ["ui.x042"] = ("• Верхній відсік: Метелик під тригранник (1 шт)", "• Top bay: Triangle latch (1 pc)", "• Górny przedział: Zamek trójkątny (1 szt)"),
            ["ui.x043"] = ("• Витрата захисного газу: ~36 л (0.01 балона)", "• Shielding gas: ~36 L (0.01 cyl)", "• Gaz osłonowy: ~36 l (0.01 butli)"),
            ["ui.x044"] = ("• Всього замків: 3 шт/шафу (на партію: 21 шт)", "• Total locks: 3/cab (batch: 21 pcs)", "• Razem zamków: 3/szafę (partia: 21 szt)"),
            ["ui.x045"] = ("• Габарит сітки: 350 × 300 мм", "• Grid bounds: 350 × 300 mm", "• Gabaryt siatki: 350 × 300 mm"),
            ["ui.x046"] = ("• Двері обліку (лист 0.8 мм): розгортка 745 × 1085 мм", "• Meter door (0.8 mm): blank 745 × 1085 mm", "• Drzwi liczn. (0.8 mm): formatka 745 × 1085 mm"),
            ["ui.x047"] = ("• Двері обліку: Кулачковий з ключем (1 шт)", "• Meter door: Keyed cam lock (1 pc)", "• Drzwi liczn.: Zamek krzywkowy (1 szt)"),
            ["ui.x048"] = ("• Дверцята з 4 відгинами по 15 мм: +26.9 мм до чистового габариту", "• Door with 4 × 15 mm flanges: +26.9 mm to finished size", "• Drzwi z 4 zagięciami 15 mm: +26.9 mm do wymiaru gotowego"),
            ["ui.x049"] = ("• Деталь (полки 50 + 50 мм): L = 98.45 мм (A + B - BD)", "• Part (flanges 50 + 50 mm): L = 98.45 mm (A + B - BD)", "• Detal (półki 50 + 50 mm): L = 98.45 mm (A + B - BD)"),
            ["ui.x050"] = ("• Допустимий катет: k_min = 2.0 мм ... k_max = 3.6 мм", "• Allowed leg: k_min = 2.0 mm ... k_max = 3.6 mm", "• Dopuszczalny katet: k_min = 2.0 mm ... k_max = 3.6 mm"),
            ["ui.x051"] = ("• Загальна вага шафи: ~16.5 кг (корпус ~13 кг)", "• Total weight: ~16.5 kg (body ~13 kg)", "• Masa szafy: ~16.5 kg (korpus ~13 kg)"),
            ["ui.x052"] = ("• Загальна довжина швів: 1.00 м", "• Total weld length: 1.00 m", "• Łączna długość spoin: 1.00 m"),
            ["ui.x053"] = ("• Заготовка дверей: 572 × 772 мм", "• Door blank: 572 × 772 mm", "• Formatka drzwi: 572 × 772 mm"),
            ["ui.x054"] = ("• Зазори: 40 мм (Г) × 45 мм (В)", "• Gaps: 40 mm (H) × 45 mm (V)", "• Odstępy: 40 mm (poz.) × 45 mm (pion.)"),
            ["ui.x055"] = ("• Зусилля преса: 5 т/м (лист 0.8 мм)", "• Press force: 5 t/m (0.8 mm sheet)", "• Nacisk prasy: 5 t/m (blacha 0.8 mm)"),
            ["ui.x056"] = ("• Лічильник: AD11A.1-7-1 (127 × 213 × 62 мм)", "• Meter: AD11A.1-7-1 (127 × 213 × 62 mm)", "• Licznik: AD11A.1-7-1 (127 × 213 × 62 mm)"),
            ["ui.x057"] = ("• Матриця: V = 10 мм (М.686.85)", "• Die: V = 10 mm (M.686.85)", "• Matryca: V = 10 mm (M.686.85)"),
            ["ui.x058"] = ("• Метал на партію: ~180 кг", "• Batch sheet metal: ~180 kg", "• Blacha na partię: ~180 kg"),
            ["ui.x059"] = ("• Мін. полка: B_min = 7 мм", "• Min. flange: B_min = 7 mm", "• Min. półka: B_min = 7 mm"),
            ["ui.x060"] = ("• Напуск скла на метал: 20 мм (по периметру)", "• Glass overlap: 20 mm (perimeter)", "• Zakładka szyby: 20 mm (po obwodzie)"),
            ["ui.x061"] = ("• Облік: 715 × 1055 мм", "• Metering: 715 × 1055 mm", "• Liczniki: 715 × 1055 mm"),
            ["ui.x062"] = ("• Оглядове скло: 130 × 110 × 4 мм", "• Viewing glass: 130 × 110 × 4 mm", "• Szyba wzierna: 130 × 110 × 4 mm"),
            ["ui.x063"] = ("• Отвір у дверях: 90 × 70 мм", "• Door cutout: 90 × 70 mm", "• Otwór w drzwiach: 90 × 70 mm"),
            ["ui.x064"] = ("• Петлі: 6 шт/шафу (на партію: 42 шт)", "• Hinges: 6/cab (batch: 42 pcs)", "• Zawiasy: 6/szafę (partia: 42 szt)"),
            ["ui.x065"] = ("• Площа перерізу шва: 4.95 мм²", "• Weld cross-section: 4.95 mm²", "• Przekrój spoiny: 4.95 mm²"),
            ["ui.x066"] = ("• Радіус згину: Rі = 1.7 мм (пуансон R0.8)", "• Bend radius: Ri = 1.7 mm (punch R0.8)", "• Promień gięcia: Ri = 1.7 mm (stempel R0.8)"),
            ["ui.x067"] = ("• Рекомендовано за нормою: k = 3.0 мм", "• Recommended leg: k = 3.0 mm", "• Zalecany wg normy: k = 3.0 mm"),
            ["ui.x068"] = ("• Скло: 56 шт (0.801 м²)", "• Glass: 56 pcs (0.801 m²)", "• Szyby: 56 szt (0.801 m²)"),
            ["ui.x069"] = ("• Скотч на 1 скло: 500 мм (периметр 480 + 20)", "• Tape per glass: 500 mm (480 + 20)", "• Taśma na 1 szybę: 500 mm (480 + 20)"),
            ["ui.x070"] = ("• Стояк: Кулачковий з ключем (1 шт)", "• Riser: Keyed cam lock (1 pc)", "• Pion: Zamek krzywkowy (1 szt)"),
            ["ui.x071"] = ("• Стоякові: 175 × 1315 мм", "• Riser: 175 × 1315 mm", "• Pion: 175 × 1315 mm"),
            ["ui.x072"] = ("• Стрічка: 28.00 пог. м (1 рулон по 33 м)", "• Tape: 28.00 lm (1 roll × 33 m)", "• Taśma: 28.00 mb (1 rolka × 33 m)"),
            ["ui.x073"] = ("• Фактичне зменшення BD: 1.60 мм", "• Actual Bend Deduction BD: 1.60 mm", "• Rzeczywiste odjęcie BD: 1.60 mm"),
            ["ui.x074"] = ("• Фактичний K-фактор: 0.380", "• Actual K-Factor: 0.380", "• Rzeczywisty K-Factor: 0.380"),
            ["ui.x075"] = ("• Фактичний припуск BA: 2.00 мм", "• Actual Bend Allowance BA: 2.00 mm", "• Rzeczywisty naddatek BA: 2.00 mm"),
            ["ui.x076"] = ("• Фурнітура: 21 замок, 42 завіси", "• Hardware: 21 locks, 42 hinges", "• Okucia: 21 zamków, 42 zawiasy"),
            ["ui.x077"] = ("• Час горіння дуги: ~3.0 хв", "• Arc time: ~3.0 min", "• Czas jarzenia łuku: ~3.0 min"),
            ["ui.x078"] = ("⚖️ Вага прокату та площа фарбування (м²)", "⚖️ Metal Weight & Paint Area (m²)", "⚖️ Masa stali i powierzchnia malowania (m²)"),
            ["ui.x079"] = ("⚙️ Інструмент та зусилля листогиба ЧПУ", "⚙️ CNC Press Brake Tooling & Force", "⚙️ Narzędzia i nacisk prasy CNC"),
            ["ui.x080"] = ("⚙️ Параметри поверхової шафи", "⚙️ Floor Cabinet Parameters", "⚙️ Parametry szafy piętrowej"),
            ["ui.x081"] = ("⚙️ Параметри шафи управління", "⚙️ Control Cabinet Parameters", "⚙️ Parametry szafy sterowniczej"),
            ["ui.x082"] = ("⚙️ Пластина з отворами", "⚙️ Plate with Holes", "⚙️ Płytka z otworami"),
            ["ui.x083"] = ("⚪ Коло (діаметр d)", "⚪ Circle (diameter d)", "⚪ Koło (średnica d)"),
            ["ui.x084"] = ("⭕ Коло / Фланець (по колу PCD)", "⭕ Circle / Flange (PCD)", "⭕ Okrąg / Kołnierz (PCD)"),
            ["ui.x085"] = ("⭕ Отвір (під різьбу / кріплення / свердло)", "⭕ Hole (tap drill / clearance / drill)", "⭕ Otwór (pod gwint / przelotowy / wiertło)"),
            ["ui.x086"] = ("⬭ Паз / овал (W × H)", "⬭ Slot / Obround (W × H)", "⬭ Fasolka / Owal (W × H)"),
            ["ui.x087"] = ("⬡ Шестикутник (S)", "⬡ Hexagon (S)", "⬡ Sześciokąt (S)"),
            ["ui.x088"] = ("0 (без замка)", "0 (no lock)", "0 (bez zamka)"),
            ["ui.x089"] = ("0.046 кг", "0.046 kg", "0.046 kg"),
            ["ui.x090"] = ("0.114 м²", "0.114 m²", "0.114 m²"),
            ["ui.x091"] = ("0.8 мм", "0.8 mm", "0.8 mm"),
            ["ui.x092"] = ("1 замок", "1 lock", "1 zamek"),
            ["ui.x093"] = ("1 замок (по центру)", "1 lock (centered)", "1 zamek (na środku)"),
            ["ui.x094"] = ("1 замок (центр)", "1 lock (center)", "1 zamek (środek)"),
            ["ui.x095"] = ("1 замок: знизу", "1 lock: bottom", "1 zamek: na dole"),
            ["ui.x096"] = ("1 замок: по центру", "1 lock: centered", "1 zamek: na środku"),
            ["ui.x097"] = ("1 рулон (33 м)", "1 roll (33 m)", "1 rolka (33 m)"),
            ["ui.x098"] = ("1. Вид механічної обробки (35 операцій)", "1. Machining Operation (35 ops)", "1. Rodzaj obróbki (35 operacji)"),
            ["ui.x099"] = ("1. Вихідний індекс поковки", "1. Forging Base Index", "1. Indeks wyjściowy odkuwki"),
            ["ui.x100"] = ("1. Задані відступи по краях (лівий / правий)", "1. Fixed edge margins (left / right)", "1. Stałe marginesy boczne (lewy / prawy)"),
            ["ui.x101"] = ("1. Листогибочний прес:", "1. Press Brake:", "1. Prasa krawędziowa:"),
            ["ui.x102"] = ("1. Прилад обліку (лічильник):", "1. Utility Meter:", "1. Licznik:"),
            ["ui.x103"] = ("1. Собівартість заготовки (Варіант 1 vs Варіант 2)", "1. Blank Cost (Option 1 vs Option 2)", "1. Koszt półfabrykatu (Wariant 1 vs 2)"),
            ["ui.x104"] = ("1. Спосіб отримання заготовки", "1. Blank Production Method", "1. Metoda wykonania półfabrykatu"),
            ["ui.x105"] = ("1. Тип конструкції воріт", "1. Gate Structure Type", "1. Typ konstrukcji bramy"),
            ["ui.x106"] = ("1.0 мм", "1.0 mm", "1.0 mm"),
            ["ui.x107"] = ("1.2 мм", "1.2 mm", "1.2 mm"),
            ["ui.x108"] = ("1.5 мм", "1.5 mm", "1.5 mm"),
            ["ui.x109"] = ("1.55 мм", "1.55 mm", "1.55 mm"),
            ["ui.x110"] = ("1.80 мм", "1.80 mm", "1.80 mm"),
            ["ui.x111"] = ("10 дн", "10 d", "10 dni"),
            ["ui.x112"] = ("100 × 80 мм (Збільшене)", "100 × 80 mm (Large)", "100 × 80 mm (Powiększone)"),
            ["ui.x113"] = ("120 × 100 мм (Напуск по 15 мм)", "120 × 100 mm (15 mm overlap)", "120 × 100 mm (zakładka 15 mm)"),
            ["ui.x114"] = ("130 × 110 мм (Напуск по 20 мм)", "130 × 110 mm (20 mm overlap)", "130 × 110 mm (zakładka 20 mm)"),
            ["ui.x115"] = ("14 дн", "14 d", "14 dni"),
            ["ui.x116"] = ("140 × 120 мм (Напуск по 25 мм)", "140 × 120 mm (25 mm overlap)", "140 × 120 mm (zakładka 25 mm)"),
            ["ui.x117"] = ("2 замки", "2 locks", "2 zamki"),
            ["ui.x118"] = ("2 замки (25/75%)", "2 locks (25/75%)", "2 zamki (25/75%)"),
            ["ui.x119"] = ("2 замки (зверху/знизу)", "2 locks (top/bottom)", "2 zamki (góra/dół)"),
            ["ui.x120"] = ("2 замки, 2 завіси", "2 locks, 2 hinges", "2 zamki, 2 zawiasy"),
            ["ui.x121"] = ("2 замки: зверху/знизу", "2 locks: top/bottom", "2 zamki: góra/dół"),
            ["ui.x122"] = ("2. Обладнання (БД верстатів)", "2. Machine Tool Database", "2. Obrabiarka (baza maszyn)"),
            ["ui.x123"] = ("2. Параметри деталі та закріплення", "2. Part & Clamping Parameters", "2. Parametry detalu i mocowania"),
            ["ui.x124"] = ("2. Параметри розміру деталі", "2. Part Dimension Parameters", "2. Parametry wymiaru detalu"),
            ["ui.x125"] = ("2. Проріз, стіни та відступи (мм)", "2. Opening, Walls & Clearances (mm)", "2. Otwór, ściany i luzy (mm)"),
            ["ui.x126"] = ("2. Просічка у дверях (отвір під дисплей):", "2. Door Display Cutout:", "2. Wycięcie w drzwiach (okienko):"),
            ["ui.x127"] = ("2. Пуансон (Creator / DXF):", "2. Punch (Creator / DXF):", "2. Stempel (Creator / DXF):"),
            ["ui.x128"] = ("2. Симетричні відступи (однакові з обох боків)", "2. Symmetric margins (equal both sides)", "2. Symetryczne marginesy (równe z obu stron)"),
            ["ui.x129"] = ("2. Собівартість операції мехобробки (Варіант 1 vs 2)", "2. Machining Operation Cost (Opt 1 vs 2)", "2. Koszt operacji obróbki (War. 1 vs 2)"),
            ["ui.x130"] = ("2.0 мм", "2.0 mm", "2.0 mm"),
            ["ui.x131"] = ("2.05 мм", "2.05 mm", "2.05 mm"),
            ["ui.x132"] = ("24 дн", "24 d", "24 dni"),
            ["ui.x133"] = ("3. Додати хвіртку (незалежні налаштування)", "3. Add Wicket Gate (independent settings)", "3. Dodaj furtkę (niezależne ustawienia)"),
            ["ui.x134"] = ("3. Матриця V (спільна з K-factor):", "3. V-Die (shared with K-Factor):", "3. Matryca V (wspólna z K-Factor):"),
            ["ui.x135"] = ("3. Оглядове скло (поклейка зсередини):", "3. Viewing Glass (glued inside):", "3. Szyba wzierna (klejona wewnątrz):"),
            ["ui.x136"] = ("3. Параметри обробки та Кзо", "3. Cutting & Load Factor", "3. Parametry obróbki i obciążenie"),
            ["ui.x137"] = ("3. Переходи механічної обробки", "3. Machining Passes", "3. Zabiegi obróbki skrawaniem"),
            ["ui.x138"] = ("3. Рівномірно по довжині (відступ = половина кроку)", "3. Evenly along length (margin = half pitch)", "3. Równomiernie na długości (margines = pół skoku)"),
            ["ui.x139"] = ("3.0 мм", "3.0 mm", "3.0 mm"),
            ["ui.x140"] = ("4 кутові отвори ⌀3.5 мм під шпильки", "4 corner holes ⌀3.5 mm for studs", "4 otwory narożne ⌀3.5 mm pod szpilki"),
            ["ui.x141"] = ("4 прилади + 9 кнопок", "4 meters + 9 buttons", "4 mierniki + 9 przycisków"),
            ["ui.x142"] = ("4. Завіси та напрямок відкривання", "4. Hinges & Opening Direction", "4. Zawiasy i kierunek otwierania"),
            ["ui.x143"] = ("4. Заданий крок (центрування по довжині)", "4. Fixed pitch (centered along length)", "4. Zadany skok (wyśrodkowany)"),
            ["ui.x144"] = ("4. Листовий метал:", "4. Sheet Metal:", "4. Arkusz blachy:"),
            ["ui.x145"] = ("4.0 мм", "4.0 mm", "4.0 mm"),
            ["ui.x146"] = ("4.00 пог. м", "4.00 lm", "4.00 mb"),
            ["ui.x147"] = ("490.0 мм", "490.0 mm", "490.0 mm"),
            ["ui.x148"] = ("5 дн", "5 d", "5 dni"),
            ["ui.x149"] = ("5. Підбір кількості за макс. кроком", "5. Auto count by max pitch", "5. Dobór liczby wg maks. skoku"),
            ["ui.x150"] = ("5. Профілі (Рама ≠ Оранжевий розкіс)", "5. Tube Profiles (Frame ≠ Brace)", "5. Profile (Rama ≠ Zastrzał)"),
            ["ui.x151"] = ("546 × 746 мм", "546 × 746 mm", "546 × 746 mm"),
            ["ui.x152"] = ("56 лічильників", "56 meters", "56 liczników"),
            ["ui.x153"] = ("6. Бажаний крок (підбір N та відступів)", "6. Desired exact pitch (auto N & margins)", "6. Żądany skok (dobór N i marginesów)"),
            ["ui.x154"] = ("7 дн", "7 d", "7 dni"),
            ["ui.x155"] = ("8 шт", "8 pcs", "8 szt"),
            ["ui.x156"] = ("80 × 60 мм (Компактне)", "80 × 60 mm (Compact)", "80 × 60 mm (Kompaktowe)"),
            ["ui.x157"] = ("90 × 70 мм (Стандартне вікно)", "90 × 70 mm (Standard window)", "90 × 70 mm (Standardowe okno)"),
            ["ui.x158"] = ("AD11A.1-7-1 (127 × 213 × 62 мм)", "AD11A.1-7-1 (127 × 213 × 62 mm)", "AD11A.1-7-1 (127 × 213 × 62 mm)"),
            ["ui.x159"] = ("B (шир.), мм", "B (wid.), mm", "B (szer.), mm"),
            ["ui.x160"] = ("c (грубий)", "c (coarse)", "c (zgrubny)"),
            ["ui.x161"] = ("d (вал), мм", "d (shaft), mm", "d (wał), mm"),
            ["ui.x162"] = ("D (корп.), мм", "D (hous.), mm", "D (opr.), mm"),
            ["ui.x163"] = ("d(max), мм", "d(max), mm", "d(max), mm"),
            ["ui.x164"] = ("d(min) окр.", "d(min) rnd.", "d(min) zaokr."),
            ["ui.x165"] = ("d(min), мм", "d(min), mm", "d(min), mm"),
            ["ui.x166"] = ("da (мм):", "da (mm):", "da (mm):"),
            ["ui.x167"] = ("df (мм):", "df (mm):", "df (mm):"),
            ["ui.x168"] = ("e (мм):", "e (mm):", "e (mm):"),
            ["ui.x169"] = ("f (точний)", "f (fine)", "f (dokładny)"),
            ["ui.x170"] = ("H (мм):", "H (mm):", "H (mm):"),
            ["ui.x171"] = ("h, мкм", "h, µm", "h, µm"),
            ["ui.x172"] = ("k = 3.0 мм", "k = 3.0 mm", "k = 3.0 mm"),
            ["ui.x173"] = ("K-фактор (нейтральна t/T):", "K-Factor (neutral t/T):", "K-Factor (oś t/T):"),
            ["ui.x174"] = ("K-фактор (нейтральна лінія t/T):", "K-Factor (neutral axis t/T):", "Współczynnik K (oś obojętna t/T):"),
            ["ui.x175"] = ("K-фактор (нейтральна лінія):", "K-Factor (neutral axis):", "Współczynnik K (oś obojętna):"),
            ["ui.x176"] = ("K-фактор згинання:", "Bend K-Factor:", "Współczynnik K gięcia:"),
            ["ui.x177"] = ("l (мм):", "l (mm):", "l (mm):"),
            ["ui.x178"] = ("m (середній)", "m (medium)", "m (średni)"),
            ["ui.x179"] = ("Min діаметр/розмір, мм:", "Min diameter / size, mm:", "Min średnica / wymiar, mm:"),
            ["ui.x180"] = ("MTX 1A10 (130 × 210 × 70 мм)", "MTX 1A10 (130 × 210 × 70 mm)", "MTX 1A10 (130 × 210 × 70 mm)"),
            ["ui.x181"] = ("№ з/п:", "Seq. No.:", "Nr kol.:"),
            ["ui.x182"] = ("PEM-гайка (лист)", "PEM Nut (sheet)", "Nakrętka PEM (blacha)"),
            ["ui.x183"] = ("R_p (мм):", "R_p (mm):", "R_p (mm):"),
            ["ui.x184"] = ("R₁ (верх-лів):", "R₁ (top-left):", "R₁ (góra-lewo):"),
            ["ui.x185"] = ("R₂ (верх-прав):", "R₂ (top-right):", "R₂ (góra-prawo):"),
            ["ui.x186"] = ("R₃ (низ-лів):", "R₃ (bot-left):", "R₃ (dół-lewo):"),
            ["ui.x187"] = ("R₄ (низ-прав):", "R₄ (bot-right):", "R₄ (dół-prawo):"),
            ["ui.x188"] = ("Ra (мкм)", "Ra (µm)", "Ra (µm)"),
            ["ui.x189"] = ("Re (МПа)", "Re (MPa)", "Re (MPa)"),
            ["ui.x190"] = ("Rm (МПа)", "Rm (MPa)", "Rm (MPa)"),
            ["ui.x191"] = ("Rz, мкм", "Rz, µm", "Rz, µm"),
            ["ui.x192"] = ("t = 0.304 мм", "t = 0.304 mm", "t = 0.304 mm"),
            ["ui.x193"] = ("Td, мкм", "Td, µm", "Td, µm"),
            ["ui.x194"] = ("W (мм):", "W (mm):", "W (mm):"),
            ["ui.x195"] = ("X, Y (мм)", "X, Y (mm)", "X, Y (mm)"),
            ["ui.x196"] = ("X, мм", "X, mm", "X, mm"),
            ["ui.x197"] = ("Y / Кут", "Y / Angle", "Y / Kąt"),
            ["ui.x198"] = ("Z-профіль (35 × 30 × 35)", "Z-Profile (35 × 30 × 35)", "Profil Z (35 × 30 × 35)"),
            ["ui.x199"] = ("Автоматично перебрати послідовність і перевороти деталі, щоб знайти варіант без колізій", "Automatically search bend order and part flips for a collision-free sequence", "Automatycznie sprawdź kolejność i obrót detalu bez kolizji"),
            ["ui.x200"] = ("Анкер", "Anchor", "Kotwa"),
            ["ui.x201"] = ("Анкерний болт із гільзою (розпірний)", "Sleeve anchor bolt (expansion)", "Kotwa tulejowa rozporowa"),
            ["ui.x202"] = ("Аргонодугове TIG (неплавкий електрод)", "TIG Welding (non-consumable)", "Spawanie TIG (elektroda nietopliwa)"),
            ["ui.x203"] = ("Без замка", "No lock", "Bez zamka"),
            ["ui.x204"] = ("Бірюзова H (стовп), мм:", "Teal H (post), mm:", "Turkusowa H (słupek), mm:"),
            ["ui.x205"] = ("Бур (бетон), мм", "Drill (concrete), mm", "Wiertło (beton), mm"),
            ["ui.x206"] = ("Вага: — кг", "Weight: — kg", "Masa: — kg"),
            ["ui.x207"] = ("Вага: ~3.5 кг", "Weight: ~3.5 kg", "Masa: ~3.5 kg"),
            ["ui.x208"] = ("Вал (мкм)", "Shaft (µm)", "Wał (µm)"),
            ["ui.x209"] = ("Варіант 1", "Option 1", "Wariant 1"),
            ["ui.x210"] = ("Варіант 2", "Option 2", "Wariant 2"),
            ["ui.x211"] = ("Вартість 1 год обробки, у.о.:", "Hourly machine rate:", "Stawka godzinowa obróbki:"),
            ["ui.x212"] = ("Вартість/шт: —", "Cost/pc: —", "Koszt/szt: —"),
            ["ui.x213"] = ("Ваша відстань до краю отвору (мм):", "Your distance to hole edge (mm):", "Twoja odległość do krawędzi otworu (mm):"),
            ["ui.x214"] = ("Введіть значення зі штангенциркуля чи мікрометра, щоб знайти найближчий стандарт і відхилення.", "Enter your caliper/micrometer reading to find the closest standard size and deviation.", "Wpisz pomiar z suwmiarki lub mikrometru, aby znaleźć najbliższą normę i odchyłkę."),
            ["ui.x215"] = ("Величина розміру деталі, мм:", "Feature dimension, mm:", "Wartość wymiaru detalu, mm:"),
            ["ui.x216"] = ("Величина розміру, мм:", "Dimension value, mm:", "Wartość wymiaru, mm:"),
            ["ui.x217"] = ("Верстато-година, грн:", "Machine-hour rate:", "Koszt maszynogodziny:"),
            ["ui.x218"] = ("Вертикальні (шт/секц.):", "Verticals (pcs/sec):", "Pionowe (szt/sekc.):"),
            ["ui.x219"] = ("Верхні дверцята (автоматика):", "Top door (breakers):", "Górne drzwiczki (automatyka):"),
            ["ui.x220"] = ("Верхній відсік (автоматика)", "Top compartment (breakers)", "Górny przedział (automatyka)"),
            ["ui.x221"] = ("Взяти активну з SW", "Use Active from SW", "Pobierz aktywne z SW"),
            ["ui.x222"] = ("Вид / спосіб:", "Type / Method:", "Typ / Metoda:"),
            ["ui.x223"] = ("Вид припуску:", "Allowance type:", "Typ naddatku:"),
            ["ui.x224"] = ("Вид прокату:", "Profile shape:", "Rodzaj profilu:"),
            ["ui.x225"] = ("Вид спереду (фасад): затисніть ЛКМ щоб пересувати камеру, колесо миші = Zoom", "Front elevation: drag LMB to pan, mouse wheel = Zoom", "Widok z przodu: przeciągnij LPM, kółko myszy = Zoom"),
            ["ui.x226"] = ("Видалити зі списку", "Remove from list", "Usuń z listy"),
            ["ui.x227"] = ("Видалити обрану матрицю з бази назавжди", "Permanently delete selected die from library", "Usuń wybraną matrycę z bazy na stałe"),
            ["ui.x228"] = ("Виділіть потрібні деталі або їх грані у відкритій збірці SolidWorks.", "Select the desired parts or faces in the open SolidWorks assembly.", "Zaznacz potrzebne części lub ściany w otwartym złożeniu SolidWorks."),
            ["ui.x229"] = ("Викон.:", "Variant:", "Wyk.:"),
            ["ui.x230"] = ("Виливка (відливка)", "Casting", "Odlew"),
            ["ui.x231"] = ("Виміряна зовнішня полка 1, мм:", "Measured outer flange 1, mm:", "Zmierzona półka zewnętrzna 1, mm:"),
            ["ui.x232"] = ("Виміряна зовнішня полка 2, мм:", "Measured outer flange 2, mm:", "Zmierzona półka zewnętrzna 2, mm:"),
            ["ui.x233"] = ("Вирив B25, кН", "Pullout B25, kN", "Wyrywanie B25, kN"),
            ["ui.x234"] = ("Виріз шиї X:", "Neck relief X:", "Podcięcie szyi X:"),
            ["ui.x235"] = ("Виробничий з матеріалом (PRJ-LT-3mm-XXX)", "Shop Code with Material (PRJ-LT-3mm-XXX)", "Produkcyjny z materiałem (PRJ-LT-3mm-XXX)"),
            ["ui.x236"] = ("Висота", "Height", "Wysokość"),
            ["ui.x237"] = ("Висота (H):", "Height (H):", "Wysokość (H):"),
            ["ui.x238"] = ("Висота (В), мм:", "Height (H), mm:", "Wysokość (H), mm:"),
            ["ui.x239"] = ("Висота a = 2.12 мм", "Throat a = 2.12 mm", "Grubość a = 2.12 mm"),
            ["ui.x240"] = ("Висота H (змінна / D2@…):", "Height H (variable / D2@…):", "Wysokość H (zmienna / D2@…):"),
            ["ui.x241"] = ("Висота H (мм):", "Height H (mm):", "Wysokość H (mm):"),
            ["ui.x242"] = ("Висота відсіку, мм:", "Compartment height, mm:", "Wysokość przedziału, mm:"),
            ["ui.x243"] = ("Висота корпусу лічильника", "Meter body height", "Wysokość korpusu licznika"),
            ["ui.x244"] = ("Висота скла", "Glass height", "Wysokość szyby"),
            ["ui.x245"] = ("Висота стін (стовпчиків):", "Wall / post height:", "Wysokość ścian (słupków):"),
            ["ui.x246"] = ("Витрата фарби (кг/м²):", "Paint consumption (kg/m²):", "Zużycie farby (kg/m²):"),
            ["ui.x247"] = ("Від правого краю, мм", "From right edge, mm", "Od prawej krawędzi, mm"),
            ["ui.x248"] = ("Відкатні (одні ворота їздять на стіну)", "Sliding Gate (slides along wall)", "Przesuwna (przesuwa się wzdłuż ściany)"),
            ["ui.x249"] = ("Відкриття хвіртки:", "Wicket swing:", "Otwieranie furtki:"),
            ["ui.x250"] = ("Віднімається від полиць", "Subtracted from flanges", "Odejmuje się od półek"),
            ["ui.x251"] = ("Відновити стандартний набір заводських матриць", "Restore default factory V-die table", "Przywróć domyślny zestaw matryc fabrycznych"),
            ["ui.x252"] = ("Відступ вершини (OSSB):", "Outside Setback (OSSB):", "Cofnięcie wierzchołka (OSSB):"),
            ["ui.x253"] = ("Відступ від верху дверей, мм:", "Offset from door top, mm:", "Odstęp od góry drzwi, mm:"),
            ["ui.x254"] = ("Відступ від верху/низу, мм:", "Top/bottom margin, mm:", "Odstęp góra/dół, mm:"),
            ["ui.x255"] = ("Відступ від краю / верху (мм):", "Edge / top margin (mm):", "Odstęp od krawędzi / góry (mm):"),
            ["ui.x256"] = ("Відступ від краю, мм:", "Edge margin, mm:", "Odstęp od krawędzi, mm:"),
            ["ui.x257"] = ("Відступ замка від краю дверей", "Lock offset from door edge", "Odstęp zamka od krawędzi drzwi"),
            ["ui.x258"] = ("Відступ зверху (мм):", "Top margin (mm):", "Odstęp od góry (mm):"),
            ["ui.x259"] = ("Відступ зверху / знизу (ворота), мм:", "Top / bottom offset (gate), mm:", "Odstęp góra / dół (brama), mm:"),
            ["ui.x260"] = ("Відступ зверху / знизу:", "Top / bottom offset:", "Odstęp góra / dół:"),
            ["ui.x261"] = ("Відступ зверху/знизу", "Top/bottom offset", "Odstęp góra/dół"),
            ["ui.x262"] = ("Відступ зверху:", "Top offset:", "Odstęp od góry:"),
            ["ui.x263"] = ("Відступ знизу (мм):", "Bottom margin (mm):", "Odstęp od dołu (mm):"),
            ["ui.x264"] = ("Відступ знизу:", "Bottom clearance:", "Odstęp od dołu:"),
            ["ui.x265"] = ("Відступ осі від верху, мм:", "Axis offset from top, mm:", "Odstęp osi od góry, mm:"),
            ["ui.x266"] = ("Відступи з боків (мм):", "Side margins (mm):", "Odstępy boczne (mm):"),
            ["ui.x267"] = ("Відступи: —", "Margins: —", "Marginesy: —"),
            ["ui.x268"] = ("Відхилення (Δ)", "Deviation (Δ)", "Odchyłka (Δ)"),
            ["ui.x269"] = ("Вікно H:", "Window H:", "Okno H:"),
            ["ui.x270"] = ("Вільний простір між стовпами:", "Clear opening between posts:", "Światło między słupkami:"),
            ["ui.x271"] = ("Вкл", "On", "Wł"),
            ["ui.x272"] = ("Власний DXF профіль", "Custom DXF profile", "Własny profil DXF"),
            ["ui.x273"] = ("Власний розмір…", "Custom size…", "Własny rozmiar…"),
            ["ui.x274"] = ("Внапуск (Н1/Н2) — накладки, планки", "Lap Joint (N1/N2) — straps, plates", "Zakładkowe (N1/N2) — nakładki"),
            ["ui.x275"] = ("Внутрішній Ø d (вал), мм:", "Bore Ø d (shaft), mm:", "Średnica wewn. d (wał), mm:"),
            ["ui.x276"] = ("Внутрішній радіус згину (Rі), мм:", "Inside bend radius (Ri), mm:", "Wewnętrzny promień gięcia (Ri), mm:"),
            ["ui.x277"] = ("Внутрішній радіус згину Rі (мм):", "Inside bend radius Ri (mm):", "Wewn. promień gięcia Ri (mm):"),
            ["ui.x278"] = ("Внутрішній розмір", "Internal dimension", "Wymiar wewnętrzny"),
            ["ui.x279"] = ("Всередину (0°..90°)", "Inward (0°..90°)", "Do wewnątrz (0°..90°)"),
            ["ui.x280"] = ("Встановлює 900×1300 мм: Автомати (700×172), Силовий канал (200×1128), Лічильник (500×1128), Слаботочний канал (200×1300)", "Sets 900×1300 mm: Breakers (700×172), Power (200×1128), Meters (500×1128), Low-voltage (200×1300)", "Ustawia 900×1300 mm: Automaty (700×172), Siłowy (200×1128), Liczniki (500×1128), Teletechnika (200×1300)"),
            ["ui.x281"] = ("Габарит (Ш × В × Г), мм:", "Size (W × H × D), mm:", "Wymiar (W × H × D), mm:"),
            ["ui.x282"] = ("Габарит: — × — мм | Примітивів: 0", "Bounds: — × — mm | Entities: 0", "Gabaryt: — × — mm | Elementów: 0"),
            ["ui.x283"] = ("Габарити шафи (зовнішні)", "Cabinet Outer Dimensions", "Wymiary zewnętrzne szafy"),
            ["ui.x284"] = ("Габаритний прямокутник (Bounding box)", "Bounding box", "Ramka gabarytowa (Bounding box)"),
            ["ui.x285"] = ("Глиб. отвору, мм", "Hole depth, mm", "Głęb. otworu, mm"),
            ["ui.x286"] = ("Глибина", "Depth", "Głębokość"),
            ["ui.x287"] = ("Глибина (D):", "Depth (D):", "Głębokość (D):"),
            ["ui.x288"] = ("Глибина (Г), мм:", "Depth (D), mm:", "Głębokość (D), mm:"),
            ["ui.x289"] = ("Глибина D (змінна / D1@…):", "Depth D (variable / D1@…):", "Głębokość D (zmienna / D1@…):"),
            ["ui.x290"] = ("Глибина корпусу лічильника", "Meter body depth", "Głębokość korpusu licznika"),
            ["ui.x291"] = ("Глибина циліндричної частини h₀, мм:", "Cylindrical depth h₀, mm:", "Głębokość części walcowej h₀, mm:"),
            ["ui.x292"] = ("Глибокий короб із відбортовкою (25 × 55 × 60 × 55 × 25)", "Deep box with flanges (25 × 55 × 60 × 55 × 25)", "Głęboka skrzynka z kołnierzem (25 × 55 × 60 × 55 × 25)"),
            ["ui.x293"] = ("Горизонтальні (шт/секц.):", "Horizontals (pcs/sec):", "Poziome (szt/sekc.):"),
            ["ui.x294"] = ("ГОСТ", "GOST", "GOST"),
            ["ui.x295"] = ("Гострий (Acute)", "Acute", "Ostry (Acute)"),
            ["ui.x296"] = ("Готово. Вставте код ezdxf і натисніть F5.", "Ready. Paste ezdxf code and press F5.", "Gotowe. Wklej kod ezdxf i naciśnij F5."),
            ["ui.x297"] = ("Група складності (1..5):", "Complexity group (1..5):", "Grupa złożoności (1..5):"),
            ["ui.x298"] = ("Група сталі:", "Steel group:", "Grupa stali:"),
            ["ui.x299"] = ("Гусяча шия (Gooseneck)", "Gooseneck", "Gęsia szyja (Gooseneck)"),
            ["ui.x300"] = ("Дата", "Date", "Data"),
            ["ui.x301"] = ("Двері (0.8 мм):", "Door (0.8 mm):", "Drzwi (0.8 mm):"),
            ["ui.x302"] = ("Двері шафи з подвійним гибом (15 × 22 × 400 × 22 × 15)", "Cabinet door double return (15 × 22 × 400 × 22 × 15)", "Drzwi szafy z podwójnym gięciem (15 × 22 × 400 × 22 × 15)"),
            ["ui.x303"] = ("Дверцята обліку (лічильники):", "Metering door (meters):", "Drzwiczki licznikowe:"),
            ["ui.x304"] = ("Двосторонній припуск", "Two-sided allowance", "Naddatek dwustronny"),
            ["ui.x305"] = ("Двосторонній припуск (2z)", "Two-sided allowance (2z)", "Naddatek dwustronny (2z)"),
            ["ui.x306"] = ("Двостулкові розпашні (2 стулки)", "Double Swing Gate (2 leaves)", "Dwuskrzydłowa rozwierna (2 skrzydła)"),
            ["ui.x307"] = ("Деталі", "Details", "Szczegóły"),
            ["ui.x308"] = ("Джерело", "Source", "Źródło"),
            ["ui.x309"] = ("Діагональ 1 (основна ↙↗)", "Diagonal 1 (main ↙↗)", "Przekątna 1 (główna ↙↗)"),
            ["ui.x310"] = ("Діагональ 2 (зустрічна ↖↘)", "Diagonal 2 (cross ↖↘)", "Przekątna 2 (przeciwna ↖↘)"),
            ["ui.x311"] = ("Діаметр / ширина, мм:", "Diameter / width, mm:", "Średnica / szerokość, mm:"),
            ["ui.x312"] = ("Діаметр наскрізного отвору d, мм:", "Through-hole diameter d, mm:", "Średnica otworu przelotowego d, mm:"),
            ["ui.x313"] = ("Діаметр отвору кнопки, мм:", "Button hole diameter, mm:", "Średnica otworu przycisku, mm:"),
            ["ui.x314"] = ("Діапазон розміру / маси заготовки:", "Blank size / mass range:", "Zakres wymiaru / masy półfabrykatu:"),
            ["ui.x315"] = ("Ділити стулку на секції (1..4):", "Split leaf into sections (1..4):", "Podziel skrzydło na sekcje (1..4):"),
            ["ui.x316"] = ("До краю отвору: —", "To hole edge: —", "Do krawędzi otworu: —"),
            ["ui.x317"] = ("Довж, мм", "Len, mm", "Dł., mm"),
            ["ui.x318"] = ("Довжина / глибина обробки, мм:", "Cut length / depth, mm:", "Długość / głębokość obróbki, mm:"),
            ["ui.x319"] = ("Довжина L (мм):", "Length L (mm):", "Długość L (mm):"),
            ["ui.x320"] = ("Довжина деталі, мм:", "Part length, mm:", "Długość detalu, mm:"),
            ["ui.x321"] = ("Довжина згину L (мм):", "Bend length L (mm):", "Długość gięcia L (mm):"),
            ["ui.x322"] = ("Довжина плоскої смужки (L0), мм:", "Flat strip length (L0), mm:", "Długość płaskiego paska (L0), mm:"),
            ["ui.x323"] = ("Довжина по дузі згину", "Neutral arc length", "Długość po łuku gięcia"),
            ["ui.x324"] = ("Довжина рулону, м:", "Roll length, m:", "Długość rolki, m:"),
            ["ui.x325"] = ("Довжина, ширина, діаметр", "Length, width, diameter", "Długość, szerokość, średnica"),
            ["ui.x326"] = ("Довідка", "Reference", "Informacja"),
            ["ui.x327"] = ("Додайте збірку (.SLDASM) і папку проєкту, потім натисніть «Знайти невикористовувані».", "Add an assembly (.SLDASM) and project folder, then click 'Find Unused'.", "Dodaj złożenie (.SLDASM) i folder projektu, następnie kliknij 'Znajdź nieużywane'."),
            ["ui.x328"] = ("Додайте креслення (.SLDDRW), налаштуйте принтери або пресети та натисніть «Друкувати конвеєром».", "Add drawings (.SLDDRW / .PDF), configure printers or presets, and click 'Batch Print'.", "Dodaj rysunki (.SLDDRW / .PDF), ustaw drukarki lub presety i kliknij 'Drukuj seryjnie'."),
            ["ui.x329"] = ("Додати нову матрицю з поточними V, Rі, B_min на постійну основу", "Add a new die with current V, Ri, B_min permanently", "Dodaj nową matrycę z bieżącymi V, Ri, B_min na stałe"),
            ["ui.x330"] = ("Допуск кінц. розміру, мкм:", "Final tolerance, µm:", "Tolerancja końcowa, µm:"),
            ["ui.x331"] = ("Допуск: —", "Tolerance: —", "Tolerancja: —"),
            ["ui.x332"] = ("Дріт / електроди:", "Wire / electrodes:", "Drut / elektrody:"),
            ["ui.x333"] = ("Експортовано: 0", "Exported: 0", "Wyeksportowano: 0"),
            ["ui.x334"] = ("Елемент", "Item", "Element"),
            ["ui.x335"] = ("Емпіричний розрахунок за зразком:", "Empirical K-Factor from test bend:", "Empiryczne obliczenie z próbki:"),
            ["ui.x336"] = ("Ескізи (Sketches)", "Sketches", "Szkice (Sketches)"),
            ["ui.x337"] = ("ЄСКД / Держзавод (АБВГ.XXXXXX.XXX)", "ESKD Standard (ABCD.XXXXXX.XXX)", "ESKD (ABCD.XXXXXX.XXX)"),
            ["ui.x338"] = ("Жовта H (ворота), мм:", "Yellow H (gate), mm:", "Żółta H (brama), mm:"),
            ["ui.x339"] = ("Жовта Ø, мм:", "Yellow Ø, mm:", "Żółta Ø, mm:"),
            ["ui.x340"] = ("Журнал згенерованих шифрів (натисніть «+1», щоб накопичувати специфікацію):", "Generated codes log (click '+1' to build a list):", "Dziennik wygenerowanych kodów (kliknij '+1'):"),
            ["ui.x341"] = ("Забивний анкер / цанга", "Drop-in anchor", "Kotwa wbijana (tuleja)"),
            ["ui.x342"] = ("Завіси (петлі):", "Hinges side:", "Zawiasy:"),
            ["ui.x343"] = ("Заводський технологічний (PRJ-FR-XXX)", "Factory Tech Code (PRJ-FR-XXX)", "Zakładowy technologiczny (PRJ-FR-XXX)"),
            ["ui.x344"] = ("Загальний припуск: —", "Total allowance: —", "Całkowity naddatek: —"),
            ["ui.x345"] = ("Зазор / Натяг", "Clearance / Interf.", "Luz / Wcisk"),
            ["ui.x346"] = ("Зазор дверей, мм:", "Door gap, mm:", "Szczelina drzwi, mm:"),
            ["ui.x347"] = ("Зазор завіс хвіртки:", "Wicket hinge gap:", "Luz zawiasów furtki:"),
            ["ui.x348"] = ("Зазор між приладами, мм:", "Gap between meters, mm:", "Odstęp między miernikami, mm:"),
            ["ui.x349"] = ("Зазор на завіси збоку:", "Side hinge gap:", "Luz na zawiasy z boku:"),
            ["ui.x350"] = ("Зазор по центру (між стулками):", "Center gap (between leaves):", "Szczelina środkowa (między skrzydłami):"),
            ["ui.x351"] = ("Зазор, мм:", "Gap, mm:", "Luz, mm:"),
            ["ui.x352"] = ("Зазори", "Gaps", "Odstępy"),
            ["ui.x353"] = ("Закріплення в центрах", "Between centers", "Mocowanie w kłach"),
            ["ui.x354"] = ("Залиште порожнім, щоб використати поточну активну збірку в SolidWorks", "Leave empty to use the active assembly in SolidWorks", "Pozostaw puste, aby użyć aktywnego złożenia w SolidWorks"),
            ["ui.x355"] = ("Замки", "Locks", "Zamki"),
            ["ui.x356"] = ("Запас на вікно, мм:", "Reserve per window, mm:", "Zapas na okno, mm:"),
            ["ui.x357"] = ("Зарплата, грн/год:", "Wage rate / h:", "Stawka płacy / godz.:"),
            ["ui.x358"] = ("Застосувати те саме до хвіртки", "Apply same infill to wicket", "Zastosuj to samo do furtki"),
            ["ui.x359"] = ("Зберігати .SLDDRW використаних деталей", "Keep .SLDDRW drawings of used parts", "Zachowaj .SLDDRW używanych części"),
            ["ui.x360"] = ("Зведена відомість / Заводські параметри:", "Summary / Factory Parameters:", "Zestawienie / Parametry fabryczne:"),
            ["ui.x361"] = ("Згенероване позначення:", "Generated designation:", "Wygenerowane oznaczenie:"),
            ["ui.x362"] = ("Зенковка (конічна під потай)", "Countersink (conical flat-head)", "Pogłębienie stożkowe"),
            ["ui.x363"] = ("Зенковка + циліндричне заглиблення", "Countersink + cylindrical recess", "Stożkowe + pogłębienie walcowe"),
            ["ui.x364"] = ("Зігніть контрольну смужку на листогибі і виміряйте полиці штангенциркулем:", "Bend a test strip on the press brake and measure both flanges:", "Zagnij pasek próbny na prasie i zmierz półki suwmiarką:"),
            ["ui.x365"] = ("Зменшення згину (BD):", "Bend Deduction (BD):", "Odjęcie gięcia (BD):"),
            ["ui.x366"] = ("Змінено", "Modified", "Zmodyfikowano"),
            ["ui.x367"] = ("Знайде .SLDDRW для всіх деталей збірки, навіть якщо вони в інших папках", "Finds .SLDDRW for all assembly parts, even in other folders", "Znajdzie .SLDDRW dla wszystkich części złożenia, nawet w innych folderach"),
            ["ui.x368"] = ("Знайдено: 0", "Found: 0", "Znaleziono: 0"),
            ["ui.x369"] = ("Зовн. Ø, мм", "Outer Ø, mm", "Śr. zewn., mm"),
            ["ui.x370"] = ("Зовнішні полиці деталі (для розрахунку розгортки):", "Outer part flanges (for flat length):", "Zewnętrzne półki detalu (dla rozwinięcia):"),
            ["ui.x371"] = ("Зовнішній Ø D (корпус), мм:", "Outer Ø D (housing), mm:", "Średnica zewn. D (oprawa), mm:"),
            ["ui.x372"] = ("Зовнішній діаметр зенковки / цековки D, мм:", "Outer countersink / bore Ø D, mm:", "Średnica zewn. pogłębienia D, mm:"),
            ["ui.x373"] = ("Зовнішній розмір", "External dimension", "Wymiar zewnętrzny"),
            ["ui.x374"] = ("Індекс: —", "Index: —", "Indeks: —"),
            ["ui.x375"] = ("Інструменти формування (Forming tools)", "Forming tools", "Narzędzia formujące (Forming tools)"),
            ["ui.x376"] = ("Інше", "Other", "Inne"),
            ["ui.x377"] = ("Кабельна PG (DIN 40430)", "Conduit PG (DIN 40430)", "Kablowy PG (DIN 40430)"),
            ["ui.x378"] = ("Каркаси, рами (крок 100 мм)", "Frames, structures (100 mm pitch)", "Ramy, konstrukcje (skok 100 mm)"),
            ["ui.x379"] = ("Категорія", "Category", "Kategoria"),
            ["ui.x380"] = ("Катет шва (k):", "Weld leg (k):", "Katet spoiny (k):"),
            ["ui.x381"] = ("Кзо: —", "Load factor: —", "Wsp. obciążenia: —"),
            ["ui.x382"] = ("Кількість верстатів, шт:", "Machine count:", "Liczba obrabiarek:"),
            ["ui.x383"] = ("Кількість деталей (шт):", "Part quantity (pcs):", "Liczba detali (szt):"),
            ["ui.x384"] = ("Кількість замків:", "Lock count:", "Liczba zamków:"),
            ["ui.x385"] = ("Кількість кнопок/ламп:", "Buttons / lamps count:", "Liczba przycisków/lampek:"),
            ["ui.x386"] = ("Кількість лічильників:", "Meter count:", "Liczba liczników:"),
            ["ui.x387"] = ("Кількість приладів:", "Meter count:", "Liczba mierników:"),
            ["ui.x388"] = ("Кількість проходів:", "Number of passes:", "Liczba przejść:"),
            ["ui.x389"] = ("Кількість шаф у партії (шт):", "Cabinets in batch (pcs):", "Liczba szaf w partii (szt):"),
            ["ui.x390"] = ("Кількість:", "Quantity:", "Ilość:"),
            ["ui.x391"] = ("Клас ЄСКД (6 цифр):", "ESKD class (6 digits):", "Klasa ESKD (6 cyfr):"),
            ["ui.x392"] = ("Клас розмірної точності:", "Dimensional accuracy class:", "Klasa dokładności wymiarowej:"),
            ["ui.x393"] = ("Клас точності маси:", "Mass accuracy class:", "Klasa dokładności masy:"),
            ["ui.x394"] = ("Клас точності поковки:", "Forging accuracy class:", "Klasa dokładności odkuwki:"),
            ["ui.x395"] = ("Клейова стрічка (скотч)", "Adhesive Tape (Glazing)", "Taśma klejąca (do szyb)"),
            ["ui.x396"] = ("Клиновий анкер (бетон M6–M20)", "Wedge anchor (concrete M6–M20)", "Kotwa klinowa (beton M6–M20)"),
            ["ui.x397"] = ("Ключ S", "Wrench S", "Klucz S"),
            ["ui.x398"] = ("Код / Позначення:", "Code / Part No.:", "Kod / Oznaczenie:"),
            ["ui.x399"] = ("Код організації / проєкту:", "Org / project code:", "Kod organizacji / projektu:"),
            ["ui.x400"] = ("Код технології:", "Process code:", "Kod technologii:"),
            ["ui.x401"] = ("Консольне закріплення", "Cantilever / Chuck", "Mocowanie wspornikowe"),
            ["ui.x402"] = ("Конструктор поверхової шафи (облік та комутація)", "Floor Distribution Cabinet Designer (Metering)", "Konfigurator szafy piętrowej (liczniki i rozdział)"),
            ["ui.x403"] = ("Конструктор шафи управління (ШУ / ЯУ / кнопки / 1 дверцята)", "Control Cabinet Designer (Buttons / Gauges / 1 Door)", "Konfigurator szafy sterowniczej (przyciski / 1 drzwi)"),
            ["ui.x404"] = ("Конструктор шифру деталі (ЄСКД / Завод)", "Part Code Builder (ESKD / Factory)", "Generator oznaczeń części (ESKD / Zakład)"),
            ["ui.x405"] = ("Конфігурація відсіків", "Compartment Layout", "Konfiguracja przedziałów"),
            ["ui.x406"] = ("Копій", "Copies", "Kopii"),
            ["ui.x407"] = ("Корпус лічильника (127×213)", "Meter body (127×213)", "Korpus licznika (127×213)"),
            ["ui.x408"] = ("Крок #", "Step #", "Krok #"),
            ["ui.x409"] = ("Крок 1 / 2", "Step 1 / 2", "Krok 1 / 2"),
            ["ui.x410"] = ("Крок P", "Pitch P", "Skok P"),
            ["ui.x411"] = ("Крок між центрами, мм:", "Center-to-center pitch, mm:", "Rozstaw osi, mm:"),
            ["ui.x412"] = ("Крок, мм", "Pitch, mm", "Skok, mm"),
            ["ui.x413"] = ("Крок: — мм", "Pitch: — mm", "Skok: — mm"),
            ["ui.x414"] = ("Круг / Пруток (ØD, довжина L)", "Round Bar (ØD, length L)", "Pręt okrągły (ØD, dł. L)"),
            ["ui.x415"] = ("Кулачковий з ключем", "Keyed cam lock", "Zamek krzywkowy z kluczem"),
            ["ui.x416"] = ("Кулачковий з ключем (поштовий)", "Keyed cam lock (mailbox)", "Zamek krzywkowy (pocztowy)"),
            ["ui.x417"] = ("Кулька Ø / виступ, мм:", "Ball Ø / protrusion, mm:", "Kulka Ø / występ, mm:"),
            ["ui.x418"] = ("Кут α (°)", "Angle α (°)", "Kąt α (°)"),
            ["ui.x419"] = ("Кут згину деталі (α), градуси:", "Bend angle (α), degrees:", "Kąt gięcia detalu (α), stopnie:"),
            ["ui.x420"] = ("Кут зенковки α, ° (стандарт 90°):", "Countersink angle α, ° (std 90°):", "Kąt pogłębienia α, ° (std 90°):"),
            ["ui.x421"] = ("Кути", "Angles", "Kąty"),
            ["ui.x422"] = ("Кутник рівно-/нерівнополичний (A × B × S, L)", "Angle Iron (A × B × S, L)", "Kątownik (A × B × S, L)"),
            ["ui.x423"] = ("Кутове (У4/У5) — кути коробів, рамки", "Corner Joint (U4/U5) — boxes, frames", "Narożne (U4/U5) — skrzynki, ramki"),
            ["ui.x424"] = ("Лист / Заготовка (W × H × S)", "Sheet / Plate (W × H × S)", "Blacha / Formatka (W × H × S)"),
            ["ui.x425"] = ("Лист 2–3 мм (заповнення 40%)", "Sheet 2–3 mm (40% fill)", "Blacha 2–3 mm (wypełnienie 40%)"),
            ["ui.x426"] = ("Лиштва (фланець), мм:", "Trim flange, mm:", "Listwa / kołnierz, mm:"),
            ["ui.x427"] = ("Ліворуч", "Left", "Po lewej"),
            ["ui.x428"] = ("Ліворуч (до воріт)", "Left (toward gate)", "Po lewej (do bramy)"),
            ["ui.x429"] = ("Лінії згину (Bend lines)", "Bend lines", "Linie gięcia (Bend lines)"),
            ["ui.x430"] = ("Магнітна защіпка", "Magnetic catch", "Zatrzask magnetyczny"),
            ["ui.x431"] = ("Має бути", "Nominal", "Powinno być"),
            ["ui.x432"] = ("Макс. L:", "Max L:", "Maks. L:"),
            ["ui.x433"] = ("Макс. т:", "Max t:", "Maks. t:"),
            ["ui.x434"] = ("Маса 1 шт / партії:", "Weight 1 pc / batch:", "Masa 1 szt / partii:"),
            ["ui.x435"] = ("Маса деталі, кг:", "Part mass, kg:", "Masa detalu, kg:"),
            ["ui.x436"] = ("Маса заготовки, кг:", "Blank mass, kg:", "Masa półfabrykatu, kg:"),
            ["ui.x437"] = ("Маса поковки, кг:", "Forging mass, kg:", "Masa odkuwki, kg:"),
            ["ui.x438"] = ("Масштаб: 1 : 20", "Scale: 1 : 20", "Skala: 1 : 20"),
            ["ui.x439"] = ("Матеріал (щільність):", "Material (density):", "Materiał (gęstość):"),
            ["ui.x440"] = ("Матеріал / товщина (для виробничого):", "Material / thickness (shop code):", "Materiał / grubość (kod prod.):"),
            ["ui.x441"] = ("Матеріал виливки:", "Casting alloy:", "Stop odlewniczy:"),
            ["ui.x442"] = ("Матеріал листового металу:", "Sheet metal material:", "Materiał arkusza blachy:"),
            ["ui.x443"] = ("Матриця V", "V-Die", "Matryca V"),
            ["ui.x444"] = ("Матриця з постійної бази (ToolingStore):", "V-Die from persistent library (ToolingStore):", "Matryca ze stałej bazy (ToolingStore):"),
            ["ui.x445"] = ("Маятникові -90°..+90°", "Bi-swing -90°..+90°", "Wahadłowe -90°..+90°"),
            ["ui.x446"] = ("Маятникові -90°..+90° (всередину і назовні)", "Bi-swing -90°..+90° (inward & outward)", "Wahadłowe -90°..+90° (wewn. i zewn.)"),
            ["ui.x447"] = ("Метелик під тригранник", "Triangle-key wing latch", "Zamek trójkątny"),
            ["ui.x448"] = ("Метрична (дрібний крок)", "Metric (fine pitch)", "Metryczny (skok drobny)"),
            ["ui.x449"] = ("Метрична (основний крок)", "Metric (coarse pitch)", "Metryczny (skok zwykły)"),
            ["ui.x450"] = ("Між вікнами по гориз. (мм):", "Horizontal gap (mm):", "Poziomy odstęp (mm):"),
            ["ui.x451"] = ("Між рядами по вертик. (мм):", "Vertical row gap (mm):", "Pionowy odstęp rzędów (mm):"),
            ["ui.x452"] = ("Міжосьова завіси 180°, мм:", "180° hinge center distance, mm:", "Rozstaw osi zawiasu 180°, mm:"),
            ["ui.x453"] = ("Мін. довжина L, мм", "Min length L, mm", "Min długość L, mm"),
            ["ui.x454"] = ("Мін. крок", "Min. Pitch", "Min. rozstaw"),
            ["ui.x455"] = ("Мін. полка (B_min), мм:", "Min. flange (B_min), mm:", "Min. półka (B_min), mm:"),
            ["ui.x456"] = ("Мініатюра", "Preview", "Miniatura"),
            ["ui.x457"] = ("Міцність σ_в (МПа):", "Tensile strength σ_u (MPa):", "Wytrzymałość σ_u (MPa):"),
            ["ui.x458"] = ("Множник: × 20.000", "Factor: × 20.000", "Mnożnik: × 20.000"),
            ["ui.x459"] = ("Можна вказати кілька папок через крапку з комою (;)", "You can specify multiple folders separated by semicolons (;)", "Możesz podać kilka folderów rozdzielonych średnikiem (;)"),
            ["ui.x460"] = ("Можна додавати свої матриці, редагувати або видаляти будь-які (у т.ч. стандартні):", "Add custom dies, edit or delete any entry (including defaults):", "Możesz dodawać, edytować i usuwać dowolne matryce (także domyślne):"),
            ["ui.x461"] = ("Момент, Н·м", "Torque, N·m", "Moment, N·m"),
            ["ui.x462"] = ("На 180° до стіни", "180° to wall", "180° do ściany"),
            ["ui.x463"] = ("На 180° до стіни (подвійний шарнір)", "180° to wall (double hinge)", "180° do ściany (podwójny zawias)"),
            ["ui.x464"] = ("На дві сторони", "Both sides", "Na dwie strony"),
            ["ui.x465"] = ("На одну сторону", "One side", "Na jedną stronę"),
            ["ui.x466"] = ("Навантаження C, кН", "Load C, kN", "Nośność C, kN"),
            ["ui.x467"] = ("Навісів:", "Hinges:", "Zawiasów:"),
            ["ui.x468"] = ("Назва / модель матриці:", "Die name / model:", "Nazwa / model matrycy:"),
            ["ui.x469"] = ("Назва деталі / DXF", "Part / DXF Name", "Nazwa części / DXF"),
            ["ui.x470"] = ("Назва преса:", "Press name:", "Nazwa prasy:"),
            ["ui.x471"] = ("Назовні (0°..90°)", "Outward (0°..90°)", "Na zewnątrz (0°..90°)"),
            ["ui.x472"] = ("Найбільший габаритний розмір, мм:", "Max overall dimension, mm:", "Maks. wymiar gabarytowy, mm:"),
            ["ui.x473"] = ("Найближчий ДСТУ: 1:20 (0%)", "Nearest ISO: 1:20 (0%)", "Najbliższa norma: 1:20 (0%)"),
            ["ui.x474"] = ("Найближчі стандартні значення («Має бути»):", "Closest standard values ('Nominal'):", "Najbliższe wartości normowe:"),
            ["ui.x475"] = ("Найменування", "Description", "Nazwa"),
            ["ui.x476"] = ("Найменування деталі:", "Part name:", "Nazwa części:"),
            ["ui.x477"] = ("Найменування:", "Description / Title:", "Nazwa:"),
            ["ui.x478"] = ("Напівавтомат MIG/MAG (дріт у CO₂/Ar)", "MIG/MAG Wire (CO₂/Ar)", "Półautomat MIG/MAG (drut CO₂/Ar)"),
            ["ui.x479"] = ("Наплавлено: 0.040 кг", "Deposited: 0.040 kg", "Stopiwo: 0.040 kg"),
            ["ui.x480"] = ("Напр. 01 для дзеркальної", "e.g. 01 for mirrored part", "np. 01 dla wersji lustrzanej"),
            ["ui.x481"] = ("Напр. 6204 або 204", "e.g. 6204 or 204", "np. 6204 lub 204"),
            ["ui.x482"] = ("Напр.: M6, M10, G 1/2, PG 16", "e.g. M6, M10, G 1/2, PG 16", "np. M6, M10, G 1/2, PG 16"),
            ["ui.x483"] = ("Напр.: PG 16, M25, замок, вентилятор, 91", "e.g. PG 16, M25, lock, fan, 91", "np. PG 16, M25, zamek, wentylator, 91"),
            ["ui.x484"] = ("Напрямок відкату:", "Slide direction:", "Kierunek przesuwu:"),
            ["ui.x485"] = ("Напуск на стіну, мм:", "Wall overlap, mm:", "Zakładka na ścianę, mm:"),
            ["ui.x486"] = ("Напуск скла на метал: 20 мм з боків, 20 мм зверху/знизу", "Glass overlap on metal: 20 mm sides, 20 mm top/bottom", "Zakładka szyby na metal: 20 mm boki, 20 mm góra/dół"),
            ["ui.x487"] = ("Наступний ▶", "Next ▶", "Następny ▶"),
            ["ui.x488"] = ("Натисніть для передачі розрахованого K-фактора у параметри шафи:", "Click to push the calculated K-Factor into the cabinet:", "Kliknij, aby przekazać K-Factor do parametrów szafy:"),
            ["ui.x489"] = ("Натисніть, щоб відкрити на весь екран", "Click to open full screen", "Kliknij, aby otworzyć na pełnym ekranie"),
            ["ui.x490"] = ("Нейтральна (K)", "Neutral (K)", "Obojętna (K)"),
            ["ui.x491"] = ("НІК 2102 / 2104 (120 × 185 × 65 мм)", "NIK 2102 / 2104 (120 × 185 × 65 mm)", "NIK 2102 / 2104 (120 × 185 × 65 mm)"),
            ["ui.x492"] = ("Номінальна маса деталі, кг:", "Nominal part mass, kg:", "Nominalna masa detalu, kg:"),
            ["ui.x493"] = ("Номінальний діаметр / розмір D (мм):", "Nominal diameter / size D (mm):", "Średnica / wymiar nominalny D (mm):"),
            ["ui.x494"] = ("Оберіть групу ніш або нішу для автопідбору габаритів:", "Pick a niche group or niche to auto-fill dimensions:", "Wybierz grupę nisz lub niszę dla auto-wymiarów:"),
            ["ui.x495"] = ("Оберіть джерело деталей і папку збереження, потім натисніть «Знайти деталі» або «Експортувати в DXF».", "Select source parts and output folder, then click 'Find Parts' or 'Export DXF'.", "Wybierz źródło części i folder zapisu, następnie kliknij 'Znajdź części' lub 'Eksportuj DXF'."),
            ["ui.x496"] = ("Оберіть рядок або значення товщини для швидкого завантаження в калькулятор:", "Select a row to load into the calculator:", "Wybierz wiersz, aby wczytać do kalkulatora:"),
            ["ui.x497"] = ("Оберіть рядок різьби для швидкої підказки по свердлу, прохідному отвору, різьбовій заклепці (бонці) та PEM.", "Select a thread row for tap drill, clearance hole, rivet nut, and PEM hole guidance.", "Wybierz wiersz gwintu, aby zobaczyć wiertło, otwór przelotowy, nitonakrętkę i PEM."),
            ["ui.x498"] = ("Об'єднати компланарні грані", "Merge coplanar faces", "Połącz współpłaszczyznowe ściany"),
            ["ui.x499"] = ("Обрати .SLDASM…", "Browse .SLDASM…", "Wybierz .SLDASM…"),
            ["ui.x500"] = ("Обрати папку…", "Browse folder…", "Wybierz folder…"),
            ["ui.x501"] = ("Односторонній припуск", "One-sided allowance", "Naddatek jednostronny"),
            ["ui.x502"] = ("Односторонній припуск (z)", "One-sided allowance (z)", "Naddatek jednostronny (z)"),
            ["ui.x503"] = ("Одностулкові розпашні (1 стулка)", "Single Swing Gate (1 leaf)", "Jednoskrzydłowa rozwierna (1 skrzydło)"),
            ["ui.x504"] = ("Оновити параметри обраної матриці в базі", "Update selected die parameters in library", "Zaktualizuj parametry wybranej matrycy w bazie"),
            ["ui.x505"] = ("Оновити статуси принтерів", "Refresh printer statuses", "Odśwież statusy drukarek"),
            ["ui.x506"] = ("Оранжевий: — м", "Braces: — m", "Zastrzały: — m"),
            ["ui.x507"] = ("Орієнтація", "Orient.", "Orientacja"),
            ["ui.x508"] = ("Орієнтовні поля відхилень (мкм) за формулами ISO 286 (для точної таблиці відкрийте «Посадки ISO 286»).", "Approximate deviations (µm) per ISO 286 formulas (open 'ISO 286 Fits' for exact tables).", "Orientacyjne odchyłki (µm) wg ISO 286 (dla dokładnych tabel otwórz 'Pasowania ISO 286')."),
            ["ui.x509"] = ("Оснащення, грн:", "Tooling / fixtures cost:", "Koszt oprzyrządowania:"),
            ["ui.x510"] = ("Отвір (мкм)", "Hole (µm)", "Otwór (µm)"),
            ["ui.x511"] = ("Отвір під бонку (заклепку)", "Rivet Nut Hole", "Otwór pod nitonakrętkę"),
            ["ui.x512"] = ("Отвір у пластині, мм", "Plate hole, mm", "Otwór w blasze, mm"),
            ["ui.x513"] = ("Отвори на дверях:", "Door cutouts:", "Otwory na drzwiach:"),
            ["ui.x514"] = ("Отвори під кнопки (⌀22.5 мм з пазом)", "Pushbutton Holes (⌀22.5 mm + keyway)", "Otwory pod przyciski (⌀22.5 mm z wpustem)"),
            ["ui.x515"] = ("Отвори під цифрові прилади (91×91 мм)", "Digital Meter Cutouts (91×91 mm)", "Otwory pod mierniki cyfrowe (91×91 mm)"),
            ["ui.x516"] = ("Отворів: —", "Holes: —", "Otworów: —"),
            ["ui.x517"] = ("Оцінка", "Verdict", "Ocena"),
            ["ui.x518"] = ("Паз: ширина × висота (мм):", "Keyway: width × height (mm):", "Wpust: szerokość × wysokość (mm):"),
            ["ui.x519"] = ("Палець H / Ø, мм:", "Pin H / Ø, mm:", "Sworzeń H / Ø, mm:"),
            ["ui.x520"] = ("Параметри металопрокату", "Rolled Metal Parameters", "Parametry wyrobu hutniczego"),
            ["ui.x521"] = ("Параметри оброблюваного розміру", "Machined Feature Parameters", "Parametry obrabianego wymiaru"),
            ["ui.x522"] = ("Перевірка витягування отвору на матриці V", "Hole Deformation Check on V-Die", "Sprawdzanie odkształcenia otworu na matrycy V"),
            ["ui.x523"] = ("Перехід / Заготовка", "Pass / Blank", "Zabieg / Półfabrykat"),
            ["ui.x524"] = ("Під викрутку / монету", "Slotted / coin latch", "Pod śrubokręt / monetę"),
            ["ui.x525"] = ("План зверху — анімація відкривання:", "Top plan — opening animation:", "Widok z góry — animacja otwierania:"),
            ["ui.x526"] = ("Площа фарбування:", "Paint area:", "Powierzchnia malowania:"),
            ["ui.x527"] = ("По рядках (1, 2, 3 →)", "By rows (1, 2, 3 →)", "Wierszami (1, 2, 3 →)"),
            ["ui.x528"] = ("По стовпчиках (1, 2, 3 ↓)", "By columns (1, 2, 3 ↓)", "Kolumnami (1, 2, 3 ↓)"),
            ["ui.x529"] = ("Повернути камеру в центр і скинути масштаб", "Reset camera to center and 100% zoom", "Wyśrodkuj kamerę i zresetuj skalę"),
            ["ui.x530"] = ("Повний текст / таблиця координат:", "Full report / coordinate table:", "Pełny raport / tabela współrzędnych:"),
            ["ui.x531"] = ("Повний текст специфікації:", "Full BOM text:", "Pełny tekst specyfikacji:"),
            ["ui.x532"] = ("Повний шлях", "Full Path", "Pełna ścieżka"),
            ["ui.x533"] = ("Поворотний метелик під тригранник", "Rotary triangle-key latch", "Obrotowy zamek trójkątny"),
            ["ui.x534"] = ("Погр., мкм", "Err., µm", "Błąd, µm"),
            ["ui.x535"] = ("Позначення", "Part No.", "Oznaczenie"),
            ["ui.x536"] = ("Показувати корпус лічильника (сірий пунктир 127×213)", "Show meter body outline (dashed gray 127×213)", "Pokaż korpus licznika (szary przerywany 127×213)"),
            ["ui.x537"] = ("Поковка", "Forging", "Odkuwka"),
            ["ui.x538"] = ("Поковки стальні штамповані (ГОСТ 7505-89)", "Steel Die Forgings (GOST 7505-89)", "Odkuwki stalowe matrycowe (GOST 7505-89)"),
            ["ui.x539"] = ("Полиця 1 (A), мм:", "Flange 1 (A), mm:", "Półka 1 (A), mm:"),
            ["ui.x540"] = ("Полиця 2 (B), мм:", "Flange 2 (B), mm:", "Półka 2 (B), mm:"),
            ["ui.x541"] = ("Полиця L (мм)", "Flange L (mm)", "Półka L (mm)"),
            ["ui.x542"] = ("Полоса / Прямокутник (A × S, довжина L)", "Flat Bar (A × S, length L)", "Płaskownik (A × S, dł. L)"),
            ["ui.x543"] = ("Помилки: 0", "Errors: 0", "Błędy: 0"),
            ["ui.x544"] = ("Порада: можна залишити поле порожнім для активної збірки в SolidWorks.", "Tip: leave empty to use the active assembly in SolidWorks.", "Wskazówka: pozostaw puste dla aktywnego złożenia w SolidWorks."),
            ["ui.x545"] = ("Порожнє = для всіх товщин", "Empty = all thicknesses", "Puste = dla wszystkich grubości"),
            ["ui.x546"] = ("Порожнє = поруч зі збіркою (*_BOM.csv)", "Empty = next to assembly (*_BOM.csv)", "Puste = obok złożenia (*_BOM.csv)"),
            ["ui.x547"] = ("Порошкова фарба (~):", "Powder coat (~):", "Farba proszkowa (~):"),
            ["ui.x548"] = ("Порядок заповнення:", "Fill order:", "Kolejność wypełniania:"),
            ["ui.x549"] = ("Посадка", "Fit", "Pasowanie"),
            ["ui.x550"] = ("Посадка вал / корпус", "Shaft / Housing Fit", "Pasowanie wał / oprawa"),
            ["ui.x551"] = ("Потреба на 1 шафу:", "Per 1 cabinet:", "Na 1 szafę:"),
            ["ui.x552"] = ("Пошук за номером (ISO / ГОСТ):", "Search by number (ISO / GOST):", "Szukaj wg numeru (ISO / GOST):"),
            ["ui.x553"] = ("Пошук:", "Search:", "Szukaj:"),
            ["ui.x554"] = ("П-профіль / Швелер (40 × 60 × 40)", "U-Channel (40 × 60 × 40)", "Ceownik / Profil U (40 × 60 × 40)"),
            ["ui.x555"] = ("Праворуч", "Right", "Po prawej"),
            ["ui.x556"] = ("Праворуч (від воріт)", "Right (away from gate)", "Po prawej (od bramy)"),
            ["ui.x557"] = ("Пресет", "Preset", "Preset"),
            ["ui.x558"] = ("Пресет кріплення (DIN 74 / EN 20273):", "Fastener preset (DIN 74 / EN 20273):", "Preset śruby (DIN 74 / EN 20273):"),
            ["ui.x559"] = ("Призначення", "Application", "Zastosowanie"),
            ["ui.x560"] = ("Примітка (необов'язково)", "Note (optional)", "Uwaga (opcjonalnie)"),
            ["ui.x561"] = ("Примітка / Шлях DXF", "Note / DXF Path", "Uwaga / Ścieżka DXF"),
            ["ui.x562"] = ("Примітка: редагування полів пресету не змінює вже додані рядки, доки ви не натиснете «Застосувати» або «Оновити».", "Note: editing preset fields does not change existing queue rows until you click Apply or Update.", "Uwaga: edycja pól presetu nie zmienia istniejących wierszy, dopóki nie klikniesz Zastosuj lub Zaktualizuj."),
            ["ui.x563"] = ("Принтер", "Printer", "Drukarka"),
            ["ui.x564"] = ("Припуск на згин (BA):", "Bend Allowance (BA):", "Naddatek gięcia (BA):"),
            ["ui.x565"] = ("Приховані лінії (Hidden edges)", "Hidden edges", "Ukryte krawędzie (Hidden edges)"),
            ["ui.x566"] = ("Програма випуску (партія), шт:", "Batch size, pcs:", "Wielkość partii, szt:"),
            ["ui.x567"] = ("Прокат", "Rolled Stock", "Walcowany"),
            ["ui.x568"] = ("Пропущено: 0", "Skipped: 0", "Pominięto: 0"),
            ["ui.x569"] = ("Проріз хвіртки, мм:", "Wicket opening, mm:", "Światło furtki, mm:"),
            ["ui.x570"] = ("Прорізне / Електрозаклепка (П) — через отвір/паз", "Slot / Plug Weld (P) — through hole/slot", "Otworowe / Szczelinowe (P)"),
            ["ui.x571"] = ("Просвіт, мм", "Clearance, mm", "Prześwit, mm"),
            ["ui.x572"] = ("Простий кутник 90° (50 × 50)", "Simple 90° angle (50 × 50)", "Prosty kątownik 90° (50 × 50)"),
            ["ui.x573"] = ("Противага, % від прорізу:", "Counterweight, % of opening:", "Przeciwwaga, % otworu:"),
            ["ui.x574"] = ("Профіль", "Profile", "Profil"),
            ["ui.x575"] = ("Прохідний отвір (точн/норм/вільн)", "Clearance Hole (fine/med/coarse)", "Otwór przelotowy (dokł/śr/zgr)"),
            ["ui.x576"] = ("Прямий (Straight)", "Straight", "Prosty (Straight)"),
            ["ui.x577"] = ("Пуансон", "Punch", "Stempel"),
            ["ui.x578"] = ("Радіус згину (R), мм:", "Bend radius (R), mm:", "Promień gięcia (R), mm:"),
            ["ui.x579"] = ("Радіус пуансона (R_p), мм:", "Punch radius (R_p), mm:", "Promień stempla (R_p), mm:"),
            ["ui.x580"] = ("Рама: — м", "Frame: — m", "Rama: — m"),
            ["ui.x581"] = ("Рамний / фасадний дюбель", "Frame / facade wall plug", "Kołek ramowy / fasadowy"),
            ["ui.x582"] = ("Результати розрахунку виливка", "Casting Calculation Results", "Wyniki obliczeń odlewu"),
            ["ui.x583"] = ("Результати розрахунку поковки", "Forging Calculation Results", "Wyniki obliczeń odkuwki"),
            ["ui.x584"] = ("Результати розрахунку трудомісткості", "Labor Calculation Results", "Wyniki pracochłonności"),
            ["ui.x585"] = ("Результати: маса та площа порошкового фарбування", "Results: Weight & Powder-Coat Area", "Wyniki: masa i powierzchnia malowania"),
            ["ui.x586"] = ("Рівномірно розподілити зазори (авто)", "Distribute gaps evenly (auto)", "Rozmieść odstępy równomiernie (auto)"),
            ["ui.x587"] = ("Різьба", "Thread", "Gwint"),
            ["ui.x588"] = ("Річна програма випуску N, шт:", "Annual volume N, pcs:", "Roczna produkcja N, szt:"),
            ["ui.x589"] = ("Річний фонд часу верстата, год:", "Annual machine hours:", "Roczny fundusz czasu, godz.:"),
            ["ui.x590"] = ("Розкладка в сітці:", "Grid columns:", "Kolumn w siatce:"),
            ["ui.x591"] = ("Розмір", "Size", "Rozmiar"),
            ["ui.x592"] = ("Розмір виливка: —", "Casting size: —", "Wymiar odlewu: —"),
            ["ui.x593"] = ("Розмір вирізу в металі", "Cutout Size in Metal", "Rozmiar wycięcia w blasze"),
            ["ui.x594"] = ("Розмір отвору (Ш × В), мм:", "Cutout size (W × H), mm:", "Rozmiar otworu (W × H), mm:"),
            ["ui.x595"] = ("Розмір отвору (Ш×В), мм:", "Cutout size (W×H), mm:", "Rozmiar otworu (W×H), mm:"),
            ["ui.x596"] = ("Розмір поковки: —", "Forging size: —", "Wymiar odkuwki: —"),
            ["ui.x597"] = ("Розрах. 2z/z, мкм", "Calc. 2z/z, µm", "Obl. 2z/z, µm"),
            ["ui.x598"] = ("Розрахунок виливок (ГОСТ 26645-85)", "Casting Allowances (GOST 26645-85)", "Obliczanie odlewów (GOST 26645-85)"),
            ["ui.x599"] = ("Розрахунок зенковки / цековки та залишку тіла", "Countersink / Counterbore & Wall Check", "Obliczanie pogłębień i pozostałej ścianki"),
            ["ui.x600"] = ("Розрахунок припусків на мехобробку", "Machining Allowance Calculator", "Obliczanie naddatków na obróbkę"),
            ["ui.x601"] = ("Розрахунок трудомісткості та вартості", "Machining Labor & Cost Estimator", "Obliczanie pracochłonności i kosztów"),
            ["ui.x602"] = ("Розробник", "Author", "Autor"),
            ["ui.x603"] = ("Розташування:", "Placement:", "Położenie:"),
            ["ui.x604"] = ("Ручай V:", "V-opening:", "Rowek V:"),
            ["ui.x605"] = ("Ручне дугове MMA (покритий електрод)", "Stick MMA (coated electrode)", "Ręczne łukowe MMA (elektroda otulona)"),
            ["ui.x606"] = ("Ряд припусків на обробку:", "Machining allowance series:", "Szereg naddatków obróbkowych:"),
            ["ui.x607"] = ("Свердло під різьбу", "Tap Drill", "Wiertło pod gwint"),
            ["ui.x608"] = ("СЕ 102 (115 × 175 × 60 мм)", "CE 102 (115 × 175 × 60 mm)", "CE 102 (115 × 175 × 60 mm)"),
            ["ui.x609"] = ("Середній стовп, мм:", "Center post, mm:", "Słupek środkowy, mm:"),
            ["ui.x610"] = ("Серія", "Series", "Seria"),
            ["ui.x611"] = ("Силовий канал (ліворуч під автоматами)", "Power channel (left below breakers)", "Kanał siłowy (po lewej pod automatami)"),
            ["ui.x612"] = ("Сітка", "Grid", "Siatka"),
            ["ui.x613"] = ("Сітка: 350 × 300 мм (доступно: 615 × 965 мм)", "Grid: 350 × 300 mm (avail: 615 × 965 mm)", "Siatka: 350 × 300 mm (dostępne: 615 × 965 mm)"),
            ["ui.x614"] = ("Скло (130×110)", "Glass (130×110)", "Szyba (130×110)"),
            ["ui.x615"] = ("Скло (оглядове):", "Viewing glass:", "Szyba wzierna:"),
            ["ui.x616"] = ("Скло (Ш × В × Товщ.), мм:", "Glass (W × H × Thick), mm:", "Szyba (W × H × Grub.), mm:"),
            ["ui.x617"] = ("Скопіювати готовий промпт, щоб ШІ видавав ідеальний код для ToolArmory", "Copy ready-to-use prompt so AI generates clean ezdxf code for ToolArmory", "Kopiuj gotowy prompt, aby AI generowało idealny kod dla ToolArmory"),
            ["ui.x618"] = ("Спосіб закріплення:", "Clamping method:", "Sposób mocowania:"),
            ["ui.x619"] = ("Спосіб:", "Method:", "Metoda:"),
            ["ui.x620"] = ("Стандарт", "Standard", "Norma"),
            ["ui.x621"] = ("Стандарт / Призначення", "Standard / Purpose", "Norma / Przeznaczenie"),
            ["ui.x622"] = ("Стандарт шифрування:", "Numbering standard:", "Standard numeracji:"),
            ["ui.x623"] = ("Створити підпапку DXF поруч із джерелом або на Робочому столі", "Create a DXF subfolder next to source or on Desktop", "Utwórz podfolder DXF obok źródła lub na Pulpicie"),
            ["ui.x624"] = ("Стикове (С2/С8) — листи в стик", "Butt Joint (S2/S8) — sheet butt", "Czołowe (S2/S8) — blachy na styk"),
            ["ui.x625"] = ("Стінка стовпа, мм:", "Post wall thickness, mm:", "Ścianka słupka, mm:"),
            ["ui.x626"] = ("Сторона завіс:", "Hinge side:", "Strona zawiasów:"),
            ["ui.x627"] = ("Стояковий відсік (слабкострумка)", "Riser compartment (low-voltage)", "Przedział pionowy (teletechnika)"),
            ["ui.x628"] = ("Стоякові дверцята (слабкострумка):", "Riser door (low-voltage):", "Drzwiczki pionu (teletechnika):"),
            ["ui.x629"] = ("Стрічка (скотч):", "Tape:", "Taśma:"),
            ["ui.x630"] = ("Ступінь складності поковки:", "Forging complexity grade:", "Stopień złożoności odkuwki:"),
            ["ui.x631"] = ("Ступінь точності поверхні:", "Surface accuracy grade:", "Stopień dokładności powierzchni:"),
            ["ui.x632"] = ("Сумарний припуск max: — мкм", "Total allowance max: — µm", "Całkowity naddatek max: — µm"),
            ["ui.x633"] = ("Сумарний припуск min: — мкм", "Total allowance min: — µm", "Całkowity naddatek min: — µm"),
            ["ui.x634"] = ("Схема розміщення:", "Placement pattern:", "Układ rozmieszczenia:"),
            ["ui.x635"] = ("Таблиця цехових матриць (V × S):", "Shop V-Die Chart (V × S):", "Tabela matryc warsztatowych (V × S):"),
            ["ui.x636"] = ("Таврове (Т1/Т3) — ребра, полиці", "T-Joint (T1/T3) — ribs, flanges", "Teowe (T1/T3) — żebra, półki"),
            ["ui.x637"] = ("Текст для кошторису / цеху:", "Shop / Estimate Summary:", "Tekst dla kosztorysu / warsztatu:"),
            ["ui.x638"] = ("Технологічний процес лиття", "Casting Process", "Proces odlewania"),
            ["ui.x639"] = ("Тип анкера / дюбеля:", "Anchor / plug type:", "Typ kotwy / kołka:"),
            ["ui.x640"] = ("Тип деталі / технологія:", "Part type / process:", "Typ części / technologia:"),
            ["ui.x641"] = ("Тип обробки:", "Hole type:", "Typ pogłębienia:"),
            ["ui.x642"] = ("Тип профілю:", "Profile type:", "Typ profilu:"),
            ["ui.x643"] = ("Тип різьби:", "Thread group:", "Typ gwintu:"),
            ["ui.x644"] = ("Тип сплаву", "Alloy Type", "Typ stopu"),
            ["ui.x645"] = ("Товстий метал ≥ 4 мм", "Thick metal ≥ 4 mm", "Gruby metal ≥ 4 mm"),
            ["ui.x646"] = ("Товщина", "Thickness", "Grubość"),
            ["ui.x647"] = ("Товщина дверей, мм:", "Door thickness, mm:", "Grubość drzwi, mm:"),
            ["ui.x648"] = ("Товщина деталі / стінки t, мм:", "Part / wall thickness t, mm:", "Grubość detalu / ścianki t, mm:"),
            ["ui.x649"] = ("Товщина корпусу, мм:", "Body thickness, mm:", "Grubość korpusu, mm:"),
            ["ui.x650"] = ("Товщина листа (S або T), мм:", "Sheet thickness (S or T), mm:", "Grubość blachy (S lub T), mm:"),
            ["ui.x651"] = ("Товщина листа S (мм):", "Sheet thickness S (mm):", "Grubość blachy S (mm):"),
            ["ui.x652"] = ("Товщина п'ятки / деталі t, мм:", "Baseplate / fixture thickness t, mm:", "Grubość podstawy / detalu t, mm:"),
            ["ui.x653"] = ("Товщина скла", "Glass thickness", "Grubość szyby"),
            ["ui.x654"] = ("Товщина стінки / листа S (мм):", "Wall / sheet thickness S (mm):", "Grubość ścianki / blachy S (mm):"),
            ["ui.x655"] = ("Тонкий метал 0.8–1.5 мм", "Thin sheet 0.8–1.5 mm", "Cienka blacha 0.8–1.5 mm"),
            ["ui.x656"] = ("Торцеве (С1) — відбортовка / торець", "Edge Joint (S1) — flanged edge", "Brzegowe (S1) — wywinięcie / krawędź"),
            ["ui.x657"] = ("Точність:", "Accuracy:", "Dokładność:"),
            ["ui.x658"] = ("Труба кругла (ØD × S, довжина L)", "Round Pipe (ØD × S, length L)", "Rura okrągła (ØD × S, dł. L)"),
            ["ui.x659"] = ("Труба профільна (A × B × S, довжина L)", "Box Tube (A × B × S, length L)", "Profil zamknięty (A × B × S, dł. L)"),
            ["ui.x660"] = ("Трубна циліндрична G (BSP)", "Pipe parallel G (BSP)", "Rurowy walcowy G (BSP)"),
            ["ui.x661"] = ("Усі кроки проходять без колізій і в межах преса.", "All steps clear without collisions and within press limits.", "Wszystkie kroki bez kolizji i w limitach prasy."),
            ["ui.x662"] = ("Усі різьби", "All threads", "Wszystkie gwinty"),
            ["ui.x663"] = ("Уточнення проміжних даних (опційно)", "Intermediate overrides (optional)", "Korekta danych pośrednich (opcjonalnie)"),
            ["ui.x664"] = ("Уточнення:", "Sub-type:", "Doprecyzowanie:"),
            ["ui.x665"] = ("Ухили: —", "Draft angles: —", "Pochylenia: —"),
            ["ui.x666"] = ("Файл (.SLDDRW / .PDF)", "File (.SLDDRW / .PDF)", "Plik (.SLDDRW / .PDF)"),
            ["ui.x667"] = ("Фактичний результат верстата:", "Actual press brake result:", "Rzeczywisty wynik maszyny:"),
            ["ui.x668"] = ("Фарбування листа з 2-х сторін (порошкова покраска)", "Paint sheet on both sides (powder coating)", "Malowanie blachy dwustronne (proszkowe)"),
            ["ui.x669"] = ("Формат", "Paper", "Format"),
            ["ui.x670"] = ("Формула дверей: W_blank = W_чистове + 2×Полка - 2×BD", "Door formula: W_blank = W_finished + 2×Flange - 2×BD", "Wzór drzwi: W_blank = W_gotowe + 2×Półka - 2×BD"),
            ["ui.x671"] = ("Характер", "Fit Type", "Charakter"),
            ["ui.x672"] = ("Хімічний анкер (шпилька)", "Chemical anchor (threaded stud)", "Kotwa chemiczna (szpilka)"),
            ["ui.x673"] = ("Хрестове / Двостороннє (Т8) — обидві сторони", "Cruciform / Double-sided (T8)", "Krzyżowe / Dwustronne (T8)"),
            ["ui.x674"] = ("Це довгий паз паралельно лінії згину (вищі вимоги)", "Long slot parallel to bend line (stricter limit)", "Długi otwór podłużny równoległy do gięcia (ostrzejszy wymóg)"),
            ["ui.x675"] = ("Цековка (циліндрична під DIN 912)", "Counterbore (cylindrical DIN 912)", "Pogłębienie walcowe (DIN 912)"),
            ["ui.x676"] = ("Ціна 1 т відходів, грн:", "Scrap price per ton:", "Cena 1 t złomu:"),
            ["ui.x677"] = ("Ціна 1 т заготовки, грн:", "Blank price per ton:", "Cena 1 t półfabrykatu:"),
            ["ui.x678"] = ("Шаблон:", "Preset:", "Szablon:"),
            ["ui.x679"] = ("Ширина", "Width", "Szerokość"),
            ["ui.x680"] = ("Ширина (W):", "Width (W):", "Szerokość (W):"),
            ["ui.x681"] = ("Ширина (Ш), мм:", "Width (W), mm:", "Szerokość (W), mm:"),
            ["ui.x682"] = ("Ширина W (змінна / D1@…):", "Width W (variable / D1@…):", "Szerokość W (zmienna / D1@…):"),
            ["ui.x683"] = ("Ширина W (мм):", "Width W (mm):", "Szerokość W (mm):"),
            ["ui.x684"] = ("Ширина корпусу лічильника", "Meter body width", "Szerokość korpusu licznika"),
            ["ui.x685"] = ("Ширина ручая (V), мм:", "Die V-opening (V), mm:", "Szerokość rowka (V), mm:"),
            ["ui.x686"] = ("Ширина ручая матриці V (мм):", "Die V-opening (mm):", "Szerokość rowka matrycy V (mm):"),
            ["ui.x687"] = ("Ширина силового каналу, мм:", "Power channel width, mm:", "Szerokość kanału siłowego, mm:"),
            ["ui.x688"] = ("Ширина скла", "Glass width", "Szerokość szyby"),
            ["ui.x689"] = ("Ширина стояка, мм:", "Riser width, mm:", "Szerokość pionu, mm:"),
            ["ui.x690"] = ("Шлях до .SLDPRT", ".SLDPRT Path", "Ścieżka do .SLDPRT"),
            ["ui.x691"] = ("Штучний час, хв:", "Cycle time, min:", "Czas jedn., min:"),
            ["ui.x692"] = ("Штучний час: —", "Cycle time: —", "Czas jednostkowy: —"),
            ["ui.x693"] = ("Що вимірюємо:", "What are we measuring:", "Co mierzymy:"),
            ["ui.x694"] = ("Я наміряв VS Має бути", "Measured vs. Nominal", "Zmierzono vs. Powinno być"),
            ["ui.x695"] = ("Я наміряв, мм:", "Measured value, mm:", "Zmierzona wartość, mm:"),
            ["ui.x696"] = ("🎄 Ялинка (декор для лазера)", "🎄 Pine Tree (laser decor)", "🎄 Choinka (dekor laserowy)"),
            ["ui.x697"] = ("🎨 AI DXF Studio — вставляйте код ezdxf від ШІ (Python не потрібен!)", "🎨 AI DXF Studio — paste AI ezdxf code (No Python needed!)", "🎨 AI DXF Studio — wklej kod ezdxf od AI (bez Pythona!)"),
            ["ui.x698"] = ("🎯 Координати ЧПУ", "🎯 CNC Coordinates", "🎯 Współrzędne CNC"),
            ["ui.x699"] = ("🎯 Перелік отворів під лазер / пробивку", "🎯 Laser / Punch Cutout List", "🎯 Lista otworów pod laser / wykrawarkę"),
            ["ui.x700"] = ("🎯 Центр (100%)", "🎯 Center (100%)", "🎯 Wyśrodkuj (100%)"),
            ["ui.x701"] = ("🎯 Швидкі посадки ISO 286", "🎯 Quick ISO 286 Fits", "🎯 Szybkie pasowania ISO 286"),
            ["ui.x702"] = ("🏛 Профіль стовпчиків:", "🏛 Post profile:", "🏛 Profil słupków:"),
            ["ui.x703"] = ("🏭 База матриць (постійна, редагована):", "🏭 V-Die Library (persistent, editable):", "🏭 Baza matryc (stała, edytowalna):"),
            ["ui.x704"] = ("🏭 Верстат та оснастка (постійна база)", "🏭 Machine & Tooling (Persistent Library)", "🏭 Maszyna i narzędzia (stała baza)"),
            ["ui.x705"] = ("🏭 Заводська таблиця", "🏭 Factory Chart", "🏭 Tabela fabryczna"),
            ["ui.x706"] = ("🐟 Короп (силует, сплайни)", "🐟 Carp (silhouette, splines)", "🐟 Karp (sylwetka, splajny)"),
            ["ui.x707"] = ("💾 Експорт DXF", "💾 Export DXF", "💾 Eksport DXF"),
            ["ui.x708"] = ("💾 Зберегти схему (PNG)…", "💾 Save Diagram (PNG)…", "💾 Zapisz schemat (PNG)…"),
            ["ui.x709"] = ("💾 Зберегти як .bas…", "💾 Save as .bas…", "💾 Zapisz jako .bas…"),
            ["ui.x710"] = ("💾 У файл TXT…", "💾 Save TXT…", "💾 Do pliku TXT…"),
            ["ui.x711"] = ("📁 Обрати папку(и)…", "📁 Browse Folder(s)…", "📁 Wybierz folder(y)…"),
            ["ui.x712"] = ("📁 Обрати папку…", "📁 Browse Folder…", "📁 Wybierz folder…"),
            ["ui.x713"] = ("📁 Підпапка DXF", "📁 DXF Subfolder", "📁 Podfolder DXF"),
            ["ui.x714"] = ("📂 Відкрити DXF…", "📂 Open DXF…", "📂 Otwórz DXF…"),
            ["ui.x715"] = ("📄 Обрати файли .SLDPRT…", "📄 Browse .SLDPRT Files…", "📄 Wybierz pliki .SLDPRT…"),
            ["ui.x716"] = ("📄 Товщина листового металу", "📄 Sheet metal thickness", "📄 Grubość arkusza blachy"),
            ["ui.x717"] = ("📊 Зведений розрахунок для всього проекту…", "📊 Full Project Summary…", "📊 Zestawienie dla całego projektu…"),
            ["ui.x718"] = ("📊 Результати розрахунку", "📊 Calculation Results", "📊 Wyniki obliczeń"),
            ["ui.x719"] = ("📊 Таблиця SolidWorks", "📊 SolidWorks Table", "📊 Tabela SolidWorks"),
            ["ui.x720"] = ("📊 Таблиця розрахунку", "📊 Calculation Table", "📊 Tabela obliczeń"),
            ["ui.x721"] = ("📋 Вставити і побудувати", "📋 Paste & Build", "📋 Wklej i zbuduj"),
            ["ui.x722"] = ("📋 Детальний звіт по кроках:", "📋 Step-by-Step Report:", "📋 Szczegółowy raport kroków:"),
            ["ui.x723"] = ("📋 Копіювати VBA-код", "📋 Copy VBA Code", "📋 Kopiuj kod VBA"),
            ["ui.x724"] = ("📋 Копіювати згин", "📋 Copy Bend", "📋 Kopiuj gięcie"),
            ["ui.x725"] = ("📋 Копіювати обраний виріз", "📋 Copy Selected Cutout", "📋 Kopiuj wybrane wycięcie"),
            ["ui.x726"] = ("📋 Копіювати обраний рядок", "📋 Copy Selected Row", "📋 Kopiuj wybrany wiersz"),
            ["ui.x727"] = ("📋 Копіювати розміри для SolidWorks", "📋 Copy Sizes for SolidWorks", "📋 Kopiuj wymiary dla SolidWorks"),
            ["ui.x728"] = ("📋 Копіювати розрахунок", "📋 Copy Calculation", "📋 Kopiuj obliczenia"),
            ["ui.x729"] = ("📋 Копіювати специфікацію", "📋 Copy BOM", "📋 Kopiuj specyfikację"),
            ["ui.x730"] = ("📋 Копіювати шифр", "📋 Copy Code", "📋 Kopiuj oznaczenie"),
            ["ui.x731"] = ("📋 Промпт для ШІ", "📋 Prompt for AI", "📋 Prompt dla AI"),
            ["ui.x732"] = ("📋 Розрахунок та параметри згину", "📋 Bend Calculation & Results", "📋 Obliczenia i parametry gięcia"),
            ["ui.x733"] = ("📋 Специфікація та координати ЧПУ", "📋 BOM & CNC Coordinates", "📋 Specyfikacja i współrzędne CNC"),
            ["ui.x734"] = ("📋 Специфікація та розкрій профілю", "📋 BOM & Profile Cut List", "📋 Specyfikacja i rozkrój profili"),
            ["ui.x735"] = ("📋 Специфікація та розрахунок", "📋 BOM & Calculation", "📋 Specyfikacja i obliczenia"),
            ["ui.x736"] = ("📏 Відступи від країв дверцят:", "📏 Margins From Door Edges:", "📏 Marginesy od krawędzi drzwi:"),
            ["ui.x737"] = ("📏 Крок заповнення: —", "📏 Infill pitch: —", "📏 Rozstaw wypełnienia: —"),
            ["ui.x738"] = ("📏 Листовий метал (двері 0.8 мм, K-фактор)", "📏 Sheet Metal (Door 0.8 mm, K-Factor)", "📏 Arkusz blachy (drzwi 0.8 mm, K-Factor)"),
            ["ui.x739"] = ("📏 Листовий метал та згинання (K-фактор)", "📏 Sheet Metal & Bending (K-Factor)", "📏 Blacha i gięcie (K-Factor)"),
            ["ui.x740"] = ("📏 Мін. відстань від отвору до лінії згину", "📏 Min. Hole-to-Bend-Line Distance", "📏 Min. odległość otworu od linii gięcia"),
            ["ui.x741"] = ("📏 Норми та діапазон катетів", "📏 Standards & Leg Range", "📏 Normy i zakres katetów"),
            ["ui.x742"] = ("📏 Розрахунок K-фактора згинання", "📏 Sheet Metal K-Factor Calculator", "📏 Kalkulator współczynnika K gięcia"),
            ["ui.x743"] = ("📏 Смуга / Планка (по довжині)", "📏 Strip / Bar (linear)", "📏 Listwa / Płaskownik (liniowo)"),
            ["ui.x744"] = ("📐 2D-схема фасаду шафи", "📐 2D Cabinet Front Diagram", "📐 Schemat 2D frontu szafy"),
            ["ui.x745"] = ("📐 З активної в SW", "📐 Active in SW", "📐 Z aktywnego w SW"),
            ["ui.x746"] = ("📐 Зазори між віконцями в сітці:", "📐 Gaps Between Windows:", "📐 Odstępy między okienkami:"),
            ["ui.x747"] = ("📐 Креслення фасаду шафи управління", "📐 Control Cabinet Front Elevation", "📐 Rysunek frontu szafy sterowniczej"),
            ["ui.x748"] = ("📐 Листовий метал (розгортка заготовок)", "📐 Sheet Metal (Flat Blanks)", "📐 Blacha (rozwinięcia formatek)"),
            ["ui.x749"] = ("📐 Параметри згинання", "📐 Bending Parameters", "📐 Parametry gięcia"),
            ["ui.x750"] = ("📐 Переріз деталі та послідовність згинів", "📐 Part Cross-Section & Bend Sequence", "📐 Przekrój detalu i kolejność gięć"),
            ["ui.x751"] = ("📐 Перетин зони згину", "📐 Bend Zone Cross-Section", "📐 Przekrój strefy gięcia"),
            ["ui.x752"] = ("📐 Розгортка заготовки полотна", "📐 Door Blank Flat Pattern", "📐 Rozwinięcie blachy drzwi"),
            ["ui.x753"] = ("📐 Розміри елементів (лічильник, отвір, скло)", "📐 Element Sizes (Meter, Cutout, Glass)", "📐 Wymiary elementów (licznik, otwór, szyba)"),
            ["ui.x754"] = ("📐 Розрахунок розгортки заготовок", "📐 Flat Blank Length Calculation", "📐 Obliczanie rozwinięcia formatek"),
            ["ui.x755"] = ("📐 Схема полів припусків і допусків", "📐 Allowance & Tolerance Diagram", "📐 Schemat pól naddatków i tolerancji"),
            ["ui.x756"] = ("📜 VBA-макрос (.bas)", "📜 VBA Macro (.bas)", "📜 Makro VBA (.bas)"),
            ["ui.x757"] = ("📥 DXF матриці…", "📥 Die DXF…", "📥 DXF matrycy…"),
            ["ui.x758"] = ("📥 DXF пуансона…", "📥 Punch DXF…", "📥 DXF stempla…"),
            ["ui.x759"] = ("📥 Застосувати обрану заводську матрицю", "📥 Apply Selected Die", "📥 Zastosuj wybraną matrycę"),
            ["ui.x760"] = ("📥 Імпорт DXF", "📥 Import DXF", "📥 Import DXF"),
            ["ui.x761"] = ("📦 Перемістити в _Unused_Backup (безпечно)", "📦 Move to _Unused_Backup (safe)", "📦 Przenieś do _Unused_Backup (bezpiecznie)"),
            ["ui.x762"] = ("📦 Разом на партію (7 шаф):", "📦 Batch total (7 cabinets):", "📦 Razem na partię (7 szaf):"),
            ["ui.x763"] = ("🔄 Показати всі", "🔄 Show All", "🔄 Pokaż wszystkie"),
            ["ui.x764"] = ("🔌 Кабельні вводи та типові вирізи шаф", "🔌 Cable Glands & Standard Cabinet Cutouts", "🔌 Dławnice kablowe i wycięcia szaf"),
            ["ui.x765"] = ("🔒 Завіси та замки (одні дверцята)", "🔒 Hinges & Locks (Single Door)", "🔒 Zawiasy i zamki (jedne drzwi)"),
            ["ui.x766"] = ("🔒 Замки для кожної дверки («яка буде»)", "🔒 Per-Door Locks", "🔒 Zamki dla każdych drzwi"),
            ["ui.x767"] = ("🔒 Замки та фурнітура («яка буде»)", "🔒 Locks & Hardware", "🔒 Zamki i okucia"),
            ["ui.x768"] = ("🔗 Зв'язок з нішами / проектом", "🔗 Link to Niches / Project", "🔗 Powiązanie z niszami / projektem"),
            ["ui.x769"] = ("🔗 Зв'язок з поточною шафою", "🔗 Link to Active Cabinet", "🔗 Powiązanie z bieżącą szafą"),
            ["ui.x770"] = ("🔗 Прив'язка до проекту (розміри ніш)", "🔗 Link to Project (Niche Sizes)", "🔗 Powiązanie z projektem (wymiary nisz)"),
            ["ui.x771"] = ("🔩 Порада шарніру: —", "🔩 Hinge tip: —", "🔩 Wskazówka zawiasu: —"),
            ["ui.x772"] = ("🔩 Різьба (зовнішня болт / внутрішня отвір)", "🔩 Thread (external bolt / internal hole)", "🔩 Gwint (zewn. śruba / wewn. otwór)"),
            ["ui.x773"] = ("🔩 Різьби (M, G, PG) + Бонки / PEM", "🔩 Threads (M, G, PG) + Rivet Nuts / PEM", "🔩 Gwinty (M, G, PG) + Nitonakrętki / PEM"),
            ["ui.x774"] = ("🔬 За виміряним зразком", "🔬 From Test Bend", "🔬 Z próbki pomiarowej"),
            ["ui.x775"] = ("🗑 Видалити назавжди з диска", "🗑 Delete permanently from disk", "🗑 Usuń trwale z dysku"),
            ["ui.x776"] = ("🗑 Прибрати", "🗑 Remove", "🗑 Usuń"),
            ["ui.x777"] = ("🚪 Калькулятор воріт", "🚪 Gate Calculator", "🚪 Kalkulator bram"),
            ["ui.x778"] = ("🚪 Профіль рами хвіртки:", "🚪 Wicket frame profile:", "🚪 Profil ramy furtki:"),
            ["ui.x779"] = ("🚪 Розміри дверей (чистові заготовки)", "🚪 Finished Door Sizes", "🚪 Wymiary drzwi (gotowe)"),
            ["ui.x780"] = ("🟧 Оранжевий профіль (розкоси/перемички):", "🟧 Brace / cross-bar profile:", "🟧 Profil zastrzałów / poprzeczek:"),
            ["ui.x781"] = ("🪟 Елементи: лічильник, отвір, скло", "🪟 Elements: Meter, Cutout, Glass", "🪟 Elementy: licznik, otwór, szyba"),
            ["ui.x782"] = ("🪟 Розкладка лічильників та зазори", "🪟 Meter Grid Layout & Gaps", "🪟 Układ liczników i odstępy"),

            // ---- Localized C# strings (UK/EN/PL) ----
            ["cs.x0001"] = ("     Точка №{0}: X = {1} мм, Y = {2} мм", "     Point #{0}: X = {1} mm, Y = {2} mm", "     Punkt nr {0}: X = {1} mm, Y = {2} mm"),
            ["cs.x0002"] = ("    BBox: {0} мм", "    BBox: {0} mm", "    BBox: {0} mm"),
            ["cs.x0003"] = ("   - Тип замка: {0} ({1} шт.)", "   - Lock type: {0} ({1} pcs)", "   - Typ zamka: {0} ({1} szt.)"),
            ["cs.x0004"] = ("   - Тип замка: {0} ({1} шт., відступ від краю {2} мм)", "   - Lock type: {0} ({1} pcs, edge offset {2} mm)", "   - Typ zamka: {0} ({1} szt., odstęp od krawędzi {2} mm)"),
            ["cs.x0005"] = ("   {0} ({1}, Y={2} мм): X/Z = [{3}] мм ({4} шт)", "   {0} ({1}, Y={2} mm): X/Z = [{3}] mm ({4} pcs)", "   {0} ({1}, Y={2} mm): X/Z = [{3}] mm ({4} szt.)"),
            ["cs.x0006"] = ("   {0}: Y = {1} мм", "   {0}: Y = {1} mm", "   {0}: Y = {1} mm"),
            ["cs.x0007"] = ("   {0}: Y = {1} мм, Z = {2} мм (h = {3} мм)", "   {0}: Y = {1} mm, Z = {2} mm (h = {3} mm)", "   {0}: Y = {1} mm, Z = {2} mm (h = {3} mm)"),
            ["cs.x0008"] = ("   |  Шпилька #{0} | {1} | {2} | Ø3.5 мм", "   |  Stud #{0}    | {1} | {2} | Ø3.5 mm", "   |  Szpilka #{0} | {1} | {2} | Ø3.5 mm"),
            ["cs.x0009"] = ("  - Замок №{0}: X = {1} мм, Y = {2} мм", "  - Lock #{0}: X = {1} mm, Y = {2} mm", "  - Zamek nr {0}: X = {1} mm, Y = {2} mm"),
            ["cs.x0010"] = ("  - Кнопка №{0}: центр X={1} мм, Y={2} мм", "  - Button #{0}: center X={1} mm, Y={2} mm", "  - Przycisk nr {0}: środek X={1} mm, Y={2} mm"),
            ["cs.x0011"] = ("  - Прилад №{0}: лівий верхній кут X={1} мм, Y={2} мм (центр X={3}, Y={4})", "  - Instrument #{0}: top-left corner X={1} mm, Y={2} mm (center X={3}, Y={4})", "  - Miernik nr {0}: lewy górny róg X={1} mm, Y={2} mm (środek X={3}, Y={4})"),
            ["cs.x0012"] = ("  4) Flat BBox: {0} × {1} × {2} мм | BendState={3}", "  4) Flat BBox: {0} × {1} × {2} mm | BendState={3}", "  4) Flat BBox: {0} × {1} × {2} mm | BendState={3}"),
            ["cs.x0013"] = ("  => {0} мм  ({1} м)", "  => {0} mm  ({1} m)", "  => {0} mm  ({1} m)"),
            ["cs.x0014"] = ("  V   |  Ri  | B_min|  Зусилля згинання P (т/м) залежно від товщини листа S (мм)         | Примітка  ", "  V   |  Ri  | B_min|  Bending force P (t/m) vs sheet thickness S (mm)                   | Note      ", "  V   |  Ri  | B_min|  Siła gięcia P (t/m) w zależności od grubości blachy S (mm)        | Uwaga     "),
            ["cs.x0015"] = ("  d₁={0} | da₁={1} | df₁={2} мм", "  d₁={0} | da₁={1} | df₁={2} mm", "  d₁={0} | da₁={1} | df₁={2} mm"),
            ["cs.x0016"] = ("  d₂={0} | da₂={1} | df₂={2} мм", "  d₂={0} | da₂={1} | df₂={2} mm", "  d₂={0} | da₂={1} | df₂={2} mm"),
            ["cs.x0017"] = ("  Спільна нормаль: W₁ = {0} мм (через k₁ = {1} зуб.)", "  Base tangent length: W₁ = {0} mm (over k₁ = {1} teeth)", "  Pomiar przez zęby: W₁ = {0} mm (przez k₁ = {1} zęb.)"),
            ["cs.x0018"] = ("  Спільна нормаль: W₂ = {0} мм (через k₂ = {1} зуб.)", "  Base tangent length: W₂ = {0} mm (over k₂ = {1} teeth)", "  Pomiar przez zęby: W₂ = {0} mm (przez k₂ = {1} zęb.)"),
            ["cs.x0019"] = ("  • {0}: {1} × {2} мм × {3} шт ({4} м²)", "  • {0}: {1} × {2} mm × {3} pcs ({4} m²)", "  • {0}: {1} × {2} mm × {3} szt. ({4} m²)"),
            ["cs.x0020"] = ("  ⚠️ УВАГА: {0}", "  ⚠️ WARNING: {0}", "  ⚠️ UWAGA: {0}"),
            ["cs.x0021"] = ("  ⚠️ УВАГА: Сітка перевищує межі дверцят на {0} мм по ширині та {1} мм по висоті!", "  ⚠️ WARNING: Grid exceeds door bounds by {0} mm in width and {1} mm in height!", "  ⚠️ UWAGA: Siatka przekracza wymiary drzwi o {0} mm na szerokość i {1} mm na wysokość!"),
            ["cs.x0022"] = (" (+{0}г)", " (+{0}g)", " (+{0}g)"),
            ["cs.x0023"] = (" ({0} × {1} × {2} мм, партія: {3} шт)", " ({0} × {1} × {2} mm, batch: {3} pcs)", " ({0} × {1} × {2} mm, partia: {3} szt.)"),
            ["cs.x0024"] = (" ({0}г)", " ({0}g)", " ({0}g)"),
            ["cs.x0025"] = (" (кут {0}°, лист {1} мм, K = {2})", " (angle {0}°, sheet {1} mm, K = {2})", " (kąt {0}°, blacha {1} mm, K = {2})"),
            ["cs.x0026"] = (" (мм) | (мм) | (мм) | 1.0 | 1.2 | 1.5 | 1.8 | 2.0 | 2.5 | 3.0 | 3.5 | 4.0 | 5.0 | 6.0 |           ", " (mm) | (mm) | (mm) | 1.0 | 1.2 | 1.5 | 1.8 | 2.0 | 2.5 | 3.0 | 3.5 | 4.0 | 5.0 | 6.0 |           ", " (mm) | (mm) | (mm) | 1.0 | 1.2 | 1.5 | 1.8 | 2.0 | 2.5 | 3.0 | 3.5 | 4.0 | 5.0 | 6.0 |           "),
            ["cs.x0027"] = (" +{0}г", " +{0}g", " +{0}g"),
            ["cs.x0028"] = (" | Відсутні на диску: {0}", " | Missing on disk: {0}", " | Brak na dysku: {0}"),
            ["cs.x0029"] = (" | заповн. {0} м", " | infill {0} m", " | wypełn. {0} m"),
            ["cs.x0030"] = (" База відліку (X=0, Y=0): лівий верхній кут чистового полотна дверей", " Datum (X=0, Y=0): top-left corner of finished door panel", " Baza odniesienia (X=0, Y=0): lewy górny róg gotowego płata drzwi"),
            ["cs.x0031"] = (" ЗАВОДСЬКА ТАБЛИЦЯ ЗГИНАННЯ (МАТРИЦІ М.686.85, М.690.85, М.598.80 | ПУАНСОН R0.8)", " FACTORY BENDING TABLE (DIES M.686.85, M.690.85, M.598.80 | PUNCH R0.8)", " FABRYCZNA TABELA GIĘCIA (MATRYCE M.686.85, M.690.85, M.598.80 | STEMPEL R0.8)"),
            ["cs.x0032"] = (" ЗВЕДЕНА ВІДОМІСТЬ МАТЕРІАЛІВ НА ПАРТІЮ ({0} ШАФ)", " BATCH BILL OF MATERIALS ({0} CABINETS)", " ZBIORCZE ZESTAWIENIE MATERIAŁÓW NA PARTIĘ ({0} SZAF)"),
            ["cs.x0033"] = (" ЗВЕДЕНИЙ РОЗРАХУНОК ПОВЕРХОВИХ ШАФ ДЛЯ ВСЬОГО ПРОЕКТУ", " PROJECT-WIDE FLOOR CABINET SUMMARY", " ZBIORCZE OBLICZENIE SZAF PIĘTROWYCH DLA CAŁEGO PROJEKTU"),
            ["cs.x0034"] = (" ПАРАМЕТРИ ЗГИНАННЯ ДЕТАЛІ (ДЛЯ ЧПУ ТА ТЕХНОЛОГА)", " PART BENDING PARAMETERS (FOR CNC & PROCESS ENGINEER)", " PARAMETRY GIĘCIA DETALU (DLA CNC I TECHNOLOGA)"),
            ["cs.x0035"] = (" ПАРТІЯ: {0} ОДНАКОВИХ ШАФ УПРАВЛІННЯ", " BATCH: {0} IDENTICAL CONTROL CABINETS", " PARTIA: {0} IDENTYCZNYCH SZAF STEROWNICZYCH"),
            ["cs.x0036"] = (" РАЗОМ НА ВСІЙ ОБ'ЄКТ (БУДИНОК / СЕКЦІЇ)", " SITE TOTAL (BUILDING / SECTIONS)", " RAZEM NA CAŁY OBIEKT (BUDYNEK / SEKCJE)"),
            ["cs.x0037"] = (" РОЗРАХУНОК ЗВАРНИХ КАТЕТІВ ТА МАТЕРІАЛІВ", " WELD LEG SIZE & CONSUMABLES CALCULATION", " OBLICZENIA BOKÓW SPOIN I MATERIAŁÓW SPAWALNICZYCH"),
            ["cs.x0038"] = (" СПЕЦИФІКАЦІЯ: ШАФА ПОВЕРХОВА (ОБЛІК ТА КОМУТАЦІЯ)", " SPECIFICATION: FLOOR DISTRIBUTION CABINET (METERING & SWITCHING)", " SPECYFIKACJA: SZAFA PIĘTROWA (POMIAR I ROZDZIAŁ)"),
            ["cs.x0039"] = (" СПЕЦИФІКАЦІЯ: ШАФА УПРАВЛІННЯ (ШУ / ПАНЕЛЬ АВТОМАТИКИ)", " SPECIFICATION: CONTROL CABINET (AUTOMATION PANEL)", " SPECYFIKACJA: SZAFA STEROWNICZA (PANEL AUTOMATYKI)"),
            ["cs.x0040"] = (" ТАБЛИЦЯ КООРДИНАТ ДЛЯ ЛАЗЕРНОГО РОЗКРОЮ / ПРОБИВАННЯ (ЧПУ)", " COORDINATE TABLE FOR LASER CUTTING / CNC PUNCHING", " TABELA WSPÓŁRZĘDNYCH DO CIĘCIA LASEROWEGO / WYKRAWANIA (CNC)"),
            ["cs.x0041"] = (" мм)!", " mm)!", " mm)!"),
            ["cs.x0042"] = ("({0} см | {1} м)", "({0} cm | {1} m)", "({0} cm | {1} m)"),
            ["cs.x0043"] = ("(не збережено)", "(unsaved)", "(niezapisane)"),
            ["cs.x0044"] = ("+{0} мм", "+{0} mm", "+{0} mm"),
            ["cs.x0045"] = ("+{0}% (+{1} мм)", "+{0}% (+{1} mm)", "+{0}% (+{1} mm)"),
            ["cs.x0046"] = ("0.5 – 3 мм", "0.5 – 3 mm", "0.5 – 3 mm"),
            ["cs.x0047"] = ("06B-1 (ПР-9.525 / 3/8\")", "06B-1 (PR-9.525 / 3/8\")", "06B-1 (PR-9.525 / 3/8\")"),
            ["cs.x0048"] = ("08B-1 (ПР-12.7 / 1/2\")", "08B-1 (PR-12.7 / 1/2\")", "08B-1 (PR-12.7 / 1/2\")"),
            ["cs.x0049"] = ("1 колонка (вертикально)", "1 column (vertical)", "1 kolumna (pionowo)"),
            ["cs.x0050"] = ("1. Верхні дверцята (автоматика): {0} × {1} мм", "1. Upper door (breakers/automation): {0} × {1} mm", "1. Drzwi górne (automatyka): {0} × {1} mm"),
            ["cs.x0051"] = ("1. Граничні відхилення зварної конструкції згідно з ISO 13920-B.\n2. Зварні шви зачистити врівень з основним металом (Ra 6.3).", "1. General tolerances for welded structures per ISO 13920-B.\n2. Grind welds flush with parent metal (Ra 6.3).", "1. Tolerancje ogólne konstrukcji spawanej wg ISO 13920-B.\n2. Spoiny zeszlifować na równo z materiałem rodzimym (Ra 6.3)."),
            ["cs.x0052"] = ("1. Клас розмірної точності: {0}\n", "1. Dimensional accuracy class: {0}\n", "1. Klasa dokładności wymiarowej: {0}\n"),
            ["cs.x0053"] = ("1. Кріпильні отвори під болти — по 12–13 квалітету (H12/H13), притупити кромки 0.5×45°.", "1. Bolt clearance holes to IT12–13 (H12/H13), break edges 0.5×45°.", "1. Otwory montażowe pod śruby w klasie IT12–13 (H12/H13), stępić krawędzie 0.5×45°."),
            ["cs.x0054"] = ("1. Неуказані граничні відхилення розмірів: H14, h14, ±IT14/2 (ISO 2768-mK).\n2. Неуказана шорсткість поверхонь: Ra 6.3.", "1. Unspecified dimensional tolerances: H14, h14, ±IT14/2 (ISO 2768-mK).\n2. Unspecified surface roughness: Ra 6.3.", "1. Nietolerowane odchyłki wymiarów: H14, h14, ±IT14/2 (ISO 2768-mK).\n2. Nieoznaczona chropowatość powierzchni: Ra 6.3."),
            ["cs.x0055"] = ("1. Неуказані граничні відхилення розмірів: ISO 2768-c (гнуття ±0.5 мм, лазер ±0.2 мм).\n2. Торці різу та поверхні — без додаткової мехобробки.", "1. Unspecified dimensional tolerances: ISO 2768-c (bending ±0.5 mm, laser ±0.2 mm).\n2. Cut edges and surfaces — no additional machining.", "1. Nietolerowane odchyłki wymiarów: ISO 2768-c (gięcie ±0.5 mm, laser ±0.2 mm).\n2. Krawędzie cięcia i powierzchnie — bez dodatkowej obróbki mechanicznej."),
            ["cs.x0056"] = ("1. Неуказані граничні відхилення розмірів: ISO 2768-fH.\n2. Неуказана шорсткість поверхонь: Ra 3.2 (для посадок Ra 0.8–1.6).", "1. Unspecified dimensional tolerances: ISO 2768-fH.\n2. Unspecified surface roughness: Ra 3.2 (Ra 0.8–1.6 for fits).", "1. Nietolerowane odchyłki wymiarów: ISO 2768-fH.\n2. Nieoznaczona chropowatość powierzchni: Ra 3.2 (dla pasowań Ra 0.8–1.6)."),
            ["cs.x0057"] = ("1. Отвори під вимірювальні прилади 91×91 мм:", "1. Measuring instrument cutouts 91×91 mm:", "1. Otwory pod przyrządy pomiarowe 91×91 mm:"),
            ["cs.x0058"] = ("1. Посадкові шийки під підшипники: вал k6 (Ra 0.8), корпус H7 (Ra 1.6).\n2. Торці упорних буртиків: Ra 1.6, биття ≤ 0.02 мм.", "1. Bearing seats: shaft k6 (Ra 0.8), housing H7 (Ra 1.6).\n2. Shoulder faces: Ra 1.6, runout ≤ 0.02 mm.", "1. Czopy pod łożyska: wał k6 (Ra 0.8), oprawa H7 (Ra 1.6).\n2. Czoła progów oporowych: Ra 1.6, bicie ≤ 0.02 mm."),
            ["cs.x0059"] = ("1. Рухоме з'єднання (вісь/втулка): отвір H7 (Ra 1.6), вал g6 (Ra 0.8).", "1. Running fit (pin/bushing): hole H7 (Ra 1.6), shaft g6 (Ra 0.8).", "1. Połączenie ruchowe (sworzeń/tuleja): otwór H7 (Ra 1.6), wał g6 (Ra 0.8)."),
            ["cs.x0060"] = ("1.27 (20 нит/\")", "1.27 (20 TPI)", "1.27 (20 zw./cal)"),
            ["cs.x0061"] = ("1.41 (18 нит/\")", "1.41 (18 TPI)", "1.41 (18 zw./cal)"),
            ["cs.x0062"] = ("1.588 (16 нит/\")", "1.588 (16 TPI)", "1.588 (16 zw./cal)"),
            ["cs.x0063"] = ("10B-1 (ПР-15.875 / 5/8\")", "10B-1 (PR-15.875 / 5/8\")", "10B-1 (PR-15.875 / 5/8\")"),
            ["cs.x0064"] = ("11 нит/\" (2.309)", "11 TPI (2.309)", "11 zw./cal (2.309)"),
            ["cs.x0065"] = ("110 мм", "110 mm", "110 mm"),
            ["cs.x0066"] = ("12.5 (ввід)", "12.5 (gland)", "12.5 (dławnica)"),
            ["cs.x0067"] = ("125–131 мм", "125–131 mm", "125–131 mm"),
            ["cs.x0068"] = ("125–150 мм між рядами", "125–150 mm between rows", "125–150 mm między rzędami"),
            ["cs.x0069"] = ("12B-1 (ПР-19.05 / 3/4\")", "12B-1 (PR-19.05 / 3/4\")", "12B-1 (PR-19.05 / 3/4\")"),
            ["cs.x0070"] = ("14 нит/\" (1.814)", "14 TPI (1.814)", "14 zw./cal (1.814)"),
            ["cs.x0071"] = ("150 мм", "150 mm", "150 mm"),
            ["cs.x0072"] = ("16.5 (ввід)", "16.5 (gland)", "16.5 (dławnica)"),
            ["cs.x0073"] = ("16B-1 (ПР-25.4 / 1\")", "16B-1 (PR-25.4 / 1\")", "16B-1 (PR-25.4 / 1\")"),
            ["cs.x0074"] = ("19 нит/\" (1.337)", "19 TPI (1.337)", "19 zw./cal (1.337)"),
            ["cs.x0075"] = ("2 колонки", "2 columns", "2 kolumny"),
            ["cs.x0076"] = ("2. Дверцята обліку (лічильники): {0} × {1} мм", "2. Metering door (meters): {0} × {1} mm", "2. Drzwi pomiarowe (liczniki): {0} × {1} mm"),
            ["cs.x0077"] = ("2. Отвори під кнопки/лампи Ø22.5 мм:", "2. Pushbutton/indicator holes Ø22.5 mm:", "2. Otwory pod przyciski/lampki Ø22.5 mm:"),
            ["cs.x0078"] = ("2. Ступінь короблення: {0}\n", "2. Warpage grade: {0}\n", "2. Stopień paczenia: {0}\n"),
            ["cs.x0079"] = ("20.5 (ввід)", "20.5 (gland)", "20.5 (dławnica)"),
            ["cs.x0080"] = ("20B-1 (ПР-31.75 / 1-1/4\")", "20B-1 (PR-31.75 / 1-1/4\")", "20B-1 (PR-31.75 / 1-1/4\")"),
            ["cs.x0081"] = ("21 мм", "21 mm", "21 mm"),
            ["cs.x0082"] = ("22 мм", "22 mm", "22 mm"),
            ["cs.x0083"] = ("24B-1 (ПР-38.1 / 1-1/2\")", "24B-1 (PR-38.1 / 1-1/2\")", "24B-1 (PR-38.1 / 1-1/2\")"),
            ["cs.x0084"] = ("25 мм", "25 mm", "25 mm"),
            ["cs.x0085"] = ("25.5 (ввід)", "25.5 (gland)", "25.5 (dławnica)"),
            ["cs.x0086"] = ("26 мм", "26 mm", "26 mm"),
            ["cs.x0087"] = ("28 нит/\" (0.907)", "28 TPI (0.907)", "28 zw./cal (0.907)"),
            ["cs.x0088"] = ("29 мм", "29 mm", "29 mm"),
            ["cs.x0089"] = ("3 колонки", "3 columns", "3 kolumny"),
            ["cs.x0090"] = ("3. Отвори під замки (стандартні круглі з лисками під кулачок):", "3. Lock cutouts (standard double-D cam lock):", "3. Otwory pod zamki (standardowe okrągłe ze ścięciami pod krzywkę):"),
            ["cs.x0091"] = ("3. Ступінь точності поверхні: {0}\n", "3. Surface accuracy grade: {0}\n", "3. Stopień dokładności powierzchni: {0}\n"),
            ["cs.x0092"] = ("30 мм", "30 mm", "30 mm"),
            ["cs.x0093"] = ("32 мм", "32 mm", "32 mm"),
            ["cs.x0094"] = ("35 мм", "35 mm", "35 mm"),
            ["cs.x0095"] = ("36 мм", "36 mm", "36 mm"),
            ["cs.x0096"] = ("4 колонки", "4 columns", "4 kolumny"),
            ["cs.x0097"] = ("4 кутові отвори Ø3.5 мм під шпильки (за потреби)", "4 corner holes Ø3.5 mm for studs (if needed)", "4 narożne otwory Ø3.5 mm pod szpilki (opcjonalnie)"),
            ["cs.x0098"] = ("4. Клас точності маси: {0}\n", "4. Mass accuracy class: {0}\n", "4. Klasa dokładności masy: {0}\n"),
            ["cs.x0099"] = ("40–45 мм", "40–45 mm", "40–45 mm"),
            ["cs.x0100"] = ("42 мм", "42 mm", "42 mm"),
            ["cs.x0101"] = ("44 мм", "44 mm", "44 mm"),
            ["cs.x0102"] = ("45×45 мм", "45×45 mm", "45×45 mm"),
            ["cs.x0103"] = ("5 колонок", "5 columns", "5 kolumn"),
            ["cs.x0104"] = ("5. Ряд припусків на обробку: {0}\n", "5. Machining allowance series: {0}\n", "5. Szereg naddatków na obróbkę: {0}\n"),
            ["cs.x0105"] = ("52 мм", "52 mm", "52 mm"),
            ["cs.x0106"] = ("54 мм", "54 mm", "54 mm"),
            ["cs.x0107"] = ("6. Допуск форми та розташування: {0} мм\n", "6. Form and position tolerance: {0} mm\n", "6. Tolerancja kształtu i położenia: {0} mm\n"),
            ["cs.x0108"] = ("64 мм", "64 mm", "64 mm"),
            ["cs.x0109"] = ("65 мм", "65 mm", "65 mm"),
            ["cs.x0110"] = ("68×68 мм", "68×68 mm", "68×68 mm"),
            ["cs.x0111"] = ("7. Допуск розміру виливка: ±{0} мм (повний {1} мм)\n", "7. Casting dimensional tolerance: ±{0} mm (total {1} mm)\n", "7. Tolerancja wymiaru odlewu: ±{0} mm (całkowita {1} mm)\n"),
            ["cs.x0112"] = ("78 мм", "78 mm", "78 mm"),
            ["cs.x0113"] = ("90 мм", "90 mm", "90 mm"),
            ["cs.x0114"] = ("90° / угли", "90° / corners", "90° / narożniki"),
            ["cs.x0115"] = ("91×91 мм (+0.5 / +1.0)", "91×91 mm (+0.5 / +1.0)", "91×91 mm (+0.5 / +1.0)"),
            ["cs.x0116"] = ("95 мм", "95 mm", "95 mm"),
            ["cs.x0117"] = ("> 1000 – 2000 мм", "> 1000 – 2000 mm", "> 1000 – 2000 mm"),
            ["cs.x0118"] = ("> 120 – 400 мм", "> 120 – 400 mm", "> 120 – 400 mm"),
            ["cs.x0119"] = ("> 2000 – 4000 мм", "> 2000 – 4000 mm", "> 2000 – 4000 mm"),
            ["cs.x0120"] = ("> 3 – 6 мм", "> 3 – 6 mm", "> 3 – 6 mm"),
            ["cs.x0121"] = ("> 30 – 120 мм", "> 30 – 120 mm", "> 30 – 120 mm"),
            ["cs.x0122"] = ("> 400 – 1000 мм", "> 400 – 1000 mm", "> 400 – 1000 mm"),
            ["cs.x0123"] = ("> 6 – 30 мм", "> 6 – 30 mm", "> 6 – 30 mm"),
            ["cs.x0124"] = ("A (мм):", "A (mm):", "A (mm):"),
            ["cs.x0125"] = ("B (мм):", "B (mm):", "B (mm):"),
            ["cs.x0126"] = ("BA = (π/2)·(R + K·T) = {0} мм   |   BD = 2·(R + T) - BA = {1} мм", "BA = (π/2)·(R + K·T) = {0} mm   |   BD = 2·(R + T) - BA = {1} mm", "BA = (π/2)·(R + K·T) = {0} mm   |   BD = 2·(R + T) - BA = {1} mm"),
            ["cs.x0127"] = ("Bent (Зігнута)", "Bent", "Bent (Zgięta)"),
            ["cs.x0128"] = ("C = {0} мм", "C = {0} mm", "C = {0} mm"),
            ["cs.x0129"] = ("DIN EN 20273 ({0} ряд)", "DIN EN 20273 ({0} series)", "DIN EN 20273 (szereg {0})"),
            ["cs.x0130"] = ("DIN-рейка TH35-7.5 / TH35-15", "DIN rail TH35-7.5 / TH35-15", "Szyna DIN TH35-7.5 / TH35-15"),
            ["cs.x0131"] = ("DIN-рейки", "DIN rails", "Szyny DIN"),
            ["cs.x0132"] = ("Flattened (Розгорнута)", "Flattened", "Flattened (Rozwinięta)"),
            ["cs.x0133"] = ("H (мм)", "H (mm)", "H (mm)"),
            ["cs.x0134"] = ("H = {0} мм", "H = {0} mm", "H = {0} mm"),
            ["cs.x0135"] = ("H стіни = {0}", "Wall H = {0}", "H ściany = {0}"),
            ["cs.x0136"] = ("H12 / H13 (вільний отвір)", "H12 / H13 (clearance hole)", "H12 / H13 (otwór przelotowy)"),
            ["cs.x0137"] = ("H7/g6 або H8/f7", "H7/g6 or H8/f7", "H7/g6 lub H8/f7"),
            ["cs.x0138"] = ("ISO 2768-cL (лазер ±0.2, згин ±0.5)", "ISO 2768-cL (laser ±0.2, bend ±0.5)", "ISO 2768-cL (laser ±0.2, gięcie ±0.5)"),
            ["cs.x0139"] = ("L (внутрішній край)  = {0} мм  ({1} м)", "L (inner edge)       = {0} mm  ({1} m)", "L (krawędź wewn.)    = {0} mm  ({1} m)"),
            ["cs.x0140"] = ("L (зовнішній контур) = {0} мм  ({1} м)", "L (outer contour)    = {0} mm  ({1} m)", "L (obrys zewnętrzny) = {0} mm  ({1} m)"),
            ["cs.x0141"] = ("L (середня лінія)    = {0} мм  ({1} м)", "L (centerline)       = {0} mm  ({1} m)", "L (linia środkowa)   = {0} mm  ({1} m)"),
            ["cs.x0142"] = ("L = {0} мм", "L = {0} mm", "L = {0} mm"),
            ["cs.x0143"] = ("L до замовлення ({0}):", "Order length L ({0}):", "Długość do zamówienia L ({0}):"),
            ["cs.x0144"] = ("L сер = {0} мм", "L mid = {0} mm", "L śr = {0} mm"),
            ["cs.x0145"] = ("M1 — Вуглецеві та леговані сталі (C ≤ 0,35%, легуючих елементів ≤ 2%)", "M1 — Carbon & alloy steels (C ≤ 0.35%, alloying elements ≤ 2%)", "M1 — Stale węglowe i stopowe (C ≤ 0,35%, pierwiastków stopowych ≤ 2%)"),
            ["cs.x0146"] = ("M10 (крок 1.5)", "M10 (pitch 1.5)", "M10 (skok 1.5)"),
            ["cs.x0147"] = ("M12 (крок 1.75)", "M12 (pitch 1.75)", "M12 (skok 1.75)"),
            ["cs.x0148"] = ("M12×1.5 (кабель Ø3–6.5 мм)", "M12×1.5 (cable Ø3–6.5 mm)", "M12×1.5 (kabel Ø3–6.5 mm)"),
            ["cs.x0149"] = ("M14 (крок 2.0)", "M14 (pitch 2.0)", "M14 (skok 2.0)"),
            ["cs.x0150"] = ("M16 (крок 2.0)", "M16 (pitch 2.0)", "M16 (skok 2.0)"),
            ["cs.x0151"] = ("M16×1.5 (кабель Ø4–8 мм)", "M16×1.5 (cable Ø4–8 mm)", "M16×1.5 (kabel Ø4–8 mm)"),
            ["cs.x0152"] = ("M18 (крок 2.5)", "M18 (pitch 2.5)", "M18 (skok 2.5)"),
            ["cs.x0153"] = ("M2 — Вуглецеві та леговані сталі (C > 0,35% або легуючих елементів > 2%)", "M2 — Carbon & alloy steels (C > 0.35% or alloying elements > 2%)", "M2 — Stale węglowe i stopowe (C > 0,35% lub pierwiastków stopowych > 2%)"),
            ["cs.x0154"] = ("M20 (крок 2.5)", "M20 (pitch 2.5)", "M20 (skok 2.5)"),
            ["cs.x0155"] = ("M20×1.5 (кабель Ø6–12 мм)", "M20×1.5 (cable Ø6–12 mm)", "M20×1.5 (kabel Ø6–12 mm)"),
            ["cs.x0156"] = ("M24 (крок 3.0)", "M24 (pitch 3.0)", "M24 (skok 3.0)"),
            ["cs.x0157"] = ("M25×1.5 (кабель Ø11–17 мм)", "M25×1.5 (cable Ø11–17 mm)", "M25×1.5 (kabel Ø11–17 mm)"),
            ["cs.x0158"] = ("M27 (крок 3.0)", "M27 (pitch 3.0)", "M27 (skok 3.0)"),
            ["cs.x0159"] = ("M3 — Високолеговані, корозійностійкі та жароміцні сталі", "M3 — High-alloy, corrosion-resistant & heat-resistant steels", "M3 — Stale wysokostopowe, odporne na korozję i żarowytrzymałe"),
            ["cs.x0160"] = ("M30 (крок 3.5)", "M30 (pitch 3.5)", "M30 (skok 3.5)"),
            ["cs.x0161"] = ("M32×1.5 (кабель Ø15–21 мм)", "M32×1.5 (cable Ø15–21 mm)", "M32×1.5 (kabel Ø15–21 mm)"),
            ["cs.x0162"] = ("M36 (крок 4.0)", "M36 (pitch 4.0)", "M36 (skok 4.0)"),
            ["cs.x0163"] = ("M4 (крок 0.7)", "M4 (pitch 0.7)", "M4 (skok 0.7)"),
            ["cs.x0164"] = ("M40×1.5 (кабель Ø19–28 мм)", "M40×1.5 (cable Ø19–28 mm)", "M40×1.5 (kabel Ø19–28 mm)"),
            ["cs.x0165"] = ("M5 (крок 0.8)", "M5 (pitch 0.8)", "M5 (skok 0.8)"),
            ["cs.x0166"] = ("M50×1.5 (кабель Ø27–38 мм)", "M50×1.5 (cable Ø27–38 mm)", "M50×1.5 (kabel Ø27–38 mm)"),
            ["cs.x0167"] = ("M6 (крок 1.0)", "M6 (pitch 1.0)", "M6 (skok 1.0)"),
            ["cs.x0168"] = ("M63×1.5 (кабель Ø34–44 мм)", "M63×1.5 (cable Ø34–44 mm)", "M63×1.5 (kabel Ø34–44 mm)"),
            ["cs.x0169"] = ("M8 (крок 1.25)", "M8 (pitch 1.25)", "M8 (skok 1.25)"),
            ["cs.x0170"] = ("PCD: {0} мм | Хорда: {1} мм", "PCD: {0} mm | Chord: {1} mm", "PCD: {0} mm | Cięciwa: {1} mm"),
            ["cs.x0171"] = ("PDF А4 Альбомна", "PDF A4 Landscape", "PDF A4 Poziomo"),
            ["cs.x0172"] = ("PDF файл не знайдено.", "PDF file not found.", "Nie znaleziono pliku PDF."),
            ["cs.x0173"] = ("PDF файл не містить сторінок або не вдалося його відкрити.", "PDF file has no pages or could not be opened.", "Plik PDF nie zawiera stron lub nie udało się go otworzyć."),
            ["cs.x0174"] = ("PG 11 (кабель Ø5–10 мм)", "PG 11 (cable Ø5–10 mm)", "PG 11 (kabel Ø5–10 mm)"),
            ["cs.x0175"] = ("PG 13.5 (кабель Ø6–12 мм)", "PG 13.5 (cable Ø6–12 mm)", "PG 13.5 (kabel Ø6–12 mm)"),
            ["cs.x0176"] = ("PG 16 (кабель Ø10–14 мм)", "PG 16 (cable Ø10–14 mm)", "PG 16 (kabel Ø10–14 mm)"),
            ["cs.x0177"] = ("PG 21 (кабель Ø13–18 мм)", "PG 21 (cable Ø13–18 mm)", "PG 21 (kabel Ø13–18 mm)"),
            ["cs.x0178"] = ("PG 29 (кабель Ø18–25 мм)", "PG 29 (cable Ø18–25 mm)", "PG 29 (kabel Ø18–25 mm)"),
            ["cs.x0179"] = ("PG 36 (кабель Ø22–32 мм)", "PG 36 (cable Ø22–32 mm)", "PG 36 (kabel Ø22–32 mm)"),
            ["cs.x0180"] = ("PG 48 (кабель Ø34–44 мм)", "PG 48 (cable Ø34–44 mm)", "PG 48 (kabel Ø34–44 mm)"),
            ["cs.x0181"] = ("PG 7 (кабель Ø3–6.5 мм)", "PG 7 (cable Ø3–6.5 mm)", "PG 7 (kabel Ø3–6.5 mm)"),
            ["cs.x0182"] = ("PG 9 (кабель Ø4–8 мм)", "PG 9 (cable Ø4–8 mm)", "PG 9 (kabel Ø4–8 mm)"),
            ["cs.x0183"] = ("Ra 12.5 (шви під фарбування Ra 6.3)", "Ra 12.5 (welds for painting Ra 6.3)", "Ra 12.5 (spoiny pod malowanie Ra 6.3)"),
            ["cs.x0184"] = ("Ra 6.3 (або Ra 3.2)", "Ra 6.3 (or Ra 3.2)", "Ra 6.3 (lub Ra 3.2)"),
            ["cs.x0185"] = ("Ra від 1,6 до 10 мкм", "Ra 1.6 to 10 µm", "Ra od 1,6 do 10 µm"),
            ["cs.x0186"] = ("Ra від 10 до 12,5 мкм", "Ra 10 to 12.5 µm", "Ra od 10 do 12,5 µm"),
            ["cs.x0187"] = ("Ra ≤ 1,25 мкм", "Ra ≤ 1.25 µm", "Ra ≤ 1,25 µm"),
            ["cs.x0188"] = ("Roll (Рулон)", "Roll", "Roll (Rola)"),
            ["cs.x0189"] = ("Rz 40 / без обробки", "Rz 40 / as-cut", "Rz 40 / bez obróbki"),
            ["cs.x0190"] = ("Rі = {0} мм", "Ri = {0} mm", "Ri = {0} mm"),
            ["cs.x0191"] = ("S1 = {0} мм", "S1 = {0} mm", "S1 = {0} mm"),
            ["cs.x0192"] = ("S2 = {0} мм", "S2 = {0} mm", "S2 = {0} mm"),
            ["cs.x0193"] = ("SLDWORKS.exe не знайдено на цьому ПК.", "SLDWORKS.exe not found on this PC.", "Nie znaleziono SLDWORKS.exe na tym komputerze."),
            ["cs.x0194"] = ("SaveAs3 PDF помилка (код {0}).", "SaveAs3 PDF error (code {0}).", "Błąd SaveAs3 PDF (kod {0})."),
            ["cs.x0195"] = ("Sheet / Лоток", "Sheet / Tray", "Arkusz / Podajnik"),
            ["cs.x0196"] = ("SolidWorks Assembly (*.sldasm)|*.sldasm|Усі файли (*.*)|*.*", "SolidWorks Assembly (*.sldasm)|*.sldasm|All files (*.*)|*.*", "Złożenie SolidWorks (*.sldasm)|*.sldasm|Wszystkie pliki (*.*)|*.*"),
            ["cs.x0197"] = ("SolidWorks Part (*.sldprt)|*.sldprt|Усі файли (*.*)|*.*", "SolidWorks Part (*.sldprt)|*.sldprt|All files (*.*)|*.*", "Część SolidWorks (*.sldprt)|*.sldprt|Wszystkie pliki (*.*)|*.*"),
            ["cs.x0198"] = ("SolidWorks не встановлено або не зареєстровано в системі (ProgID: SldWorks.Application). Ви можете скористатися вкладкою «VBA-макрос (.bas)».", "SolidWorks is not installed or registered in the system (ProgID: SldWorks.Application). You can use the \"VBA Macro (.bas)\" tab instead.", "SolidWorks nie jest zainstalowany lub zarejestrowany w systemie (ProgID: SldWorks.Application). Możesz użyć zakładki „Makro VBA (.bas)”."),
            ["cs.x0199"] = ("SolidWorks не запущено (або запущено з правами адміністратора, тоді запустіть ToolArmory також від імені адміністратора).", "SolidWorks is not running (or is running as Administrator — if so, run ToolArmory as Administrator too).", "SolidWorks nie jest uruchomiony (lub działa jako administrator — wówczas uruchom ToolArmory również jako administrator)."),
            ["cs.x0200"] = ("T = {0} мм", "T = {0} mm", "T = {0} mm"),
            ["cs.x0201"] = ("V = {0} мм", "V = {0} mm", "V = {0} mm"),
            ["cs.x0202"] = ("V = {0} мм (Rі = {1} мм, B_min = {2} мм)", "V = {0} mm (Ri = {1} mm, B_min = {2} mm)", "V = {0} mm (Ri = {1} mm, B_min = {2} mm)"),
            ["cs.x0203"] = ("V = {0} мм (Rі = {1} мм, B_min = {2} мм) — {3}", "V = {0} mm (Ri = {1} mm, B_min = {2} mm) — {3}", "V = {0} mm (Ri = {1} mm, B_min = {2} mm) — {3}"),
            ["cs.x0204"] = ("VBA Module (*.bas)|*.bas|Усі файли (*.*)|*.*", "VBA Module (*.bas)|*.bas|All files (*.*)|*.*", "Moduł VBA (*.bas)|*.bas|Wszystkie pliki (*.*)|*.*"),
            ["cs.x0205"] = ("VBA-код макросу скопійовано в буфер обміну.", "VBA macro code copied to clipboard.", "Kod makra VBA skopiowano do schowka."),
            ["cs.x0206"] = ("W (k={0}) = {1} мм | Фаска: {2}×45° (або {3}×45°) | ст. точн. 8-B", "W (k={0}) = {1} mm | Chamfer: {2}×45° (or {3}×45°) | acc. grade 8-B", "W (k={0}) = {1} mm | Faza: {2}×45° (lub {3}×45°) | kl. dokł. 8-B"),
            ["cs.x0207"] = ("W (мм)", "W (mm)", "W (mm)"),
            ["cs.x0208"] = ("[1] z₁={0}: d={1}, da={2}..{3}, df={4} мм", "[1] z₁={0}: d={1}, da={2}..{3}, df={4} mm", "[1] z₁={0}: d={1}, da={2}..{3}, df={4} mm"),
            ["cs.x0209"] = ("[1] Колесо z₁={0}, x₁={1}:", "[1] Gear z₁={0}, x₁={1}:", "[1] Koło z₁={0}, x₁={1}:"),
            ["cs.x0210"] = ("[2] z₂={0}: d={1}, da={2}..{3}, df={4} мм", "[2] z₂={0}: d={1}, da={2}..{3}, df={4} mm", "[2] z₂={0}: d={1}, da={2}..{3}, df={4} mm"),
            ["cs.x0211"] = ("[2] Колесо z₂={0}, x₂={1}:", "[2] Gear z₂={0}, x₂={1}:", "[2] Koło z₂={0}, x₂={1}:"),
            ["cs.x0212"] = ("[Колесо 2] z₂={0}; x₂={1}; d₂={2}; da₂={3}; df₂={4}; W₂(k={5})={6} мм", "[Gear 2] z₂={0}; x₂={1}; d₂={2}; da₂={3}; df₂={4}; W₂(k={5})={6} mm", "[Koło 2] z₂={0}; x₂={1}; d₂={2}; da₂={3}; df₂={4}; W₂(k={5})={6} mm"),
            ["cs.x0213"] = ("a = {0} мм", "a = {0} mm", "a = {0} mm"),
            ["cs.x0214"] = ("d = {0} | da = {1} | df = {2} мм", "d = {0} | da = {1} | df = {2} mm", "d = {0} | da = {1} | df = {2} mm"),
            ["cs.x0215"] = ("d_max ({0}) = {1} мм", "d_max ({0}) = {1} mm", "d_max ({0}) = {1} mm"),
            ["cs.x0216"] = ("d_min ({0}) = {1} мм", "d_min ({0}) = {1} mm", "d_min ({0}) = {1} mm"),
            ["cs.x0217"] = ("h={0} × b={1} мм ({2} сх.)", "h={0} × b={1} mm ({2} st.)", "h={0} × b={1} mm ({2} st.)"),
            ["cs.x0218"] = ("import ezdxf\nimport math\n\ndoc = ezdxf.new('R2010')\nmsp = doc.modelspace()\n\n# Декоративна ялинка для лазерної різки (мм)\npts = [\n    (-12, 0), (-12, 25),\n    (-75, 25), (-32, 75),\n    (-62, 75), (-22, 125),\n    (-45, 125), (0, 185),\n    (45, 125), (22, 125),\n    (62, 75), (32, 75),\n    (75, 25), (12, 25),\n    (12, 0)\n]\nmsp.add_lwpolyline(pts, close=True, dxfattribs={'color': 3})\n\n# Декоративні отвори-кульки\nballs = [(-25, 45, 6), (20, 52, 7), (-15, 95, 5), (18, 102, 5.5), (0, 145, 5)]\nfor bx, by, br in balls:\n    msp.add_circle((bx, by), br, dxfattribs={'color': 2})\n\n# Отвір під підвіс на верхівці\nmsp.add_circle((0, 173), 3.0, dxfattribs={'color': 1})\ndoc.saveas('yalynka.dxf')", "import ezdxf\nimport math\n\ndoc = ezdxf.new('R2010')\nmsp = doc.modelspace()\n\n# Decorative Christmas tree for laser cutting (mm)\npts = [\n    (-12, 0), (-12, 25),\n    (-75, 25), (-32, 75),\n    (-62, 75), (-22, 125),\n    (-45, 125), (0, 185),\n    (45, 125), (22, 125),\n    (62, 75), (32, 75),\n    (75, 25), (12, 25),\n    (12, 0)\n]\nmsp.add_lwpolyline(pts, close=True, dxfattribs={'color': 3})\n\n# Decorative ornament holes\nballs = [(-25, 45, 6), (20, 52, 7), (-15, 95, 5), (18, 102, 5.5), (0, 145, 5)]\nfor bx, by, br in balls:\n    msp.add_circle((bx, by), br, dxfattribs={'color': 2})\n\n# Top hanging hole\nmsp.add_circle((0, 173), 3.0, dxfattribs={'color': 1})\ndoc.saveas('tree.dxf')", "import ezdxf\nimport math\n\ndoc = ezdxf.new('R2010')\nmsp = doc.modelspace()\n\n# Dekoracyjna choinka do cięcia laserowego (mm)\npts = [\n    (-12, 0), (-12, 25),\n    (-75, 25), (-32, 75),\n    (-62, 75), (-22, 125),\n    (-45, 125), (0, 185),\n    (45, 125), (22, 125),\n    (62, 75), (32, 75),\n    (75, 25), (12, 25),\n    (12, 0)\n]\nmsp.add_lwpolyline(pts, close=True, dxfattribs={'color': 3})\n\n# Dekoracyjne otwory-bombki\nballs = [(-25, 45, 6), (20, 52, 7), (-15, 95, 5), (18, 102, 5.5), (0, 145, 5)]\nfor bx, by, br in balls:\n    msp.add_circle((bx, by), br, dxfattribs={'color': 2})\n\n# Otwór do zawieszenia na czubku\nmsp.add_circle((0, 173), 3.0, dxfattribs={'color': 1})\ndoc.saveas('choinka.dxf')"),
            ["cs.x0219"] = ("import ezdxf\nimport math\n\ndoc = ezdxf.new('R2010')\nmsp = doc.modelspace()\n\n# Кронштейн 160x90 мм з 4 отворами Ø8.5 та центральним вирізом Ø40\nW, H = 160, 90\nmsp.add_lwpolyline([(0, 0), (W, 0), (W, H), (0, H)], close=True, dxfattribs={'color': 7})\nmsp.add_circle((W / 2, H / 2), 20.0, dxfattribs={'color': 4})\n\nfor x in [18, W - 18]:\n    for y in [18, H - 18]:\n        msp.add_circle((x, y), 4.25, dxfattribs={'color': 1})\n\ndoc.saveas('bracket.dxf')", "import ezdxf\nimport math\n\ndoc = ezdxf.new('R2010')\nmsp = doc.modelspace()\n\n# Bracket 160x90 mm with 4 Ø8.5 holes and Ø40 center cutout\nW, H = 160, 90\nmsp.add_lwpolyline([(0, 0), (W, 0), (W, H), (0, H)], close=True, dxfattribs={'color': 7})\nmsp.add_circle((W / 2, H / 2), 20.0, dxfattribs={'color': 4})\n\nfor x in [18, W - 18]:\n    for y in [18, H - 18]:\n        msp.add_circle((x, y), 4.25, dxfattribs={'color': 1})\n\ndoc.saveas('bracket.dxf')", "import ezdxf\nimport math\n\ndoc = ezdxf.new('R2010')\nmsp = doc.modelspace()\n\n# Wspornik 160x90 mm z 4 otworami Ø8.5 i centralnym wycięciem Ø40\nW, H = 160, 90\nmsp.add_lwpolyline([(0, 0), (W, 0), (W, H), (0, H)], close=True, dxfattribs={'color': 7})\nmsp.add_circle((W / 2, H / 2), 20.0, dxfattribs={'color': 4})\n\nfor x in [18, W - 18]:\n    for y in [18, H - 18]:\n        msp.add_circle((x, y), 4.25, dxfattribs={'color': 1})\n\ndoc.saveas('bracket.dxf')"),
            ["cs.x0220"] = ("import ezdxf\nimport math\n\ndoc = ezdxf.new('R2010')\nmsp = doc.modelspace()\n\n# Органічний силует коропа (сплайни + луска)\ntop_body = [\n    (0, 0), (25, 22), (70, 38), (125, 36), (175, 18), (215, 34), (205, 0)\n]\nbottom_body = [\n    (205, 0), (215, -32), (175, -16), (125, -34), (70, -34), (25, -18), (0, 0)\n]\nmsp.add_spline(top_body, dxfattribs={'color': 4})\nmsp.add_spline(bottom_body, dxfattribs={'color': 4})\n\n# Спинний плавець\nmsp.add_spline([(65, 36), (95, 58), (135, 50), (145, 30)], dxfattribs={'color': 2})\n# Око та зябра\nmsp.add_circle((26, 6), 5.5, dxfattribs={'color': 1})\nmsp.add_arc((38, 0), 22, -55, 55, dxfattribs={'color': 2})\n\n# Декоративна луска дугами\nfor col in range(4):\n    for row in range(-1, 2):\n        cx = 72 + col * 24 + (row % 2) * 8\n        cy = row * 14\n        msp.add_arc((cx, cy), 10, -60, 60, dxfattribs={'color': 3})\n\ndoc.saveas('korop.dxf')", "import ezdxf\nimport math\n\ndoc = ezdxf.new('R2010')\nmsp = doc.modelspace()\n\n# Organic carp silhouette (splines + scales)\ntop_body = [\n    (0, 0), (25, 22), (70, 38), (125, 36), (175, 18), (215, 34), (205, 0)\n]\nbottom_body = [\n    (205, 0), (215, -32), (175, -16), (125, -34), (70, -34), (25, -18), (0, 0)\n]\nmsp.add_spline(top_body, dxfattribs={'color': 4})\nmsp.add_spline(bottom_body, dxfattribs={'color': 4})\n\n# Dorsal fin\nmsp.add_spline([(65, 36), (95, 58), (135, 50), (145, 30)], dxfattribs={'color': 2})\n# Eye and gill\nmsp.add_circle((26, 6), 5.5, dxfattribs={'color': 1})\nmsp.add_arc((38, 0), 22, -55, 55, dxfattribs={'color': 2})\n\n# Decorative arc scales\nfor col in range(4):\n    for row in range(-1, 2):\n        cx = 72 + col * 24 + (row % 2) * 8\n        cy = row * 14\n        msp.add_arc((cx, cy), 10, -60, 60, dxfattribs={'color': 3})\n\ndoc.saveas('carp.dxf')", "import ezdxf\nimport math\n\ndoc = ezdxf.new('R2010')\nmsp = doc.modelspace()\n\n# Organiczna sylwetka karpia (splajny + łuski)\ntop_body = [\n    (0, 0), (25, 22), (70, 38), (125, 36), (175, 18), (215, 34), (205, 0)\n]\nbottom_body = [\n    (205, 0), (215, -32), (175, -16), (125, -34), (70, -34), (25, -18), (0, 0)\n]\nmsp.add_spline(top_body, dxfattribs={'color': 4})\nmsp.add_spline(bottom_body, dxfattribs={'color': 4})\n\n# Płetwa grzbietowa\nmsp.add_spline([(65, 36), (95, 58), (135, 50), (145, 30)], dxfattribs={'color': 2})\n# Oko i skrzela\nmsp.add_circle((26, 6), 5.5, dxfattribs={'color': 1})\nmsp.add_arc((38, 0), 22, -55, 55, dxfattribs={'color': 2})\n\n# Dekoracyjne łuski z łuków\nfor col in range(4):\n    for row in range(-1, 2):\n        cx = 72 + col * 24 + (row % 2) * 8\n        cy = row * 14\n        msp.add_arc((cx, cy), 10, -60, 60, dxfattribs={'color': 3})\n\ndoc.saveas('karp.dxf')"),
            ["cs.x0221"] = ("k = {0} мм", "k = {0} mm", "k = {0} mm"),
            ["cs.x0222"] = ("m = {0} мм | z = {1} | α = 20° | x = {2}", "m = {0} mm | z = {1} | α = 20° | x = {2}", "m = {0} mm | z = {1} | α = 20° | x = {2}"),
            ["cs.x0223"] = ("t (мм)", "t (mm)", "t (mm)"),
            ["cs.x0224"] = ("t = {0} мм (від вн. радіуса)", "t = {0} mm (from inner radius)", "t = {0} mm (od promienia wewn.)"),
            ["cs.x0225"] = ("{0}  (2h+b = {1} мм, α = {2}°)", "{0}  (2h+b = {1} mm, α = {2}°)", "{0}  (2h+b = {1} mm, α = {2}°)"),
            ["cs.x0226"] = ("{0}  (Rm={1}, Re={2} МПа)", "{0}  (Rm={1}, Re={2} MPa)", "{0}  (Rm={1}, Re={2} MPa)"),
            ["cs.x0227"] = ("{0}  •  Клас {1}  (ключ S{2}, As = {3} мм²)", "{0}  •  Class {1}  (wrench S{2}, As = {3} mm²)", "{0}  •  Klasa {1}  (klucz S{2}, As = {3} mm²)"),
            ["cs.x0228"] = ("{0} (R{1}, {2}°, H={3} мм)", "{0} (R{1}, {2}°, H={3} mm)", "{0} (R{1}, {2}°, H={3} mm)"),
            ["cs.x0229"] = ("{0} ({1} т / {2} мм)", "{0} ({1} t / {2} mm)", "{0} ({1} t / {2} mm)"),
            ["cs.x0230"] = ("{0} ({1}) | Зовн. Ø = {2} мм | Крок = {3} | ", "{0} ({1}) | Major Ø = {2} mm | Pitch = {3} | ", "{0} ({1}) | Śr. zewn. Ø = {2} mm | Skok = {3} | "),
            ["cs.x0231"] = ("{0} (повна {1}) × {2}", "{0} (total {1}) × {2}", "{0} (całk. {1}) × {2}"),
            ["cs.x0232"] = ("{0} / {1} кг", "{0} / {1} kg", "{0} / {1} kg"),
            ["cs.x0233"] = ("{0} | {1} | {2} | {3} | {4} шт", "{0} | {1} | {2} | {3} | {4} pcs", "{0} | {1} | {2} | {3} | {4} szt."),
            ["cs.x0234"] = ("{0} | {1} | {2} | {3} шт", "{0} | {1} | {2} | {3} pcs", "{0} | {1} | {2} | {3} szt."),
            ["cs.x0235"] = ("{0} | Кнопка/лампа | {1} | {2} | Ø{3} (паз {4}×{5})", "{0} | Button/lamp | {1} | {2} | Ø{3} (notch {4}×{5})", "{0} | Przycisk/l. | {1} | {2} | Ø{3} (wyc. {4}×{5})"),
            ["cs.x0236"] = ("{0} | Прямокутний | {1} | {2} | {3} × {4} мм", "{0} | Rectangular | {1} | {2} | {3} × {4} mm", "{0} | Prostokątny | {1} | {2} | {3} × {4} mm"),
            ["cs.x0237"] = ("{0} × {1} × {2} мм", "{0} × {1} × {2} mm", "{0} × {1} × {2} mm"),
            ["cs.x0238"] = ("{0} × {1} мм", "{0} × {1} mm", "{0} × {1} mm"),
            ["cs.x0239"] = ("{0} × {1} мм  |  {2}: {3}{4}", "{0} × {1} mm  |  {2}: {3}{4}", "{0} × {1} mm  |  {2}: {3}{4}"),
            ["cs.x0240"] = ("{0} КБ", "{0} KB", "{0} KB"),
            ["cs.x0241"] = ("{0} МБ", "{0} MB", "{0} MB"),
            ["cs.x0242"] = ("{0} діаг. ({1} мм, {2}°)", "{0} diag. ({1} mm, {2}°)", "{0} przek. ({1} mm, {2}°)"),
            ["cs.x0243"] = ("{0} замки, {1} завіси", "{0} locks, {1} hinges", "{0} zamki, {1} zawiasy"),
            ["cs.x0244"] = ("{0} кН", "{0} kN", "{0} kN"),
            ["cs.x0245"] = ("{0} кН ({1} кг)", "{0} kN ({1} kg)", "{0} kN ({1} kg)"),
            ["cs.x0246"] = ("{0} кг", "{0} kg", "{0} kg"),
            ["cs.x0247"] = ("{0} м²", "{0} m²", "{0} m²"),
            ["cs.x0248"] = ("{0} м² ({1}×{2} мм)", "{0} m² ({1}×{2} mm)", "{0} m² ({1}×{2} mm)"),
            ["cs.x0249"] = ("{0} мм", "{0} mm", "{0} mm"),
            ["cs.x0250"] = ("{0} мм (+цинк ~{1} мм)", "{0} mm (+zinc ~{1} mm)", "{0} mm (+cynk ~{1} mm)"),
            ["cs.x0251"] = ("{0} мм ({1} мкм)", "{0} mm ({1} µm)", "{0} mm ({1} µm)"),
            ["cs.x0252"] = ("{0} мм ({1}°)", "{0} mm ({1}°)", "{0} mm ({1}°)"),
            ["cs.x0253"] = ("{0} пог. м", "{0} lin. m", "{0} mb"),
            ["cs.x0254"] = ("{0} прилад. + {1} кнопок", "{0} instr. + {1} buttons", "{0} miern. + {1} przyc."),
            ["cs.x0255"] = ("{0} рул. (по {1} м)", "{0} rolls ({1} m each)", "{0} rol. (po {1} m)"),
            ["cs.x0256"] = ("{0} секц. по {1} мм", "{0} sect. × {1} mm", "{0} sekc. po {1} mm"),
            ["cs.x0257"] = ("{0} точок обліку", "{0} metering points", "{0} punktów pomiarowych"),
            ["cs.x0258"] = ("{0} шт", "{0} pcs", "{0} szt."),
            ["cs.x0259"] = ("{0}. X = {1} мм | Y/Кут: {2}", "{0}. X = {1} mm | Y/Angle: {2}", "{0}. X = {1} mm | Y/Kąt: {2}"),
            ["cs.x0260"] = ("{0}. Лінійка: {1} мм → Реальний: {2} мм ({3} см) [{4}] {5}", "{0}. Ruler: {1} mm → Actual: {2} mm ({3} cm) [{4}] {5}", "{0}. Linijka: {1} mm → Rzeczywisty: {2} mm ({3} cm) [{4}] {5}"),
            ["cs.x0261"] = ("{0}: {1} × {2} × {3} мм | {4}: {5} мм | t = {6} мм", "{0}: {1} × {2} × {3} mm | {4}: {5} mm | t = {6} mm", "{0}: {1} × {2} × {3} mm | {4}: {5} mm | t = {6} mm"),
            ["cs.x0262"] = ("{0}: {1} × {2} мм | {3}: {4} × {5} мм", "{0}: {1} × {2} mm | {3}: {4} × {5} mm", "{0}: {1} × {2} mm | {3}: {4} × {5} mm"),
            ["cs.x0263"] = ("{0}: виріз {1} (мін. крок {2}) — {3}", "{0}: cutout {1} (min. pitch {2}) — {3}", "{0}: wycięcie {1} (min. rozstaw {2}) — {3}"),
            ["cs.x0264"] = ("{0}_max ({1}) = {2} мкм", "{0}_max ({1}) = {2} µm", "{0}_max ({1}) = {2} µm"),
            ["cs.x0265"] = ("{0}_min ({1}) = {2} мкм", "{0}_min ({1}) = {2} µm", "{0}_min ({1}) = {2} µm"),
            ["cs.x0266"] = ("{0}–{1} Н·м", "{0}–{1} N·m", "{0}–{1} N·m"),
            ["cs.x0267"] = ("±0.05 мм", "±0.05 mm", "±0.05 mm"),
            ["cs.x0268"] = ("±0.10 мм", "±0.10 mm", "±0.10 mm"),
            ["cs.x0269"] = ("±0.15 мм", "±0.15 mm", "±0.15 mm"),
            ["cs.x0270"] = ("±0.20 мм", "±0.20 mm", "±0.20 mm"),
            ["cs.x0271"] = ("±0.30 мм", "±0.30 mm", "±0.30 mm"),
            ["cs.x0272"] = ("±0.5 мм (ISO 13920-B)", "±0.5 mm (ISO 13920-B)", "±0.5 mm (ISO 13920-B)"),
            ["cs.x0273"] = ("±0.50 мм", "±0.50 mm", "±0.50 mm"),
            ["cs.x0274"] = ("±0.8 мм (ISO 13920-B)", "±0.8 mm (ISO 13920-B)", "±0.8 mm (ISO 13920-B)"),
            ["cs.x0275"] = ("±0.80 мм", "±0.80 mm", "±0.80 mm"),
            ["cs.x0276"] = ("±1.2 мм (ISO 13920-B)", "±1.2 mm (ISO 13920-B)", "±1.2 mm (ISO 13920-B)"),
            ["cs.x0277"] = ("±1.20 мм", "±1.20 mm", "±1.20 mm"),
            ["cs.x0278"] = ("±2.0 мм (ISO 13920-B)", "±2.0 mm (ISO 13920-B)", "±2.0 mm (ISO 13920-B)"),
            ["cs.x0279"] = ("±2.00 мм", "±2.00 mm", "±2.00 mm"),
            ["cs.x0280"] = ("±3.0 мм (ISO 13920-B)", "±3.0 mm (ISO 13920-B)", "±3.0 mm (ISO 13920-B)"),
            ["cs.x0281"] = ("±3.00 мм", "±3.00 mm", "±3.00 mm"),
            ["cs.x0282"] = ("±4.0 мм (ISO 13920-B)", "±4.0 mm (ISO 13920-B)", "±4.0 mm (ISO 13920-B)"),
            ["cs.x0283"] = ("±4.00 мм", "±4.00 mm", "±4.00 mm"),
            ["cs.x0284"] = ("Ø116 мм + 4×Ø4.5 (105×105)", "Ø116 mm + 4×Ø4.5 (105×105)", "Ø116 mm + 4×Ø4.5 (105×105)"),
            ["cs.x0285"] = ("Ø12.3 мм", "Ø12.3 mm", "Ø12.3 mm"),
            ["cs.x0286"] = ("Ø12.7 мм", "Ø12.7 mm", "Ø12.7 mm"),
            ["cs.x0287"] = ("Ø15.4 мм", "Ø15.4 mm", "Ø15.4 mm"),
            ["cs.x0288"] = ("Ø16.3 мм", "Ø16.3 mm", "Ø16.3 mm"),
            ["cs.x0289"] = ("Ø18.8 мм", "Ø18.8 mm", "Ø18.8 mm"),
            ["cs.x0290"] = ("Ø19.2 мм з лисками 16.2 мм", "Ø19.2 mm with 16.2 mm flats", "Ø19.2 mm ze ścięciami 16.2 mm"),
            ["cs.x0291"] = ("Ø20.3 мм", "Ø20.3 mm", "Ø20.3 mm"),
            ["cs.x0292"] = ("Ø20.7 мм", "Ø20.7 mm", "Ø20.7 mm"),
            ["cs.x0293"] = ("Ø20–22 мм (шток Ø10–12, L=100 мм)", "Ø20–22 mm (pin Ø10–12, L=100 mm)", "Ø20–22 mm (trzpień Ø10–12, L=100 mm)"),
            ["cs.x0294"] = ("Ø22.5 мм + паз 3.5×24.3", "Ø22.5 mm + keyway 3.5×24.3", "Ø22.5 mm + wpust 3.5×24.3"),
            ["cs.x0295"] = ("Ø22.5 мм з лисками 20.1 мм", "Ø22.5 mm with 20.1 mm flats", "Ø22.5 mm ze ścięciami 20.1 mm"),
            ["cs.x0296"] = ("Ø22.8 мм", "Ø22.8 mm", "Ø22.8 mm"),
            ["cs.x0297"] = ("Ø25.4 мм", "Ø25.4 mm", "Ø25.4 mm"),
            ["cs.x0298"] = ("Ø25–28 мм (шток Ø14, L=120 мм)", "Ø25–28 mm (pin Ø14, L=120 mm)", "Ø25–28 mm (trzpień Ø14, L=120 mm)"),
            ["cs.x0299"] = ("Ø28.6 мм", "Ø28.6 mm", "Ø28.6 mm"),
            ["cs.x0300"] = ("Ø30–32 мм (шток Ø16, L=140 мм)", "Ø30–32 mm (pin Ø16, L=140 mm)", "Ø30–32 mm (trzpień Ø16, L=140 mm)"),
            ["cs.x0301"] = ("Ø32.4 мм", "Ø32.4 mm", "Ø32.4 mm"),
            ["cs.x0302"] = ("Ø36–40 мм (шток Ø20, L=150 мм)", "Ø36–40 mm (pin Ø20, L=150 mm)", "Ø36–40 mm (trzpień Ø20, L=150 mm)"),
            ["cs.x0303"] = ("Ø37.4 мм", "Ø37.4 mm", "Ø37.4 mm"),
            ["cs.x0304"] = ("Ø40.4 мм", "Ø40.4 mm", "Ø40.4 mm"),
            ["cs.x0305"] = ("Ø42–50 мм або 3 завіси на стулку (L=160 мм)", "Ø42–50 mm or 3 hinges per leaf (L=160 mm)", "Ø42–50 mm lub 3 zawiasy na skrzydło (L=160 mm)"),
            ["cs.x0306"] = ("Ø47.5 мм", "Ø47.5 mm", "Ø47.5 mm"),
            ["cs.x0307"] = ("Ø50.5 мм", "Ø50.5 mm", "Ø50.5 mm"),
            ["cs.x0308"] = ("Ø59.8 мм", "Ø59.8 mm", "Ø59.8 mm"),
            ["cs.x0309"] = ("Ø63.5 мм", "Ø63.5 mm", "Ø63.5 mm"),
            ["cs.x0310"] = ("Ø76 мм + 4×Ø4.5 (71.5×71.5)", "Ø76 mm + 4×Ø4.5 (71.5×71.5)", "Ø76 mm + 4×Ø4.5 (71.5×71.5)"),
            ["cs.x0311"] = ("Ø89 мм + 4×Ø4.5 (82.5×82.5)", "Ø89 mm + 4×Ø4.5 (82.5×82.5)", "Ø89 mm + 4×Ø4.5 (82.5×82.5)"),
            ["cs.x0312"] = ("ØD (мм):", "ØD (mm):", "ØD (mm):"),
            ["cs.x0313"] = ("Ø{0} мм", "Ø{0} mm", "Ø{0} mm"),
            ["cs.x0314"] = ("Δ{0}  {1}  (суцільний: Δ{2})", "Δ{0}  {1}  (continuous: Δ{2})", "Δ{0}  {1}  (ciągła: Δ{2})"),
            ["cs.x0315"] = ("α = {0}°  |  Косоур ≈ {1} мм", "α = {0}°  |  Stringer ≈ {1} mm", "α = {0}°  |  Wanga ≈ {1} mm"),
            ["cs.x0316"] = ("δ ({0}) = {1} мкм", "δ ({0}) = {1} µm", "δ ({0}) = {1} µm"),
            ["cs.x0317"] = ("Індекс: {0}", "Index: {0}", "Indeks: {0}"),
            ["cs.x0318"] = ("А3 Альбомна (Fit)", "A3 Landscape (Fit)", "A3 Poziomo (Fit)"),
            ["cs.x0319"] = ("А4 Альбомна (Fit)", "A4 Landscape (Fit)", "A4 Poziomo (Fit)"),
            ["cs.x0320"] = ("Автомати та напівавтомати токарно-револьверні одношпиндельні (1Д118)", "Single-spindle automatic & semi-auto turret lathes (1Д118)", "Automaty i półautomaty tokarskie rewolwerowe jednowrzecionowe (1Д118)"),
            ["cs.x0321"] = ("Автомати токарні багатошпиндельні горизонтальні пруткові (1Б265-8К)", "Multi-spindle horizontal bar automatic lathes (1Б265-8К)", "Automaty tokarskie wielowrzecionowe poziome prętowe (1Б265-8К)"),
            ["cs.x0322"] = ("Автомати фасонно-відрізні та токарні поздовжнього точення (1М10А)", "Form-turning cut-off & Swiss-type automatic lathes (1М10А)", "Automaty tokarskie wzdłużne i kształtowo-odcinające (1М10А)"),
            ["cs.x0323"] = ("Активну збірку в SolidWorks не знайдено (або збірка ще не збережена).", "No active SolidWorks assembly found (or the assembly is not saved yet).", "Nie znaleziono aktywnego złożenia w SolidWorks (lub złożenie nie zostało jeszcze zapisane)."),
            ["cs.x0324"] = ("Активну збірку в SolidWorks не знайдено.", "No active assembly found in SolidWorks.", "Nie znaleziono aktywnego złożenia w SolidWorks."),
            ["cs.x0325"] = ("Альбом", "Landscape", "Poziom"),
            ["cs.x0326"] = ("Алюміній", "Aluminum", "Aluminium"),
            ["cs.x0327"] = ("Алюміній (2700)", "Aluminum (2700)", "Aluminium (2700)"),
            ["cs.x0328"] = ("Алюміній (АМг2 / АМг3 / Д16)", "Aluminum (5052 / 5754 / 2024)", "Aluminium (AMg2 / AMg3 / D16)"),
            ["cs.x0329"] = ("Алюміній АМг / АД31 (2.70 г/см³)", "Aluminum 5xxx / 6063 (2.70 g/cm³)", "Aluminium AMg / 6063 (2.70 g/cm³)"),
            ["cs.x0330"] = ("Аргонодугове TIG", "Gas tungsten arc TIG", "Spawanie TIG"),
            ["cs.x0331"] = ("Аркуш", "Sheet", "Arkusz"),
            ["cs.x0332"] = ("Бажаний крок p, мм:", "Target pitch p, mm:", "Docelowa podziałka p, mm:"),
            ["cs.x0333"] = ("Балясини: {0} шт ({1} шт/проліт) × {2} мм", "Balusters: {0} pcs ({1} pcs/span) × {2} mm", "Tralki: {0} szt. ({1} szt./przęsło) × {2} mm"),
            ["cs.x0334"] = ("Без повороту (Ш×В×Г)", "No rotation (W×H×D)", "Bez obrotu (S×W×G)"),
            ["cs.x0335"] = ("Без розкосів (порожня рама)", "No bracing (open frame)", "Bez zastrzałów (pusta rama)"),
            ["cs.x0336"] = ("Безпека (h + b)    = {0} мм  [норма 450–470]", "Safety (h + b)     = {0} mm  [target 450–470]", "Bezpieczeństwo (h + b) = {0} mm  [norma 450–470]"),
            ["cs.x0337"] = ("Безцентрово-шліфувальний високої точності (3М184І)", "High-precision centerless grinder (3М184І)", "Szlifierka bezkłowa wysokiej dokładności (3М184І)"),
            ["cs.x0338"] = ("Блондель (2h + b)  = {0} мм  [норма 600–640]", "Blondel (2h + b)   = {0} mm  [target 600–640]", "Blondel (2h + b)   = {0} mm  [norma 600–640]"),
            ["cs.x0339"] = ("Бонка: Ø{0} | PEM: Ø{1} | Ключ S = {2}", "Rivnut: Ø{0} | PEM: Ø{1} | Wrench S = {2}", "Nitonakrętka: Ø{0} | PEM: Ø{1} | Klucz S = {2}"),
            ["cs.x0340"] = ("Бірюзова {0} (+палець {1})\nКатет K={2} мм", "Cyan {0} (+pin {1})\nWeld leg K={2} mm", "Turkusowa {0} (+trzpień {1})\nSpoina K={2} mm"),
            ["cs.x0341"] = ("В кокіль", "In permanent molds", "W kokilach"),
            ["cs.x0342"] = ("В оболонкові форми", "In shell molds", "W formach skorupowych"),
            ["cs.x0343"] = ("В проекті: {0} груп ({1} ніш)", "In project: {0} groups ({1} niches)", "W projekcie: {0} grup ({1} wnęk)"),
            ["cs.x0344"] = ("В піщано-глинисті форми", "In green sand molds", "W formach piaskowo-gliniastych"),
            ["cs.x0345"] = ("Вага: ~{0} кг", "Weight: ~{0} kg", "Waga: ~{0} kg"),
            ["cs.x0346"] = ("Вага: ~{0} кг (двері)", "Weight: ~{0} kg (door)", "Waga: ~{0} kg (drzwi)"),
            ["cs.x0347"] = ("Важконавантажені шестерні, підшипники з ударним навантаженням", "Heavy-duty gears, bearings under shock loads", "Mocno obciążone koła zębate, łożyska pod obciążeniem udarowym"),
            ["cs.x0348"] = ("Важкі ворота, колони", "Heavy gates, columns", "Ciężkie bramy, słupy"),
            ["cs.x0349"] = ("Важкі кріплення (гільза Ø16)", "Heavy fastenings (sleeve Ø16)", "Ciężkie mocowania (tuleja Ø16)"),
            ["cs.x0350"] = ("Вал k6 / Корпус H7", "Shaft k6 / Housing H7", "Wał k6 / Oprawa H7"),
            ["cs.x0351"] = ("Вали в опорах, втулки, деталі з тепловим розширенням", "Shafts in bearings, bushings, parts subject to thermal expansion", "Wały w podporach, tuleje, części z rozszerzalnością cieplną"),
            ["cs.x0352"] = ("Вартість/шт: {0} у.о.", "Cost/pc: {0} c.u.", "Koszt/szt.: {0} j.u."),
            ["cs.x0353"] = ("Введіть коректний виміряний розмір (> 0 мм).", "Enter a valid measured dimension (> 0 mm).", "Wprowadź poprawny zmierzony wymiar (> 0 mm)."),
            ["cs.x0354"] = ("Векторний PDF", "Vector PDF", "Wektorowy PDF"),
            ["cs.x0355"] = ("Вентилятор 120×120 мм", "Fan 120×120 mm", "Wentylator 120×120 mm"),
            ["cs.x0356"] = ("Вентилятор 80×80 мм", "Fan 80×80 mm", "Wentylator 80×80 mm"),
            ["cs.x0357"] = ("Вентилятор 92×92 мм", "Fan 92×92 mm", "Wentylator 92×92 mm"),
            ["cs.x0358"] = ("Верстати відрізні та ін.", "Cut-off & other machines", "Przecinarki i inne obrabiarki"),
            ["cs.x0359"] = ("Верстати з ЧПК", "CNC machines", "Obrabiarki CNC"),
            ["cs.x0360"] = ("Верстати зубо- та різьбообробні", "Gear & thread cutting machines", "Obrabiarki do kół zębatych i gwintów"),
            ["cs.x0361"] = ("Верстати оздоблювальні", "Finishing machines", "Obrabiarki wykańczające"),
            ["cs.x0362"] = ("Верстати свердлильні та розточувальні", "Drilling & boring machines", "Wiertarki i wytaczarki"),
            ["cs.x0363"] = ("Верстати стругальні, довбальні і протяжні", "Planing, slotting & broaching machines", "Strugarki, dłutownice i przeciągarki"),
            ["cs.x0364"] = ("Верстати токарні", "Lathes", "Tokarki"),
            ["cs.x0365"] = ("Верстати фрезерні", "Milling machines", "Frezarki"),
            ["cs.x0366"] = ("Верстати шліфувальні та полірувальні", "Grinding & polishing machines", "Szlifierki i polerki"),
            ["cs.x0367"] = ("Верт. {0} шт/секц: крок {1} мм (просвіт {2} мм)", "Vert. {0} pcs/sect: pitch {1} mm (gap {2} mm)", "Pion. {0} szt/sekc: rozstaw {1} mm (prześwit {2} mm)"),
            ["cs.x0368"] = ("Вертикальний крок віконець ({0} мм) менший за висоту лічильника ({1} мм, {2}). Прилади не помістяться вертикально на DIN-рейках!", "Vertical window pitch ({0} mm) is smaller than meter height ({1} mm, {2}). Meters will not fit vertically on DIN rails!", "Pionowy skok okienek ({0} mm) jest mniejszy niż wysokość licznika ({1} mm, {2}). Aparaty nie zmieszczą się pionowo na szynach DIN!"),
            ["cs.x0369"] = ("Вертикально-доводочний дводисковий напівавтомат (3Д817)", "Vertical twin-disc semi-auto lapping machine (3Д817)", "Półautomatyczna docierarka pionowa dwutarczowa (3Д817)"),
            ["cs.x0370"] = ("Вертикально-протяжні (7Б65)", "Vertical broaching machines (7Б65)", "Przeciągarki pionowe (7Б65)"),
            ["cs.x0371"] = ("Вертикально-свердлильні багатошпиндельні (2М150)", "Multi-spindle upright drilling machines (2М150)", "Wiertarki pionowe wielowrzecionowe (2М150)"),
            ["cs.x0372"] = ("Вертикально-свердлильні з ЧПК (2Н118Ф2)", "CNC vertical drilling machines (2Н118Ф2)", "Wiertarki pionowe CNC (2Н118Ф2)"),
            ["cs.x0373"] = ("Вертикально-свердлильні одношпиндельні (2Н150)", "Single-spindle upright drilling machines (2Н150)", "Wiertarki pionowe jednowrzecionowe (2Н150)"),
            ["cs.x0374"] = ("Вертикально-фрезерні з ЧПК (6Р1Ф31)", "CNC vertical milling machines (6Р1Ф31)", "Frezarki pionowe CNC (6Р1Ф31)"),
            ["cs.x0375"] = ("Вертикально-фрезерні консольні (6Р11)", "Knee-type vertical milling machines (6Р11)", "Frezarki wspornikowe pionowe (6Р11)"),
            ["cs.x0376"] = ("Верх: {0} | Низ: {1} | Зазор завіси: {2} | Центр: {3} мм", "Top: {0} | Bottom: {1} | Hinge gap: {2} | Center: {3} mm", "Góra: {0} | Dół: {1} | Luz zawiasu: {2} | Środek: {3} mm"),
            ["cs.x0377"] = ("Верх: стовп {0}мм | стулка -{1}мм", "Top: post {0}mm | leaf -{1}mm", "Góra: słupek {0}mm | skrzydło -{1}mm"),
            ["cs.x0378"] = ("Вид збоку (D × H)", "Side view (D × H)", "Widok z boku (D × H)"),
            ["cs.x0379"] = ("Вид спереду (W × H)", "Front view (W × H)", "Widok z przodu (W × H)"),
            ["cs.x0380"] = ("Видалення", "Removal", "Usuwanie"),
            ["cs.x0381"] = ("Видалено «{0}». Залишилось: {1}.", "Removed \"{0}\". Remaining: {1}.", "Usunięto „{0}”. Pozostało: {1}."),
            ["cs.x0382"] = ("Видалено вибраних: {0}. Залишилось: {1}.", "Removed selected: {0}. Remaining: {1}.", "Usunięto zaznaczonych: {0}. Pozostało: {1}."),
            ["cs.x0383"] = ("Видалено папку «{0}» ({1} деталей). Залишилось: {2}.", "Removed folder \"{0}\" ({1} parts). Remaining: {2}.", "Usunięto folder „{0}” ({1} części). Pozostało: {2}."),
            ["cs.x0384"] = ("Видалено папку «{0}» ({1} файлів). Залишилось: {2}.", "Removed folder \"{0}\" ({1} files). Remaining: {2}.", "Usunięto folder „{0}” ({1} plików). Pozostało: {2}."),
            ["cs.x0385"] = ("Видалено файлів: {0}.", "Files deleted: {0}.", "Usunięto plików: {0}."),
            ["cs.x0386"] = ("Видалити «{0}» з черги друку?", "Remove \"{0}\" from print queue?", "Usunąć „{0}” z kolejki drukowania?"),
            ["cs.x0387"] = ("Видалити «{0}» зі списку DXF?", "Remove \"{0}\" from the DXF list?", "Usunąć „{0}” z listy DXF?"),
            ["cs.x0388"] = ("Видалити НАЗАВЖДИ {0} файлів? Цю дію неможливо скасувати.", "PERMANENTLY delete {0} files? This action cannot be undone.", "Usunąć TRWALE {0} plików? Tej operacji nie można cofnąć."),
            ["cs.x0389"] = ("Видалити вибрані деталі ({0} шт.) зі списку DXF?", "Remove selected parts ({0} pcs) from the DXF list?", "Usunąć zaznaczone części ({0} szt.) z listy DXF?"),
            ["cs.x0390"] = ("Видалити вибрані файли ({0} шт.) з черги друку?", "Remove selected files ({0} pcs) from print queue?", "Usunąć zaznaczone pliki ({0} szt.) z kolejki drukowania?"),
            ["cs.x0391"] = ("Видалити матрицю «{0}» з бази назавжди?", "Permanently delete die \"{0}\" from database?", "Usunąć matrycę „{0}” z bazy na stałe?"),
            ["cs.x0392"] = ("Видалити папку «{0}» ({1} деталей) зі списку?", "Remove folder \"{0}\" ({1} parts) from the list?", "Usunąć folder „{0}” ({1} części) z listy?"),
            ["cs.x0393"] = ("Видалити папку «{0}» ({1} файлів) з черги?", "Remove folder \"{0}\" ({1} files) from queue?", "Usunąć folder „{0}” ({1} plików) z kolejki?"),
            ["cs.x0394"] = ("Видалити пресет «{0}»?", "Delete preset \"{0}\"?", "Usunąć preset „{0}”?"),
            ["cs.x0395"] = ("Виділення", "Selection", "Zaznaczenie"),
            ["cs.x0396"] = ("Виділіть один або кілька рядків у таблиці черги.", "Select one or more rows in the queue table.", "Zaznacz jeden lub więcej wierszy w tabeli kolejki."),
            ["cs.x0397"] = ("Виділіть рядки у таблиці для видалення.", "Select rows in the table to remove.", "Zaznacz wiersze w tabeli do usunięcia."),
            ["cs.x0398"] = ("Використовуй тільки msp.add_line, msp.add_circle, msp.add_arc, msp.add_lwpolyline(..., close=True), msp.add_spline та msp.add_ellipse. Усі координати в міліметрах, контур чистий і замкнений.", "Use only msp.add_line, msp.add_circle, msp.add_arc, msp.add_lwpolyline(..., close=True), msp.add_spline, and msp.add_ellipse. All coordinates in millimeters, clean closed contour.", "Używaj wyłącznie msp.add_line, msp.add_circle, msp.add_arc, msp.add_lwpolyline(..., close=True), msp.add_spline oraz msp.add_ellipse. Wszystkie współrzędne w milimetrach, kontur czysty i zamknięty."),
            ["cs.x0399"] = ("Виливка", "Casting", "Odlew"),
            ["cs.x0400"] = ("Висновок:  {0}", "Verdict:   {0}", "Wniosek:   {0}"),
            ["cs.x0401"] = ("Висока", "High", "Wysoka"),
            ["cs.x0402"] = ("Висота H (мм)", "Height H (mm)", "Wysokość H (mm)"),
            ["cs.x0403"] = ("Висота a = {0} мм", "Throat a = {0} mm", "Grubość a = {0} mm"),
            ["cs.x0404"] = ("Висота сходинки h  = {0} мм", "Riser height h     = {0} mm", "Wysokość stopnia h = {0} mm"),
            ["cs.x0405"] = ("Вказану папку з деталями не знайдено.", "Specified parts folder not found.", "Nie znaleziono wskazanego folderu z częściami."),
            ["cs.x0406"] = ("Власний матеріал", "Custom material", "Własny materiał"),
            ["cs.x0407"] = ("Власний розмір", "Custom size", "Własny wymiar"),
            ["cs.x0408"] = ("Внутрішньошліфувальні універсальні підвищеної точності (3К225А)", "Universal high-accuracy internal grinders (3К225А)", "Szlifierki uniwersalne do otworów podwyższonej dokładności (3К225А)"),
            ["cs.x0409"] = ("Внутрішнє шліфування отворів 7-го квалітету", "Internal hole grinding to IT7", "Szlifowanie wewnętrzne otworów w klasie IT7"),
            ["cs.x0410"] = ("Внутрішнє шліфування отворів 9-го квалітету", "Internal hole grinding to IT9", "Szlifowanie wewnętrzne otworów w klasie IT9"),
            ["cs.x0411"] = ("Внутрішні кільця підшипників кочення на валу, зірочки, напівмуфти", "Rolling bearing inner rings on shafts, sprockets, coupling halves", "Pierścienie wewnętrzne łożysk tocznych na wale, koła łańcuchowe, półsprzęgła"),
            ["cs.x0412"] = ("Внутрішній діаметр отвору під різьбу", "Minor diameter of threaded hole", "Średnica wewnętrzna otworu pod gwint"),
            ["cs.x0413"] = ("Ворота, закладні, верстати", "Gates, embedded plates, machines", "Bramy, marki stalowe, maszyny"),
            ["cs.x0414"] = ("Всього груп типорозмірів у проекті: {0}", "Total cabinet size groups in project: {0}", "Łącznie grup typoszeregów w projekcie: {0}"),
            ["cs.x0415"] = ("Втулка / Вал", "Bushing / Shaft", "Tuleja / Wał"),
            ["cs.x0416"] = ("Вузол у зборі", "Subassembly", "Zespół zmontowany"),
            ["cs.x0417"] = ("Вузол: H={0} мм | Зазор {1} мм | Кулька Ø{2}", "Assembly: H={0} mm | Gap {1} mm | Ball Ø{2}", "Zespół: H={0} mm | Luz {1} mm | Kulka Ø{2}"),
            ["cs.x0418"] = ("Відгин (мм)", "Flange (mm)", "Zaginięcie (mm)"),
            ["cs.x0419"] = ("Відкатне полотно рухається вправо і перекриває хвіртку зсередини!", "Sliding gate leaf retracts to the right and blocks the wicket gate from inside!", "Skrzydło przesuwne porusza się w prawo i zasłania furtkę od wewnątrz!"),
            ["cs.x0420"] = ("Відкрита кришка", "Cover open", "Otwarta pokrywa"),
            ["cs.x0421"] = ("Відкрити збережений список деталей DXF", "Open saved DXF parts list", "Otwórz zapisaną listę części DXF"),
            ["cs.x0422"] = ("Відкрити збережену чергу друку", "Open saved print queue", "Otwórz zapisaną kolejkę drukowania"),
            ["cs.x0423"] = ("Відновити стандартний заводський список матриць (М.686.85, М.690.85, М.598.80)?", "Restore default factory die list (M.686.85, M.690.85, M.598.80)?", "Przywrócić domyślną fabryczną listę matryc (M.686.85, M.690.85, M.598.80)?"),
            ["cs.x0424"] = ("Відрізання", "Parting off", "Odcinanie"),
            ["cs.x0425"] = ("Відрізні абразивні (8230)", "Abrasive cut-off machines (8230)", "Przecinarki ściernicowe (8230)"),
            ["cs.x0426"] = ("Відрізні дискові (8Г681)", "Circular cold saws (8Г681)", "Przecinarki tarczowe (8Г681)"),
            ["cs.x0427"] = ("Відступ від краю a (або 0):", "Edge distance a (or 0):", "Odsunięcie od krawędzi a (lub 0):"),
            ["cs.x0428"] = ("Відступ від краю: {0} мм", "Edge distance: {0} mm", "Odsunięcie od krawędzi: {0} mm"),
            ["cs.x0429"] = ("Відступ від країв X/Y, мм:", "Edge distance X/Y, mm:", "Odsunięcie od krawędzi X/Y, mm:"),
            ["cs.x0430"] = ("Відступ від країв a, мм:", "Edge distance a, mm:", "Odsunięcie od krawędzi a, mm:"),
            ["cs.x0431"] = ("Відступ: {0} мм", "Offset: {0} mm", "Odsunięcie: {0} mm"),
            ["cs.x0432"] = ("Відступи: {0} / {1} мм", "Offsets: {0} / {1} mm", "Odsunięcia: {0} / {1} mm"),
            ["cs.x0433"] = ("Відсік автоматики", "Breaker compartment", "Komora automatyki"),
            ["cs.x0434"] = ("Відцентрове", "Centrifugal", "Odśrodkowe"),
            ["cs.x0435"] = ("Вільна (груба)", "Loose running (coarse)", "Luźne (zgrubne)"),
            ["cs.x0436"] = ("Вільний отвір під болт (DIN EN 20273)", "Bolt clearance hole (DIN EN 20273)", "Otwór przelotowy pod śrubę (DIN EN 20273)"),
            ["cs.x0437"] = ("ГОСТ 13568 / ISO 606: {0}", "GOST 13568 / ISO 606: {0}", "GOST 13568 / ISO 606: {0}"),
            ["cs.x0438"] = ("ГОСТ 13755 / ISO 53 (α=20°, ha*=1, c*=0.25, m={0} мм)", "GOST 13755 / ISO 53 (α=20°, ha*=1, c*=0.25, m={0} mm)", "GOST 13755 / ISO 53 (α=20°, ha*=1, c*=0.25, m={0} mm)"),
            ["cs.x0439"] = ("Габарит: {0} × {1} мм  |  Примітивів: {2}", "Bounds: {0} × {1} mm  |  Primitives: {2}", "Gabaryt: {0} × {1} mm  |  Prymitywów: {2}"),
            ["cs.x0440"] = ("Гарячокатана сталь (EN 10051)", "Hot-rolled steel (EN 10051)", "Stal walcowana na gorąco (EN 10051)"),
            ["cs.x0441"] = ("Глибина цековки H, мм:", "Counterbore depth H, mm:", "Głębokość pogłębienia H, mm:"),
            ["cs.x0442"] = ("Гориз. {0} шт/секц: крок {1} мм (просвіт {2} мм)", "Horiz. {0} pcs/sect: pitch {1} mm (gap {2} mm)", "Poz. {0} szt/sekc: rozstaw {1} mm (prześwit {2} mm)"),
            ["cs.x0443"] = ("Горизонтально-протяжні для внутрішнього протягування (7Б55)", "Horizontal internal broaching machines (7Б55)", "Przeciągarki poziome do przeciągania wewnętrznego (7Б55)"),
            ["cs.x0444"] = ("Горизонтально-розточувальні з поворотним столом (2630)", "Horizontal boring machines with rotary table (2630)", "Wytaczarki poziome ze stołem obrotowym (2630)"),
            ["cs.x0445"] = ("Горизонтально-фрезерні консольні (6Р82Г)", "Knee-type horizontal milling machines (6Р82Г)", "Frezarki wspornikowe poziome (6Р82Г)"),
            ["cs.x0446"] = ("Гострий пуансон 30° R0.8", "Acute punch 30° R0.8", "Stempel ostry 30° R0.8"),
            ["cs.x0447"] = ("Готовий", "Ready", "Gotowa"),
            ["cs.x0448"] = ("Гусяча шия R0.8 (глибокі короби)", "Gooseneck punch R0.8 (deep boxes)", "Stempel gęsia szyja R0.8 (głębokie skrzynki)"),
            ["cs.x0449"] = ("Гусяча шия глибока H=180 R1.0", "Deep gooseneck punch H=180 R1.0", "Stempel głęboka gęsia szyja H=180 R1.0"),
            ["cs.x0450"] = ("Гільза Ø20", "Sleeve Ø20", "Tuleja Ø20"),
            ["cs.x0451"] = ("Дата формування: {0}", "Generated on: {0}", "Data wygenerowania: {0}"),
            ["cs.x0452"] = ("Двостороннє таврове / хрестове (Т8)", "Double-sided T / cruciform joint (T8)", "Złącze teowe dwustronne / krzyżowe (T8)"),
            ["cs.x0453"] = ("Двотавр №10 (100×55×7.2)", "I-beam #10 (100×55×7.2)", "Dwuteownik nr 10 (100×55×7.2)"),
            ["cs.x0454"] = ("Двотавр №12 (120×64×7.3)", "I-beam #12 (120×64×7.3)", "Dwuteownik nr 12 (120×64×7.3)"),
            ["cs.x0455"] = ("Двотавр №14 (140×73×7.5)", "I-beam #14 (140×73×7.5)", "Dwuteownik nr 14 (140×73×7.5)"),
            ["cs.x0456"] = ("Двотавр №16 (160×81×7.8)", "I-beam #16 (160×81×7.8)", "Dwuteownik nr 16 (160×81×7.8)"),
            ["cs.x0457"] = ("Двотавр №20 (200×100×8.4)", "I-beam #20 (200×100×8.4)", "Dwuteownik nr 20 (200×100×8.4)"),
            ["cs.x0458"] = ("Двотавр №24 (240×115×9.5)", "I-beam #24 (240×115×9.5)", "Dwuteownik nr 24 (240×115×9.5)"),
            ["cs.x0459"] = ("Дерево 40 мм (24 кг/м²)", "Timber 40 mm (24 kg/m²)", "Drewno 40 mm (24 kg/m²)"),
            ["cs.x0460"] = ("Деталей для експорту не знайдено.", "No parts found to export.", "Nie znaleziono części do eksportu."),
            ["cs.x0461"] = ("Деталь не збережена на диск", "Part is not saved to disk", "Część nie została zapisana na dysku"),
            ["cs.x0462"] = ("Деталь: L = {0} мм | Отворів: {1} | Крок/хорда = {2} мм", "Part: L = {0} mm | Holes: {1} | Pitch/chord = {2} mm", "Detal: L = {0} mm | Otworów: {1} | Podziałka/cięciwa = {2} mm"),
            ["cs.x0463"] = ("Для дверей 0.8–2.0 мм", "For 0.8–2.0 mm doors", "Do drzwi 0.8–2.0 mm"),
            ["cs.x0464"] = ("Для обраного поєднання розміру виливки та класу точності в таблиці відсутні дані (0).", "No table data available (0) for the selected casting size and accuracy grade.", "Brak danych w tabeli (0) dla wybranej kombinacji wymiaru odlewu i klasy dokładności."),
            ["cs.x0465"] = ("Для цього режиму активним документом у SolidWorks має бути збірка (.SLDASM) з виділеними деталями.", "For this mode, the active SolidWorks document must be an assembly (.SLDASM) with selected parts.", "Dla tego trybu aktywnym dokumentem w SolidWorks musi być złożenie (.SLDASM) z zaznaczonymi częściami."),
            ["cs.x0466"] = ("До 0,25 м", "Up to 0.25 m", "Do 0,25 m"),
            ["cs.x0467"] = ("До 10 мм", "Up to 10 mm", "Do 10 mm"),
            ["cs.x0468"] = ("До 180 г", "Up to 180 g", "Do 180 g"),
            ["cs.x0469"] = ("До 30 мм", "Up to 30 mm", "Do 30 mm"),
            ["cs.x0470"] = ("До 500 мм", "Up to 500 mm", "Do 500 mm"),
            ["cs.x0471"] = ("Довбальні (7430)", "Slotting machines (7430)", "Dłutownice (7430)"),
            ["cs.x0472"] = ("Довжина згину ({0} мм) перевищує макс. ширину преса ({1} мм)!", "Bend length ({0} mm) exceeds max press brake width ({1} mm)!", "Długość gięcia ({0} mm) przekracza maks. szerokość prasy ({1} mm)!"),
            ["cs.x0473"] = ("Довжина пазу W, мм:", "Slot length W, mm:", "Długość fasolki W, mm:"),
            ["cs.x0474"] = ("Довжина поручня: {0} мм (гориз. {1} мм, кут {2}°)", "Handrail length: {0} mm (horiz. {1} mm, angle {2}°)", "Długość poręczy: {0} mm (poz. {1} mm, kąt {2}°)"),
            ["cs.x0475"] = ("Доводочні однодискові (3806П)", "Single-disc lapping machines (3806П)", "Docierarki jednotarczowe (3806П)"),
            ["cs.x0476"] = ("Додайте принаймні 2 полиці з кутом згину ≠ 0°.", "Add at least 2 flanges with bend angle ≠ 0°.", "Dodaj co najmniej 2 półki z kątem gięcia ≠ 0°."),
            ["cs.x0477"] = ("Додайте хоча б одну збірку (.SLDASM) та вкажіть існуючу папку проєкту.", "Add at least one assembly (.SLDASM) and specify an existing project folder.", "Dodaj co najmniej jedno złożenie (.SLDASM) i wskaż istniejący folder projektu."),
            ["cs.x0478"] = ("Додано відкритих креслень: {0}. Усього в черзі: {1}.", "Open drawings added: {0}. Total in queue: {1}.", "Dodano otwartych rysunków: {0}. Razem w kolejce: {1}."),
            ["cs.x0479"] = ("Додано деталей: {0}. Усього в списку: {1}.", "Parts added: {0}. Total in list: {1}.", "Dodano części: {0}. Razem na liście: {1}."),
            ["cs.x0480"] = ("Додано нових деталей: {0} | Відмічено ✓ без готового DXF: {1}.", "New parts added: {0} | Checked ✓ without existing DXF: {1}.", "Dodano nowych części: {0} | Zaznaczono ✓ bez gotowego DXF: {1}."),
            ["cs.x0481"] = ("Додано файлів: {0}. Усього в списку: {1}.", "Files added: {0}. Total in list: {1}.", "Dodano plików: {0}. Razem na liście: {1}."),
            ["cs.x0482"] = ("Додано файлів: {0}. Усього в черзі: {1}.", "Files added: {0}. Total in queue: {1}.", "Dodano plików: {0}. Razem w kolejce: {1}."),
            ["cs.x0483"] = ("Додаткове циліндричне заглиблення h₀, мм:", "Additional cylindrical recess h₀, mm:", "Dodatkowe wgłębienie walcowe h₀, mm:"),
            ["cs.x0484"] = ("Допуск ±{0} мм", "Tolerance ±{0} mm", "Tolerancja ±{0} mm"),
            ["cs.x0485"] = ("Допуск: ±{0} мм", "Tolerance: ±{0} mm", "Tolerancja: ±{0} mm"),
            ["cs.x0486"] = ("Друк ({0}/{1}): {2} → {3}…", "Printing ({0}/{1}): {2} → {3}…", "Drukowanie ({0}/{1}): {2} → {3}…"),
            ["cs.x0487"] = ("Друкує", "Printing", "Drukowanie"),
            ["cs.x0488"] = ("Дрібний крок", "Fine pitch", "Skok drobnozwojny"),
            ["cs.x0489"] = ("Дюбель Ø10 (шуруп Ø7)", "Wall plug Ø10 (screw Ø7)", "Kołek Ø10 (wkręt Ø7)"),
            ["cs.x0490"] = ("Дюбель Ø12", "Wall plug Ø12", "Kołek Ø12"),
            ["cs.x0491"] = ("Дюбель Ø14", "Wall plug Ø14", "Kołek Ø14"),
            ["cs.x0492"] = ("Дюбель Ø8 (шуруп Ø5.5-6)", "Wall plug Ø8 (screw Ø5.5-6)", "Kołek Ø8 (wkręt Ø5.5-6)"),
            ["cs.x0493"] = ("Діаметр ØD (мм):", "Diameter ØD (mm):", "Średnica ØD (mm):"),
            ["cs.x0494"] = ("Діаметр прокату:", "Rolled bar diameter:", "Średnica pręta walcowanego:"),
            ["cs.x0495"] = ("Експорт DXF", "DXF Export", "Eksport DXF"),
            ["cs.x0496"] = ("Експорт зупинено. Експортовано: {0} з {1}.", "Export stopped. Exported: {0} of {1}.", "Eksport zatrzymany. Wyeksportowano: {0} z {1}."),
            ["cs.x0497"] = ("Експорт у PDF ({0}/{1}): {2}…", "Exporting to PDF ({0}/{1}): {2}…", "Eksport do PDF ({0}/{1}): {2}…"),
            ["cs.x0498"] = ("Електроерозійний вирізний з ЧПК (4532Ф3)", "CNC wire EDM machine (4532Ф3)", "Wycinarka elektroerozyjna drutowa CNC (4532Ф3)"),
            ["cs.x0499"] = ("Жовта {0}×Ø{1}\nКатет K={2} мм", "Yellow {0}×Ø{1}\nWeld leg K={2} mm", "Żółta {0}×Ø{1}\nSpoina K={2} mm"),
            ["cs.x0500"] = ("З великим зазором", "Slack running", "Z dużym luzem"),
            ["cs.x0501"] = ("З'єднання внапуск (Н1/Н2)", "Lap joint (N1/N2)", "Złącze zakładkowe (N1/N2)"),
            ["cs.x0502"] = ("Завантаження списку", "Load List", "Wczytywanie listy"),
            ["cs.x0503"] = ("Завантаження черги", "Load Queue", "Wczytywanie kolejki"),
            ["cs.x0504"] = ("Завантажено з файлу: {0} деталей. Усього: {1}.", "Loaded from file: {0} parts. Total: {1}.", "Wczytano z pliku: {0} części. Razem: {1}."),
            ["cs.x0505"] = ("Завантажено з файлу: {0} креслень. Усього в черзі: {1}.", "Loaded from file: {0} drawings. Total in queue: {1}.", "Wczytano z pliku: {0} rysunków. Razem w kolejce: {1}."),
            ["cs.x0506"] = ("Завершено! Виконано: {0}, пропущено: {1}, помилки: {2}.", "Done! Completed: {0}, skipped: {1}, errors: {2}.", "Zakończono! Wykonano: {0}, pominięto: {1}, błędy: {2}."),
            ["cs.x0507"] = ("Завершено! Експортовано: {0}, пропущено (DXF є): {1}, не листовий метал: {2}, помилки: {3}.", "Done! Exported: {0}, skipped (DXF exists): {1}, not sheet metal: {2}, errors: {3}.", "Zakończono! Wyeksportowano: {0}, pominięto (DXF istnieje): {1}, nie jest blachą: {2}, błędy: {3}."),
            ["cs.x0508"] = ("Загальний припуск: {0} мм", "Total allowance: {0} mm", "Naddatek całkowity: {0} mm"),
            ["cs.x0509"] = ("Заготовка лита", "Cast blank", "Półfabrykat odlewany"),
            ["cs.x0510"] = ("Зазор +{0} .. +{1} мкм", "Clearance +{0} .. +{1} µm", "Luz +{0} .. +{1} µm"),
            ["cs.x0511"] = ("Зазор між вікнами ({0} мм) менший за подвійний напуск скла ({1} мм). Скла на внутрішній стороні дверцят накладатимуться!", "Gap between windows ({0} mm) is smaller than double glass overlap ({1} mm). Glass panes on the inner door side will overlap!", "Odstęp między oknami ({0} mm) jest mniejszy niż podwójna zakładka szyby ({1} mm). Szyby po wewnętrznej stronie drzwi będą na siebie nachodzić!"),
            ["cs.x0512"] = ("Зазор по центру між стулками менший за 2 мм — стулки можуть заклинювати.", "Center gap between leaves is less than 2 mm — leaves may bind.", "Szczelina środkowa między skrzydłami jest mniejsza niż 2 mm — skrzydła mogą się zakleszczać."),
            ["cs.x0513"] = ("Зайнятий", "Busy", "Zajęta"),
            ["cs.x0514"] = ("Закладна пластина 4мм", "Embedded plate 4mm", "Płyta montażowa 4mm"),
            ["cs.x0515"] = ("Залишок {0} мм", "Remaining {0} mm", "Pozostało {0} mm"),
            ["cs.x0516"] = ("Замок поворотний (язичковий, тригранник)", "Quarter-turn cam lock (triangle key)", "Zamek krzywkowy (językowy, trójkąt)"),
            ["cs.x0517"] = ("Замок поштовий малий", "Small mailbox cam lock", "Zamek skrzynkowy mały"),
            ["cs.x0518"] = ("Замок №{0}: центр X = {1} мм, Y = {2} мм", "Lock #{0}: center X = {1} mm, Y = {2} mm", "Zamek nr {0}: środek X = {1} mm, Y = {2} mm"),
            ["cs.x0519"] = ("Замінити поточний список? (Так — замінити, Ні — додати до поточного)", "Replace current list? (Yes — replace, No — append to current)", "Zastąpić bieżącą listę? (Tak — zastąp, Nie — dodaj do bieżącej)"),
            ["cs.x0520"] = ("Замінити поточну чергу? (Так — замінити, Ні — додати до поточної)", "Replace current queue? (Yes — replace, No — append to current)", "Zastąpić bieżącą kolejkę? (Tak — zastąp, Nie — dodaj do bieżącej)"),
            ["cs.x0521"] = ("Заміри скопійовано в буфер обміну.", "Measurements copied to clipboard.", "Pomiary skopiowano do schowka."),
            ["cs.x0522"] = ("Запил на пилі: {0}° / {1}°  |  Підйом: {2} мм", "Saw miter cut: {0}° / {1}°  |  Rise: {2} mm", "Cięcie ukośne piłą: {0}° / {1}°  |  Wzniesienie: {2} mm"),
            ["cs.x0523"] = ("Запресовувані втулки, бандажі, передача моменту без шпонки", "Press-fit bushings, rims, keyless torque transmission", "Tuleje wtłaczane, wieńce, przenoszenie momentu bez wpustu"),
            ["cs.x0524"] = ("Запуск експорту в DXF…", "Starting DXF export…", "Uruchamianie eksportu do DXF…"),
            ["cs.x0525"] = ("Запуск експорту в PDF…", "Starting PDF export…", "Uruchamianie eksportu do PDF…"),
            ["cs.x0526"] = ("Запуск конвеєра друку…", "Starting print pipeline…", "Uruchamianie potoku drukowania…"),
            ["cs.x0527"] = ("Застряг папір", "Paper jam", "Zacięcie papieru"),
            ["cs.x0528"] = ("Зберегти VBA-макрос SolidWorks", "Save SolidWorks VBA macro", "Zapisz makro VBA SolidWorks"),
            ["cs.x0529"] = ("Зберегти список деталей DXF у файл", "Save DXF parts list to file", "Zapisz listę części DXF do pliku"),
            ["cs.x0530"] = ("Зберегти схему полів припусків і допусків", "Save allowance and tolerance zone diagram", "Zapisz schemat pól naddatków i tolerancji"),
            ["cs.x0531"] = ("Зберегти чергу друку у файл", "Save print queue to file", "Zapisz kolejkę drukowania do pliku"),
            ["cs.x0532"] = ("Збереження списку", "Save List", "Zapisywanie listy"),
            ["cs.x0533"] = ("Збереження черги", "Save Queue", "Zapisywanie kolejki"),
            ["cs.x0534"] = ("Збережено", "Saved", "Zapisano"),
            ["cs.x0535"] = ("Збігів не знайдено.", "No matches found.", "Nie znaleziono dopasowań."),
            ["cs.x0536"] = ("Збільшіть відступ знизу до ≥ {0} мм.", "Increase bottom offset to ≥ {0} mm.", "Zwiększ odstęp od dołu do ≥ {0} mm."),
            ["cs.x0537"] = ("Зварна конструкція / рама", "Weldment / frame", "Konstrukcja spawana / rama"),
            ["cs.x0538"] = ("Зварні вузли, петлі воріт, захисні кожухи, осі без вимог до люфту", "Welded assemblies, gate hinges, guards, axles with no play requirements", "Zespoły spawane, zawiasy bram, osłony, osie bez wymagań co do luzu"),
            ["cs.x0539"] = ("Зведений розрахунок успішно скопійовано!", "Summary report copied successfully!", "Zestawienie zbiorcze zostało skopiowane!"),
            ["cs.x0540"] = ("Зведений_розрахунок_шаф_{0}.txt", "Cabinet_Summary_Report_{0}.txt", "Zestawienie_szaf_{0}.txt"),
            ["cs.x0541"] = ("Зенкерування", "Counterboring / core drilling", "Pogłębianie"),
            ["cs.x0542"] = ("Змінні шестерні, муфти, точні центрувальні буртики (збірка вручну)", "Change gears, couplings, precision locating spigots (hand assembly)", "Koła zmianowe, sprzęgła, precyzyjne progi centrujące (montaż ręczny)"),
            ["cs.x0543"] = ("Знайдено відкриту збірку:\n{0}\n\nШукати креслення для її деталей? (Ні — обрати інший файл .SLDASM)", "Open assembly found:\n{0}\n\nSearch for drawings of its parts? (No — select another .SLDASM file)", "Znaleziono otwarte złożenie:\n{0}\n\nWyszukać rysunki dla jego części? (Nie — wybierz inny plik .SLDASM)"),
            ["cs.x0544"] = ("Знайдено невикористовуваних файлів: {0}. Перевірте список перед очищенням.", "Unused files found: {0}. Review the list before cleanup.", "Znaleziono nieużywanych plików: {0}. Sprawdź listę przed czyszczeniem."),
            ["cs.x0545"] = ("Знайдено нових у папках: {0} | Ненадрукованих/пропущених увімкнено: {1}", "New files found in folders: {0} | Unprinted/skipped enabled: {1}", "Znaleziono nowych w folderach: {0} | Niewydrukowanych/pominiętych włączono: {1}"),
            ["cs.x0546"] = ("Знайдено: {0}", "Found: {0}", "Znaleziono: {0}"),
            ["cs.x0547"] = ("Зовнішній ØD (мм):", "Outer ØD (mm):", "Średnica zewn. ØD (mm):"),
            ["cs.x0548"] = ("Зовнішній діаметр деталі D, мм:", "Part outer diameter D, mm:", "Średnica zewn. detalu D, mm:"),
            ["cs.x0549"] = ("Зовнішній діаметр різьби (болт/вал)", "Major thread diameter (bolt/shaft)", "Średnica zewnętrzna gwintu (śruba/wałek)"),
            ["cs.x0550"] = ("Зубодовбальні верстати (5111)", "Gear shaping machines (5111)", "Dłutownice do kół zębatych (5111)"),
            ["cs.x0551"] = ("Зубофрезерні автомати для циліндричних коліс (5302)", "Automatic gear hobbers for cylindrical gears (5302)", "Automaty do frezowania obwiedniowego kół walcowych (5302)"),
            ["cs.x0552"] = ("Зубофрезерні верстати для конічних коліс (528)", "Bevel gear cutting machines (528)", "Frezarki do kół zębatych stożkowych (528)"),
            ["cs.x0553"] = ("Зубошліфувальні для циліндричних коліс (5В833)", "Cylindrical gear grinding machines (5В833)", "Szlifierki do kół zębatych walcowych (5В833)"),
            ["cs.x0554"] = ("Зубчаста / шліцьова деталь", "Gear / splined part", "Część zębata / wielowypustowa"),
            ["cs.x0555"] = ("Зупинено. Виконано: {0}.", "Stopped. Completed: {0}.", "Zatrzymano. Wykonano: {0}."),
            ["cs.x0556"] = ("Зупинка після завершення поточного креслення…", "Stopping after current drawing finishes…", "Zatrzymywanie po zakończeniu bieżącego rysunku…"),
            ["cs.x0557"] = ("Зупинка після завершення поточної деталі…", "Stopping after current part finishes…", "Zatrzymywanie po zakończeniu bieżącej części…"),
            ["cs.x0558"] = ("Зі збірки знайдено креслень: {0}. Усього в черзі: {1}.", "Drawings found from assembly: {0}. Total in queue: {1}.", "Znaleziono rysunków ze złożenia: {0}. Razem w kolejce: {1}."),
            ["cs.x0559"] = ("Зірочка z={0}; ланцюг {1}; B₁={2}", "Sprocket z={0}; chain {1}; B₁={2}", "Koło łańcuchowe z={0}; łańcuch {1}; B₁={2}"),
            ["cs.x0560"] = ("Кабельні вводи M", "Metric cable glands (M)", "Dławnice kablowe M"),
            ["cs.x0561"] = ("Кабельні вводи PG", "PG cable glands", "Dławnice kablowe PG"),
            ["cs.x0562"] = ("Кзо: {0}", "Load factor: {0}", "Wsp. obc.: {0}"),
            ["cs.x0563"] = ("Клас точності виливка:", "Casting accuracy class:", "Klasa dokładności odlewu:"),
            ["cs.x0564"] = ("Ключ S15", "Wrench S15", "Klucz S15"),
            ["cs.x0565"] = ("Ключ S15 / гайка ~Ø19", "Wrench S15 / nut ~Ø19", "Klucz S15 / nakrętka ~Ø19"),
            ["cs.x0566"] = ("Ключ S19", "Wrench S19", "Klucz S19"),
            ["cs.x0567"] = ("Ключ S19 / гайка ~Ø22", "Wrench S19 / nut ~Ø22", "Klucz S19 / nakrętka ~Ø22"),
            ["cs.x0568"] = ("Ключ S22 / гайка ~Ø25", "Wrench S22 / nut ~Ø25", "Klucz S22 / nakrętka ~Ø25"),
            ["cs.x0569"] = ("Ключ S24", "Wrench S24", "Klucz S24"),
            ["cs.x0570"] = ("Ключ S24 / гайка ~Ø28", "Wrench S24 / nut ~Ø28", "Klucz S24 / nakrętka ~Ø28"),
            ["cs.x0571"] = ("Ключ S27 / гайка ~Ø31", "Wrench S27 / nut ~Ø31", "Klucz S27 / nakrętka ~Ø31"),
            ["cs.x0572"] = ("Ключ S29", "Wrench S29", "Klucz S29"),
            ["cs.x0573"] = ("Ключ S33 / гайка ~Ø38", "Wrench S33 / nut ~Ø38", "Klucz S33 / nakrętka ~Ø38"),
            ["cs.x0574"] = ("Ключ S36", "Wrench S36", "Klucz S36"),
            ["cs.x0575"] = ("Ключ S42 / гайка ~Ø48", "Wrench S42 / nut ~Ø48", "Klucz S42 / nakrętka ~Ø48"),
            ["cs.x0576"] = ("Ключ S46", "Wrench S46", "Klucz S46"),
            ["cs.x0577"] = ("Ключ S53 / гайка ~Ø60", "Wrench S53 / nut ~Ø60", "Klucz S53 / nakrętka ~Ø60"),
            ["cs.x0578"] = ("Ключ S55", "Wrench S55", "Klucz S55"),
            ["cs.x0579"] = ("Ключ S65 / гайка ~Ø73", "Wrench S65 / nut ~Ø73", "Klucz S65 / nakrętka ~Ø73"),
            ["cs.x0580"] = ("Ключ S68", "Wrench S68", "Klucz S68"),
            ["cs.x0581"] = ("Книжк", "Portrait", "Pion"),
            ["cs.x0582"] = ("Кнопка / лампа Ø22 (стандарт)", "Pushbutton / pilot light Ø22 (standard)", "Przycisk / lampka Ø22 (standard)"),
            ["cs.x0583"] = ("Кнопки та замки", "Buttons and locks", "Przyciski i zamki"),
            ["cs.x0584"] = ("Ковзна (нульовий зазор)", "Sliding (zero clearance)", "Suwliwe (zerowy luz)"),
            ["cs.x0585"] = ("Ковкий/високоміцний чавун (КЧ, ВЧ)", "Malleable / ductile iron", "Żeliwo ciągliwe / sferoidalne"),
            ["cs.x0586"] = ("Кольорові легкі нетермообробні сплави", "Non-heat-treatable light non-ferrous alloys", "Nieobrabialne cieplnie lekkie stopy metali nieżelaznych"),
            ["cs.x0587"] = ("Колізія полиці #{0} з верхньою траверсою преса!", "Collision of flange #{0} with press upper beam!", "Kolizja półki #{0} z górną belką prasy!"),
            ["cs.x0588"] = ("Колізія полиці #{0} з матрицею!", "Collision of flange #{0} with die!", "Kolizja półki #{0} z matrycą!"),
            ["cs.x0589"] = ("Колізія полиці #{0} з тілом пуансона! (спробуйте «Гусячу шию», Flip або інший порядок згинів)", "Collision of flange #{0} with punch body! (try a Gooseneck punch, Flip, or another bend sequence)", "Kolizja półki #{0} z korpusem stempla! (spróbuj stempla „Gęsia szyja”, Flip lub innej kolejności gięć)"),
            ["cs.x0590"] = ("Колізія полиці #{0} зі столом листогиба!", "Collision of flange #{0} with press brake bed!", "Kolizja półki #{0} ze stołem prasy krawędziowej!"),
            ["cs.x0591"] = ("Координати отворів скопійовано в буфер обміну.", "Hole coordinates copied to clipboard.", "Współrzędne otworów skopiowano do schowka."),
            ["cs.x0592"] = ("Координати стійок (X): {0} мм", "Post positions (X): {0} mm", "Współrzędne słupków (X): {0} mm"),
            ["cs.x0593"] = ("Координатно-розточувальні одностійкові особливо високої точності (2431)", "Single-column ultra-precision jig borers (2431)", "Wytaczarki współrzędnościowe jednostojakowe o szczególnie wysokiej dokładności (2431)"),
            ["cs.x0594"] = ("Координатно-шліфувальний особливо високої точності (3Б282)", "Ultra-precision jig grinder (3Б282)", "Szlifierka współrzędnościowa o szczególnie wysokiej dokładności (3Б282)"),
            ["cs.x0595"] = ("Корпус фрезерований", "Milled housing", "Korpus frezowany"),
            ["cs.x0596"] = ("Корпуси підшипників, шківи, шестерні (збірка легким постукуванням)", "Bearing housings, pulleys, gears (assembled by light tapping)", "Oprawy łożysk, koła pasowe, koła zębate (montaż lekkim pobijaniem)"),
            ["cs.x0597"] = ("Косоур: {0} шт × {1} мм = {2} м ({3} кг)", "Stringer: {0} pcs × {1} mm = {2} m ({3} kg)", "Wanga: {0} szt. × {1} mm = {2} m ({3} kg)"),
            ["cs.x0598"] = ("Креслення зі збірки", "Assembly Drawings", "Rysunki ze złożenia"),
            ["cs.x0599"] = ("Креслення та PDF (*.slddrw;*.pdf)|*.slddrw;*.pdf|SolidWorks Drawing (*.slddrw)|*.slddrw|PDF документи (*.pdf)|*.pdf|Усі файли (*.*)|*.*", "Drawings and PDF (*.slddrw;*.pdf)|*.slddrw;*.pdf|SolidWorks Drawing (*.slddrw)|*.slddrw|PDF documents (*.pdf)|*.pdf|All files (*.*)|*.*", "Rysunki i PDF (*.slddrw;*.pdf)|*.slddrw;*.pdf|Rysunek SolidWorks (*.slddrw)|*.slddrw|Dokumenty PDF (*.pdf)|*.pdf|Wszystkie pliki (*.*)|*.*"),
            ["cs.x0600"] = ("Крок = {0} мм  |  Поручень = {1} мм", "Pitch = {0} mm  |  Handrail = {1} mm", "Rozstaw = {0} mm  |  Poręcz = {1} mm"),
            ["cs.x0601"] = ("Крок X: {0} | Y: {1} мм", "Pitch X: {0} | Y: {1} mm", "Podziałka X: {0} | Y: {1} mm"),
            ["cs.x0602"] = ("Крок p = {0} мм | h = {1} мм", "Pitch p = {0} mm | h = {1} mm", "Podziałka p = {0} mm | h = {1} mm"),
            ["cs.x0603"] = ("Крок t={0} мм | Ролик d₁={1} мм | B₁≈{2} мм", "Pitch t={0} mm | Roller d₁={1} mm | B₁≈{2} mm", "Podziałka t={0} mm | Rolka d₁={1} mm | B₁≈{2} mm"),
            ["cs.x0604"] = ("Крок {0} (згин #{1}, {2}°{3}) — {4} | {5} т ({6} т/м)", "Step {0} (bend #{1}, {2}°{3}) — {4} | {5} t ({6} t/m)", "Krok {0} (gięcie #{1}, {2}°{3}) — {4} | {5} t ({6} t/m)"),
            ["cs.x0605"] = ("Крок {0} / {1} (згин #{2}, {3}°)", "Step {0} / {1} (bend #{2}, {3}°)", "Krok {0} / {1} (gięcie #{2}, {3}°)"),
            ["cs.x0606"] = ("Крок {0} мм | d₂={1} | Свердло Ø{2}", "Pitch {0} mm | d₂={1} | Drill Ø{2}", "Skok {0} mm | d₂={1} | Wiertło Ø{2}"),
            ["cs.x0607"] = ("Крок по висоті: {0} мм", "Vertical spacing: {0} mm", "Rozstaw pionowy: {0} mm"),
            ["cs.x0608"] = ("Крок стійок: {0} мм (вздовж: {1} мм)", "Post spacing: {0} mm (along slope: {1} mm)", "Rozstaw słupków: {0} mm (wzdłuż: {1} mm)"),
            ["cs.x0609"] = ("Крок: {0} мм", "Pitch: {0} mm", "Podziałka: {0} mm"),
            ["cs.x0610"] = ("Крок: — (1 отвір)", "Pitch: — (1 hole)", "Podziałka: — (1 otwór)"),
            ["cs.x0611"] = ("Кронштейн листовий", "Sheet metal bracket", "Wspornik z blachy"),
            ["cs.x0612"] = ("Круг Ø{0} мм, L={1} мм", "Round bar Ø{0} mm, L={1} mm", "Pręt okrągły Ø{0} mm, L={1} mm"),
            ["cs.x0613"] = ("Круглошліфувальні універсальні підвищеної точності (3А110В)", "Universal high-accuracy cylindrical grinders (3А110В)", "Szlifierki uniwersalne do wałków podwyższonej dokładności (3А110В)"),
            ["cs.x0614"] = ("Кріплення болтами M5/M6 по осі, крок 25 мм", "Centerline M5/M6 bolt mounting, 25 mm pitch", "Mocowanie śrubami M5/M6 w osi, podziałka 25 mm"),
            ["cs.x0615"] = ("Кування на підкладних штампах / ковальське", "Impression-die / open-die forging", "Kucie w matrycach otwartych / swobodne"),
            ["cs.x0616"] = ("Кут нахилу α       = {0}°  (запил верх: {1}°)", "Slope angle α      = {0}°  (top miter: {1}°)", "Kąt nachylenia α   = {0}°  (cięcie górne: {1}°)"),
            ["cs.x0617"] = ("Кут пуансона ({0}°) більший за внутрішній кут згину ({1}°) — потрібен гостріший пуансон!", "Punch angle ({0}°) is larger than internal bend angle ({1}°) — a sharper punch is required!", "Kąt stempla ({0}°) jest większy niż wewnętrzny kąt gięcia ({1}°) — wymagany ostrzejszy stempel!"),
            ["cs.x0618"] = ("Кутник {0}×{1}×{2} мм, L={3} мм", "Angle {0}×{1}×{2} mm, L={3} mm", "Kątownik {0}×{1}×{2} mm, L={3} mm"),
            ["cs.x0619"] = ("Кутове з'єднання (У4/У5)", "Corner joint (U4/U5)", "Złącze narożne (U4/U5)"),
            ["cs.x0620"] = ("Кількість отворів по колу N:", "Number of holes on circle N:", "Liczba otworów na okręgu N:"),
            ["cs.x0621"] = ("Кількість по X (стовпців):", "Count along X (columns):", "Liczba wzdłuż X (kolumn):"),
            ["cs.x0622"] = ("Кількість: {0} шт", "Quantity: {0} pcs", "Ilość: {0} szt."),
            ["cs.x0623"] = ("ЛДСП / МДФ 16–18 мм (700)", "Chipboard / MDF 16–18 mm (700)", "Płyta laminowana / MDF 16–18 mm (700)"),
            ["cs.x0624"] = ("Ланцюг: {0} ланок (≈ {1} м)", "Chain: {0} links (≈ {1} m)", "Łańcuch: {0} ogniw (≈ {1} m)"),
            ["cs.x0625"] = ("Латунь Л63 (8.50 г/см³)", "Brass CuZn37 / L63 (8.50 g/cm³)", "Mosiądz M63 (8.50 g/cm³)"),
            ["cs.x0626"] = ("Легкий", "Light", "Lekkie"),
            ["cs.x0627"] = ("Легкий натяг", "Light press fit", "Lekki wcisk"),
            ["cs.x0628"] = ("Легкі кронштейни, перила", "Light brackets, railings", "Lekkie wsporniki, balustrady"),
            ["cs.x0629"] = ("Лист 3 мм + кутник (26 кг/м²)", "Sheet 3 mm + angle (26 kg/m²)", "Blacha 3 mm + kątownik (26 kg/m²)"),
            ["cs.x0630"] = ("Лист 8×220 (13.8 кг/м)", "Plate 8×220 (13.8 kg/m)", "Płaskownik 8×220 (13.8 kg/m)"),
            ["cs.x0631"] = ("Лист {0} × {1} × S{2} мм", "Sheet {0} × {1} × S{2} mm", "Blacha {0} × {1} × S{2} mm"),
            ["cs.x0632"] = ("Лист {0} мм", "Sheet {0} mm", "Blacha {0} mm"),
            ["cs.x0633"] = ("Лист рифлений 4 мм", "Checker plate 4 mm", "Blacha ryflowana 4 mm"),
            ["cs.x0634"] = ("Лист рифлений 4 мм (33 кг/м²)", "Checkered plate 4 mm (33 kg/m²)", "Blacha ryflowana 4 mm (33 kg/m²)"),
            ["cs.x0635"] = ("Лист: S={0} мм, L={1} мм, σ_в={2} МПа", "Sheet: t={0} mm, L={1} mm, UTS={2} MPa", "Blacha: S={0} mm, L={1} mm, Rm={2} MPa"),
            ["cs.x0636"] = ("Листовий метал (лазер + згин)", "Sheet metal (laser + bending)", "Blacha (laser + gięcie)"),
            ["cs.x0637"] = ("Литво в землю і кокіль", "Sand and permanent mold casting", "Odlewanie piaskowe i kokilowe"),
            ["cs.x0638"] = ("Литво в оболонкові форми", "Shell mold casting", "Odlewanie w formach skorupowych"),
            ["cs.x0639"] = ("Литво по випалюваних моделях", "Burn-out pattern casting", "Odlewanie z modeli wypalanych"),
            ["cs.x0640"] = ("Литво по виплавлюваних моделях", "Investment casting", "Odlewanie metodą traconego wosku"),
            ["cs.x0641"] = ("Литво по газифікованих моделях", "Lost-foam casting", "Odlewanie z modeli zgazowywanych"),
            ["cs.x0642"] = ("Литво під тиском", "Die casting", "Odlewanie ciśnieniowe"),
            ["cs.x0643"] = ("Лиття / Поковка", "Casting / Forging", "Odlew / Odkuwka"),
            ["cs.x0644"] = ("Лиття в кокіль із піщаними стрижнями", "Permanent mold casting with sand cores", "Odlewanie kokilowe z rdzeniami piaskowymi"),
            ["cs.x0645"] = ("Лиття в облицьований кокіль, лиття у вакуумно-плівкові піщані форми", "Lined permanent mold casting, vacuum-film (V-process) sand casting", "Odlewanie w kokilach wykładanych, odlewanie próżniowo-foliowe w formach piaskowych"),
            ["cs.x0646"] = ("Лиття в оболонкові форми з термореактивних сумішей", "Shell mold casting with thermosetting mixtures", "Odlewanie w formach skorupowych z mas termoutwardzalnych"),
            ["cs.x0647"] = ("Лиття в піщані тверді, сухі або підсушені непофарбовані форми", "Sand casting in rigid, dry, or skin-dried uncoated molds", "Odlewanie w piaskowych formach sztywnych, suchych lub podsuszanych niemalowanych"),
            ["cs.x0648"] = ("Лиття за газифікованими моделями в піщані форми", "Lost-foam casting in sand molds", "Odlewanie z modeli zgazowywanych w formach piaskowych"),
            ["cs.x0649"] = ("Лиття по випалюваних моделях із застосуванням кварцових вогнетривких матеріалів", "Burn-out pattern casting using quartz refractories", "Odlewanie z modeli wypalanych z użyciem kwarcowych materiałów ogniotrwałych"),
            ["cs.x0650"] = ("Лиття по виплавлюваних моделях із застосуванням кварцових вогнетривких матеріалів", "Investment casting using quartz refractories", "Odlewanie metodą traconego wosku z użyciem kwarcowych materiałów ogniotrwałych"),
            ["cs.x0651"] = ("Лиття під низьким тиском і в кокіль без піщаних стрижнів, відцентрове лиття в металеві форми", "Low-pressure and permanent mold casting without sand cores, centrifugal casting in metal molds", "Odlewanie niskociśnieniowe i kokilowe bez rdzeni piaskowych, odlewanie odśrodkowe w formach metalowych"),
            ["cs.x0652"] = ("Лиття під тиском у металеві форми", "Die casting in metal molds", "Odlewanie ciśnieniowe w formach metalowych"),
            ["cs.x0653"] = ("Лиття у форми з рідких самотвердіючих сумішей", "Casting in fluid self-hardening sand molds", "Odlewanie w formach z ciekłych mas samoutwardzalnych"),
            ["cs.x0654"] = ("Лоботокарні верстати (1М692)", "Facing lathes (1М692)", "Tokarki tarczowe (1М692)"),
            ["cs.x0655"] = ("Лоток", "Tray", "Podajnik"),
            ["cs.x0656"] = ("Люк ревізійний {0}", "Inspection hatch {0}", "Klapa rewizyjna {0}"),
            ["cs.x0657"] = ("М.598.80", "M.598.80", "M.598.80"),
            ["cs.x0658"] = ("М.686.85", "M.686.85", "M.686.85"),
            ["cs.x0659"] = ("М.690.85", "M.690.85", "M.690.85"),
            ["cs.x0660"] = ("Магнітна защіпка (натискна)", "Magnetic push latch", "Zatrzask magnetyczny (dociskowy)"),
            ["cs.x0661"] = ("Макрос збережено: {0}", "Macro saved: {0}", "Makro zapisano: {0}"),
            ["cs.x0662"] = ("Макс. крок p_max, мм:", "Max. pitch p_max, mm:", "Maks. podziałka p_max, mm:"),
            ["cs.x0663"] = ("Макс: {0} т ({1}% преса)", "Max: {0} t ({1}% of press)", "Maks.: {0} t ({1}% prasy)"),
            ["cs.x0664"] = ("Маса поковки:", "Forging mass:", "Masa odkuwki:"),
            ["cs.x0665"] = ("Масштаб: 1 : {0}", "Scale: 1 : {0}", "Skala: 1 : {0}"),
            ["cs.x0666"] = ("Масштаб: {0} : 1", "Scale: {0} : 1", "Skala: {0} : 1"),
            ["cs.x0667"] = ("Матриця V = {0} мм (B_min = {1} мм)", "Die V = {0} mm (B_min = {1} mm)", "Matryca V = {0} mm (B_min = {1} mm)"),
            ["cs.x0668"] = ("Має бути:  {0} ({1})\n", "Nominal:   {0} ({1})\n", "Nominalny: {0} ({1})\n"),
            ["cs.x0669"] = ("Має залишитися хоча б 1 прес.", "At least 1 press brake must remain.", "Musi pozostać co najmniej 1 prasa."),
            ["cs.x0670"] = ("Метраж: поручень {0} м | стійки {1} м", "Total length: handrail {0} m | posts {1} m", "Metraż: poręcz {0} m | słupki {1} m"),
            ["cs.x0671"] = ("Множник: × {0}", "Multiplier: × {0}", "Mnożnik: × {0}"),
            ["cs.x0672"] = ("Мідь / Латунь (Л63 / М1)", "Copper / Brass (L63 / M1)", "Miedź / Mosiądz (L63 / M1)"),
            ["cs.x0673"] = ("Мідь / Латунь (Л63)", "Copper / Brass (CuZn37)", "Miedź / Mosiądz (M63)"),
            ["cs.x0674"] = ("Мідь М1 (8.96 г/см³)", "Copper C11000 / M1 (8.96 g/cm³)", "Miedź M1 (8.96 g/cm³)"),
            ["cs.x0675"] = ("Міжосьова: a = {0} мм | aw = {1} мм (αw = {2}°) | u = {3}", "Center distance: a = {0} mm | aw = {1} mm (αw = {2}°) | u = {3}", "Odległość osi: a = {0} mm | aw = {1} mm (αw = {2}°) | u = {3}"),
            ["cs.x0676"] = ("Мін. крок по осях 30×40 мм (комфорт 45 мм)", "Min. center pitch 30×40 mm (comfortable 45 mm)", "Min. rozstaw osiowy 30×40 mm (komfort 45 mm)"),
            ["cs.x0677"] = ("Мініатюрний", "Miniature", "Miniaturowe"),
            ["cs.x0678"] = ("На молотах", "On hammers", "Na młotach"),
            ["cs.x0679"] = ("На пресах", "On presses", "Na prasach"),
            ["cs.x0680"] = ("На підкладних штампах", "On impression dies", "Na matrycach otwartych"),
            ["cs.x0681"] = ("Навантаження ({0} т/м) перевищує ліміт матриці ({1} т/м)!", "Load ({0} t/m) exceeds die limit ({1} t/m)!", "Obciążenie ({0} t/m) przekracza limit matrycy ({1} t/m)!"),
            ["cs.x0682"] = ("Навантаження ({0} т/м) перевищує ліміт пуансона ({1} т/м)!", "Load ({0} t/m) exceeds punch limit ({1} t/m)!", "Obciążenie ({0} t/m) przekracza limit stempla ({1} t/m)!"),
            ["cs.x0683"] = ("Надлегкий", "Extra-light", "Bardzo lekkie"),
            ["cs.x0684"] = ("Найближчий ДСТУ: {0} (похибка {1}%)", "Nearest standard: {0} (error {1}%)", "Najbliższa norma: {0} (błąd {1}%)"),
            ["cs.x0685"] = ("Найкраща спроба ({0}): дефіцит {1} мм", "Best attempt ({0}): shortfall {1} mm", "Najlepsza próba ({0}): brak {1} mm"),
            ["cs.x0686"] = ("Напиши Python-скрипт на бібліотеці ezdxf (тільки стандартний модуль math, без numpy/shapely), який малює [ОПИС ФІГУРИ, НАПРИКЛАД: декоративний силует коропа шириною 200 мм для лазерної різки]. ", "Write a Python script using ezdxf (standard math module only, no numpy/shapely) that draws [SHAPE DESCRIPTION, E.G.: decorative carp silhouette 200 mm wide for laser cutting]. ", "Napisz skrypt Python z biblioteką ezdxf (tylko standardowy moduł math, bez numpy/shapely), który rysuje [OPIS KSZTAŁTU, NP.: dekoracyjną sylwetkę karpia o szerokości 200 mm do cięcia laserowego]. "),
            ["cs.x0687"] = ("Наплавлено: {0} кг", "Deposited: {0} kg", "Stopiwo: {0} kg"),
            ["cs.x0688"] = ("Напуск відкатного полотна ({0} мм) більший за ширину середнього стовпа ({1} мм)!", "Sliding leaf overlap ({0} mm) exceeds the center post width ({1} mm)!", "Zakład skrzydła przesuwnego ({0} mm) jest większy niż szerokość słupka środkowego ({1} mm)!"),
            ["cs.x0689"] = ("Напуск скла на метал: {0} мм з боків, {1} мм зверху/знизу", "Glass overlap on sheet metal: {0} mm sides, {1} mm top/bottom", "Zakładka szyby na blachę: {0} mm po bokach, {1} mm góra/dół"),
            ["cs.x0690"] = ("Напівавтомати притирочні вертикальні (3Е820Д)", "Vertical semi-auto lapping machines (3Е820Д)", "Półautomaty docierające pionowe (3Е820Д)"),
            ["cs.x0691"] = ("Напівавтомати токарні з ЧПК (1751Ф3)", "Semi-automatic CNC lathes (1751Ф3)", "Półautomaty tokarskie CNC (1751Ф3)"),
            ["cs.x0692"] = ("Напівавтоматичне MIG/MAG (дріт у захисному газі)", "Semi-automatic MIG/MAG (gas-shielded wire)", "Półautomatyczne MIG/MAG (drut w osłonie gazu)"),
            ["cs.x0693"] = ("Напівчистова", "Semi-finish", "Półwykańczająca"),
            ["cs.x0694"] = ("Нарізання мітчиком різьби в отворах (d=10...24)", "Internal hole tapping (d=10...24)", "Gwintowanie otworów gwintownikiem (d=10...24)"),
            ["cs.x0695"] = ("Нарізання різьблення на валу (d=32...120)", "External shaft threading (d=32...120)", "Nacinanie gwintu na wałku (d=32...120)"),
            ["cs.x0696"] = ("Натяг {0} .. {1} мкм", "Interference {0} .. {1} µm", "Wcisk {0} .. {1} µm"),
            ["cs.x0697"] = ("Натяг {0} .. Зазор +{1} мкм", "Interference {0} .. Clearance +{1} µm", "Wcisk {0} .. Luz +{1} µm"),
            ["cs.x0698"] = ("Не вдалося відкрити деталь (код помилки: {0}).", "Failed to open part (error code: {0}).", "Nie udało się otworzyć części (kod błędu: {0})."),
            ["cs.x0699"] = ("Не вдалося відкрити збірку (код помилки SolidWorks: {0}).", "Failed to open assembly (SolidWorks error code: {0}).", "Nie udało się otworzyć złożenia (kod błędu SolidWorks: {0})."),
            ["cs.x0700"] = ("Не вдалося відкрити креслення (код: {0}).", "Failed to open drawing (code: {0}).", "Nie udało się otworzyć rysunku (kod: {0})."),
            ["cs.x0701"] = ("Не вдалося експортувати розгортку (перевірте Flat-Pattern у деталі).", "Failed to export flat pattern (check Flat-Pattern in part).", "Nie udało się wyeksportować rozwinięcia (sprawdź Flat-Pattern w części)."),
            ["cs.x0702"] = ("Не вдалося запустити екземпляр SolidWorks.", "Failed to launch SolidWorks instance.", "Nie udało się uruchomić instancji SolidWorks."),
            ["cs.x0703"] = ("Не вдалося зберегти PDF через SolidWorks SaveAs.", "Failed to save PDF via SolidWorks SaveAs.", "Nie udało się zapisać PDF przez SolidWorks SaveAs."),
            ["cs.x0704"] = ("Не вдалося знайти 2D-профіль матриці у DXF.", "Could not find a 2D die profile in DXF.", "Nie udało się znaleźć profilu 2D matrycy w pliku DXF."),
            ["cs.x0705"] = ("Не вдалося знайти замкнутий 2D-профіль у DXF.", "Could not find a closed 2D profile in DXF.", "Nie udało się znaleźć zamkniętego profilu 2D w pliku DXF."),
            ["cs.x0706"] = ("Не вдалося отримати IModelDocExtension.", "Failed to get IModelDocExtension.", "Nie udało się uzyskać IModelDocExtension."),
            ["cs.x0707"] = ("Не вдалося отримати зображення для перегляду.", "Failed to obtain preview image.", "Nie udało się uzyskać obrazu podglądu."),
            ["cs.x0708"] = ("Не вдалося прочитати файл списку:\n", "Failed to read list file:\n", "Nie udało się odczytać pliku listy:\n"),
            ["cs.x0709"] = ("Не вдалося прочитати файл черги:\n", "Failed to read queue file:\n", "Nie udało się odczytać pliku kolejki:\n"),
            ["cs.x0710"] = ("Не вдалося створити конфігурацію '{0}'.", "Failed to create configuration '{0}'.", "Nie udało się utworzyć konfiguracji '{0}'."),
            ["cs.x0711"] = ("Не вибрано жодної деталі (поставте прапорці ✓ навпроти потрібних деталей).", "No parts selected (check ✓ next to the required parts).", "Nie wybrano żadnej części (zaznacz pola ✓ przy wymaganych częściach)."),
            ["cs.x0712"] = ("Не вказано принтер для друку PDF.", "No printer specified for PDF printing.", "Nie wskazano drukarki do wydruku PDF."),
            ["cs.x0713"] = ("Не листовий метал", "Not sheet metal", "Nie jest blachą"),
            ["cs.x0714"] = ("Невідомий", "Unknown", "Nieznany"),
            ["cs.x0715"] = ("Недоступний", "Unavailable", "Niedostępna"),
            ["cs.x0716"] = ("Нейтральна лінія (K = {0})", "Neutral axis (K = {0})", "Warstwa obojętna (K = {0})"),
            ["cs.x0717"] = ("Немає геометрії для збереження.", "No geometry to save.", "Brak geometrii do zapisania."),
            ["cs.x0718"] = ("Немає паперу", "Out of paper", "Brak papieru"),
            ["cs.x0719"] = ("Нержавійка (EN 10088-2)", "Stainless steel (EN 10088-2)", "Stal nierdzewna (EN 10088-2)"),
            ["cs.x0720"] = ("Нержавійка AISI 304 (7900)", "Stainless steel AISI 304 (7900)", "Stal nierdzewna AISI 304 (7900)"),
            ["cs.x0721"] = ("Нержавіюча сталь (AISI 304 / 430)", "Stainless steel (AISI 304 / 430)", "Stal nierdzewna (AISI 304 / 430)"),
            ["cs.x0722"] = ("Нержавіюча сталь AISI 304 (7.90 г/см³)", "Stainless steel AISI 304 (7.90 g/cm³)", "Stal nierdzewna AISI 304 (7.90 g/cm³)"),
            ["cs.x0723"] = ("Несучі колони, ферми", "Load-bearing columns, trusses", "Słupy nośne, kratownice"),
            ["cs.x0724"] = ("Нетермообробні чорні та кольорові тугоплавкі сплави та термообробні кольорові легкі сплави", "Non-heat-treatable ferrous & refractory non-ferrous alloys, and heat-treatable light non-ferrous alloys", "Nieobrabialne cieplnie stopy żelaza i trudno topliwe nieżelazne oraz obrabialne cieplnie lekkie stopy nieżelazne"),
            ["cs.x0725"] = ("Низ: стовп {0}мм | стулка +{1}мм", "Bottom: post {0}mm | leaf +{1}mm", "Dół: słupek {0}mm | skrzydło +{1}mm"),
            ["cs.x0726"] = ("Нормальна", "Normal", "Zwykła"),
            ["cs.x0727"] = ("Обдирання IT 14", "Heavy roughing IT 14", "Zdzieranie IT 14"),
            ["cs.x0728"] = ("Обдирання IT 16", "Roughing IT 16", "Obróbka zgrubna IT 16"),
            ["cs.x0729"] = ("Обдирання IT 17", "Heavy roughing IT 17", "Zdzieranie IT 17"),
            ["cs.x0730"] = ("Оберіть деталі SolidWorks (.SLDPRT)", "Select SolidWorks parts (.SLDPRT)", "Wybierz części SolidWorks (.SLDPRT)"),
            ["cs.x0731"] = ("Оберіть збірку SolidWorks (.SLDASM)", "Select SolidWorks assembly (.SLDASM)", "Wybierz złożenie SolidWorks (.SLDASM)"),
            ["cs.x0732"] = ("Оберіть креслення SolidWorks (.SLDDRW) або готові PDF", "Select SolidWorks drawings (.SLDDRW) or ready PDFs", "Wybierz rysunki SolidWorks (.SLDDRW) lub gotowe pliki PDF"),
            ["cs.x0733"] = ("Оберіть папку для збереження DXF", "Select folder to save DXF files", "Wybierz folder do zapisu plików DXF"),
            ["cs.x0734"] = ("Оберіть папку для збереження DXF-файлів.", "Select a folder to save DXF files.", "Wybierz folder do zapisu plików DXF."),
            ["cs.x0735"] = ("Оберіть папку для збереження PDF", "Select folder to save PDF files", "Wybierz folder do zapisu plików PDF"),
            ["cs.x0736"] = ("Оберіть папку проєкту", "Select project folder", "Wybierz folder projektu"),
            ["cs.x0737"] = ("Оберіть папку(и) з деталями (.SLDPRT)", "Select folder(s) with parts (.SLDPRT)", "Wybierz folder(y) z częściami (.SLDPRT)"),
            ["cs.x0738"] = ("Оберіть папку(и) з кресленнями (.SLDDRW / .PDF)", "Select folder(s) with drawings (.SLDDRW / .PDF)", "Wybierz folder(y) z rysunkami (.SLDDRW / .PDF)"),
            ["cs.x0739"] = ("Оберіть принтер або PDF для цього файлу.", "Select a printer or PDF for this file.", "Wybierz drukarkę lub PDF dla tego pliku."),
            ["cs.x0740"] = ("Оберіть файл збірки SolidWorks (.SLDASM)", "Select SolidWorks assembly file (.SLDASM)", "Wybierz plik złożenia SolidWorks (.SLDASM)"),
            ["cs.x0741"] = ("Оберіть хоча б одну операцію механічної обробки.", "Select at least one machining operation.", "Wybierz co najmniej jedną operację obróbki skrawaniem."),
            ["cs.x0742"] = ("Обладнання / тип:", "Equipment / type:", "Urządzenie / typ:"),
            ["cs.x0743"] = ("Обробка ({0}/{1}): {2}…", "Processing ({0}/{1}): {2}…", "Przetwarzanie ({0}/{1}): {2}…"),
            ["cs.x0744"] = ("Обробка зубців черв'ячних коліс (D=100...400)", "Worm gear tooth cutting (D=100...400)", "Obróbka uzębień ślimacznic (D=100...400)"),
            ["cs.x0745"] = ("Оновлено {0} рядків із пресетом «{1}».", "Updated {0} rows with preset \"{1}\".", "Zaktualizowano {0} wierszy z presetem „{1}”."),
            ["cs.x0746"] = ("Оранжева перемичка хвіртки (під замок)", "Orange wicket lock crossbar", "Pomarańczowa poprzeczka furtki (pod zamek)"),
            ["cs.x0747"] = ("Оранжевий розкіс (діагональ)", "Orange brace (diagonal)", "Pomarańczowy zastrzał (przekątna)"),
            ["cs.x0748"] = ("Оранжевий розкіс (хрест X)", "Orange brace (X-cross)", "Pomarańczowy zastrzał (krzyż X)"),
            ["cs.x0749"] = ("Оранжевий розкіс противаги", "Orange counterweight brace", "Pomarańczowy zastrzał przeciwwagi"),
            ["cs.x0750"] = ("Оранжевий розкіс хвіртки", "Orange wicket gate brace", "Pomarańczowy zastrzał furtki"),
            ["cs.x0751"] = ("Оранжевий: {0} м", "Orange: {0} m", "Pomarańczowy: {0} m"),
            ["cs.x0752"] = ("Оранжеві верт. стійки (крок {0} мм)", "Orange vert. pickets (pitch {0} mm)", "Pomarańczowe pion. słupki (rozstaw {0} mm)"),
            ["cs.x0753"] = ("Оранжеві верт. хвіртки (крок {0} мм)", "Orange vert. wicket pickets (pitch {0} mm)", "Pomarańczowe pion. furtki (rozstaw {0} mm)"),
            ["cs.x0754"] = ("Оранжеві гориз. перемички (крок {0} мм)", "Orange horiz. rails (pitch {0} mm)", "Pomarańczowe poz. poprzeczki (rozstaw {0} mm)"),
            ["cs.x0755"] = ("Оранжеві гориз. хвіртки (крок {0} мм)", "Orange horiz. wicket rails (pitch {0} mm)", "Pomarańczowe poz. furtki (rozstaw {0} mm)"),
            ["cs.x0756"] = ("Орієнтація: {0} | Запас (з урахуванням зазору {1} мм): мін. {2} мм", "Orientation: {0} | Margin (incl. {1} mm clearance): min {2} mm", "Orientacja: {0} | Zapas (z luzem {1} mm): min. {2} mm"),
            ["cs.x0757"] = ("Орієнтовна маса секції: {0} кг", "Estimated section mass: {0} kg", "Szacowana masa sekcji: {0} kg"),
            ["cs.x0758"] = ("Основний крок", "Coarse pitch", "Skok zwykły"),
            ["cs.x0759"] = ("Отворів: {0} шт", "Holes: {0} pcs", "Otworów: {0} szt."),
            ["cs.x0760"] = ("Отворів: {0} шт ({1}×{2})", "Holes: {0} pcs ({1}×{2})", "Otworów: {0} szt. ({1}×{2})"),
            ["cs.x0761"] = ("Отвір Ø{0} мм", "Hole Ø{0} mm", "Otwór Ø{0} mm"),
            ["cs.x0762"] = ("Отвір під {0} ({1})", "Clearance hole for {0} ({1})", "Otwór pod {0} ({1})"),
            ["cs.x0763"] = ("Отвір під нарізання різьби", "Tap drill hole", "Otwór pod gwintowanie"),
            ["cs.x0764"] = ("Офлайн", "Offline", "Offline"),
            ["cs.x0765"] = ("Оцинкована листова сталь (DX51D)", "Galvanized sheet steel (DX51D)", "Blacha stalowa ocynkowana (DX51D)"),
            ["cs.x0766"] = ("Оцинкована сталь (+~0.03 мм цинку)", "Galvanized steel (+~0.03 mm zinc)", "Stal ocynkowana (+~0.03 mm cynku)"),
            ["cs.x0767"] = ("Очистити весь список деталей ({0} шт.)?", "Clear the entire parts list ({0} pcs)?", "Wyczyścić całą listę części ({0} szt.)?"),
            ["cs.x0768"] = ("Очистити всю чергу друку ({0} файлів)?", "Clear the entire print queue ({0} files)?", "Wyczyścić całą kolejkę drukowania ({0} plików)?"),
            ["cs.x0769"] = ("Очищення проєкту", "Project Cleanup", "Czyszczenie projektu"),
            ["cs.x0770"] = ("Очікує (збережено)", "Pending (saved)", "Oczekuje (zapisano)"),
            ["cs.x0771"] = ("Папка збереження", "Output Folder", "Folder zapisu"),
            ["cs.x0772"] = ("Параметри: лист S = {0} мм | матриця V = {1} мм | Rі = {2} мм", "Parameters: sheet S = {0} mm | V-die = {1} mm | Ri = {2} mm", "Parametry: blacha S = {0} mm | matryca V = {1} mm | Ri = {2} mm"),
            ["cs.x0773"] = ("Пауза", "Paused", "Wstrzymano"),
            ["cs.x0774"] = ("Перегляд", "Preview", "Podgląd"),
            ["cs.x0775"] = ("Перемичка до краю: {0} мм", "Edge web: {0} mm", "Mostek do krawędzi: {0} mm"),
            ["cs.x0776"] = ("Перемичка: {0} мм", "Web: {0} mm", "Mostek: {0} mm"),
            ["cs.x0777"] = ("Перемістити {0} файлів у папку _Unused_Backup?", "Move {0} files to the _Unused_Backup folder?", "Przenieść {0} plików do folderu _Unused_Backup?"),
            ["cs.x0778"] = ("Переміщено в _Unused_Backup: {0} файлів.", "Moved to _Unused_Backup: {0} files.", "Przeniesiono do _Unused_Backup: {0} plików."),
            ["cs.x0779"] = ("Переріз збережено в DXF:\n{0}", "Cross-section saved to DXF:\n{0}", "Przekrój zapisano w DXF:\n{0}"),
            ["cs.x0780"] = ("Перехідна напружена", "Locational transition (tight)", "Mieszane ciasne"),
            ["cs.x0781"] = ("Перехідна туга", "Heavy transition (push)", "Mieszane bardzo ciasne"),
            ["cs.x0782"] = ("Перехідна щільна", "Locational transition (snug)", "Mieszane przylgowe"),
            ["cs.x0783"] = ("Плоскошліфувальні з круглим столом (3Д741В)", "Rotary-table surface grinders (3Д741В)", "Szlifierki do płaszczyzn ze stołem obrotowym (3Д741В)"),
            ["cs.x0784"] = ("Плоскошліфувальні з прямокутним столом (3Д722)", "Rectangular-table surface grinders (3Д722)", "Szlifierki do płaszczyzn ze stołem prostokątnym (3Д722)"),
            ["cs.x0785"] = ("Площа заповнення: {0} м²", "Infill area: {0} m²", "Powierzchnia wypełnienia: {0} m²"),
            ["cs.x0786"] = ("Поворот (В×Г×Ш)", "Rotated (H×D×W)", "Obrót (W×G×S)"),
            ["cs.x0787"] = ("Поворот (Г×Ш×В)", "Rotated (D×W×H)", "Obrót (G×S×W)"),
            ["cs.x0788"] = ("Поворот 90° по глибині (Г×В×Ш)", "90° depth rotation (D×H×W)", "Obrót 90° w głąb (G×W×S)"),
            ["cs.x0789"] = ("Поворот 90° у площині (В×Ш×Г)", "90° in-plane rotation (H×W×D)", "Obrót 90° w płaszczyźnie (W×S×G)"),
            ["cs.x0790"] = ("Поворот на бік (Ш×Г×В)", "Tipped on side (W×D×H)", "Obrót na bok (S×G×W)"),
            ["cs.x0791"] = ("Поворотний метелик під тригранник (8 мм)", "Quarter-turn triangle key lock (8 mm)", "Zamek motylkowy na klucz trójkątny (8 mm)"),
            ["cs.x0792"] = ("Подвійний D-виріз (Double-D)", "Double-D cutout", "Wycięcie podwójne D (Double-D)"),
            ["cs.x0793"] = ("Поздовжньо-стругальні двостойкові (7112)", "Double-column planers (7112)", "Strugarki wzdłużne dwustojakowe (7112)"),
            ["cs.x0794"] = ("Поздовжньо-фрезерні двостоїчні (6Г610)", "Double-column plano-milling machines (6Г610)", "Frezarki bramowe wzdłużne dwustojakowe (6Г610)"),
            ["cs.x0795"] = ("Позначення на кресленні:", "Drawing legend:", "Oznaczenia na rysunku:"),
            ["cs.x0796"] = ("Полиця #{0} ({1} мм) коротша за B_min матриці ({2} мм) — провалиться в ручай V={3}!", "Flange #{0} ({1} mm) is shorter than die B_min ({2} mm) — will drop into V={3} opening!", "Półka #{0} ({1} mm) jest krótsza niż B_min matrycy ({2} mm) — wpadnie w rowek V={3}!"),
            ["cs.x0797"] = ("Полиця A (мм):", "Flange A (mm):", "Półka A (mm):"),
            ["cs.x0798"] = ("Полиця B (мм):", "Flange B (mm):", "Półka B (mm):"),
            ["cs.x0799"] = ("Полиця s:", "Flange s:", "Półka s:"),
            ["cs.x0800"] = ("Полиця t:", "Flange t:", "Stopka t:"),
            ["cs.x0801"] = ("Полоса {0}×{1} мм, L={2} мм", "Flat bar {0}×{1} mm, L={2} mm", "Płaskownik {0}×{1} mm, L={2} mm"),
            ["cs.x0802"] = ("Полотно дверей: {0} × {1} мм (розгортка {2} × {3} мм)", "Door panel: {0} × {1} mm (flat pattern {2} × {3} mm)", "Płat drzwi: {0} × {1} mm (rozwinięcie {2} × {3} mm)"),
            ["cs.x0803"] = ("Полірувальні двосторонні підвищеної точності (3Б854)", "Double-ended high-accuracy polishing machines (3Б854)", "Polerki dwustronne podwyższonej dokładności (3Б854)"),
            ["cs.x0804"] = ("Помилка буфера обміну: {0}", "Clipboard error: {0}", "Błąd schowka: {0}"),
            ["cs.x0805"] = ("Помилка друку PDF: ", "PDF print error: ", "Błąd drukowania PDF: "),
            ["cs.x0806"] = ("Помилка друку: ", "Print error: ", "Błąd drukowania: "),
            ["cs.x0807"] = ("Помилка експорту DXF", "DXF Export Error", "Błąd eksportu DXF"),
            ["cs.x0808"] = ("Помилка експорту: ", "Export error: ", "Błąd eksportu: "),
            ["cs.x0809"] = ("Помилка збереження файлу: {0}", "File save error: {0}", "Błąd zapisu pliku: {0}"),
            ["cs.x0810"] = ("Помилка збереження: ", "Save error: ", "Błąd zapisu: "),
            ["cs.x0811"] = ("Помилка конвеєрного друку", "Batch Print Error", "Błąd drukowania wsadowego"),
            ["cs.x0812"] = ("Помилка пошуку деталей", "Part Search Error", "Błąd wyszukiwania części"),
            ["cs.x0813"] = ("Помилка пошуку: ", "Search error: ", "Błąd wyszukiwania: "),
            ["cs.x0814"] = ("Помилка сканування", "Scan Error", "Błąd skanowania"),
            ["cs.x0815"] = ("Помилки: {0}", "Errors: {0}", "Błędy: {0}"),
            ["cs.x0816"] = ("Понад 0,25 до 4", "Over 0.25 to 4", "Powyżej 0,25 do 4"),
            ["cs.x0817"] = ("Понад 10 до 18 мм", "Over 10 to 18 mm", "Powyżej 10 do 18 mm"),
            ["cs.x0818"] = ("Понад 100 до 200", "Over 100 to 200", "Powyżej 100 do 200"),
            ["cs.x0819"] = ("Понад 120 до 180 мм", "Over 120 to 180 mm", "Powyżej 120 do 180 mm"),
            ["cs.x0820"] = ("Понад 1250 до 3150 г", "Over 1250 to 3150 g", "Powyżej 1250 do 3150 g"),
            ["cs.x0821"] = ("Понад 1250 до 3150 мм", "Over 1250 to 3150 mm", "Powyżej 1250 do 3150 mm"),
            ["cs.x0822"] = ("Понад 18 до 30 мм", "Over 18 to 30 mm", "Powyżej 18 do 30 mm"),
            ["cs.x0823"] = ("Понад 180 до 250 мм", "Over 180 to 250 mm", "Powyżej 180 do 250 mm"),
            ["cs.x0824"] = ("Понад 180 до 500 г", "Over 180 to 500 g", "Powyżej 180 do 500 g"),
            ["cs.x0825"] = ("Понад 25 до 40", "Over 25 to 40", "Powyżej 25 do 40"),
            ["cs.x0826"] = ("Понад 30 до 50 мм", "Over 30 to 50 mm", "Powyżej 30 do 50 mm"),
            ["cs.x0827"] = ("Понад 30 до 80 мм", "Over 30 to 80 mm", "Powyżej 30 do 80 mm"),
            ["cs.x0828"] = ("Понад 3150 до 6300 г", "Over 3150 to 6300 g", "Powyżej 3150 do 6300 g"),
            ["cs.x0829"] = ("Понад 3150 до 6300 мм", "Over 3150 to 6300 mm", "Powyżej 3150 do 6300 mm"),
            ["cs.x0830"] = ("Понад 4 до 25", "Over 4 to 25", "Powyżej 4 do 25"),
            ["cs.x0831"] = ("Понад 40 до 100", "Over 40 to 100", "Powyżej 40 do 100"),
            ["cs.x0832"] = ("Понад 50 до 80 мм", "Over 50 to 80 mm", "Powyżej 50 do 80 mm"),
            ["cs.x0833"] = ("Понад 500 до 1250 г", "Over 500 to 1250 g", "Powyżej 500 do 1250 g"),
            ["cs.x0834"] = ("Понад 500 до 1250 мм", "Over 500 to 1250 mm", "Powyżej 500 do 1250 mm"),
            ["cs.x0835"] = ("Понад 6300 до 10000 г", "Over 6300 to 10000 g", "Powyżej 6300 do 10000 g"),
            ["cs.x0836"] = ("Понад 6300 мм", "Over 6300 mm", "Powyżej 6300 mm"),
            ["cs.x0837"] = ("Понад 80 до 120 мм", "Over 80 to 120 mm", "Powyżej 80 do 120 mm"),
            ["cs.x0838"] = ("Понад 80 до 180 мм", "Over 80 to 180 mm", "Powyżej 80 do 180 mm"),
            ["cs.x0839"] = ("Поперечно-гвинтовий", "Cross-helical rolled", "Walcowany poprzeczno-śrubowo"),
            ["cs.x0840"] = ("Поперечно-стругальні (7307)", "Shaping machines (7307)", "Strugarki poprzeczne (7307)"),
            ["cs.x0841"] = ("Потрібне зусилля ({0} т) перевищує потужність преса ({1} т)!", "Required force ({0} t) exceeds press capacity ({1} t)!", "Wymagana siła ({0} t) przekracza nacisk prasy ({1} t)!"),
            ["cs.x0842"] = ("Початковий кут φ0, °:", "Start angle φ0, °:", "Kąt początkowy φ0, °:"),
            ["cs.x0843"] = ("Пошук деталей…", "Searching for parts…", "Wyszukiwanie części…"),
            ["cs.x0844"] = ("Пошук зі збірки", "Search from Assembly", "Wyszukiwanie ze złożenia"),
            ["cs.x0845"] = ("Пошук креслень (.SLDDRW) для деталей збірки…", "Searching for drawings (.SLDDRW) of assembly parts…", "Wyszukiwanie rysunków (.SLDDRW) dla części złożenia…"),
            ["cs.x0846"] = ("Прес", "Press brake", "Prasa"),
            ["cs.x0847"] = ("Прес: {0}", "Press: {0}", "Prasa: {0}"),
            ["cs.x0848"] = ("Пресет ", "Preset ", "Preset "),
            ["cs.x0849"] = ("Пресет «{0}» видалено.", "Preset \"{0}\" deleted.", "Preset „{0}” usunięto."),
            ["cs.x0850"] = ("Пресет «{0}» застосовано до {1} файлів.", "Preset \"{0}\" applied to {1} files.", "Preset „{0}” zastosowano do {1} plików."),
            ["cs.x0851"] = ("Пресет «{0}» застосовано до всіх файлів ({1}).", "Preset \"{0}\" applied to all files ({1}).", "Preset „{0}” zastosowano do wszystkich plików ({1})."),
            ["cs.x0852"] = ("Пресет «{0}» збережено.", "Preset \"{0}\" saved.", "Preset „{0}” zapisano."),
            ["cs.x0853"] = ("Пресова (натяг)", "Press fit (interference)", "Wtłaczane (wcisk)"),
            ["cs.x0854"] = ("Прецизійні напрямні, втулки кондукторів, золотники", "Precision guides, drill jig bushings, spool valves", "Precyzyjne prowadnice, tuleje wiertarskie, suwaki rozdzielaczy"),
            ["cs.x0855"] = ("При відкритті на 180° права стулка ({0} мм) заходить за середній стовп ({1} мм) на {2} мм і перетинається з хвірткою!", "When opened 180°, the right leaf ({0} mm) extends past the center post ({1} mm) by {2} mm and collides with the wicket gate!", "Przy otwarciu o 180° prawe skrzydło ({0} mm) zachodzi za słupek środkowy ({1} mm) o {2} mm i koliduje z furtką!"),
            ["cs.x0856"] = ("Прилади та вентиляція", "Instruments and ventilation", "Mierniki i wentylacja"),
            ["cs.x0857"] = ("Примітка: відстань міряється від ВНУТРІШНЬОЇ площини сусідньої полиці (лінії згину) до НАЙБЛИЖЧОГО КРАЮ отвору (не до центру!).", "Note: distance is measured from the INNER plane of the adjacent flange (bend line) to the NEAREST EDGE of the hole (not the center!).", "Uwaga: odległość mierzy się od WEWNĘTRZNEJ płaszczyzny sąsiedniej półki (linii gięcia) do NAJBLIŻSZEJ KRAWĘDZI otworu (nie do środka!)."),
            ["cs.x0858"] = ("Принтер «{0}» не знайдено.", "Printer \"{0}\" not found.", "Nie znaleziono drukarki „{0}”."),
            ["cs.x0859"] = ("Промислове обладнання", "Industrial equipment", "Urządzenia przemysłowe"),
            ["cs.x0860"] = ("Пропущено", "Skipped", "Pominięto"),
            ["cs.x0861"] = ("Пропущено (DXF вже є)", "Skipped (DXF already exists)", "Pominięto (DXF już istnieje)"),
            ["cs.x0862"] = ("Пропущено (DXF є)", "Skipped (DXF exists)", "Pominięto (DXF istnieje)"),
            ["cs.x0863"] = ("Пропущено (вже PDF)", "Skipped (already PDF)", "Pominięto (już jest PDF)"),
            ["cs.x0864"] = ("Пропущено (відсутній Sheet Metal / Flat Pattern)", "Skipped (no Sheet Metal / Flat Pattern)", "Pominięto (brak Sheet Metal / Flat Pattern)"),
            ["cs.x0865"] = ("Пропущено: {0}", "Skipped: {0}", "Pominięto: {0}"),
            ["cs.x0866"] = ("Проріз {0} мм", "Opening {0} mm", "Światło {0} mm"),
            ["cs.x0867"] = ("Прорізне / електрозаклепка (П)", "Slot / plug weld (P)", "Spoina otworowa / elektrozaklepka (P)"),
            ["cs.x0868"] = ("Проступ b          = {0} мм (з навісом: {1} мм)", "Tread depth b      = {0} mm (with nosing: {1} mm)", "Głębokość stopnia b = {0} mm (z noskiem: {1} mm)"),
            ["cs.x0869"] = ("Протяжка отворів та шпонкових канавок", "Broaching of holes and keyways", "Przeciąganie otworów i rowków wpustowych"),
            ["cs.x0870"] = ("Профіль: {0}", "Profile: {0}", "Profil: {0}"),
            ["cs.x0871"] = ("Процес SLDWORKS.exe вже запущений (можливо, SolidWorks ще завантажується або запущений від імені адміністратора). Зачекайте завершення запуску SW або запустіть ToolArmory з тими самими правами.", "SLDWORKS.exe is already running (SolidWorks may still be loading or running as Administrator). Wait for SW to finish starting or run ToolArmory with the same privileges.", "Proces SLDWORKS.exe jest już uruchomiony (SolidWorks może się jeszcze ładować lub działać jako administrator). Poczekaj na uruchomienie SW lub uruchom ToolArmory z takimi samymi uprawnieniami."),
            ["cs.x0872"] = ("Пружина / Вісь", "Spring / Axle", "Sprężyna / Oś"),
            ["cs.x0873"] = ("Пружина / Кріплення спец.", "Spring / Custom fastener", "Sprężyna / Element złączny spec."),
            ["cs.x0874"] = ("Прямий пуансон R0.8 (стандарт)", "Straight punch R0.8 (standard)", "Stempel prosty R0.8 (standard)"),
            ["cs.x0875"] = ("Пуансон R_p = {0} мм", "Punch R_p = {0} mm", "Stempel R_p = {0} mm"),
            ["cs.x0876"] = ("Пуансон прямий R0.8", "Straight punch R0.8", "Stempel prosty R0.8"),
            ["cs.x0877"] = ("Пуансон: {0} | Матриця: V={1} (B_min={2})", "Punch: {0} | Die: V={1} (B_min={2})", "Stempel: {0} | Matryca: V={1} (B_min={2})"),
            ["cs.x0878"] = ("Півширина ручая матриці V/2 = {0} мм", "Half V-die opening V/2 = {0} mm", "Połowa szerokości rowka matrycy V/2 = {0} mm"),
            ["cs.x0879"] = ("Під болт M10 (свердлити Ø12)", "For M10 bolt (drill Ø12)", "Pod śrubę M10 (wiercić Ø12)"),
            ["cs.x0880"] = ("Під болт M12 (свердлити Ø15)", "For M12 bolt (drill Ø15)", "Pod śrubę M12 (wiercić Ø15)"),
            ["cs.x0881"] = ("Під болт M16 (свердлити Ø20)", "For M16 bolt (drill Ø20)", "Pod śrubę M16 (wiercić Ø20)"),
            ["cs.x0882"] = ("Під болт M6 (свердлити Ø8)", "For M6 bolt (drill Ø8)", "Pod śrubę M6 (wiercić Ø8)"),
            ["cs.x0883"] = ("Під болт M8 (свердлити Ø10)", "For M8 bolt (drill Ø10)", "Pod śrubę M8 (wiercić Ø10)"),
            ["cs.x0884"] = ("Під ключ (шестикутник) S, мм:", "Across flats (hex) S, mm:", "Pod klucz (sześciokąt) S, mm:"),
            ["cs.x0885"] = ("Під різьбу {0}", "For thread {0}", "Pod gwint {0}"),
            ["cs.x0886"] = ("Підвищена", "Enhanced", "Podwyższona"),
            ["cs.x0887"] = ("Підйомів: {0} шт  |  Сходинок: {1} шт", "Risers: {0} pcs  |  Treads: {1} pcs", "Podstopni: {0} szt.  |  Stopni: {1} szt."),
            ["cs.x0888"] = ("Підтвердження", "Confirmation", "Potwierdzenie"),
            ["cs.x0889"] = ("Підшипники ковзання, напрямні, вали, що вільно обертаються", "Plain bearings, guides, freely rotating shafts", "Łożyska ślizgowe, prowadnice, swobodnie obracające się wały"),
            ["cs.x0890"] = ("Радіально-свердлильні (2К52)", "Radial drilling machines (2К52)", "Wiertarki promieniowe (2К52)"),
            ["cs.x0891"] = ("Разом орієнтовна маса: {0} кг", "Total estimated mass: {0} kg", "Łączna szacowana masa: {0} kg"),
            ["cs.x0892"] = ("Рама воріт (вертикалі)", "Gate frame (verticals)", "Rama bramy (piony)"),
            ["cs.x0893"] = ("Рама воріт (горизонталі)", "Gate frame (horizontals)", "Rama bramy (poziomy)"),
            ["cs.x0894"] = ("Рама зварна", "Welded frame", "Rama spawana"),
            ["cs.x0895"] = ("Рама стулки (вертикалі)", "Leaf frame (verticals)", "Rama skrzydła (piony)"),
            ["cs.x0896"] = ("Рама стулки (горизонталі)", "Leaf frame (horizontals)", "Rama skrzydła (poziomy)"),
            ["cs.x0897"] = ("Рама хвіртки (вертикалі)", "Wicket gate frame (verticals)", "Rama furtki (pionowe)"),
            ["cs.x0898"] = ("Рама хвіртки (горизонталі)", "Wicket gate frame (horizontals)", "Rama furtki (poziome)"),
            ["cs.x0899"] = ("Рама: {0} м", "Frame: {0} m", "Rama: {0} m"),
            ["cs.x0900"] = ("Рамка 48×48 мм", "Bezel 48×48 mm", "Ramka 48×48 mm"),
            ["cs.x0901"] = ("Рамка 72×72 мм", "Bezel 72×72 mm", "Ramka 72×72 mm"),
            ["cs.x0902"] = ("Решітка настилу 30×3 (29 кг/м²)", "Steel grating 30×3 (29 kg/m²)", "Krata pomostowa 30×3 (29 kg/m²)"),
            ["cs.x0903"] = ("Решітка фільтра 105×105", "Filter grille 105×105", "Kratka filtra 105×105"),
            ["cs.x0904"] = ("Решітка фільтра 148×148", "Filter grille 148×148", "Kratka filtra 148×148"),
            ["cs.x0905"] = ("Решітка фільтра 92×92", "Filter grille 92×92", "Kratka filtra 92×92"),
            ["cs.x0906"] = ("Ригелі (леєри): {0} рядів × {1} мм", "Rails (mid-bars): {0} rows × {1} mm", "Poprzeczki (relingi): {0} rzędy × {1} mm"),
            ["cs.x0907"] = ("Розвертка чистова", "Finish reaming", "Rozwiercanie wykańczające"),
            ["cs.x0908"] = ("Розвертка чорнова", "Rough reaming", "Rozwiercanie zgrubne"),
            ["cs.x0909"] = ("Розгортання плаваючою розгорткою за 7-м квалітетом", "Floating reaming to IT7", "Rozwiercanie rozwiertakiem pływającym w klasie IT7"),
            ["cs.x0910"] = ("Розгортка плаваючою розгорткою за 9-м квалітетом", "Floating reaming to IT9", "Rozwiercanie rozwiertakiem pływającym w klasie IT9"),
            ["cs.x0911"] = ("Розкладка сітки", "Grid layout", "Układ siatki"),
            ["cs.x0912"] = ("Розмір виливка:", "Casting dimension:", "Wymiar odlewu:"),
            ["cs.x0913"] = ("Розмір виливка: {0} мм", "Casting size: {0} mm", "Wymiar odlewu: {0} mm"),
            ["cs.x0914"] = ("Розмір деталі має бути більшим за 0.", "Part size must be greater than 0.", "Wymiar detalu musi być większy od 0."),
            ["cs.x0915"] = ("Розмір поковки: {0} мм", "Forging size: {0} mm", "Wymiar odkuwki: {0} mm"),
            ["cs.x0916"] = ("Розмір, м:", "Dimension, m:", "Wymiar, m:"),
            ["cs.x0917"] = ("Розсвердлювання d=20...60", "Core drilling d=20...60", "Powiercanie d=20...60"),
            ["cs.x0918"] = ("Розточування отворів на токарному верстаті", "Hole boring on a lathe", "Wytaczanie otworów na tokarce"),
            ["cs.x0919"] = ("Рулон", "Roll", "Rola"),
            ["cs.x0920"] = ("Різниця:   {0}\n", "Deviation: {0}\n", "Odchyłka:  {0}\n"),
            ["cs.x0921"] = ("Різьбошліфувальні універсальні високої точності (5К822Г)", "Universal high-precision thread grinders (5К822Г)", "Szlifierki uniwersalne do gwintów wysokiej dokładności (5К822Г)"),
            ["cs.x0922"] = ("С1 — Проста (Gф / Gзаг > 0,63)", "C1 — Simple (G_f / G_blank > 0.63)", "C1 — Prosta (G_f / G_pół > 0,63)"),
            ["cs.x0923"] = ("С2 — Середня (0,32 < Gф / Gзаг ≤ 0,63)", "C2 — Medium (0.32 < G_f / G_blank ≤ 0.63)", "C2 — Średnia (0,32 < G_f / G_pół ≤ 0,63)"),
            ["cs.x0924"] = ("С3 — Складна (0,16 < Gф / Gзаг ≤ 0,32)", "C3 — Complex (0.16 < G_f / G_blank ≤ 0.32)", "C3 — Złożona (0,16 < G_f / G_pół ≤ 0,32)"),
            ["cs.x0925"] = ("С4 — Особливо складна (Gф / Gзаг ≤ 0,16)", "C4 — Extra complex (G_f / G_blank ≤ 0.16)", "C4 — Bardzo złożona (G_f / G_pół ≤ 0,16)"),
            ["cs.x0926"] = ("Самоперетин деталі: полиця #{0} впирається у полицю #{1}!", "Part self-intersection: flange #{0} interferes with flange #{1}!", "Samoprzecięcie detalu: półka #{0} koliduje z półką #{1}!"),
            ["cs.x0927"] = ("Свердлильно-фрезерно-розточувальні з ЧПК (6М140Ф3)", "CNC drilling-milling-boring centers (6М140Ф3)", "Centra wiertarsko-frezarsko-wytaczarskie CNC (6М140Ф3)"),
            ["cs.x0928"] = ("Свердло Ø{0} мм", "Drill Ø{0} mm", "Wiertło Ø{0} mm"),
            ["cs.x0929"] = ("Свердло під різьбу: Ø{0} мм | Прохідний: {1} мм | ", "Tap drill: Ø{0} mm | Clearance: {1} mm | ", "Wiertło pod gwint: Ø{0} mm | Przelot: {1} mm | "),
            ["cs.x0930"] = ("Свердління отворів", "Hole drilling", "Wiercenie otworów"),
            ["cs.x0931"] = ("Середн.: {0}мм", "Mid: {0}mm", "Środ.: {0}mm"),
            ["cs.x0932"] = ("Середні навантаження (гільза Ø12)", "Medium loads (sleeve Ø12)", "Średnie obciążenia (tuleja Ø12)"),
            ["cs.x0933"] = ("Середній", "Medium", "Średnie"),
            ["cs.x0934"] = ("Силовий\nканал", "Power\nduct", "Kanał\nsiłowy"),
            ["cs.x0935"] = ("Сканування збірок і папки проєкту…", "Scanning assemblies and project folder…", "Skanowanie złożeń i folderu projektu…"),
            ["cs.x0936"] = ("Складальна одиниця (СБ)", "Assembly unit (ASSY)", "Zespół montażowy (ZES)"),
            ["cs.x0937"] = ("Скло / Лист: {0} панелей × {1} × {2} мм", "Glass / Sheet: {0} panels × {1} × {2} mm", "Szkło / Blacha: {0} paneli × {1} × {2} mm"),
            ["cs.x0938"] = ("Сортовий", "Bar stock", "Prętowy"),
            ["cs.x0939"] = ("Специфікація_Шафа_Поверхова_{0}x{1}.txt", "Specification_Floor_Cabinet_{0}x{1}.txt", "Specyfikacja_Szafa_Pietrowa_{0}x{1}.txt"),
            ["cs.x0940"] = ("Список ({0} деталей) збережено: {1}", "List ({0} parts) saved: {1}", "Listę ({0} części) zapisano: {1}"),
            ["cs.x0941"] = ("Список DXF ToolArmory (*.tadxf)|*.tadxf|JSON файл (*.json)|*.json", "ToolArmory DXF List (*.tadxf)|*.tadxf|JSON file (*.json)|*.json", "Lista DXF ToolArmory (*.tadxf)|*.tadxf|Plik JSON (*.json)|*.json"),
            ["cs.x0942"] = ("Список DXF ToolArmory (*.tadxf;*.json)|*.tadxf;*.json|Усі файли (*.*)|*.*", "ToolArmory DXF List (*.tadxf;*.json)|*.tadxf;*.json|All files (*.*)|*.*", "Lista DXF ToolArmory (*.tadxf;*.json)|*.tadxf;*.json|Wszystkie pliki (*.*)|*.*"),
            ["cs.x0943"] = ("Список деталей очищено.", "Parts list cleared.", "Listę części wyczyszczono."),
            ["cs.x0944"] = ("Список порожній — нічого зберігати.", "The list is empty — nothing to save.", "Lista jest pusta — nie ma czego zapisać."),
            ["cs.x0945"] = ("Спосіб кування / штампування:", "Forging / stamping method:", "Metoda kucia / matrycowania:"),
            ["cs.x0946"] = ("Спосіб лиття:", "Casting method:", "Metoda odlewania:"),
            ["cs.x0947"] = ("Спочатку натисніть «Розрахувати припуски».", "Click \"Calculate Allowances\" first.", "Najpierw kliknij «Oblicz naddatki»."),
            ["cs.x0948"] = ("Сталь", "Steel", "Stal"),
            ["cs.x0949"] = ("Сталь 0.8–1.5 мм (7850)", "Steel 0.8–1.5 mm (7850)", "Stal 0.8–1.5 mm (7850)"),
            ["cs.x0950"] = ("Сталь вуглецева / Ст3 / оцинковка (7.85 г/см³)", "Carbon steel / St3 / galvanized (7.85 g/cm³)", "Stal węglowa / St3 / ocynk (7.85 g/cm³)"),
            ["cs.x0951"] = ("Стандартна (Ш×В×Г)", "Standard (W×H×D)", "Standardowa (S×W×G)"),
            ["cs.x0952"] = ("Стандартний ряд свердел", "Standard drill series", "Standardowy szereg wierteł"),
            ["cs.x0953"] = ("Статуси принтерів оновлено.", "Printer statuses updated.", "Statusy drukarek zaktualizowano."),
            ["cs.x0954"] = ("Стикове з'єднання (С2/С8)", "Butt joint (S2/S8)", "Złącze doczołowe (S2/S8)"),
            ["cs.x0955"] = ("Стовп", "Post", "Słupek"),
            ["cs.x0956"] = ("Сторона A (мм):", "Side A (mm):", "Bok A (mm):"),
            ["cs.x0957"] = ("Сторона B (мм):", "Side B (mm):", "Bok B (mm):"),
            ["cs.x0958"] = ("Сторона квадрата a, мм:", "Square side a, mm:", "Bok kwadratu a, mm:"),
            ["cs.x0959"] = ("Стояк (слабкострумка)", "Riser (low-voltage)", "Pion (niskoprądowy)"),
            ["cs.x0960"] = ("Стругання чистове під шліфування або шабрування", "Finish planing for grinding or scraping", "Struganie wykańczające pod szlifowanie lub skrobanie"),
            ["cs.x0961"] = ("Стругання чорнове на поздовжньо-стругальних верстатах", "Rough planing on double-housing planers", "Struganie zgrubne na strugarkach wzdłużnych"),
            ["cs.x0962"] = ("Стрічково-відрізні напівавтомати (8543)", "Semi-automatic bandsaws (8543)", "Przecinarki taśmowe półautomatyczne (8543)"),
            ["cs.x0963"] = ("Стулка ~{0} кг (з обшивкою ~{1} кг) → {2}", "Leaf ~{0} kg (with cladding ~{1} kg) → {2}", "Skrzydło ~{0} kg (z poszyciem ~{1} kg) → {2}"),
            ["cs.x0964"] = ("Стулка воріт", "Gate leaf", "Skrzydło bramy"),
            ["cs.x0965"] = ("Стійка межі противаги", "Counterweight divider post", "Słupek granicy przeciwwagi"),
            ["cs.x0966"] = ("Стійка секцій стулки ({0} секц.)", "Leaf section mullion ({0} sect.)", "Słupek sekcji skrzydła ({0} sekc.)"),
            ["cs.x0967"] = ("Стійки, консолі, труби", "Posts, cantilevers, pipes", "Słupki, wsporniki, rury"),
            ["cs.x0968"] = ("Стійки: {0} шт × {1} мм ({2} прольотів)", "Posts: {0} pcs × {1} mm ({2} spans)", "Słupki: {0} szt. × {1} mm ({2} przęseł)"),
            ["cs.x0969"] = ("Стінка s:", "Wall s:", "Ścianka s:"),
            ["cs.x0970"] = ("Сумарний припуск max: {0} мкм", "Total allowance max: {0} µm", "Całkowity naddatek max: {0} µm"),
            ["cs.x0971"] = ("Сумарний припуск min: {0} мкм", "Total allowance min: {0} µm", "Całkowity naddatek min: {0} µm"),
            ["cs.x0972"] = ("Схема", "Diagram", "Schemat"),
            ["cs.x0973"] = ("Схему збережено у PNG.", "Diagram saved as PNG.", "Schemat zapisano jako PNG."),
            ["cs.x0974"] = ("Сходинки: {0} шт × {1}×{2} мм = {3} м² ({4} кг)", "Treads: {0} pcs × {1}×{2} mm = {3} m² ({4} kg)", "Stopnie: {0} szt. × {1}×{2} mm = {3} m² ({4} kg)"),
            ["cs.x0975"] = ("Сірий чавун (СЧ)", "Gray cast iron (GCI)", "Żeliwo szare (EN-GJL)"),
            ["cs.x0976"] = ("Сітка: {0} × {1} мм (доступно: {2} × {3} мм)", "Grid: {0} × {1} mm (available: {2} × {3} mm)", "Siatka: {0} × {1} mm (dostępne: {2} × {3} mm)"),
            ["cs.x0977"] = ("Т1 — Підвищена точність (гаряче калібрування)", "T1 — High accuracy (hot coining/sizing)", "T1 — Podwyższona dokładność (kalibrowanie na gorąco)"),
            ["cs.x0978"] = ("Т2 — Висока точність (штампування на КГШП)", "T2 — High precision (crank press forging)", "T2 — Wysoka dokładność (kucie na prasach korbowych)"),
            ["cs.x0979"] = ("Т3 — Підвищена серійна точність", "T3 — Enhanced batch accuracy", "T3 — Podwyższona dokładność seryjna"),
            ["cs.x0980"] = ("Т4 — Нормальна точність (молоти, КГШП)", "T4 — Normal accuracy (hammers, crank presses)", "T4 — Zwykła dokładność (młoty, prasy korbowe)"),
            ["cs.x0981"] = ("Т5 — Знижена точність", "T5 — Reduced accuracy", "T5 — Obniżona dokładność"),
            ["cs.x0982"] = ("Таблиця_згинання_K_Factor_{0}мм.txt", "Bend_Table_K_Factor_{0}mm.txt", "Tabela_giecia_K_Factor_{0}mm.txt"),
            ["cs.x0983"] = ("Таврове з'єднання (Т)", "T-joint (T)", "Złącze teowe (T)"),
            ["cs.x0984"] = ("Таврове з'єднання (Т1/Т3)", "T-joint (T1/T3)", "Złącze teowe (T1/T3)"),
            ["cs.x0985"] = ("Текстові файли (*.txt)|*.txt", "Text files (*.txt)|*.txt", "Pliki tekstowe (*.txt)|*.txt"),
            ["cs.x0986"] = ("Текстові файли (*.txt)|*.txt|Усі файли (*.*)|*.*", "Text files (*.txt)|*.txt|All files (*.*)|*.*", "Pliki tekstowe (*.txt)|*.txt|Wszystkie pliki (*.*)|*.*"),
            ["cs.x0987"] = ("Термооброблювані сталеві сплави", "Heat-treatable steel alloys", "Obrabialne cieplnie stopy stali"),
            ["cs.x0988"] = ("Термообробні чавунні та кольорові тугоплавкі сплави", "Heat-treatable cast iron & refractory non-ferrous alloys", "Obrabialne cieplnie żeliwa i trudno topliwe stopy nieżelazne"),
            ["cs.x0989"] = ("Тип отвору:", "Hole type:", "Typ otworu:"),
            ["cs.x0990"] = ("Тип прокату / матеріалу:", "Stock / material type:", "Rodzaj wyrobu / materiału:"),
            ["cs.x0991"] = ("Товщ. t (мм)", "Thick. t (mm)", "Grub. t (mm)"),
            ["cs.x0992"] = ("Токарна (тіло обертання)", "Turned (body of revolution)", "Toczona (bryła obrotowa)"),
            ["cs.x0993"] = ("Токарно-гвинторізні з ЧПК (16К20Ф3-С5)", "CNC screw-cutting lathes (16К20Ф3-С5)", "Tokarki CNC (16К20Ф3-С5)"),
            ["cs.x0994"] = ("Токарно-гвинторізні та токарні верстати нормальної точності (1К62)", "Engine & screw-cutting lathes, normal accuracy (1К62)", "Tokarki uniwersalne pociągowe normalnej dokładności (1К62)"),
            ["cs.x0995"] = ("Токарно-гвинторізні та токарні верстати підвищеної точності (1К62Б)", "Engine & screw-cutting lathes, high accuracy (1К62Б)", "Tokarki uniwersalne pociągowe podwyższonej dokładności (1К62Б)"),
            ["cs.x0996"] = ("Токарно-карусельні одностойкові верстати (1510)", "Single-column vertical turret lathes (1510)", "Tokarki karuzelowe jednostojakowe (1510)"),
            ["cs.x0997"] = ("Токарні багаторізцеві напівавтомати (1А730)", "Multi-tool semi-automatic lathes (1А730)", "Półautomaty tokarskie wielonożowe (1А730)"),
            ["cs.x0998"] = ("Тонка", "Fine", "Dokładna"),
            ["cs.x0999"] = ("Торцева фаска зубців: {0}×45° (станд., ~0.4m) або {1}×45° (термообр./монтаж, ~0.6m)", "Tooth end chamfer: {0}×45° (std., ~0.4m) or {1}×45° (heat-treat/assy, ~0.6m)", "Faza czołowa zębów: {0}×45° (std., ~0.4m) lub {1}×45° (obr. cieplna/montaż, ~0.6m)"),
            ["cs.x1000"] = ("Торцеве з'єднання (С1)", "Edge joint (S1)", "Złącze brzeżne (S1)"),
            ["cs.x1001"] = ("Точ./фрез. н/чис. IT 11", "Semi-fin. turn./mill. IT 11", "Tocz./frez. półwyk. IT 11"),
            ["cs.x1002"] = ("Точ./фрез. н/чис. IT 12", "Semi-fin. turn./mill. IT 12", "Tocz./frez. półwyk. IT 12"),
            ["cs.x1003"] = ("Точ./фрез. н/чист. IT 12", "Turn./mill. semi-fin. IT 12", "Tocz./frez. półwyk. IT 12"),
            ["cs.x1004"] = ("Точ./фрез. н/чист. IT 13", "Turn./mill. semi-fin. IT 13", "Tocz./frez. półwyk. IT 13"),
            ["cs.x1005"] = ("Точ./фрез. н/чист. IT 14", "Turn./mill. semi-fin. IT 14", "Tocz./frez. półwyk. IT 14"),
            ["cs.x1006"] = ("Точ./фрез. тонк. IT 7", "Turn./mill. fine IT 7", "Tocz./frez. dokł. IT 7"),
            ["cs.x1007"] = ("Точ./фрез. тонк. IT 8", "Turn./mill. fine IT 8", "Tocz./frez. dokł. IT 8"),
            ["cs.x1008"] = ("Точ./фрез. тонк. IT 9", "Turn./mill. fine IT 9", "Tocz./frez. dokł. IT 9"),
            ["cs.x1009"] = ("Точ./фрез. тонке IT 7", "Turn./mill. fine IT 7", "Tocz./frez. dokładne IT 7"),
            ["cs.x1010"] = ("Точ./фрез. тонке IT 7 (2)", "Turn./mill. fine IT 7 (2)", "Tocz./frez. dokładne IT 7 (2)"),
            ["cs.x1011"] = ("Точ./фрез. чист. IT 10", "Turn./mill. fin. IT 10", "Tocz./frez. wyk. IT 10"),
            ["cs.x1012"] = ("Точ./фрез. чист. IT 11", "Turn./mill. fin. IT 11", "Tocz./frez. wyk. IT 11"),
            ["cs.x1013"] = ("Точ./фрез. чистове IT 10", "Turn./mill. finish IT 10", "Tocz./frez. wykańcz. IT 10"),
            ["cs.x1014"] = ("Точ./фрез. чистове IT 11", "Turn./mill. finish IT 11", "Tocz./frez. wykańcz. IT 11"),
            ["cs.x1015"] = ("Точ./фрез. чорн. IT 12", "Turn./mill. rough IT 12", "Tocz./frez. zgr. IT 12"),
            ["cs.x1016"] = ("Точ./фрез. чорн. IT 14", "Rough turn./mill. IT 14", "Tocz./frez. zgrub. IT 14"),
            ["cs.x1017"] = ("Точ./фрез. чорн. IT 15", "Rough turn./mill. IT 15", "Tocz./frez. zgrub. IT 15"),
            ["cs.x1018"] = ("Точ./фрез. чорнове IT 14", "Turn./mill. rough IT 14", "Tocz./frez. zgrubne IT 14"),
            ["cs.x1019"] = ("Точ./фрез. чорнове IT 15", "Turn./mill. rough IT 15", "Tocz./frez. zgrubne IT 15"),
            ["cs.x1020"] = ("Точ./фрез. чорнове IT 16", "Turn./mill. rough IT 16", "Tocz./frez. zgrubne IT 16"),
            ["cs.x1021"] = ("Точна міжосьова C = {0} мм", "Exact center distance C = {0} mm", "Dokładna odległość osi C = {0} mm"),
            ["cs.x1022"] = ("Точна рухома", "Close running", "Dokładne ruchowe"),
            ["cs.x1023"] = ("Точність прокату:", "Rolling accuracy:", "Dokładność walcowania:"),
            ["cs.x1024"] = ("Точіння напівчистове IT 11", "Semi-finish turning IT 11", "Toczenie półwykańczające IT 11"),
            ["cs.x1025"] = ("Точіння тонке IT 7", "Fine turning IT 7", "Toczenie dokładne IT 7"),
            ["cs.x1026"] = ("Точіння тонке IT 8", "Fine turning IT 8", "Toczenie dokładne IT 8"),
            ["cs.x1027"] = ("Точіння тонке IT 9", "Fine turning IT 9", "Toczenie dokładne IT 9"),
            ["cs.x1028"] = ("Точіння чистове IT 10", "Finish turning IT 10", "Toczenie wykańczające IT 10"),
            ["cs.x1029"] = ("Точіння чорнове IT 12", "Rough turning IT 12", "Toczenie zgrubne IT 12"),
            ["cs.x1030"] = ("Траєкторії відкривання правої стулки і хвіртки перетинаються (сума {0} > {1} мм)!", "Swing paths of the right leaf and wicket gate intersect (sum {0} > {1} mm)!", "Tory otwierania prawego skrzydła i furtki przecinają się (suma {0} > {1} mm)!"),
            ["cs.x1031"] = ("Труба 100×50×3 (6.8 кг/м)", "Tube 100×50×3 (6.8 kg/m)", "Profil 100×50×3 (6.8 kg/m)"),
            ["cs.x1032"] = ("Труба 120×60×4", "Tube 120×60×4", "Profil 120×60×4"),
            ["cs.x1033"] = ("Труба 120×60×4 (10.6 кг/м)", "Tube 120×60×4 (10.6 kg/m)", "Profil 120×60×4 (10.6 kg/m)"),
            ["cs.x1034"] = ("Труба 140×60×4 (11.8 кг/м)", "Tube 140×60×4 (11.8 kg/m)", "Profil 140×60×4 (11.8 kg/m)"),
            ["cs.x1035"] = ("Труба 30×30×2 (1.75 кг/м)", "Tube 30×30×2 (1.75 kg/m)", "Profil 30×30×2 (1.75 kg/m)"),
            ["cs.x1036"] = ("Труба 40×40×2 (2.4 кг/м)", "Tube 40×40×2 (2.4 kg/m)", "Profil 40×40×2 (2.4 kg/m)"),
            ["cs.x1037"] = ("Труба 40×40×2.0", "Tube 40×40×2.0", "Profil 40×40×2.0"),
            ["cs.x1038"] = ("Труба 50×25×2 (2.2 кг/м)", "Tube 50×25×2 (2.2 kg/m)", "Profil 50×25×2 (2.2 kg/m)"),
            ["cs.x1039"] = ("Труба 50×50×3 (4.35 кг/м)", "Tube 50×50×3 (4.35 kg/m)", "Profil 50×50×3 (4.35 kg/m)"),
            ["cs.x1040"] = ("Труба 60×30×2 (2.7 кг/м)", "Tube 60×30×2 (2.7 kg/m)", "Profil 60×30×2 (2.7 kg/m)"),
            ["cs.x1041"] = ("Труба Ø16×1.5", "Pipe Ø16×1.5", "Rura Ø16×1.5"),
            ["cs.x1042"] = ("Труба Ø38×1.5 (1.35 кг/м)", "Pipe Ø38×1.5 (1.35 kg/m)", "Rura Ø38×1.5 (1.35 kg/m)"),
            ["cs.x1043"] = ("Труба Ø42.4×2 (2.0 кг/м)", "Pipe Ø42.4×2 (2.0 kg/m)", "Rura Ø42.4×2 (2.0 kg/m)"),
            ["cs.x1044"] = ("Труба Ø42.4×2.0", "Pipe Ø42.4×2.0", "Rura Ø42.4×2.0"),
            ["cs.x1045"] = ("Труба кругла Ø{0}×{1} мм, L={2} мм", "Round tube Ø{0}×{1} mm, L={2} mm", "Rura okrągła Ø{0}×{1} mm, L={2} mm"),
            ["cs.x1046"] = ("Труба профільна {0}×{1}×{2} мм, L={3} мм", "Rectangular tube {0}×{1}×{2} mm, L={3} mm", "Profil zamknięty {0}×{1}×{2} mm, L={3} mm"),
            ["cs.x1047"] = ("Трубна циліндрична (11 ниток/дюйм)", "Parallel pipe thread (11 TPI)", "Gwint rurowy walcowy (11 zw./cal)"),
            ["cs.x1048"] = ("Трубна циліндрична (14 ниток/дюйм)", "Parallel pipe thread (14 TPI)", "Gwint rurowy walcowy (14 zw./cal)"),
            ["cs.x1049"] = ("Трубна циліндрична (19 ниток/дюйм)", "Parallel pipe thread (19 TPI)", "Gwint rurowy walcowy (19 zw./cal)"),
            ["cs.x1050"] = ("Трубна циліндрична (28 ниток/дюйм)", "Parallel pipe thread (28 TPI)", "Gwint rurowy walcowy (28 zw./cal)"),
            ["cs.x1051"] = ("У DXF має бути щонайменше 2 відрізки (3 точки) для перерізу.", "DXF must contain at least 2 segments (3 points) for a cross-section.", "Plik DXF musi zawierać co najmniej 2 odcinki (3 punkty) dla przekroju."),
            ["cs.x1052"] = ("У SolidWorks немає відкритих креслень (.SLDDRW).", "No open drawings (.SLDDRW) in SolidWorks.", "Brak otwartych rysunków (.SLDDRW) w SolidWorks."),
            ["cs.x1053"] = ("У SolidWorks немає відкритої активної збірки (.SLDASM).", "No active open assembly (.SLDASM) in SolidWorks.", "Brak otwartego aktywnego złożenia (.SLDASM) w SolidWorks."),
            ["cs.x1054"] = ("У SolidWorks немає відкритої активної збірки (.SLDASM). Оберіть файл збірки або відкрийте її.", "No active open assembly (.SLDASM) in SolidWorks. Select an assembly file or open it.", "Brak otwartego aktywnego złożenia (.SLDASM) w SolidWorks. Wybierz plik złożenia lub otwórz go."),
            ["cs.x1055"] = ("У збірці не виділено жодного компонента або грані деталі.", "No component or part face is selected in the assembly.", "W złożeniu nie zaznaczono żadnego komponentu ani ściany części."),
            ["cs.x1056"] = ("У черзі немає рядків із пресетом «{0}». Натисніть «Застосувати до виділених» або «Застосувати до всіх».", "No rows in the queue use preset \"{0}\". Click \"Apply to Selected\" or \"Apply to All\".", "W kolejce brak wierszy z presetem „{0}”. Kliknij „Zastosuj do zaznaczonych” lub „Zastosuj do wszystkich”."),
            ["cs.x1057"] = ("У черзі: {0}", "Queued: {0}", "W kolejce: {0}"),
            ["cs.x1058"] = ("Увага: відстань між центрами по хорді ({0} мм) менша за ширину отвору ({1} мм)!", "Warning: chord center-to-center distance ({0} mm) is less than hole width ({1} mm)!", "Uwaga: odległość środków po cięciwie ({0} mm) jest mniejsza niż szerokość otworu ({1} mm)!"),
            ["cs.x1059"] = ("Увага: відступ від зовнішнього краю менший за піврозмір отвору!", "Warning: outer edge distance is less than half the hole size!", "Uwaga: odsunięcie od krawędzi zewn. jest mniejsze niż połowa rozmiaru otworu!"),
            ["cs.x1060"] = ("Увага: відступ від краю менший за піврозмір отвору!", "Warning: edge distance is less than half the hole size!", "Uwaga: odsunięcie od krawędzi jest mniejsze niż połowa rozmiaru otworu!"),
            ["cs.x1061"] = ("Увага: відступи від країв від'ємні (отвори виходять за межі довжини)!", "Warning: edge distances are negative (holes extend beyond length)!", "Uwaga: odsunięcia od krawędzi są ujemne (otwory wykraczają poza długość)!"),
            ["cs.x1062"] = ("Увага: крок ({0} мм) менший або дорівнює ширині отвору ({1} мм) — отвори перетинаються!", "Warning: pitch ({0} mm) is less than or equal to hole width ({1} mm) — holes overlap!", "Uwaga: podziałka ({0} mm) jest mniejsza lub równa szerokości otworu ({1} mm) — otwory się nakładają!"),
            ["cs.x1063"] = ("Увага: навіть з нульовими зазорами отвори ({0} кол. × {1} мм = {2} мм) ", "Warning: even with zero gaps, cutouts ({0} col. × {1} mm = {2} mm) ", "Uwaga: nawet przy zerowych odstępach otwory ({0} kol. × {1} mm = {2} mm) "),
            ["cs.x1064"] = ("Увага: отвори у сітці перетинаються!", "Warning: grid holes overlap!", "Uwaga: otwory w siatce nakładają się!"),
            ["cs.x1065"] = ("Увага: центр крайнього отвору ближче до краю, ніж півширина отвору (", "Warning: end hole center is closer to the edge than half the hole width (", "Uwaga: środek skrajnego otworu jest bliżej krawędzi niż połowa szerokości otworu ("),
            ["cs.x1066"] = ("Усі (під різьбу, кріплення, свердло)", "All (tapping, clearance, drill)", "Wszystkie (gwint, przelot, wiertło)"),
            ["cs.x1067"] = ("Усі {0} знайдених деталей вже є в списку.", "All {0} found parts are already in the list.", "Wszystkie {0} znalezione części są już na liście."),
            ["cs.x1068"] = ("Усі кроки чисті. {0} ({1} т із {2} т).", "All steps clear. {0} ({1} t of {2} t).", "Wszystkie kroki czyste. {0} ({1} t z {2} t)."),
            ["cs.x1069"] = ("Усі розміри елементів для SolidWorks скопійовано в буфер обміну.", "All element dimensions for SolidWorks copied to clipboard.", "Wszystkie wymiary elementów dla SolidWorks skopiowano do schowka."),
            ["cs.x1070"] = ("Ухили: {0}° / {1}°", "Draft angles: {0}° / {1}°", "Pochylenia: {0}° / {1}°"),
            ["cs.x1071"] = ("Файл збірки (.SLDASM) не знайдено.", "Assembly file (.SLDASM) not found.", "Nie znaleziono pliku złożenia (.SLDASM)."),
            ["cs.x1072"] = ("Файл списку порожній або має невірний формат.", "List file is empty or has an invalid format.", "Plik listy jest pusty lub ma nieprawidłowy format."),
            ["cs.x1073"] = ("Файл успішно збережено!", "File saved successfully!", "Plik został zapisany!"),
            ["cs.x1074"] = ("Файл черги порожній або має невірний формат.", "Queue file is empty or has an invalid format.", "Plik kolejki jest pusty lub ma nieprawidłowy format."),
            ["cs.x1075"] = ("Фактичний просвіт: {0} мм [безпечно ≤ 120 мм]", "Actual gap: {0} mm [safe ≤ 120 mm]", "Rzeczywisty prześwit: {0} mm [bezpiecznie ≤ 120 mm]"),
            ["cs.x1076"] = ("Фрезерно-відрізні автомати (8В66А)", "Automatic milling cut-off saws (8В66А)", "Automaty frezarsko-odcinające (8В66А)"),
            ["cs.x1077"] = ("Фрезерована (ЧПУ / універсал)", "Milled (CNC / conventional)", "Frezowana (CNC / konwencjonalna)"),
            ["cs.x1078"] = ("Фрезерування зубців черв'ячною фрезою (D=80...300)", "Gear hobbing (D=80...300)", "Frezowanie uzębień frezem ślimakowym (D=80...300)"),
            ["cs.x1079"] = ("Фрезерування торцевою фрезою чистове", "Finish face milling", "Frezowanie wykańczające frezem czołowym"),
            ["cs.x1080"] = ("Фрезерування чорнове торцевою фрезою за прохід", "Single-pass rough face milling", "Frezowanie zgrubne frezem czołowym w jednym przejściu"),
            ["cs.x1081"] = ("Фрезерування чорнове циліндричною фрезою", "Rough slab milling", "Frezowanie zgrubne frezem walcowym"),
            ["cs.x1082"] = ("Фрезерування шліцьових валів методом обкатки", "Spline shaft hobbing", "Frezowanie obwiedniowe wałków wielowypustowych"),
            ["cs.x1083"] = ("Хвіртка {0}", "Wicket gate {0}", "Furtka {0}"),
            ["cs.x1084"] = ("Ходова (рухома)", "Free running (clearance)", "Obrotowe (ruchowe)"),
            ["cs.x1085"] = ("Холоднокатана сталь (EN 10131)", "Cold-rolled steel (EN 10131)", "Stal walcowana na zimno (EN 10131)"),
            ["cs.x1086"] = ("Холоднокатана сталь 08кп", "Cold-rolled steel 08kp (DC01)", "Stal zimnowalcowana 08kp (DC01)"),
            ["cs.x1087"] = ("Холоднокатана сталь 08кп / Ст3 (DC01)", "Cold-rolled steel 08kp / St3 (DC01)", "Stal zimnowalcowana 08kp / St3 (DC01)"),
            ["cs.x1088"] = ("Хонінгувальні вертикальні (3Г833)", "Vertical honing machines (3Г833)", "Gładzarki pionowe (3Г833)"),
            ["cs.x1089"] = ("Цегла / бетон (гільза Ø10)", "Brick / concrete (sleeve Ø10)", "Cegła / beton (tuleja Ø10)"),
            ["cs.x1090"] = ("Цегла / бетон (гільза Ø8)", "Brick / concrete (sleeve Ø8)", "Cegła / beton (tuleja Ø8)"),
            ["cs.x1091"] = ("Центр", "Center", "Środek"),
            ["cs.x1092"] = ("Цифровий щитовий прилад 96×96", "Digital panel meter 96×96", "Cyfrowy miernik tablicowy 96×96"),
            ["cs.x1093"] = ("Черга друку ToolArmory (*.taprint)|*.taprint|JSON файл (*.json)|*.json", "ToolArmory Print Queue (*.taprint)|*.taprint|JSON file (*.json)|*.json", "Kolejka druku ToolArmory (*.taprint)|*.taprint|Plik JSON (*.json)|*.json"),
            ["cs.x1094"] = ("Черга друку ToolArmory (*.taprint;*.json)|*.taprint;*.json|Усі файли (*.*)|*.*", "ToolArmory Print Queue (*.taprint;*.json)|*.taprint;*.json|All files (*.*)|*.*", "Kolejka druku ToolArmory (*.taprint;*.json)|*.taprint;*.json|Wszystkie pliki (*.*)|*.*"),
            ["cs.x1095"] = ("Черга порожня — нічого зберігати.", "Queue is empty — nothing to save.", "Kolejka jest pusta — nie ma czego zapisać."),
            ["cs.x1096"] = ("Чергу ({0} файлів) збережено: {1}", "Queue ({0} files) saved: {1}", "Kolejkę ({0} plików) zapisano: {1}"),
            ["cs.x1097"] = ("Чергу очищено.", "Queue cleared.", "Kolejkę wyczyszczono."),
            ["cs.x1098"] = ("Чистова", "Finish", "Wykańczająca"),
            ["cs.x1099"] = ("Чистове обточування за 11-м квалітетом", "Finish turning to IT11", "Toczenie wykańczające w klasie IT11"),
            ["cs.x1100"] = ("Чистове обточування за 9-м квалітетом", "Finish turning to IT9", "Toczenie wykańczające w klasie IT9"),
            ["cs.x1101"] = ("Чистове підрізування торця Ra 1,6", "Finish facing Ra 1.6", "Planowanie wykańczające czoła Ra 1,6"),
            ["cs.x1102"] = ("Чорнова", "Rough", "Zgrubna"),
            ["cs.x1103"] = ("Чорнова підрізка торця Ra 6,3", "Rough facing Ra 6.3", "Planowanie zgrubne czoła Ra 6,3"),
            ["cs.x1104"] = ("Чорнове обточування за один прохід", "Single-pass rough turning", "Toczenie zgrubne w jednym przejściu"),
            ["cs.x1105"] = ("Чорнове розточування отворів за один прохід Ra=12,5", "Single-pass rough hole boring Ra=12.5", "Wytaczanie zgrubne otworów w jednym przejściu Ra=12,5"),
            ["cs.x1106"] = ("Чорнове розточування під розгортку", "Rough boring for reaming", "Wytaczanie zgrubne pod rozwiercanie"),
            ["cs.x1107"] = ("Чорнове та чистове обточування фасонним різцем", "Rough & finish turning with form tool", "Toczenie zgrubne i wykańczające nożem kształtowym"),
            ["cs.x1108"] = ("Швелер 12П (10.4 кг/м)", "Channel 12P (10.4 kg/m)", "Ceownik 12P (10.4 kg/m)"),
            ["cs.x1109"] = ("Швелер 14П (12.3 кг/м)", "Channel 14P (12.3 kg/m)", "Ceownik 14P (12.3 kg/m)"),
            ["cs.x1110"] = ("Швелер 16П (14.2 кг/м)", "Channel 16P (14.2 kg/m)", "Ceownik 16P (14.2 kg/m)"),
            ["cs.x1111"] = ("Швелер №10 (100×46×7.6)", "Channel #10 (100×46×7.6)", "Ceownik nr 10 (100×46×7.6)"),
            ["cs.x1112"] = ("Швелер №12 (120×52×7.8)", "Channel #12 (120×52×7.8)", "Ceownik nr 12 (120×52×7.8)"),
            ["cs.x1113"] = ("Швелер №16 (160×64×8.4)", "Channel #16 (160×64×8.4)", "Ceownik nr 16 (160×64×8.4)"),
            ["cs.x1114"] = ("Швелер №20 (200×76×9.0)", "Channel #20 (200×76×9.0)", "Ceownik nr 20 (200×76×9.0)"),
            ["cs.x1115"] = ("Швелер №8 (80×40×7.4)", "Channel #8 (80×40×7.4)", "Ceownik nr 8 (80×40×7.4)"),
            ["cs.x1116"] = ("Шестерня / Зірочка", "Gear / Sprocket", "Koło zębate / Koło łańcuchowe"),
            ["cs.x1117"] = ("Ширина (мм)", "Width (mm)", "Szerokość (mm)"),
            ["cs.x1118"] = ("Ширина 35 мм, висота 7.5 або 15 мм", "Width 35 mm, height 7.5 or 15 mm", "Szerokość 35 mm, wysokość 7.5 lub 15 mm"),
            ["cs.x1119"] = ("Ширина A (мм):", "Width A (mm):", "Szerokość A (mm):"),
            ["cs.x1120"] = ("Ширина плити L, мм:", "Plate width L, mm:", "Szerokość płyty L, mm:"),
            ["cs.x1121"] = ("Ширина прямокутника W, мм:", "Rectangle width W, mm:", "Szerokość prostokąta W, mm:"),
            ["cs.x1122"] = ("Широкоуніверсальні з поворотною головкою (6Р82)", "Universal milling machines with swivel head (6Р82)", "Frezarki szerokouniwersalne z głowicą obrotową (6Р82)"),
            ["cs.x1123"] = ("Шліф. тонк. IT 5", "Fine grind. IT 5", "Szlif. dokładne IT 5"),
            ["cs.x1124"] = ("Шліф. тонк. IT 6", "Fine grind. IT 6", "Szlif. dokładne IT 6"),
            ["cs.x1125"] = ("Шліф. чист. IT 6", "Finish grind. IT 6", "Szlif. wykończ. IT 6"),
            ["cs.x1126"] = ("Шліф. чист. IT 7", "Finish grind. IT 7", "Szlif. wykończ. IT 7"),
            ["cs.x1127"] = ("Шліф. чист. IT 8", "Finish grind. IT 8", "Szlif. wykończ. IT 8"),
            ["cs.x1128"] = ("Шліф. чорн. IT 8", "Rough grind. IT 8", "Szlif. zgr. IT 8"),
            ["cs.x1129"] = ("Шліф. чорн. IT 9", "Rough grind. IT 9", "Szlif. zgr. IT 9"),
            ["cs.x1130"] = ("Шліфування грубе за 11-м квалітетом", "Coarse grinding to IT11", "Szlifowanie zgrubne w klasie IT11"),
            ["cs.x1131"] = ("Шліфування площин торцем кола", "Surface grinding with wheel face", "Szlifowanie płaszczyzn czołem ściernicy"),
            ["cs.x1132"] = ("Шліфування тонке IT 5", "Fine grinding IT 5", "Szlifowanie dokładne IT 5"),
            ["cs.x1133"] = ("Шліфування тонке IT 6", "Fine grinding IT 6", "Szlifowanie dokładne IT 6"),
            ["cs.x1134"] = ("Шліфування чистове IT 6", "Finish grinding IT 6", "Szlifowanie wykańczające IT 6"),
            ["cs.x1135"] = ("Шліфування чистове IT 7", "Finish grinding IT 7", "Szlifowanie wykańczające IT 7"),
            ["cs.x1136"] = ("Шліфування чистове IT 8", "Finish grinding IT 8", "Szlifowanie wykańczające IT 8"),
            ["cs.x1137"] = ("Шліфування чистове за 6-м квалітетом", "Finish grinding to IT6", "Szlifowanie wykańczające w klasie IT6"),
            ["cs.x1138"] = ("Шліфування чистове за 9-м квалітетом", "Finish grinding to IT9", "Szlifowanie wykańczające w klasie IT9"),
            ["cs.x1139"] = ("Шліфування чорнове IT 10", "Rough grinding IT 10", "Szlifowanie zgrubne IT 10"),
            ["cs.x1140"] = ("Шліфування чорнове IT 8", "Rough grinding IT 8", "Szlifowanie zgrubne IT 8"),
            ["cs.x1141"] = ("Шліфування чорнове IT 9", "Rough grinding IT 9", "Szlifowanie zgrubne IT 9"),
            ["cs.x1142"] = ("Шліцешліфування", "Spline grinding", "Szlifowanie wielowypustów"),
            ["cs.x1143"] = ("Шпилька M10 + бур Ø12", "Stud M10 + drill Ø12", "Szpilka M10 + wiertło Ø12"),
            ["cs.x1144"] = ("Шпилька M12 + бур Ø14", "Stud M12 + drill Ø14", "Szpilka M12 + wiertło Ø14"),
            ["cs.x1145"] = ("Шпилька M16 + бур Ø18", "Stud M16 + drill Ø18", "Szpilka M16 + wiertło Ø18"),
            ["cs.x1146"] = ("Шпилька M20 + бур Ø24", "Stud M20 + drill Ø24", "Szpilka M20 + wiertło Ø24"),
            ["cs.x1147"] = ("Шпилька M24 + бур Ø28", "Stud M24 + drill Ø28", "Szpilka M24 + wiertło Ø28"),
            ["cs.x1148"] = ("Шпилька M8 + бур Ø10", "Stud M8 + drill Ø10", "Szpilka M8 + wiertło Ø10"),
            ["cs.x1149"] = ("Шпонково-фрезерні верстати (692Р)", "Keyway milling machines (692Р)", "Frezarki do rowków wpustowych (692Р)"),
            ["cs.x1150"] = ("Штампування", "Forging / Stamping", "Kucie matrycowe / Tłoczenie"),
            ["cs.x1151"] = ("Штампування на КГШП / молотах", "Die forging on crank presses / hammers", "Kucie matrycowe na prasach korbowych / młotach"),
            ["cs.x1152"] = ("Штифти, зубчасті колеса, нерухомі втулки (потрібен прес)", "Dowel pins, gears, stationary bushings (press required)", "Kołki, koła zębate, tuleje stałe (wymagana prasa)"),
            ["cs.x1153"] = ("Штучний час: {0} хв", "Piece time: {0} min", "Czas jednostkowy: {0} min"),
            ["cs.x1154"] = ("Щитовий прилад 48×48 (1/16 DIN)", "Panel meter 48×48 (1/16 DIN)", "Miernik tablicowy 48×48 (1/16 DIN)"),
            ["cs.x1155"] = ("Щитовий прилад 72×72", "Panel meter 72×72", "Miernik tablicowy 72×72"),
            ["cs.x1156"] = ("Що виміряно:", "Measured feature:", "Co zmierzono:"),
            ["cs.x1157"] = ("Щільність (г/см³)", "Density (g/cm³)", "Gęstość (g/cm³)"),
            ["cs.x1158"] = ("Щільність (кг/м³)", "Density (kg/m³)", "Gęstość (kg/m³)"),
            ["cs.x1159"] = ("Щільність матеріалу: {0} г/см³", "Material density: {0} g/cm³", "Gęstość materiału: {0} g/cm³"),
            ["cs.x1160"] = ("Я наміряв: {0} мм\n", "Measured:  {0} mm\n", "Zmierzono: {0} mm\n"),
            ["cs.x1161"] = ("Який анкер та отвори під нього?", "Which anchor and holes for it?", "Jaka kotwa i otwory pod nią?"),
            ["cs.x1162"] = ("Який підшипник?", "Which bearing?", "Jakie łożysko?"),
            ["cs.x1163"] = ("Якщо отвір ближче — він потрапляє на плече матриці V і витягується в овал або заламує полицю.", "If the hole is closer, it falls onto the V-die shoulder and elongates into an oval or kinks the flange.", "Jeśli otwór jest bliżej, trafia na krawędź matrycy V i rozciąga się w owal lub załamuje półkę."),
            ["cs.x1164"] = ("вільний", "coarse", "zgrubny"),
            ["cs.x1165"] = ("за місцем", "fit on site", "dopasować na miejscu"),
            ["cs.x1166"] = ("кг/м (kg/m)", "kg/m", "kg/m"),
            ["cs.x1167"] = ("кг/м² (kg/m²)", "kg/m²", "kg/m²"),
            ["cs.x1168"] = ("матриця {0}", "die {0}", "matryca {0}"),
            ["cs.x1169"] = ("перевищують доступну зону дверей ({0} мм).\nЗменшіть кількість колонок або збільшіть габарити шафи.", "exceed available door width ({0} mm).\nReduce column count or increase cabinet dimensions.", "przekraczają dostępną strefę drzwi ({0} mm).\nZmniejsz liczbę kolumn lub powiększ wymiary szafy."),
            ["cs.x1170"] = ("середній", "medium", "średni"),
            ["cs.x1171"] = ("тісний", "fine", "dokładny"),
            ["cs.x1172"] = ("— [Ввести розміри вручну] —", "— [Enter dimensions manually] —", "— [Wprowadź wymiary ręcznie] —"),
            ["cs.x1173"] = ("• B_min — мінімальна ширина полиці, що не падає в матрицю (мм)", "• B_min — minimum flange width without dropping into die (mm)", "• B_min — minimalna szerokość półki niewpadającej w matrycę (mm)"),
            ["cs.x1174"] = ("• K-фактор згинання: {0} | Радіус R: {1} мм", "• Bend K-factor: {0} | Radius R: {1} mm", "• Współczynnik K gięcia: {0} | Promień R: {1} mm"),
            ["cs.x1175"] = ("• K-фактор нейтральної лінії: {0}", "• Neutral axis K-factor: {0}", "• Współczynnik K warstwy obojętnej: {0}"),
            ["cs.x1176"] = ("• K-фактор: {0} (R = {1} мм) | BA = {2} мм | BD = {3} мм", "• K-factor: {0} (R = {1} mm) | BA = {2} mm | BD = {3} mm", "• Współczynnik K: {0} (R = {1} mm) | BA = {2} mm | BD = {3} mm"),
            ["cs.x1177"] = ("• R0.8 — робочий радіус верхнього пуансона (мм)", "• R0.8 — upper punch tip radius (mm)", "• R0.8 — promień roboczy górnego stempla (mm)"),
            ["cs.x1178"] = ("• Ri — внутрішній радіус деталі після згинання (мм)", "• Ri — inner part radius after bending (mm)", "• Ri — promień wewnętrzny detalu po gięciu (mm)"),
            ["cs.x1179"] = ("• V — розкриття ручая матриці (мм)", "• V — die V-opening width (mm)", "• V — szerokość rowka matrycy (mm)"),
            ["cs.x1180"] = ("• {0} кнопок ⌀{1} з пазом {2}×{3} мм (Y = {4} мм)", "• {0} buttons ⌀{1} with notch {2}×{3} mm (Y = {4} mm)", "• {0} przycisków ⌀{1} z wycięciem {2}×{3} mm (Y = {4} mm)"),
            ["cs.x1181"] = ("• {0} прилади {1}×{2} (зазор {3} мм, Y = {4} мм)", "• {0} instruments {1}×{2} (gap {3} mm, Y = {4} mm)", "• {0} mierników {1}×{2} (odstęp {3} mm, Y = {4} mm)"),
            ["cs.x1182"] = ("• Антиповоротний паз: ширина {0} мм, висота до вершини {1} мм", "• Anti-rotation notch: width {0} mm, height to top {1} mm", "• Wycięcie antyobrotowe: szerokość {0} mm, wysokość do wierzchołka {1} mm"),
            ["cs.x1183"] = ("• Бірюзова (стовп):  H = {0} мм (база {1} + палець {2}), Ø{3}/Ø{4} мм\n", "• Cyan (post):       H = {0} mm (base {1} + pin {2}), Ø{3}/Ø{4} mm\n", "• Turkusowa (słupek): H = {0} mm (baza {1} + trzpień {2}), Ø{3}/Ø{4} mm\n"),
            ["cs.x1184"] = ("• Вага 1 шафи: двері ~{0} кг, корпус ~{1} кг, разом ~{2} кг", "• Weight per cabinet: door ~{0} kg, body ~{1} kg, total ~{2} kg", "• Waga 1 szafy: drzwi ~{0} kg, korpus ~{1} kg, łącznie ~{2} kg"),
            ["cs.x1185"] = ("• Вага металу на 1 шафу: двері ~{0} кг, корпус ~{1} кг, разом ~{2} кг", "• Steel weight per cabinet: doors ~{0} kg, body ~{1} kg, total ~{2} kg", "• Waga stali na 1 szafę: drzwi ~{0} kg, korpus ~{1} kg, łącznie ~{2} kg"),
            ["cs.x1186"] = ("• Вартість обробки: {0} у.о./шт | Разом за партію: {1} у.о.\n", "• Machining cost: {0} c.u./pc | Batch total: {1} c.u.\n", "• Koszt obróbki: {0} j.u./szt. | Razem za partię: {1} j.u.\n"),
            ["cs.x1187"] = ("• Варіант 1: {0} грн/шт | Варіант 2: {1} грн/шт\n", "• Option 1: {0} UAH/pc | Option 2: {1} UAH/pc\n", "• Wariant 1: {0} UAH/szt. | Wariant 2: {1} UAH/szt.\n"),
            ["cs.x1188"] = ("• Ваша введена відстань до краю:          {0} мм", "• Your entered edge distance:              {0} mm", "• Wprowadzona odległość do krawędzi:       {0} mm"),
            ["cs.x1189"] = ("• Верхня бірюзова: уступ на {0} мм від верху стовпа, низ на {1} мм від верху (або {2} мм від землі)\n", "• Upper cyan: shoulder {0} mm from post top, bottom {1} mm from top (or {2} mm from ground)\n", "• Górna turkusowa: uskok {0} mm od góry słupka, dół {1} mm od góry (lub {2} mm od gruntu)\n"),
            ["cs.x1190"] = ("• Верхня жовта: верх на {0} мм від верху стулки (низ на {1} мм)\n", "• Upper yellow: top at {0} mm from leaf top (bottom at {1} mm)\n", "• Górna żółta: góra {0} mm od góry skrzydła (dół na {1} mm)\n"),
            ["cs.x1191"] = ("• Верхні (автомати): {0} × {1} мм", "• Upper (breakers): {0} × {1} mm", "• Górne (automatyka): {0} × {1} mm"),
            ["cs.x1192"] = ("• Верхній відсік: {0} ({1} шт)", "• Upper compartment: {0} ({1} pcs)", "• Komora górna: {0} ({1} szt.)"),
            ["cs.x1193"] = ("• Верхній відсік: вимкнено", "• Upper compartment: disabled", "• Komora górna: wyłączona"),
            ["cs.x1194"] = ("• Витрата захисного газу ({0} л/хв): {1} л ({2} балона)", "• Shielding gas consumption ({0} L/min): {1} L ({2} cyl.)", "• Zużycie gazu osłonowego ({0} l/min): {1} l ({2} butli)"),
            ["cs.x1195"] = ("• Витрата захисного газу ({0} л/хв): ~{1} л ({2} балона)", "• Shielding gas consumption ({0} L/min): ~{1} L ({2} cyl.)", "• Zużycie gazu osłonowego ({0} l/min): ~{1} l ({2} butli)"),
            ["cs.x1196"] = ("• Витрата на 1 віконце (з запасом +{0} мм): {1} мм ({2} м)", "• Usage per window (with +{0} mm allowance): {1} mm ({2} m)", "• Zużycie na 1 okienko (z zapasem +{0} mm): {1} mm ({2} m)"),
            ["cs.x1197"] = ("• Вихідний індекс (ГОСТ 7505-89): {0}\n", "• Base index (GOST 7505-89): {0}\n", "• Indeks bazowy (GOST 7505-89): {0}\n"),
            ["cs.x1198"] = ("• Внутрішній просвіт рами: {0} × {1} мм", "• Frame inner opening: {0} × {1} mm", "• Wewnętrzne światło ramy: {0} × {1} mm"),
            ["cs.x1199"] = ("• Внутрішній радіус пуансона (R): {0} мм (співвідношення R/T = {1})", "• Punch inner radius (R): {0} mm (ratio R/T = {1})", "• Promień wewn. stempla (R): {0} mm (stosunek R/T = {1})"),
            ["cs.x1200"] = ("• Всього завіс: {0} шт.", "• Total hinges: {0} pcs", "• Łącznie zawiasów: {0} szt."),
            ["cs.x1201"] = ("• Всього замків на шафу: {0} шт.", "• Total locks per cabinet: {0} pcs", "• Łącznie zamków na szafę: {0} szt."),
            ["cs.x1202"] = ("• Всього замків: {0} шт.", "• Total locks: {0} pcs", "• Łącznie zamków: {0} szt."),
            ["cs.x1203"] = ("• Всього замків: {0} шт/шафу (на партію: {1} шт)", "• Total locks: {0} pcs/cabinet (batch: {1} pcs)", "• Łącznie zamków: {0} szt./szafę (na partię: {1} szt.)"),
            ["cs.x1204"] = ("• Всього однакових шаф у партії: {0} шт.", "• Total identical cabinets in batch: {0} pcs", "• Łącznie identycznych szaf w partii: {0} szt."),
            ["cs.x1205"] = ("• Всього отворів під кнопки: {0} шт.", "• Total pushbutton holes: {0} pcs", "• Łącznie otworów pod przyciski: {0} szt."),
            ["cs.x1206"] = ("• Всього отворів під прилади: {0} шт.", "• Total instrument cutouts: {0} pcs", "• Łącznie otworów pod mierniki: {0} szt."),
            ["cs.x1207"] = ("• Всього приладів обліку (лічильників): {0} шт.", "• Total meters: {0} pcs", "• Łącznie liczników: {0} szt."),
            ["cs.x1208"] = ("• Всього точок обліку (лічильників): {0} шт.", "• Total metering points (meters): {0} pcs", "• Łącznie punktów pomiarowych (liczników): {0} szt."),
            ["cs.x1209"] = ("• Відстань до нейтрального шару: t = {0} мм", "• Distance to neutral axis: t = {0} mm", "• Odległość do warstwy obojętnej: t = {0} mm"),
            ["cs.x1210"] = ("• Відстань осі від верху: {0} мм", "• Centerline distance from top: {0} mm", "• Odległość osi od góry: {0} mm"),
            ["cs.x1211"] = ("• Відступ вершини згину (OSSB): {0} мм", "• Outside setback (OSSB): {0} mm", "• Odsunięcie zewnętrzne (OSSB): {0} mm"),
            ["cs.x1212"] = ("• Відступ від верхнього краю дверей: {0} мм", "• Offset from top door edge: {0} mm", "• Odstęp od górnej krawędzi drzwi: {0} mm"),
            ["cs.x1213"] = ("• Відступи від країв дверцят: зверху {0} мм, знизу {1} мм, з боків {2} мм", "• Door edge margins: top {0} mm, bottom {1} mm, sides {2} mm", "• Marginesy od krawędzi drzwi: góra {0} mm, dół {1} mm, boki {2} mm"),
            ["cs.x1214"] = ("• Габарит сітки отворів (Ш×В): {0} × {1} мм (макс. доступно: {2} × {3} мм)", "• Cutout grid size (W×H): {0} × {1} mm (max available: {2} × {3} mm)", "• Gabaryt siatki otworów (S×W): {0} × {1} mm (maks. dostępne: {2} × {3} mm)"),
            ["cs.x1215"] = ("• Габарит сітки: {0} × {1} мм (макс. {2} × {3})", "• Grid size: {0} × {1} mm (max {2} × {3})", "• Gabaryt siatki: {0} × {1} mm (maks. {2} × {3})"),
            ["cs.x1216"] = ("• Габарити шафи (Ш×В×Г): {0} × {1} × {2} мм", "• Cabinet dimensions (W×H×D): {0} × {1} × {2} mm", "• Wymiary szafy (S×W×G): {0} × {1} × {2} mm"),
            ["cs.x1217"] = ("• Глибина конуса (α={0}°): {1} мм\n", "• Cone depth (α={0}°):     {1} mm\n", "• Głębokość stożka (α={0}°): {1} mm\n"),
            ["cs.x1218"] = ("• Глибина цековки H:        {0} мм\n", "• Counterbore depth H:      {0} mm\n", "• Głębokość pogłębienia H:  {0} mm\n"),
            ["cs.x1219"] = ("• Глухий отвір у жовтій: {0} мм → дає зазор {1} мм\n", "• Blind bore in yellow: {0} mm → gives {1} mm gap\n", "• Otwór nieprzelotowy w żółtej: {0} mm → daje luz {1} mm\n"),
            ["cs.x1220"] = ("• Дверцята з 4 відгинами по {0} мм: +{1} мм до чистового габариту", "• Door panel with 4 flanges of {0} mm: +{1} mm to finished size", "• Drzwiczki z 4 zagięciami po {0} mm: +{1} mm do wymiaru gotowego"),
            ["cs.x1221"] = ("• Двері обліку (лист {0} мм): розгортка {1} × {2} мм (~{3} кг)", "• Metering door ({0} mm sheet): flat {1} × {2} mm (~{3} kg)", "• Drzwi pomiarowe (blacha {0} mm): rozwinięcie {1} × {2} mm (~{3} kg)"),
            ["cs.x1222"] = ("• Двері обліку: {0} ({1} шт)", "• Metering door: {0} ({1} pcs)", "• Drzwi pomiarowe: {0} ({1} szt.)"),
            ["cs.x1223"] = ("• Двостороння клейова стрічка: {0} пог. м", "• Double-sided adhesive tape: {0} lin. m", "• Taśma klejąca dwustronna: {0} mb"),
            ["cs.x1224"] = ("• Деталь (полки {0} + {1} мм): L = {2} мм (A + B - BD)", "• Part (flanges {0} + {1} mm): L = {2} mm (A + B - BD)", "• Detal (półki {0} + {1} mm): L = {2} mm (A + B - BD)"),
            ["cs.x1225"] = ("• До стулки воріт ({0}, стінка {1} мм):  катет K = {2} мм (макс. {3} мм, 2 шви по {4} мм)\n", "• To gate leaf ({0}, wall {1} mm):  leg K = {2} mm (max {3} mm, 2 welds × {4} mm)\n", "• Do skrzydła bramy ({0}, ścianka {1} mm):  bok K = {2} mm (maks. {3} mm, 2 spoiny po {4} mm)\n"),
            ["cs.x1226"] = ("• До хвіртки ({0}, стінка {1} мм):  катет K = {2} мм (макс. {3} мм)\n", "• To wicket gate ({0}, wall {1} mm):  leg K = {2} mm (max {3} mm)\n", "• Do furtki ({0}, ścianka {1} mm):  bok K = {2} mm (maks. {3} mm)\n"),
            ["cs.x1227"] = ("• Довжина розгортки деталі: {0} мм (при полках {1} та {2} мм)", "• Flat pattern length: {0} mm (for flanges {1} and {2} mm)", "• Długość rozwinięcia detalu: {0} mm (dla półek {1} i {2} mm)"),
            ["cs.x1228"] = ("• Допустиме на зріз (по різьбі):    {0} кН  (≈ {1} кгс)  [{2} шт.]", "• Allowable shear load (threads):   {0} kN  (≈ {1} kgf)  [{2} pcs]", "• Dopuszczalna na ścinanie (gwint): {0} kN  (≈ {1} kG)  [{2} szt.]"),
            ["cs.x1229"] = ("• Допустиме на розтяг (запас {0}): {1} кН  (≈ {2} кгс)  [{3} шт.]", "• Allowable tensile load (SF {0}): {1} kN  (≈ {2} kgf)  [{3} pcs]", "• Dopuszczalna na rozciąganie (zapas {0}): {1} kN  (≈ {2} kG)  [{3} szt.]"),
            ["cs.x1230"] = ("• Допустимий діапазон катету: k_min = {0} мм ... k_max = {1} мм", "• Allowable leg size range: k_min = {0} mm ... k_max = {1} mm", "• Dopuszczalny zakres boku spoiny: k_min = {0} mm ... k_max = {1} mm"),
            ["cs.x1231"] = ("• Допустимий катет: k_min = {0} мм ... k_max = {1} мм", "• Allowable leg size: k_min = {0} mm ... k_max = {1} mm", "• Dopuszczalny bok spoiny: k_min = {0} mm ... k_max = {1} mm"),
            ["cs.x1232"] = ("• Діаметр отвору: Ø{0} мм", "• Hole diameter: Ø{0} mm", "• Średnica otworu: Ø{0} mm"),
            ["cs.x1233"] = ("• Жовта (ворота):    H = {0} мм, Ø{1} мм\n", "• Yellow (gate):     H = {0} mm, Ø{1} mm\n", "• Żółta (brama):     H = {0} mm, Ø{1} mm\n"),
            ["cs.x1234"] = ("• Загальна вага металу на об'єкт: ~{0} кг", "• Total steel weight for site: ~{0} kg", "• Łączna waga stali na obiekt: ~{0} kg"),
            ["cs.x1235"] = ("• Загальна вага партії: ~{0} кг", "• Total batch weight: ~{0} kg", "• Łączna waga partii: ~{0} kg"),
            ["cs.x1236"] = ("• Загальна вага сталі на партію: ~{0} кг", "• Total steel weight for batch: ~{0} kg", "• Łączna waga stali na partię: ~{0} kg"),
            ["cs.x1237"] = ("• Загальна витрата стрічки на 1 шафу: {0} пог. м", "• Total tape per cabinet: {0} lin. m", "• Łączne zużycie taśmy na 1 szafę: {0} mb"),
            ["cs.x1238"] = ("• Загальна глибина вибірки: {0} мм\n", "• Total recess depth:       {0} mm\n", "• Całkowita głęb. wybrania: {0} mm\n"),
            ["cs.x1239"] = ("• Загальна довжина швів: {0} м ({1} шт по {2} м)", "• Total weld length: {0} m ({1} pcs × {2} m)", "• Całkowita długość spoin: {0} m ({1} szt. po {2} m)"),
            ["cs.x1240"] = ("• Загальна кількість поверхових шаф: {0} шт.", "• Total floor cabinets: {0} pcs", "• Łączna liczba szaf piętrowych: {0} szt."),
            ["cs.x1241"] = ("• Загальна площа скла на 1 шафу: {0} м²", "• Total glass area per cabinet: {0} m²", "• Łączna powierzchnia szyb na 1 szafę: {0} m²"),
            ["cs.x1242"] = ("• Загальна площа:        {0} м²", "• Total area:            {0} m²", "• Powierzchnia całkowita: {0} m²"),
            ["cs.x1243"] = ("• Заготовка дверей: {0} × {1} мм (лист {2} мм)", "• Door blank: {0} × {1} mm ({2} mm sheet)", "• Formatka drzwi: {0} × {1} mm (blacha {2} mm)"),
            ["cs.x1244"] = ("• Зазор між приладами: {0} мм", "• Gap between instruments: {0} mm", "• Odstęp między miernikami: {0} mm"),
            ["cs.x1245"] = ("• Залишок тіла (стінки):    {0} мм ({1}%)\n", "• Remaining wall thickness: {0} mm ({1}%)\n", "• Pozostała ścianka:        {0} mm ({1}%)\n"),
            ["cs.x1246"] = ("• Замки сумарно на партію: {0} шт.", "• Total locks for batch: {0} pcs", "• Zamki łącznie na partię: {0} szt."),
            ["cs.x1247"] = ("• Замки сумарно: {0} шт.", "• Total locks: {0} pcs", "• Zamki łącznie: {0} szt."),
            ["cs.x1248"] = ("• Замки: {0} шт. (відступ від краю {1} мм)", "• Locks: {0} pcs (edge offset {1} mm)", "• Zamki: {0} szt. (odstęp od krawędzi {1} mm)"),
            ["cs.x1249"] = ("• Замки: облік — {0}, верх — {1}, стояк — {2}", "• Locks: metering — {0}, upper — {1}, riser — {2}", "• Zamki: pomiar — {0}, góra — {1}, pion — {2}"),
            ["cs.x1250"] = ("• Запас по висоті (ΔH): {0} мм {1}\n", "• Height margin (ΔH): {0} mm {1}\n", "• Zapas na wysokość (ΔH): {0} mm {1}\n"),
            ["cs.x1251"] = ("• Запас по глибині (ΔD): {0} мм {1}", "• Depth margin (ΔD): {0} mm {1}", "• Zapas na głębokość (ΔD): {0} mm {1}"),
            ["cs.x1252"] = ("• Запас по ширині (ΔW): {0} мм {1}\n", "• Width margin (ΔW): {0} mm {1}\n", "• Zapas na szerokość (ΔW): {0} mm {1}\n"),
            ["cs.x1253"] = ("• Заповнення/розкоси: {0}", "• Infill/bracing: {0}", "• Wypełnienie/zastrzały: {0}"),
            ["cs.x1254"] = ("• Застосування: {0}", "• Application: {0}", "• Zastosowanie: {0}"),
            ["cs.x1255"] = ("• Захисний газ не використовується (покритий електрод)", "• Shielding gas not used (coated electrode)", "• Gaz osłonowy nie jest używany (elektroda otulona)"),
            ["cs.x1256"] = ("• Зменшення розгортки на 1 згин (BD): {0} мм", "• Bend deduction per bend (BD): {0} mm", "• Odjęcie gięcia na 1 gięcie (BD): {0} mm"),
            ["cs.x1257"] = ("• Зовнішній діаметр D:      Ø{0} мм\n", "• Outer diameter D:         Ø{0} mm\n", "• Średnica zewnętrzna D:    Ø{0} mm\n"),
            ["cs.x1258"] = ("• Зусилля преса: ~{0} т/м ({1})", "• Press force: ~{0} t/m ({1})", "• Siła nacisku prasy: ~{0} t/m ({1})"),
            ["cs.x1259"] = ("• Клейова двостороння стрічка: {0} пог. м ({1} рул. по {2} м)", "• Double-sided adhesive tape: {0} lin. m ({1} rolls × {2} m)", "• Taśma klejąca dwustronna: {0} mb ({1} rol. po {2} m)"),
            ["cs.x1260"] = ("• Коефіцієнт завантаження обладнання (Кзо): {0}", "• Equipment load factor (K_load): {0}", "• Współczynnik obciążenia urządzenia (K_obc): {0}"),
            ["cs.x1261"] = ("• Крок між центрами кнопок: {0} мм", "• Pushbutton center pitch: {0} mm", "• Rozstaw osi przycisków: {0} mm"),
            ["cs.x1262"] = ("• Кулька підшипника: Ø{0} мм (виступ {1} мм, лунка {2} мм)\n", "• Bearing ball:      Ø{0} mm (protrusion {1} mm, seat {2} mm)\n", "• Kulka łożyskowa:   Ø{0} mm (występ {1} mm, gniazdo {2} mm)\n"),
            ["cs.x1263"] = ("• Кут згину (α): {0}° (деформація θ = {1}°)", "• Bend angle (α): {0}° (deformation θ = {1}°)", "• Kąt gięcia (α): {0}° (odkształcenie θ = {1}°)"),
            ["cs.x1264"] = ("• Кутові отвори під шпильки: 4 шт × Ø{0} мм на кожен прилад (відступ {1} мм)", "• Corner stud holes: 4 × Ø{0} mm per instrument (offset {1} mm)", "• Otwory narożne pod szpilki: 4 szt. × Ø{0} mm na miernik (odstęp {1} mm)"),
            ["cs.x1265"] = ("• Кількість однакових шаф у партії: {0} шт.", "• Identical cabinets in batch: {0} pcs", "• Liczba identycznych szaf w partii: {0} szt."),
            ["cs.x1266"] = ("• Кількість отворів керування: {0} шт. ({1} кол. × {2} ряд.)", "• Control cutouts: {0} pcs ({1} col. × {2} rows)", "• Liczba otworów sterowniczych: {0} szt. ({1} kol. × {2} rz.)"),
            ["cs.x1267"] = ("• Кількість приладів обліку: {0} шт. ({1} кол. × {2} ряд.)", "• Number of meters: {0} pcs ({1} col. × {2} rows)", "• Liczba liczników: {0} szt. ({1} kol. × {2} rz.)"),
            ["cs.x1268"] = ("• Кількість приладів: {0} шт. ({1} кол. × {2} ряд.)", "• Number of instruments: {0} pcs ({1} col. × {2} rows)", "• Liczba mierników: {0} szt. ({1} kol. × {2} rz.)"),
            ["cs.x1269"] = ("• Лиштва по периметру: {0} мм", "• Perimeter trim frame: {0} mm", "• Ramka maskująca na obwodzie: {0} mm"),
            ["cs.x1270"] = ("• Лічильник: {0} ({1} × {2} × {3} мм)", "• Meter: {0} ({1} × {2} × {3} mm)", "• Licznik: {0} ({1} × {2} × {3} mm)"),
            ["cs.x1271"] = ("• Маса 1 шт:             {0} кг", "• Mass per pc:           {0} kg", "• Masa 1 szt.:           {0} kg"),
            ["cs.x1272"] = ("• Маса наплавленого металу: {0} кг", "• Deposited weld metal mass: {0} kg", "• Masa stopiwa: {0} kg"),
            ["cs.x1273"] = ("• Маса партії ({0} шт):  {1} кг", "• Batch mass ({0} pcs):  {1} kg", "• Masa partii ({0} szt.): {1} kg"),
            ["cs.x1274"] = ("• Матеріал: {0}", "• Material: {0}", "• Materiał: {0}"),
            ["cs.x1275"] = ("• Матриця ЧПУ: V = {0} мм (для листа {1} мм)", "• CNC die: V = {0} mm (for {1} mm sheet)", "• Matryca CNC: V = {0} mm (dla blachy {1} mm)"),
            ["cs.x1276"] = ("• Межа текучості Fy (початок потягу): {0} кН  (≈ {1} кгс)", "• Yield load Fy (onset of yielding): {0} kN  (≈ {1} kgf)", "• Granica plastyczności Fy (płynięcie): {0} kN  (≈ {1} kG)"),
            ["cs.x1277"] = ("• Метал на партію: ~{0} кг", "• Steel for batch: ~{0} kg", "• Stal na partię: ~{0} kg"),
            ["cs.x1278"] = ("• Міжцентрова відстань між навісами: {0} мм\n\n", "• Center-to-center hinge spacing: {0} mm\n\n", "• Rozstaw osiowy między zawiasami: {0} mm\n\n"),
            ["cs.x1279"] = ("• Мін. відстань до краю КРУГЛОГО отвору: {0} мм  (комфортно: {1} мм)", "• Min. distance to ROUND hole edge: {0} mm  (comfortable: {1} mm)", "• Min. odległość do krawędzi otworu OKRĄGŁEGO: {0} mm  (komfortowo: {1} mm)"),
            ["cs.x1280"] = ("• Мін. відстань до краю ПАЗА парал. згину: {0} мм", "• Min. distance to SLOT edge parallel to bend: {0} mm", "• Min. odległość do krawędzi FASOLKI równol. do gięcia: {0} mm"),
            ["cs.x1281"] = ("• Мінімальна полиця, що не падає в ручай: b_min = {0} мм", "• Minimum flange without dropping into die: b_min = {0} mm", "• Minimalna półka niewpadająca w rowek: b_min = {0} mm"),
            ["cs.x1282"] = ("• Мінімальна полиця: b_min ≈ {0} мм", "• Minimum flange: b_min ≈ {0} mm", "• Minimalna półka: b_min ≈ {0} mm"),
            ["cs.x1283"] = ("• Місце (контейнер): {0} × {1} × {2} мм (необхідний зазор: {3} мм)\n", "• Space (enclosure): {0} × {1} × {2} mm (required clearance: {3} mm)\n", "• Miejsce (kontener): {0} × {1} × {2} mm (wymagany luz: {3} mm)\n"),
            ["cs.x1284"] = ("• Навантаження на верхній шов: {0} МПа | Запас міцності: {1}× ✔", "• Upper weld stress: {0} MPa | Safety factor: {1}× ✔", "• Naprężenie górnej spoiny: {0} MPa | Współczynnik bezpieczeństwa: {1}× ✔"),
            ["cs.x1285"] = ("• Напуск скла на метал: по {0} мм (Ш) та {1} мм (В)", "• Glass overlap on sheet metal: {0} mm (W) and {1} mm (H) per side", "• Zakładka szyby na blachę: po {0} mm (S) i {1} mm (W)"),
            ["cs.x1286"] = ("• Наскрізний отвір d:       Ø{0} мм\n", "• Through-hole d:           Ø{0} mm\n", "• Otwór przelotowy d:       Ø{0} mm\n"),
            ["cs.x1287"] = ("• Нижня бірюзова:  низ на {0} мм від землі (уступ на {1} мм від землі)\n\n", "• Lower cyan: bottom {0} mm from ground (shoulder {1} mm from ground)\n\n", "• Dolna turkusowa: dół {0} mm od gruntu (uskok {1} mm od gruntu)\n\n"),
            ["cs.x1288"] = ("• Нижня жовта:  низ на {0} мм від низу стулки (верх на {1} мм)\n", "• Lower yellow: bottom at {0} mm from leaf bottom (top at {1} mm)\n", "• Dolna żółta: dół {0} mm od dołu skrzydła (góra na {1} mm)\n"),
            ["cs.x1289"] = ("• Ніші: {0}", "• Niches: {0}", "• Wnęki: {0}"),
            ["cs.x1290"] = ("• Об'єкт ({0}): {1} × {2} × {3} мм\n", "• Object ({0}): {1} × {2} × {3} mm\n", "• Obiekt ({0}): {1} × {2} × {3} mm\n"),
            ["cs.x1291"] = ("• Облік (лічильники): {0} × {1} мм", "• Metering (meters): {0} × {1} mm", "• Pomiar (liczniki): {0} × {1} mm"),
            ["cs.x1292"] = ("• Оглядове скло ({0} × {1} мм): {2} шт. ({3} м²)", "• Viewing glass ({0} × {1} mm): {2} pcs ({3} m²)", "• Szyba wziernikowa ({0} × {1} mm): {2} szt. ({3} m²)"),
            ["cs.x1293"] = ("• Оглядове скло (поклейка зсередини): {0} × {1} × {2} мм — {3} шт.", "• Viewing glass (bonded inside): {0} × {1} × {2} mm — {3} pcs", "• Szyba wziernikowa (klejona od wewnątrz): {0} × {1} × {2} mm — {3} szt."),
            ["cs.x1294"] = ("• Оглядове скло {0} × {1} мм: {2} шт. ({3} м²)", "• Viewing glass {0} × {1} mm: {2} pcs ({3} m²)", "• Szyba wziernikowa {0} × {1} mm: {2} szt. ({3} m²)"),
            ["cs.x1295"] = ("• Оглядове скло: {0} × {1} × {2} мм ({3} шт./шафу)", "• Viewing glass: {0} × {1} × {2} mm ({3} pcs/cabinet)", "• Szyba wziernikowa: {0} × {1} × {2} mm ({3} szt./szafę)"),
            ["cs.x1296"] = ("• Операція: {0}\n", "• Operation: {0}\n", "• Operacja: {0}\n"),
            ["cs.x1297"] = ("• Оранжевий ({0}): {1} м (~{2} кг)", "• Orange ({0}): {1} m (~{2} kg)", "• Pomarańczowy ({0}): {1} m (~{2} kg)"),
            ["cs.x1298"] = ("• Орієнтовний тоннаж згинання: ~{0} т/м лінії згину", "• Estimated bending tonnage: ~{0} t/m of bend line", "• Szacowana siła gięcia: ~{0} t/m linii gięcia"),
            ["cs.x1299"] = ("• Орієнтовний час горіння дуги: {0} хв", "• Estimated arc-on time: {0} min", "• Szacowany czas jarzenia łuku: {0} min"),
            ["cs.x1300"] = ("• Основний припуск на сторону: {0} мм | Додатковий (за шорсткістю): {1} мм\n", "• Base allowance per side: {0} mm | Extra (roughness): {1} mm\n", "• Naddatek podstawowy na stronę: {0} mm | Dodatkowy (chropowatość): {1} mm\n"),
            ["cs.x1301"] = ("• Основний час (Tо): {0} хв | Допоміжний (Tд): {1} хв\n", "• Machining time (T_m): {0} min | Auxiliary (T_a): {1} min\n", "• Czas główny (T_g): {0} min | Pomocniczy (T_p): {1} min\n"),
            ["cs.x1302"] = ("• Отвори під вимірювальні прилади: відсутні", "• Measuring instrument cutouts: none", "• Otwory pod przyrządy pomiarowe: brak"),
            ["cs.x1303"] = ("• Отвори під кнопки та лампи: відсутні", "• Pushbutton & indicator holes: none", "• Otwory pod przyciski i lampki: brak"),
            ["cs.x1304"] = ("• Отвори під кнопки: вимкнено", "• Pushbutton holes: disabled", "• Otwory pod przyciski: wyłączone"),
            ["cs.x1305"] = ("• Отвори під прилади: вимкнено", "• Instrument cutouts: disabled", "• Otwory pod mierniki: wyłączone"),
            ["cs.x1306"] = ("• Отвір у дверях: {0} × {1} мм", "• Door cutout: {0} × {1} mm", "• Otwór w drzwiach: {0} × {1} mm"),
            ["cs.x1307"] = ("• Периметр 1 скла: {0} мм", "• Perimeter of 1 glass pane: {0} mm", "• Obwód 1 szyby: {0} mm"),
            ["cs.x1308"] = ("• Петлі (приварні/шарнірні): {0} шт.", "• Hinges (weld-on / pivot): {0} pcs", "• Zawiasy (spawane / przegubowe): {0} szt."),
            ["cs.x1309"] = ("• Петлі шарнірні / приварні: {0} шт.", "• Pivot / weld-on hinges: {0} pcs", "• Zawiasy przegubowe / spawane: {0} szt."),
            ["cs.x1310"] = ("• Петлі: {0} шт/шафу (на партію: {1} шт)", "• Hinges: {0} pcs/cabinet (batch: {1} pcs)", "• Zawiasy: {0} szt./szafę (na partię: {1} szt.)"),
            ["cs.x1311"] = ("• Площа перерізу шва (F): {0} мм²", "• Weld cross-section area (F): {0} mm²", "• Pole przekroju spoiny (F): {0} mm²"),
            ["cs.x1312"] = ("• Площа перерізу шва: {0} мм²", "• Weld cross-section area: {0} mm²", "• Pole przekroju spoiny: {0} mm²"),
            ["cs.x1313"] = ("• Площа фарбування 1 шт: {0} м²", "• Paint area per pc:     {0} m²", "• Pow. malowania 1 szt.: {0} m²"),
            ["cs.x1314"] = ("• Повна висота в зборі:  {0} мм\n\n", "• Total assembled height: {0} mm\n\n", "• Całkowita wysokość złożenia: {0} mm\n\n"),
            ["cs.x1315"] = ("• Повна довжина відкату (з противагою): {0} мм", "• Total sliding length (with counterweight): {0} mm", "• Całkowita długość bramy przesuwnej (z przeciwwagą): {0} mm"),
            ["cs.x1316"] = ("• Позначення ISO 15786:     {0}", "• ISO 15786 designation:    {0}", "• Oznaczenie ISO 15786:     {0}"),
            ["cs.x1317"] = ("• Позначення ISO 2553 (a n×l(e)): {0}", "• ISO 2553 symbol (a n×l(e)): {0}", "• Oznaczenie ISO 2553 (a n×l(e)): {0}"),
            ["cs.x1318"] = ("• Позначення ГОСТ 2.312 (Δk l/e): {0}", "• GOST 2.312 symbol (Δk l/e): {0}", "• Oznaczenie GOST 2.312 (Δk l/e): {0}"),
            ["cs.x1319"] = ("• Полотен дверей: {0} шт. (розгортка {1} × {2} мм)", "• Door panels: {0} pcs (flat pattern {1} × {2} mm)", "• Płaty drzwi: {0} szt. (rozwinięcie {1} × {2} mm)"),
            ["cs.x1320"] = ("• Порада (EN 1993-1-8 / середовище): {0}", "• Advisory (EN 1993-1-8 / environment): {0}", "• Wskazówka (EN 1993-1-8 / środowisko): {0}"),
            ["cs.x1321"] = ("• Порошкова фарба (~{0} кг/м²): {1} кг", "• Powder coating (~{0} kg/m²): {1} kg", "• Farba proszkowa (~{0} kg/m²): {1} kg"),
            ["cs.x1322"] = ("• Потрібно зварювального матеріалу (дріт/електроди): {0} кг", "• Filler metal required (wire/electrodes): {0} kg", "• Zapotrzebowanie na spoiwo (drut/elektrody): {0} kg"),
            ["cs.x1323"] = ("• Потрібно рулонів стрічки (по {0} м): {1} шт.", "• Tape rolls required ({0} m each): {1} pcs", "• Wymagana liczba rolek taśmy (po {0} m): {1} szt."),
            ["cs.x1324"] = ("• Прив'язка до проекту: {0}", "• Project reference: {0}", "• Odniesienie do projektu: {0}"),
            ["cs.x1325"] = ("• Прилад обліку: {0} — габарити корпусу {1} × {2} × {3} мм", "• Metering device: {0} — body size {1} × {2} × {3} mm", "• Licznik: {0} — wymiary obudowy {1} × {2} × {3} mm"),
            ["cs.x1326"] = ("• Примітка: ГОСТ 20/50 = провар 20, крок 50 (проміжок 30); ISO 20(30) = провар 20, проміжок 30. Шаховий: 20 Z 50; ○ — замкнутий; ⚑ — монтажний.", "• Note: GOST 20/50 = weld 20, pitch 50 (gap 30); ISO 20(30) = weld 20, gap 30. Staggered: 20 Z 50; ○ — all-around; ⚑ — field weld.", "• Uwaga: GOST 20/50 = spoina 20, podziałka 50 (przerwa 30); ISO 20(30) = spoina 20, przerwa 30. Przestawna: 20 Z 50; ○ — obwodowa; ⚑ — montażowa."),
            ["cs.x1327"] = ("• Припуск на згин (BA): {0} мм", "• Bend allowance (BA): {0} mm", "• Naddatek na gięcie (BA): {0} mm"),
            ["cs.x1328"] = ("• Припуск на згин (BA): {0} мм | Зменшення згину (BD): {1} мм", "• Bend Allowance (BA): {0} mm | Bend Deduction (BD): {1} mm", "• Naddatek na gięcie (BA): {0} mm | Odjęcie gięcia (BD): {1} mm"),
            ["cs.x1329"] = ("• Природний радіус згину: R ≈ {0} мм", "• Natural bend radius: R ≈ {0} mm", "• Naturalny promień gięcia: R ≈ {0} mm"),
            ["cs.x1330"] = ("• Провар (прихватки {0}): {1} м ({2} шт.) із {3} м", "• Weld length (stitches {0}): {1} m ({2} pcs) of {3} m", "• Długość spawania (sczepy {0}): {1} m ({2} szt.) z {3} m"),
            ["cs.x1331"] = ("• Проріз воріт: {0} мм | Зазор завіси: {1} мм | Центр. зазор: {2} мм", "• Gate opening: {0} mm | Hinge gap: {1} mm | Center gap: {2} mm", "• Światło bramy: {0} mm | Luz zawiasu: {1} mm | Szczelina środ.: {2} mm"),
            ["cs.x1332"] = ("• Просічка в металі дверей (отвір під дисплей): {0} × {1} мм", "• Door sheet cutout (display window): {0} × {1} mm", "• Wycięcie w blasze drzwi (otwór pod wyświetlacz): {0} × {1} mm"),
            ["cs.x1333"] = ("• Рама ({0}): {1} м (~{2} кг)", "• Frame ({0}): {1} m (~{2} kg)", "• Rama ({0}): {1} m (~{2} kg)"),
            ["cs.x1334"] = ("• Рекомендована V-матриця: V = {0} мм", "• Recommended V-die: V = {0} mm", "• Zalecana V-matryca: V = {0} mm"),
            ["cs.x1335"] = ("• Рекомендований катет шва (k): {0} мм", "• Recommended leg size (k): {0} mm", "• Zalecany bok spoiny (k): {0} mm"),
            ["cs.x1336"] = ("• Рекомендований момент затяжки:    {0} … {1} Н·м  (змащ. / сухий)", "• Recommended tightening torque:    {0} … {1} N·m  (lubricated / dry)", "• Zalecany moment dokręcania:       {0} … {1} N·m  (smar. / suchy)"),
            ["cs.x1337"] = ("• Рекомендований шарнір: {0}", "• Recommended hinge: {0}", "• Zalecany zawias: {0}"),
            ["cs.x1338"] = ("• Рекомендовано за нормою: k = {0} мм", "• Code recommended: k = {0} mm", "• Zalecane wg normy: k = {0} mm"),
            ["cs.x1339"] = ("• Розгортка верхніх дверей: {0} × {1} мм (вага: ~{2} кг)", "• Upper door flat pattern: {0} × {1} mm (weight: ~{2} kg)", "• Rozwinięcie drzwi górnych: {0} × {1} mm (waga: ~{2} kg)"),
            ["cs.x1340"] = ("• Розгортка дверей (лист {0} мм): облік {1}×{2} мм, верх {3}×{4} мм, стояк {5}×{6} мм", "• Door flat patterns ({0} mm sheet): metering {1}×{2} mm, upper {3}×{4} mm, riser {5}×{6} mm", "• Rozwinięcia drzwi (blacha {0} mm): pomiar {1}×{2} mm, góra {3}×{4} mm, pion {5}×{6} mm"),
            ["cs.x1341"] = ("• Розгортка дверей обліку: {0} × {1} мм (вага: ~{2} кг)", "• Metering door flat pattern: {0} × {1} mm (weight: ~{2} kg)", "• Rozwinięcie drzwi pomiarowych: {0} × {1} mm (waga: ~{2} kg)"),
            ["cs.x1342"] = ("• Розгортка дверей силового каналу: {0} × {1} мм (вага: ~{2} кг)", "• Power duct door flat pattern: {0} × {1} mm (weight: ~{2} kg)", "• Rozwinięcie drzwi kanału siłowego: {0} × {1} mm (waga: ~{2} kg)"),
            ["cs.x1343"] = ("• Розгортка полотна дверей: {0} × {1} мм", "• Door panel flat pattern: {0} × {1} mm", "• Rozwinięcie płata drzwi: {0} × {1} mm"),
            ["cs.x1344"] = ("• Розгортка стоякових дверей: {0} × {1} мм (вага: ~{2} кг)", "• Riser door flat pattern: {0} × {1} mm (weight: ~{2} kg)", "• Rozwinięcie drzwi pionu: {0} × {1} mm (waga: ~{2} kg)"),
            ["cs.x1345"] = ("• Розмір прямокутного отвору: {0} × {1} мм", "• Rectangular cutout size: {0} × {1} mm", "• Wymiar otworu prostokątnego: {0} × {1} mm"),
            ["cs.x1346"] = ("• Розрахункова висота (товщина a): a = {0} мм", "• Design throat thickness (a): a = {0} mm", "• Obliczeniowa grubość spoiny (a): a = {0} mm"),
            ["cs.x1347"] = ("• Розрахунковий катет (прийнятий): k = {0} мм", "• Design leg size (adopted): k = {0} mm", "• Obliczeniowy bok spoiny (przyjęty): k = {0} mm"),
            ["cs.x1348"] = ("• Розривне зусилля (1 болт):        {0} кН  (≈ {1} кгс)", "• Ultimate tensile load (1 bolt):   {0} kN  (≈ {1} kgf)", "• Siła zrywająca (1 śruba):         {0} kN  (≈ {1} kG)"),
            ["cs.x1349"] = ("• Річна економія ({0} шт): {1} грн", "• Annual savings ({0} pcs): {1} UAH", "• Roczna oszczędność ({0} szt.): {1} UAH"),
            ["cs.x1350"] = ("• Річний економічний ефект ({0} шт): {1} грн", "• Annual economic effect ({0} pcs): {1} UAH", "• Roczny efekt ekonomiczny ({0} szt.): {1} UAH"),
            ["cs.x1351"] = ("• Світловий отвір каркаса: {0} × {1} мм", "• Clear frame opening: {0} × {1} mm", "• Światło otworu ramy: {0} × {1} mm"),
            ["cs.x1352"] = ("• Середня бірюзова: низ на {0} мм від землі\n", "• Middle cyan: bottom {0} mm from ground\n", "• Środkowa turkusowa: dół {0} mm od gruntu\n"),
            ["cs.x1353"] = ("• Середня жовта: верх на {0} мм від верху стулки\n", "• Middle yellow: top at {0} mm from leaf top\n", "• Środkowa żółta: góra {0} mm od góry skrzydła\n"),
            ["cs.x1354"] = ("• Скло {0}×{1} мм: {2} шт. ({3} м²)", "• Glass {0}×{1} mm: {2} pcs ({3} m²)", "• Szyba {0}×{1} mm: {2} szt. ({3} m²)"),
            ["cs.x1355"] = ("• Скло {0}×{1}: {2} шт ({3} м²)", "• Glass {0}×{1}: {2} pcs ({3} m²)", "• Szyba {0}×{1}: {2} szt. ({3} m²)"),
            ["cs.x1356"] = ("• Скотч на 1 скло: {0} мм (периметр {1} + {2})", "• Tape per glass pane: {0} mm (perimeter {1} + {2})", "• Taśma na 1 szybę: {0} mm (obwód {1} + {2})"),
            ["cs.x1357"] = ("• Спосіб зварювання: {0}", "• Welding process: {0}", "• Metoda spawania: {0}"),
            ["cs.x1358"] = ("• Статус безпеки: {0}", "• Safety status: {0}", "• Status bezpieczeństwa: {0}"),
            ["cs.x1359"] = ("• Стояк: {0} ({1} шт)", "• Riser: {0} ({1} pcs)", "• Pion: {0} ({1} szt.)"),
            ["cs.x1360"] = ("• Стояковий відсік: вимкнено", "• Riser compartment: disabled", "• Komora pionu: wyłączona"),
            ["cs.x1361"] = ("• Стоякові (слабкострумка): {0} × {1} мм", "• Riser (low-voltage): {0} × {1} mm", "• Pion (niskoprądowy): {0} × {1} mm"),
            ["cs.x1362"] = ("• Стрічка двостороння: {0} м ({1} рул. по {2}м)", "• Double-sided tape: {0} m ({1} rolls × {2}m)", "• Taśma dwustronna: {0} m ({1} rol. po {2}m)"),
            ["cs.x1363"] = ("• Стрічка: {0} пог. м ({1} рул. по {2} м)", "• Tape: {0} lin. m ({1} rolls × {2} m)", "• Taśma: {0} mb ({1} rol. po {2} m)"),
            ["cs.x1364"] = ("• Стулка воріт (зовн.): {0} × {1} мм ({2} шт)", "• Gate leaf (outer): {0} × {1} mm ({2} pcs)", "• Skrzydło bramy (zewn.): {0} × {1} mm ({2} szt.)"),
            ["cs.x1365"] = ("• Стіна/стовп H = {0} мм | Відступи: верх {1} мм, низ {2} мм", "• Wall/post H = {0} mm | Clearances: top {1} mm, bottom {2} mm", "• Ściana/słupek H = {0} mm | Luzy: góra {1} mm, dół {2} mm"),
            ["cs.x1366"] = ("• Тип з'єднання: {0}", "• Joint type: {0}", "• Typ złącza: {0}"),
            ["cs.x1367"] = ("• Товщина деталі t:         {0} мм\n", "• Part thickness t:         {0} mm\n", "• Grubość detalu t:         {0} mm\n"),
            ["cs.x1368"] = ("• Товщина листа (T): {0} мм", "• Sheet thickness (T): {0} mm", "• Grubość blachy (T): {0} mm"),
            ["cs.x1369"] = ("• Товщина металу дверей: {0} мм (за замовчуванням 0.8 мм)", "• Door sheet thickness: {0} mm (default 0.8 mm)", "• Grubość blachy drzwi: {0} mm (domyślnie 0.8 mm)"),
            ["cs.x1370"] = ("• Товщина металу дверей: {0} мм (корпус: {1} мм)", "• Door sheet thickness: {0} mm (body: {1} mm)", "• Grubość blachy drzwi: {0} mm (korpus: {1} mm)"),
            ["cs.x1371"] = ("• Товщина металу корпусу: {0} мм", "• Enclosure body sheet thickness: {0} mm", "• Grubość blachy korpusu: {0} mm"),
            ["cs.x1372"] = ("• Трудомісткість партії ({0} шт): {1} нормо-год\n", "• Batch labor ({0} pcs): {1} std-hrs\n", "• Pracochłonność partii ({0} szt.): {1} rbg\n"),
            ["cs.x1373"] = ("• Фактичне зменшення BD: {0} мм", "• Actual bend deduction BD: {0} mm", "• Rzeczywiste odjęcie BD: {0} mm"),
            ["cs.x1374"] = ("• Фактичний K-фактор: {0}", "• Actual K-factor: {0}", "• Rzeczywisty współczynnik K: {0}"),
            ["cs.x1375"] = ("• Фактичний припуск BA: {0} мм", "• Actual bend allowance BA: {0} mm", "• Rzeczywisty naddatek BA: {0} mm"),
            ["cs.x1376"] = ("• Фурнітура: {0} замків, {1} завіс", "• Hardware: {0} locks, {1} hinges", "• Okucia: {0} zamków, {1} zawiasów"),
            ["cs.x1377"] = ("• Фурнітура: замки сумарно — {0} шт., петлі — {1} шт.", "• Hardware: total locks — {0} pcs, hinges — {1} pcs", "• Okucia: zamki łącznie — {0} szt., zawiasy — {1} szt."),
            ["cs.x1378"] = ("• Хвіртка (зовн.): {0} × {1} мм (проріз {2} мм)", "• Wicket gate (outer): {0} × {1} mm (opening {2} mm)", "• Furtka (zewn.): {0} × {1} mm (światło {2} mm)"),
            ["cs.x1379"] = ("• Циліндричне заглибл. h₀:  {0} мм\n", "• Cylindrical recess h₀:    {0} mm\n", "• Wgłębienie walcowe h₀:    {0} mm\n"),
            ["cs.x1380"] = ("• Час горіння дуги: ~{0} хв", "• Arc-on time: ~{0} min", "• Czas jarzenia łuku: ~{0} min"),
            ["cs.x1381"] = ("• Чистове полотно дверей: {0} × {1} мм (1 шт.)", "• Finished door panel: {0} × {1} mm (1 pc)", "• Gotowy płat drzwi: {0} × {1} mm (1 szt.)"),
            ["cs.x1382"] = ("• Штампувальні ухили: зовнішня поверхня {0}°, внутрішня {1}°\n", "• Forging draft angles: external {0}°, internal {1}°\n", "• Pochylenia kuźnicze: zewnętrzne {0}°, wewnętrzne {1}°\n"),
            ["cs.x1383"] = ("• Штучний час (Tшт): {0} хв/шт\n", "• Piece time (T_pc): {0} min/pc\n", "• Czas jednostkowy (T_j): {0} min/szt.\n"),
            ["cs.x1384"] = ("№  | Тип отвору  | Центр X (мм) | Центр Y (мм) | Параметри", "#  | Hole type   | Center X (mm) | Center Y (mm) | Parameters", "Nr | Typ otworu  | Środek X (mm) | Środek Y (mm) | Parametry"),
            ["cs.x1385"] = ("№  | Тип отвору  | Центр X (мм) | Центр Y (мм) | Розмір (Ш×В)", "#  | Cutout type | Center X (mm) | Center Y (mm) | Size (W×H)", "Nr | Typ otworu  | Środek X (mm) | Środek Y (mm) | Wymiar (S×W)"),
            ["cs.x1386"] = ("ℹ Вільніше стандарту", "ℹ Looser than standard", "ℹ Luźniejszy niż norma"),
            ["cs.x1387"] = ("ℹ Для несучих швів (S > 3 мм) за EN 1993-1-8 бажана довжина однієї ділянки l ≥ 4×k ({0} мм).", "ℹ For structural welds (S > 3 mm) per EN 1993-1-8, recommended single segment length is l ≥ 4×k ({0} mm).", "ℹ Dla spoin nośnych (S > 3 mm) wg EN 1993-1-8 zalecana długość pojedynczego odcinka to l ≥ 4×k ({0} mm)."),
            ["cs.x1388"] = ("ℹ Зазор на завіси ({0} мм) менший за Ø{1} мм — завіси варяться накладним способом (по грані профілю, як із монтажною планкою).", "ℹ Hinge gap ({0} mm) is smaller than Ø{1} mm — hinges are surface-welded along the tube face (as with a mounting strap).", "ℹ Luz na zawiasy ({0} mm) jest mniejszy niż Ø{1} mm — zawiasy spawa się nakładkowo (po krawędzi profilu, jak z płaskownikiem montażowym)."),
            ["cs.x1389"] = ("ℹ Найближчий крок 0.5 мм", "ℹ Nearest 0.5 mm step", "ℹ Najbliższy skok 0.5 mm"),
            ["cs.x1390"] = ("ℹ️ Катет k = {0} мм менший за нормативний мінімум k_min = {1} мм.", "ℹ️ Leg size k = {0} mm is below the code minimum k_min = {1} mm.", "ℹ️ Bok spoiny k = {0} mm jest mniejszy niż minimum normowe k_min = {1} mm."),
            ["cs.x1391"] = ("← Зазор {0} мм", "← Gap {0} mm", "← Luz {0} mm"),
            ["cs.x1392"] = ("↺ Відновлено стандартну заводську базу матриць.", "↺ Default factory die database restored.", "↺ Przywrócono domyślną fabryczną bazę matryc."),
            ["cs.x1393"] = ("── ІНСТРУМЕНТ ЛИСТОГИБА ЧПУ (AMADA / TRUMPF / BYSTRONIC) ──────", "── CNC PRESS BRAKE TOOLING (AMADA / TRUMPF / BYSTRONIC) ───────", "── NARZĘDZIA PRASY KRAWĘDZIOWEJ CNC (AMADA / TRUMPF / BYSTRONIC) ──"),
            ["cs.x1394"] = ("── ВИТРАТИ МАТЕРІАЛІВ ТА ЧАСУ ─────────────────────────", "── CONSUMABLES & TIME ─────────────────────────────────", "── ZUŻYCIE MATERIAŁÓW I CZAS ──────────────────────────"),
            ["cs.x1395"] = ("── ГЕОМЕТРІЯ ШВА ──────────────────────────────────────", "── WELD GEOMETRY ──────────────────────────────────────", "── GEOMETRIA SPOINY ───────────────────────────────────"),
            ["cs.x1396"] = ("── ДВЕРЦЯТА ТА ІНДИВІДУАЛЬНІ ЗАМКИ («ЯКА БУДЕ») ────────────────", "── DOORS & INDIVIDUAL LOCKS (CUSTOM) ───────────────────────────", "── DRZWI I ZAMKI INDYWIDUALNE (WG KONFIGURACJI) ────────────────"),
            ["cs.x1397"] = ("── ЗАМКИ ТА ЗАВІСИ ──────────────────────────────────────────────", "── LOCKS & HINGES ───────────────────────────────────────────────", "── ZAMKI I ZAWIASY ──────────────────────────────────────────────"),
            ["cs.x1398"] = ("── ЛИСТОВИЙ МЕТАЛ ТА РОЗГОРТКА ДВЕРЕЙ (ЛИСТ 0.8 ММ) ────────────", "── SHEET METAL & DOOR FLAT PATTERN (0.8 MM SHEET) ──────────────", "── BLACHA I ROZWINIĘCIE DRZWI (BLACHA 0.8 MM) ──────────────────"),
            ["cs.x1399"] = ("── ЛИСТОВИЙ МЕТАЛ ТА РОЗГОРТКА ЗАГОТОВОК ───────────────────────", "── SHEET METAL & BLANK FLAT PATTERNS ───────────────────────────", "── BLACHA I ROZWINIĘCIA FORMATEK ───────────────────────────────"),
            ["cs.x1400"] = ("── На кресленні (ГОСТ 2.408 / ISO 606) ──", "── Drawing callout (GOST 2.408 / ISO 606) ──", "── Na rysunku (GOST 2.408 / ISO 606) ──"),
            ["cs.x1401"] = ("── ОТВОРИ ПІД КНОПКИ ТА ЛАМПИ (Ø22.5 ММ З ПАЗОМ) ───────────────", "── PUSHBUTTON & INDICATOR HOLES (Ø22.5 MM KEYED) ───────────────", "── OTWORY POD PRZYCISKI I LAMPKI (Ø22.5 MM Z WYCIĘCIEM) ────────"),
            ["cs.x1402"] = ("── ОТВОРИ ПІД ПРИЛАДИ (91×91 ММ) ───────────────────────────────", "── INSTRUMENT CUTOUTS (91×91 MM) ───────────────────────────────", "── OTWORY POD MIERNIKI (91×91 MM) ──────────────────────────────"),
            ["cs.x1403"] = ("── ПАРАМЕТРИ ЕЛЕМЕНТІВ (ЛІЧИЛЬНИК, ОТВІР, СКЛО) ───────────────", "── COMPONENT PARAMETERS (METER, CUTOUT, GLASS) ─────────────────", "── PARAMETRY ELEMENTÓW (LICZNIK, OTWÓR, SZYBA) ─────────────────"),
            ["cs.x1404"] = ("── ПОЗНАЧЕННЯ НА КРЕСЛЕННІ ТА ПРИХВАТКИ ───────────────", "── DRAWING SYMBOLS & STITCH WELDS ─────────────────────", "── OZNACZENIA NA RYSUNKU I SCZEPY ─────────────────────"),
            ["cs.x1405"] = ("── РОЗРАХУНОК КЛЕЙОВОЇ СТРІЧКИ (СКОТЧУ НА 1 ШАФУ) ─────────", "── ADHESIVE TAPE CALCULATION (PER 1 CABINET) ──────────────", "── OBLICZENIE TAŚMY KLEJĄCEJ (NA 1 SZAFĘ) ─────────────────"),
            ["cs.x1406"] = ("── СІТКА РОЗМІЩЕННЯ ТА ЗАЗОРИ ──────────────────────────────────", "── LAYOUT GRID & CLEARANCES ────────────────────────────────────", "── SIATKA ROZMIESZCZENIA I ODSTĘPY ─────────────────────────────"),
            ["cs.x1407"] = ("── ТИПОРОЗМІР №{0}: {1} × {2} × {3} мм ({4} ШАФ) ─────────", "── SIZE GROUP #{0}: {1} × {2} × {3} mm ({4} CABINETS) ────", "── TYPOSZEREG NR {0}: {1} × {2} × {3} mm ({4} SZAF) ──────"),
            ["cs.x1408"] = ("── Таблиця ГОСТ 2.402 / ISO 2203 ──", "── Table GOST 2.402 / ISO 2203 ──", "── Tabela GOST 2.402 / ISO 2203 ──"),
            ["cs.x1409"] = ("── ФУРНІТУРА НА 1 ШАФУ ───────────────────────────────────", "── HARDWARE PER 1 CABINET ────────────────────────────────", "── OKUCIA NA 1 SZAFĘ ─────────────────────────────────────"),
            ["cs.x1410"] = ("═══ ВУЗОЛ ЗАВІСИ (1 шт) ═══\n", "═══ HINGE ASSEMBLY (1 pc) ═══\n", "═══ ZESPÓŁ ZAWIASU (1 szt.) ═══\n"),
            ["cs.x1411"] = ("═══ ЗВАРНИЙ КАТЕТ ═══\n", "═══ FILLET WELD LEG ═══\n", "═══ BOK SPOINY PACHWINOWEJ ═══\n"),
            ["cs.x1412"] = ("═══ РОЗМІРИ ДЛЯ SOLIDWORKS ═══", "═══ DIMENSIONS FOR SOLIDWORKS ═══", "═══ WYMIARY DLA SOLIDWORKS ═══"),
            ["cs.x1413"] = ("═══ РОЗМІТКА НА ВОРОТАХ (СТУЛКА H={0} мм) ═══\n", "═══ GATE MARKING (LEAF H={0} mm) ═══\n", "═══ TRASOWANIE NA BRAMIE (SKRZYDŁO H={0} mm) ═══\n"),
            ["cs.x1414"] = ("═══ РОЗМІТКА НА СТОВПЧИКУ (ЗАЗОР {0} мм) ═══\n", "═══ POST MARKING (GAP {0} mm) ═══\n", "═══ TRASOWANIE NA SŁUPKU (LUZ {0} mm) ═══\n"),
            ["cs.x1415"] = ("⚠ Більше номіналу", "⚠ Above nominal", "⚠ Powyżej nominału"),
            ["cs.x1416"] = ("⚠ ВУЛИЦЯ / ВОЛОГА: переривчастий шов не рекомендується — у щілинах між прихватками накопичується волога та піде корозія. Робіть суцільний шов або обов'язкову герметизацію!", "⚠ OUTDOOR / MOISTURE: intermittent welding is not recommended — moisture traps in gaps between stitches and causes corrosion. Use a continuous weld or mandatory sealing!", "⚠ ZEWNĄTRZ / WILGOĆ: spoina przerywana nie jest zalecana — w szczelinach między odcinkami gromadzi się wilgoć powodująca korozję. Wykonaj spoinę ciągłą lub obowiązkowe uszczelnienie!"),
            ["cs.x1417"] = ("⚠ Завеликий (неповний профіль різьби)", "⚠ Too large (incomplete thread profile)", "⚠ Za duży (niepełny zarys gwintu)"),
            ["cs.x1418"] = ("⚠ Завеликий отвір", "⚠ Hole too large", "⚠ Za duży otwór"),
            ["cs.x1419"] = ("⚠ Залишається дуже мало тіла: {0} мм ({1}%) — ризик деформації / прориву.", "⚠ Very thin wall remaining: {0} mm ({1}%) — risk of deformation / breakthrough.", "⚠ Pozostaje bardzo mało materiału: {0} mm ({1}%) — ryzyko odkształcenia / przebicia."),
            ["cs.x1420"] = ("⚠ Замалий (може зламати мітчик)", "⚠ Too small (risk of tap breakage)", "⚠ Za mały (ryzyko złamania gwintownika)"),
            ["cs.x1421"] = ("⚠ Замалий отвір", "⚠ Hole too small", "⚠ Za mały otwór"),
            ["cs.x1422"] = ("⚠ При відкаті вправо полотно з противагою перекриє хвіртку зсередини! Рекомендується відкат вліво або перенести хвіртку.", "⚠ When sliding right, the counterweight tail will block the wicket gate from inside! Slide left or relocate the wicket gate.", "⚠ Przy przesuwie w prawo skrzydło z przeciwwagą zasłoni furtkę od wewnątrz! Zalecany przesuw w lewo lub przeniesienie furtki."),
            ["cs.x1423"] = ("⚠ Прокатано в мінус (економ-лист!)", "⚠ Rolled undersize (economy sheet!)", "⚠ Walcowana na minus (blacha ekonomiczna!)"),
            ["cs.x1424"] = ("⚠ Проміжок між прихватками {0} мм > норми {1} мм (16×S за EN 1993-1-8) — тонкий метал може жолобити/випинати між швами.", "⚠ Gap between stitches {0} mm > limit {1} mm (16×S per EN 1993-1-8) — thin metal may warp/buckle between welds.", "⚠ Przerwa między odcinkami {0} mm > normy {1} mm (16×S wg EN 1993-1-8) — cienki metal może się paczyć/wyboczać między spoinami."),
            ["cs.x1425"] = ("⚠ Прослаблена / зношена різьба", "⚠ Undersized / worn thread", "⚠ Osłabiony / zużyty gwint"),
            ["cs.x1426"] = ("⚠ Товстіше стандарту", "⚠ Thicker than standard", "⚠ Grubsza niż norma"),
            ["cs.x1427"] = ("⚠ Тісніше стандарту", "⚠ Tighter than standard", "⚠ Ciaśniejszy niż norma"),
            ["cs.x1428"] = ("⚠ УВАГА: Нижня бірюзова частина виходить за межі землі ({0} мм)! ", "⚠ WARNING: Lower cyan part extends below ground level ({0} mm)! ", "⚠ UWAGA: Dolna część turkusowa schodzi poniżej poziomu gruntu ({0} mm)! "),
            ["cs.x1429"] = ("⚠️ {0} кнопок ({1} кол. × {2} ряд.) перевищують габарити дверей по висоті (потрібно {3} мм, доступно {4} мм)! Максимум поміщається {5} шт. ({6} ряд.).", "⚠️ {0} pushbuttons ({1} col. × {2} rows) exceed door height (required {3} mm, available {4} mm)! Max fit: {5} pcs ({6} rows).", "⚠️ {0} przycisków ({1} kol. × {2} rz.) przekracza wysokość drzwi (wymagane {3} mm, dostępne {4} mm)! Maksymalnie mieści się {5} szt. ({6} rz.)."),
            ["cs.x1430"] = ("⚠️ {0} приладів ({1} кол. × {2} ряд.) перевищують габарити дверей по висоті (потрібно {3} мм, доступно {4} мм)! Максимум поміщається {5} шт. ({6} ряд.).", "⚠️ {0} instruments ({1} col. × {2} rows) exceed door height (required {3} mm, available {4} mm)! Max fit: {5} pcs ({6} rows).", "⚠️ {0} mierników ({1} kol. × {2} rz.) przekracza wysokość drzwi (wymagane {3} mm, dostępne {4} mm)! Maksymalnie mieści się {5} szt. ({6} rz.)."),
            ["cs.x1431"] = ("⚠️ Катет k = {0} мм більший за норму k_max = {1} мм — зайве тепловкладення, короблення або підріз.", "⚠️ Leg size k = {0} mm exceeds code limit k_max = {1} mm — excessive heat input, distortion, or undercut.", "⚠️ Bok spoiny k = {0} mm przekracza normę k_max = {1} mm — nadmierna ilość ciepła, odkształcenia lub podtopienie."),
            ["cs.x1432"] = ("⚠️ Кнопки (Y = {0} мм) накладаються на прилади (закінчуються на Y = {1} мм)! Збільшіть відступ кнопок від верху до {2} мм.", "⚠️ Pushbuttons (Y = {0} mm) overlap instruments (ending at Y = {1} mm)! Increase button top offset to {2} mm.", "⚠️ Przyciski (Y = {0} mm) nachodzą na mierniki (kończące się na Y = {1} mm)! Zwiększ odstęp przycisków od góry do {2} mm."),
            ["cs.x1433"] = ("⚠️ Код виконано, але жодного примітива не створено (перевірте виклики msp.add_line / add_circle / add_lwpolyline / add_spline).", "⚠️ Code executed, but no primitives were created (check msp.add_line / add_circle / add_lwpolyline / add_spline calls).", "⚠️ Kod wykonano, ale nie utworzono żadnych prymitywów (sprawdź wywołania msp.add_line / add_circle / add_lwpolyline / add_spline)."),
            ["cs.x1434"] = ("⚠️ НА МЕЖІ ({0} мм, бажано ≥ {1} мм) — можлива легка овальність краю.", "⚠️ BORDERLINE ({0} mm, recommended ≥ {1} mm) — slight edge ovality possible.", "⚠️ NA GRANICY ({0} mm, zalecane ≥ {1} mm) — możliwa lekka owalizacja krawędzi."),
            ["cs.x1435"] = ("⚠️ Немає згинів", "⚠️ No bends", "⚠️ Brak gięć"),
            ["cs.x1436"] = ("⚠️ Різнотовщинне з'єднання ({0} мм до {1} мм): ризик пропалу тонкої стінки! Направляйте дугу переважно на товсту деталь та робіть прихватки 20/50.", "⚠️ Unequal-thickness joint ({0} mm to {1} mm): risk of burning through the thin wall! Direct the arc primarily onto the thicker part and use 20/50 stitches.", "⚠️ Złącze o różnych grubościach ({0} mm do {1} mm): ryzyko przepalenia cienkiej ścianki! Kieruj łuk głównie na grubszy element i wykonuj spoiny sczepne 20/50."),
            ["cs.x1437"] = ("⚠️ Сітка віконець ({0}×{1} мм) виходить за межі дверцят (+{2} мм Ш, +{3} мм В)! Натисніть кнопку «⚡ Вписати зазори» або зменшіть колонки.", "⚠️ Window grid ({0}×{1} mm) exceeds door bounds (+{2} mm W, +{3} mm H)! Click \"⚡ Fit gaps\" or reduce columns.", "⚠️ Siatka okienek ({0}×{1} mm) wychodzi poza drzwi (+{2} mm S, +{3} mm W)! Kliknij „⚡ Dopasuj odstępy” lub zmniejsz liczbę kolumn."),
            ["cs.x1438"] = ("⚠️ Тонкий лист S = {0} мм + електрод (MMA): високий ризик пропалу! Перейдіть на MIG/MAG (дріт 0.8 мм) або TIG, або варіть прихватками 10/50.", "⚠️ Thin sheet S = {0} mm + electrode (MMA): high burn-through risk! Switch to MIG/MAG (0.8 mm wire) or TIG, or stitch weld 10/50.", "⚠️ Cienka blacha S = {0} mm + elektroda (MMA): wysokie ryzyko przepalenia! Przejdź na MIG/MAG (drut 0.8 mm) lub TIG, albo spawaj sczepami 10/50."),
            ["cs.x1439"] = ("⚠️ УВАГА: Катет k = {0} мм перевищує товщину деталі S = {1} мм! Високий ризик пропалу. Зменшіть k ≤ {2} мм або варіть переривчасто/прихватками ({3}) в імпульсному MIG/TIG.", "⚠️ WARNING: Leg size k = {0} mm exceeds part thickness S = {1} mm! High burn-through risk. Reduce k ≤ {2} mm or use intermittent/stitch welding ({3}) with pulsed MIG/TIG.", "⚠️ UWAGA: Bok spoiny k = {0} mm przekracza grubość elementu S = {1} mm! Wysokie ryzyko przepalenia. Zmniejsz k ≤ {2} mm lub spawaj przerywanie/sczepnie ({3}) pulsacyjnym MIG/TIG."),
            ["cs.x1440"] = ("⚡ Прийняти {0}", "⚡ Apply {0}", "⚡ Zastosuj {0}"),
            ["cs.x1441"] = ("✅ БЕЗПЕЧНО ({0} мм ≥ рекомендованих {1} мм) — отвір не деформується!", "✅ SAFE ({0} mm ≥ recommended {1} mm) — hole will not deform!", "✅ BEZPIECZNIE ({0} mm ≥ zalecanych {1} mm) — otwór nie ulegnie deformacji!"),
            ["cs.x1442"] = ("✅ Встановлено фактичний K-фактор: {0}", "✅ Actual K-factor set: {0}", "✅ Ustawiono rzeczywisty współczynnik K: {0}"),
            ["cs.x1443"] = ("✅ ГОСТ {0} = провар {1} мм, крок {2} мм (проміжок {3} мм, макс. за нормою {4} мм).", "✅ GOST {0} = weld {1} mm, pitch {2} mm (gap {3} mm, code max. {4} mm).", "✅ GOST {0} = spoina {1} mm, podziałka {2} mm (przerwa {3} mm, maks. wg normy {4} mm)."),
            ["cs.x1444"] = ("✅ ЗІГНЕ! ({0} згин.)", "✅ BENDABLE! ({0} bends)", "✅ ZAGNIE! ({0} gięć)"),
            ["cs.x1445"] = ("✅ Застосовано матрицю V = {0} мм для листа {1} мм", "✅ Applied die V = {0} mm for {1} mm sheet", "✅ Zastosowano matrycę V = {0} mm dla blachy {1} mm"),
            ["cs.x1446"] = ("✅ Збережено у файл: {0}", "✅ Saved to file: {0}", "✅ Zapisano do pliku: {0}"),
            ["cs.x1447"] = ("✅ Збережено: {0}", "✅ Saved: {0}", "✅ Zapisano: {0}"),
            ["cs.x1448"] = ("✅ Знайдено порядок згинів без колізій!", "✅ Collision-free bend sequence found!", "✅ Znaleziono bezkolizyjną kolejność gięć!"),
            ["cs.x1449"] = ("✅ Катет k = {0} мм допустимий. Через різницю товщин ({1} / {2} мм) зміщуйте дугу на товстішу деталь.", "✅ Leg size k = {0} mm is acceptable. Due to thickness difference ({1} / {2} mm), bias the arc toward the thicker part.", "✅ Bok spoiny k = {0} mm jest dopuszczalny. Ze względu na różnicę grubości ({1} / {2} mm) kieruj łuk na grubszy element."),
            ["cs.x1450"] = ("✅ Катет k = {0} мм оптимальний для товщини деталей {1} мм (без ризику пропалу).", "✅ Leg size k = {0} mm is optimal for {1} mm part thickness (no burn-through risk).", "✅ Bok spoiny k = {0} mm jest optymalny dla grubości elementów {1} mm (bez ryzyka przepalenia)."),
            ["cs.x1451"] = ("✅ Матрицю V = {0} мм додано до постійної бази.", "✅ Die V = {0} mm added to permanent database.", "✅ Matrycę V = {0} mm dodano do stałej bazy."),
            ["cs.x1452"] = ("✅ Параметри згинання скопійовано в буфер обміну!", "✅ Bending parameters copied to clipboard!", "✅ Parametry gięcia skopiowano do schowka!"),
            ["cs.x1453"] = ("✅ Розрахунок скопійовано в буфер обміну!", "✅ Calculation copied to clipboard!", "✅ Obliczenia skopiowano do schowka!"),
            ["cs.x1454"] = ("✅ Специфікацію скопійовано в буфер обміну!", "✅ Specification copied to clipboard!", "✅ Specyfikacja skopiowana do schowka!"),
            ["cs.x1455"] = ("✅ Таблицю згинання SolidWorks скопійовано!", "✅ SolidWorks bend table copied!", "✅ Tabelę gięcia SolidWorks skopiowano!"),
            ["cs.x1456"] = ("✅ Таблицю координат ЧПУ скопійовано в буфер обміну!", "✅ CNC coordinate table copied to clipboard!", "✅ Tabela współrzędnych CNC skopiowana do schowka!"),
            ["cs.x1457"] = ("✅ Успішно побудовано {0} примітивів без Python! Можна зберігати в .DXF.", "✅ Built {0} primitives without Python! Ready to save as .DXF.", "✅ Zbudowano {0} prymitywów bez Pythona! Można zapisać jako .DXF."),
            ["cs.x1458"] = ("✔ PDF збережено", "✔ PDF saved", "✔ PDF zapisano"),
            ["cs.x1459"] = ("✔ PDF надруковано", "✔ PDF printed", "✔ PDF wydrukowano"),
            ["cs.x1460"] = ("✔ PDF скопійовано", "✔ PDF copied", "✔ PDF skopiowano"),
            ["cs.x1461"] = ("✔ В допуску (±{0} мм)", "✔ Within tolerance (±{0} mm)", "✔ W tolerancji (±{0} mm)"),
            ["cs.x1462"] = ("✔ В межах норми під нарізання різьби", "✔ Within tap-drill limits", "✔ W normie pod gwintowanie"),
            ["cs.x1463"] = ("✔ Відповідає DIN EN 20273", "✔ Conforms to DIN EN 20273", "✔ Zgodny z DIN EN 20273"),
            ["cs.x1464"] = ("✔ Експортовано", "✔ Exported", "✔ Wyeksportowano"),
            ["cs.x1465"] = ("✔ Залишається тіла: {0} мм ({1}% від товщини {2} мм).", "✔ Remaining wall: {0} mm ({1}% of {2} mm thickness).", "✔ Pozostała ścianka: {0} mm ({1}% z grubości {2} mm)."),
            ["cs.x1466"] = ("✔ Зіткнень не виявлено (траєкторії вільні)", "✔ No collisions detected (paths are clear)", "✔ Nie wykryto kolizji (tory są wolne)"),
            ["cs.x1467"] = ("✔ Надруковано", "✔ Printed", "✔ Wydrukowano"),
            ["cs.x1468"] = ("✔ Норма для зовнішньої різьби", "✔ OK for external thread", "✔ Norma dla gwintu zewnętrznego"),
            ["cs.x1469"] = ("✔ Норма для отвору під різьбу", "✔ OK for tapped hole", "✔ Norma dla otworu pod gwint"),
            ["cs.x1470"] = ("✔ Стандартне свердло", "✔ Standard drill size", "✔ Standardowe wiertło"),
            ["cs.x1471"] = ("✖ ЗІТКНЕННЯ: ", "✖ COLLISION: ", "✖ KOLIZJA: "),
            ["cs.x1472"] = ("✖ НЕ ВПИСУЄТЬСЯ", "✖ DOES NOT FIT", "✖ NIE MIEŚCI SIĘ"),
            ["cs.x1473"] = ("✖ Немає принтера", "✖ No printer", "✖ Brak drukarki"),
            ["cs.x1474"] = ("✖ Помилка", "✖ Error", "✖ Błąd"),
            ["cs.x1475"] = ("✖ Помилка експорту", "✖ Export error", "✖ Błąd eksportu"),
            ["cs.x1476"] = ("✖ Пробиває наскрізь! Не вистачає {0} мм (на виході отвір Ø{1} мм замість Ø{2} мм).", "✖ Breaks through! Short by {0} mm (exit hole Ø{1} mm instead of Ø{2} mm).", "✖ Przebija na wylot! Brakuje {0} mm (na wylocie otwór Ø{1} mm zamiast Ø{2} mm)."),
            ["cs.x1477"] = ("✖ Пробиває наскрізь! Не вистачає {0} мм товщини (отвір розшириться до Ø{1} мм).", "✖ Breaks through! Short by {0} mm thickness (hole will widen to Ø{1} mm).", "✖ Przebija na wylot! Brakuje {0} mm grubości (otwór powiększy się do Ø{1} mm)."),
            ["cs.x1478"] = ("✖ Файл не знайдено", "✖ File not found", "✖ Nie znaleziono pliku"),
            ["cs.x1479"] = ("❌ З цим пуансоном/матрицею не вдалося знайти варіант без колізій.\nСпробуйте змінити пуансон на «Гусяча шия» або перевірити B_min.", "❌ No collision-free sequence found with this punch/die.\nTry switching to a Gooseneck punch or checking B_min.", "❌ Dla tego stempla/matrycy nie znaleziono wariantu bez kolizji.\nSpróbuj zmienić stempel na „Gęsia szyja” lub sprawdzić B_min."),
            ["cs.x1480"] = ("❌ НЕ ЗІГНЕ! (проблема на кроці {0})", "❌ CANNOT BEND! (issue at step {0})", "❌ NIE ZAGNIE! (problem w kroku {0})"),
            ["cs.x1481"] = ("❌ ПОТЯГНЕ ЯЙЦЕМ! Відсуньте отвір мінімум на +{0} мм (до ≥ {1} мм) або зробіть розвантажувальний виріз.", "❌ HOLE DISTORTION! Move the hole by at least +{0} mm (to ≥ {1} mm) or add a bend relief cutout.", "❌ OWALIZACJA OTWORU! Odsuń otwór o co najmniej +{0} mm (do ≥ {1} mm) lub dodaj podcięcie odciążające."),
            ["cs.x1482"] = ("❌ ПРОБЛЕМА", "❌ ISSUE", "❌ PROBLEM"),
            ["cs.x1483"] = ("❌ Помилка коду: {0}", "❌ Code error: {0}", "❌ Błąd kodu: {0}"),
            ["cs.x1484"] = ("🎯 Центр ({0}%)", "🎯 Center ({0}%)", "🎯 Środek ({0}%)"),
            ["cs.x1485"] = ("💾 Зберегти у TXT…", "💾 Save to TXT…", "💾 Zapisz do TXT…"),
            ["cs.x1486"] = ("💾 Збережено DXF: {0}", "💾 Saved DXF: {0}", "💾 Zapisano DXF: {0}"),
            ["cs.x1487"] = ("💾 Матрицю V = {0} мм оновлено в базі.", "💾 Die V = {0} mm updated in database.", "💾 Matrycę V = {0} mm zaktualizowano w bazie."),
            ["cs.x1488"] = ("📂 Відкрито DXF: {0} ({1} примітивів)", "📂 Opened DXF: {0} ({1} primitives)", "📂 Otwarto DXF: {0} ({1} prymitywów)"),
            ["cs.x1489"] = ("📊 Зведений розрахунок поверхових шаф для всього проекту", "📊 Project-Wide Floor Cabinet Summary", "📊 Zbiorcze obliczenie szaf piętrowych dla projektu"),
            ["cs.x1490"] = ("📋 Копіювати зведений розрахунок", "📋 Copy summary report", "📋 Kopiuj zestawienie zbiorcze"),
            ["cs.x1491"] = ("📋 Промпт для ШІ скопійовано! Вставте його в ШІ, замініть [ОПИС ФІГУРИ] і скопіюйте код сюди.", "📋 AI prompt copied! Paste it into your AI tool, replace [SHAPE DESCRIPTION], and paste the code here.", "📋 Prompt dla AI skopiowany! Wklej go do AI, zastąp [OPIS KSZTAŁTU] i wklej wygenerowany kod tutaj."),
            ["cs.x1492"] = ("📏 Крок заповнення: {0}", "📏 Infill pitch: {0}", "📏 Rozstaw wypełnienia: {0}"),
            ["cs.x1493"] = ("📦 Група №{0}: {1} × {2} × {3} мм ({4} шт.)", "📦 Group #{0}: {1} × {2} × {3} mm ({4} pcs)", "📦 Grupa nr {0}: {1} × {2} × {3} mm ({4} szt.)"),
            ["cs.x1494"] = ("📦 Разом на партію ({0} шаф):", "📦 Batch total ({0} cabinets):", "📦 Razem na partię ({0} szaf):"),
            ["cs.x1495"] = ("🔩 Порада шарніру: {0}", "🔩 Hinge recommendation: {0}", "🔩 Zalecany zawias: {0}"),
            ["cs.x1496"] = ("🗑 Матрицю V = {0} мм видалено з бази.", "🗑 Die V = {0} mm deleted from database.", "🗑 Matrycę V = {0} mm usunięto z bazy."),
            ["cs.x1497"] = ("🚪 Ніша {0}: {1} мм ({2})", "🚪 Niche {0}: {1} mm ({2})", "🚪 Wnęka {0}: {1} mm ({2})"),
            ["cs.ez.step_limit"] = ("Перевищено ліміт кроків виконання (можливий нескінченний цикл).", "Execution step limit exceeded (possible infinite loop).", "Przekroczono limit kroków wykonania (możliwa nieskończona pętla)."),
            ["cs.ez.bad_def"] = ("Рядок {0}: некоректне оголошення функції.", "Line {0}: invalid function definition.", "Linia {0}: nieprawidłowa definicja funkcji."),
            ["cs.ez.bad_for"] = ("Рядок {0}: некоректний цикл for.", "Line {0}: invalid for loop.", "Linia {0}: nieprawidłowa pętla for."),
            ["cs.ez.while_limit"] = ("Перевищено ліміт ітерацій циклу while.", "While loop iteration limit exceeded.", "Przekroczono limit iteracji pętli while."),
            ["cs.auto"] = ("Авто", "Auto", "Auto"),

            // Smart filters for Print/PDF & DXF queues
            ["swp.lbl.folder_mode"] = ("Що підтягувати з папки:", "Files to include from folder:", "Jakie pliki pobierać z folderu:"),
            ["swp.mode.all"] = ("Все (SLDDRW + PDF)", "All (SLDDRW + PDF)", "Wszystko (SLDDRW + PDF)"),
            ["swp.mode.slddrw"] = ("Тільки креслення SW (.SLDDRW)", "Only SW drawings (.SLDDRW)", "Tylko rysunki SW (.SLDDRW)"),
            ["swp.mode.pdf"] = ("Тільки PDF (.PDF)", "Only PDF (.PDF)", "Tylko PDF (.PDF)"),
            ["swp.mode.dedup_pdf"] = ("Без дублів (пріоритет PDF)", "No duplicates (prefer PDF)", "Bez duplikatów (priorytet PDF)"),
            ["swp.mode.dedup_sw"] = ("Без дублів (пріоритет SLDDRW)", "No duplicates (prefer SLDDRW)", "Bez duplikatów (priorytet SLDDRW)"),
            ["q.lbl.exclude"] = ("Виключити за маскою (через ;):", "Exclude mask (separated by ;):", "Wyklucz wg maski (rozdziel ;):"),
            ["q.tip.exclude"] = ("Файли та папки, що містять ці слова, будуть пропущені при скануванні. Наприклад: архів; old; backup; _test", "Files and folders containing these words will be skipped during scan. Example: archive; old; backup; _test", "Pliki i foldery zawierające te słowa zostaną pominięte podczas skanowania. Przykład: archiwum; old; backup; _test"),
            ["q.lbl.search"] = ("🔍 Пошук:", "🔍 Search:", "🔍 Szukaj:"),
            ["q.tip.search"] = ("Пошук по назві, папці або статусу. Підтримує кілька слів і виключення через мінус (напр.: 02. -архів)", "Search by name, folder or status. Supports multiple words and minus exclusion (e.g.: 02. -archive)", "Szukaj wg nazwy, folderu lub statusu. Obsługuje wiele słów i wykluczenia z minusem (np.: 02. -archiwum)"),
            ["q.btn.clear_filter"] = ("Скинути", "Reset", "Resetuj"),
            ["q.lbl.filter"] = ("Фільтр:", "Filter:", "Filtr:"),
            ["q.shown"] = ("Показано: {0} / {1}", "Shown: {0} / {1}", "Wyświetlono: {0} / {1}"),
            ["q.shown_selected"] = ("Показано: {0} / {1}  •  Обрано: {2} / {1}", "Shown: {0} / {1}  •  Selected: {2} / {1}", "Wyświetlono: {0} / {1}  •  Wybrano: {2} / {1}"),
            ["q.selected_only"] = ("Обрано: {0} / {1}", "Selected: {0} / {1}", "Wybrano: {0} / {1}"),
            ["swp.flt.all"] = ("Всі файли", "All files", "Wszystkie pliki"),
            ["swp.flt.slddrw"] = ("Тільки .SLDDRW", "Only .SLDDRW", "Tylko .SLDDRW"),
            ["swp.flt.pdf"] = ("Тільки .PDF", "Only .PDF", "Tylko .PDF"),
            ["swp.flt.enabled"] = ("Лише увімкнені (✔)", "Enabled only (✔)", "Tylko zaznaczone (✔)"),
            ["swp.flt.errors"] = ("Помилки / не знайдено", "Errors / missing", "Błędy / brak pliku"),
            ["swd.lbl.scan_filter"] = ("Фільтр при скануванні:", "Scan filter:", "Filtr skanowania:"),
            ["swd.scan.all"] = ("Всі деталі (.SLDPRT)", "All parts (.SLDPRT)", "Wszystkie części (.SLDPRT)"),
            ["swd.scan.missing"] = ("Тільки без DXF (нові)", "Only without DXF (new)", "Tylko bez DXF (nowe)"),
            ["swd.scan.newer"] = ("Тільки нові або оновлені (новіше за DXF)", "Only new or updated (newer than DXF)", "Tylko nowe lub zaktualizowane (nowsze niż DXF)"),
            ["swd.status.outdated"] = ("🔄 Оновлено (новіше за DXF)", "🔄 Updated (newer than DXF)", "🔄 Zaktualizowano (nowsze niż DXF)"),
            ["swd.flt.all"] = ("Всі деталі", "All parts", "Wszystkie części"),
            ["swd.flt.no_dxf"] = ("Ще без DXF", "Without DXF yet", "Jeszcze bez DXF"),
            ["swd.flt.newer"] = ("Оновлені (новіше за DXF)", "Updated (newer than DXF)", "Zaktualizowane (nowsze niż DXF)"),
            ["swd.flt.has_dxf"] = ("Вже є DXF", "Already has DXF", "Ma już DXF"),
            ["swd.flt.selected"] = ("Лише обрані (✔)", "Selected only (✔)", "Tylko zaznaczone (✔)"),
            ["swd.flt.sheet_metal"] = ("Листовий метал", "Sheet metal", "Blacha"),
            ["swd.flt.errors"] = ("З помилками", "With errors", "Z błędami"),

            // Wardrobe tool cabinet & free builder support
            ["ward.pre.tool_cab"] = ("🔧 Інструментальна (2150×2200)", "🔧 Tool Cabinet (2150×2200)", "🔧 Szafa narzędziowa (2150×2200)"),
            ["ward.lbl.door_thick"] = ("t двері, мм", "Door t, mm", "t drzwi, mm"),
            ["ward.lbl.shelf_thick"] = ("t полиці, мм", "Shelf t, mm", "t półek, mm"),
            ["ward.lbl.part_thick.tip"] = ("Порожньо або 0 — така ж товщина, як корпус", "Empty or 0 — same thickness as body", "Puste lub 0 — taka sama grubość jak korpus"),
            ["ward.lbl.sec_widths"] = ("Ширини секцій (через ;):", "Section widths (sep. by ;):", "Szerokości sekcji (rozdziel ;):"),
            ["ward.lbl.sec_widths.tip"] = ("Залиште порожнім для рівних секцій, або задайте напр.: 1000; 1150", "Leave blank for equal sections, or enter e.g.: 1000; 1150", "Pozostaw puste dla równych sekcji lub wpisz np.: 1000; 1150"),
            ["ward.lbl.shelf_spacings"] = ("Висоти відсіків полиць (зверху вниз, ;):", "Shelf bay heights (top-down, ;):", "Wysokości półek (od góry, ;):"),
            ["ward.lbl.shelf_spacings.tip"] = ("Для колонки полиць: напр. 450; 450; 450; 750 (порожньо = рівномірно)", "For shelf column: e.g. 450; 450; 450; 750 (empty = equal spacing)", "Dla kolumny półek: np. 450; 450; 450; 750 (puste = równomiernie)"),
            ["ward.lay.split_lr"] = ("Ліво — одяг / гачки, Право — полиці", "Left — clothes / hooks, Right — shelves", "Lewo — odzież / haki, Prawo — półki"),
            ["ward.col.thick"] = ("t, мм", "t, mm", "t, mm"),
            ["ward.col.weight"] = ("Вага, кг", "Wt, kg", "Masa, kg"),
            ["ward.rep.by_thick"] = ("По товщинах листа:", "By sheet thickness:", "Wg grubości blachy:"),

            // Wardrobe interactive free builder
            ["ward.fb.sec_hdr"] = ("Конструктор секцій (вільний)", "Section Builder (Free)", "Konstruktor sekcji (dowolny)"),
            ["ward.fb.sec_item"] = ("Секція {0} ({1} мм)", "Section {0} ({1} mm)", "Sekcja {0} ({1} mm)"),
            ["ward.fb.add_sec"] = ("+ Секція", "+ Section", "+ Sekcja"),
            ["ward.fb.del_sec"] = ("Видалити секцію", "Delete section", "Usuń sekcję"),
            ["ward.fb.sec_w"] = ("Ширина секції, мм", "Section width, mm", "Szerokość sekcji, mm"),
            ["ward.fb.shelves_hdr"] = ("Полиці в обраній секції:", "Shelves in selected section:", "Półki w wybranej sekcji:"),
            ["ward.fb.add_shelf"] = ("+ Полиця", "+ Shelf", "+ Półka"),
            ["ward.fb.ref_floor"] = ("Від підлоги", "From floor", "Od podłogi"),
            ["ward.fb.ref_top"] = ("Від верху", "From top", "Od góry"),
            ["ward.fb.ref_above"] = ("Над нижньою", "Above last", "Nad dolną"),
            ["ward.fb.even"] = ("Рівномірно:", "Evenly:", "Równomiernie:"),
            ["ward.fb.apply"] = ("Застосувати", "Apply", "Zastosuj"),
            ["ward.fb.clear"] = ("Очистити", "Clear", "Wyczyść"),
            ["ward.fb.no_shelves"] = ("Немає полиць — клікніть на схемі або додайте вище", "No shelves — click on the blueprint or add above", "Brak półek — kliknij na schemacie lub dodaj powyżej"),
            ["ward.fb.rod_y"] = ("Штанга (Y від підлоги):", "Rod (Y from floor):", "Drążek (Y od podłogi):"),
            ["ward.fb.hooks_row"] = ("Гачки (шт. / Y / стінка):", "Hooks (qty / Y / wall):", "Haki (szt. / Y / ściana):"),
            ["ward.fb.tool_move"] = ("🖱 Рухати / Вибір", "🖱 Move / Select", "🖱 Przesuń / Wybierz"),
            ["ward.fb.tool_shelf"] = ("➕ Додати полицю", "➕ Add Shelf", "➕ Dodaj półkę"),
            ["ward.fb.tool_hook"] = ("🪝 Додати гачок", "🪝 Add Hook", "🪝 Dodaj hak"),
            ["ward.fb.snap"] = ("Крок, мм:", "Snap, mm:", "Skok, mm:"),
            ["ward.fb.hint"] = ("Клік по секції — вибір • Перетягніть полицю/штангу/гачок • ПКМ — видалити", "Click section to select • Drag shelf/rod/hook • Right-click to delete", "Kliknij sekcję, aby wybrać • Przeciągnij półkę/drążek/hak • PPM — usuń"),
            ["ward.fb.shelf_y_tip"] = ("Висота полиці від підлоги (мм)", "Shelf height from floor (mm)", "Wysokość półki od podłogi (mm)"),
            ["ward.fb.shelf_t_tip"] = ("Індивідуальна товщина полиці (порожньо = базова)", "Per-shelf thickness override (empty = default)", "Indywidualna grubość półki (puste = domyślna)"),
            ["ward.fb.align_hooks"] = ("⎯ В ряд", "⎯ Align Row", "⎯ Wyrównaj"),
            ["ward.fb.align_hooks_tip"] = ("Вирівняти всі гачки обраної секції на одну висоту та рівномірно по ширині", "Align all hooks in the selected section to the same height and evenly across width", "Wyrównaj wszystkie haki w wybranej sekcji na jednej wysokości i równomiernie na szerokość"),
            ["common.undo_tip"] = ("Скасувати дію (Ctrl+Z)", "Undo (Ctrl+Z)", "Cofnij (Ctrl+Z)"),
            ["common.redo_tip"] = ("Повернути дію (Ctrl+Y / Ctrl+Shift+Z)", "Redo (Ctrl+Y / Ctrl+Shift+Z)", "Ponów (Ctrl+Y / Ctrl+Shift+Z)"),
            ["common.close"] = ("Закрити", "Close", "Zamknij"),

            // Hotkeys cheat-sheet window (F1)
            ["hk.win.title"] = ("Гарячі клавіші — ToolArmory", "Keyboard Shortcuts — ToolArmory", "Skróty klawiszowe — ToolArmory"),
            ["hk.hdr"] = ("⌨ Гарячі клавіші та керування мишею", "⌨ Keyboard Shortcuts & Mouse Controls", "⌨ Skróty klawiszowe i obsługa myszy"),
            ["hk.sub"] = ("Швидка шпаргалка по всіх інструментах ToolArmory", "Quick reference across all ToolArmory tools", "Szybka ściągawka dla wszystkich narzędzi ToolArmory"),
            ["hk.btn_tip"] = ("Гарячі клавіші (F1)", "Keyboard shortcuts (F1)", "Skróty klawiszowe (F1)"),
            ["hk.footer_hint"] = ("Натисніть Esc або F1, щоб закрити це вікно", "Press Esc or F1 to close this window", "Naciśnij Esc lub F1, aby zamknąć to okno"),
            ["hk.grp.global"] = ("Глобальні (по всій програмі)", "Global (All Windows)", "Globalne (cały program)"),
            ["hk.grp.wardrobe"] = ("Конструктор шаф (2D-схема)", "Cabinet Builder (2D Blueprint)", "Konstruktor szaf (schemat 2D)"),
            ["hk.grp.cal_proj"] = ("Календар робочого часу та Проєкти", "Work Calendar & Projects", "Kalendarz pracy i Projekty"),
            ["hk.grp.graphics"] = ("AI DXF Studio, Симулятор гнуття, Перегляд", "AI DXF Studio, Bend Simulator & Preview", "AI DXF Studio, Symulator gięcia i Podgląd"),
            ["hk.k.lmb_drag"] = ("ЛКМ + тягнути", "LMB + drag", "LPM + przeciągnij"),
            ["hk.k.drag"] = ("тягнути", "drag", "przeciągnij"),
            ["hk.k.rmb"] = ("ПКМ", "Right-click", "PPM"),
            ["hk.k.click"] = ("Клік", "Click", "Klik"),
            ["hk.k.wheel_drag"] = ("Колесо / ЛКМ", "Wheel / Drag", "Kółko / LPM"),
            ["hk.d.f1"] = ("Відкрити або закрити цю шпаргалку гарячих клавіш", "Open or close this shortcuts reference", "Otwórz lub zamknij tę listę skrótów"),
            ["hk.d.undo"] = ("Скасувати останню дію (шафи, черги, проєкти, гнуття, календар, каталоги, текст)", "Undo last action (cabinets, queues, projects, bending, calendar, catalogs, text)", "Cofnij ostatnią akcję (szafy, kolejki, projekty, gięcie, kalendarz, katalogi, tekst)"),
            ["hk.d.redo"] = ("Повернути скасовану дію", "Redo undone action", "Ponów cofniętą akcję"),
            ["hk.d.find"] = ("Швидкий перехід у поле пошуку (Друк, DXF, Проєкти, Макроси, Довідник, Календар)", "Focus the search box (Print, DXF, Projects, Macros, Reference, Calendar)", "Przejdź do pola wyszukiwania (Druk, DXF, Projekty, Makra, Katalog, Kalendarz)"),
            ["hk.d.home"] = ("Повернутися на головний екран («Всі інструменти»)", "Return to main launcher (All Tools)", "Wróć do ekranu głównego (Wszystkie narzędzia)"),
            ["hk.d.copy"] = ("Копіювати виділені рядки або текст", "Copy selected rows or text", "Kopiuj zaznaczone wiersze lub tekst"),
            ["hk.d.ward_drag"] = ("Вибрати секцію, перетягнути полицю, штангу або гачок", "Select section, drag shelf, rod, or hook", "Wybierz sekcję, przeciągnij półkę, drążek lub hak"),
            ["hk.d.ward_snap"] = ("Точне переміщення з кроком 1 мм (ігнорувати сітку)", "Fine move with 1 mm precision (override snap grid)", "Precyzyjne przesuwanie z krokiem 1 mm (bez siatki)"),
            ["hk.d.ward_del"] = ("Видалити полицю або гачок під курсором", "Delete shelf or hook under cursor", "Usuń półkę lub hak pod kursorem"),
            ["hk.d.cal_multi"] = ("Вибрати кілька окремих днів у календарі для пакетної правки", "Select multiple individual days in calendar for batch editing", "Zaznacz wiele pojedynczych dni w kalendarzu do edycji zbiorczej"),
            ["hk.d.cal_range"] = ("Вибрати діапазон днів у календарі", "Select a range of days in calendar", "Zaznacz zakres dni w kalendarzu"),
            ["hk.d.proj_enter"] = ("Швидко додати пункт чекліста, деталь або запис часу", "Quickly add a checklist item, part, or time entry", "Szybko dodaj punkt listy, detal lub wpis czasu"),
            ["hk.d.dxf_run"] = ("Виконати скрипт і перемалювати DXF у AI DXF Studio", "Run script and redraw DXF in AI DXF Studio", "Uruchom skrypt i przerysuj DXF w AI DXF Studio"),
            ["hk.d.zoom_pan"] = ("Масштабування та переміщення креслення / 2D-симуляції", "Zoom and pan drawing / 2D simulation", "Powiększanie i przesuwanie rysunku / symulacji 2D"),
            ["hk.d.img_prev"] = ("У вікні перегляду мініатюр: масштаб +/-, вписати (0), 100% (1), закрити (Esc)", "In image preview: zoom +/-, fit (0), 100% (1), close (Esc)", "W podglądzie obrazu: zoom +/-, dopasuj (0), 100% (1), zamknij (Esc)"),
            ["hk.d.inline_math"] = ("Математика прямо в будь-якому числовому полі (+, -, *, /, ^, дужки — як у SolidWorks)", "Inline math in any numeric input (+, -, *, /, ^, parentheses — like SolidWorks)", "Matematyka wprost w polu liczbowym (+, -, *, /, ^, nawiasy — jak w SolidWorks)"),
            ["hk.d.layout_fix"] = ("Виправити текст на неправильній розкладці (EN/PL ↔ UK: виділене або слово/рядок)", "Fix text typed in wrong keyboard layout (EN/PL ↔ UK: selection or word/line)", "Napraw tekst wpisany w złym układzie klawiatury (EN/PL ↔ UK: zaznaczenie lub wyraz/wiersz)"),
            ["ward.warn.shelf_overlap"] = ("Секція {0}: полиці #{1} і #{2} накладаються або занадто близько ({3} мм)!", "Section {0}: shelves #{1} and #{2} overlap or are too close ({3} mm)!", "Sekcja {0}: półki #{1} i #{2} nakładają się lub są zbyt blisko ({3} mm)!"),
            ["ward.err.shelf_no_space"] = ("У цій секції немає вільного місця для ще однієї полиці (мін. зазор 30 мм).", "No free vertical space left for another shelf in this section (min. gap 30 mm).", "Brak wolnego miejsca na kolejną półkę w tej sekcji (min. odstęp 30 mm)."),

            // Unified Engineering Databases Hub
            ["btn.databases"] = ("📚 Бази", "📚 Databases", "📚 Bazy"),
            ["db.card.title"] = ("📚 Центр баз і довідників", "📚 Databases & Libraries Hub", "📚 Centrum baz i katalogów"),
            ["db.card.desc"] = ("Матеріали, профілі, матриці, пуансони, преси, підшипники, вирізи та пресети в одному вікні", "Materials, profiles, dies, punches, press brakes, bearings, cutouts, and presets in one place", "Materiały, profile, matryce, stemple, prasy, łożyska, wycięcia i presety w jednym oknie"),
            ["db.win.title"] = ("Центр баз і довідників — ToolArmory", "Databases & Libraries Hub — ToolArmory", "Centrum baz i katalogów — ToolArmory"),
            ["db.hdr"] = ("📚 Центр баз матеріалів, інструменту та пресетів", "📚 Materials, Tooling & Presets Hub", "📚 Centrum baz materiałów, narzędzi i presetów"),
            ["db.sub"] = ("Єдине місце для редагування всіх довідників ToolArmory — зміни автоматично зберігаються у %AppData%\\ToolArmory", "Single place to edit all ToolArmory catalogs — changes persist under %AppData%\\ToolArmory", "Jedno miejsce do edycji wszystkich katalogów ToolArmory — zmiany zapisują się w %AppData%\\ToolArmory"),
            ["db.btn.open_dir"] = ("📂 Папка баз", "📂 Data Folder", "📂 Folder baz"),
            ["db.btn.export_all"] = ("📤 Експорт усіх баз", "📤 Export All", "📤 Eksportuj bazy"),
            ["db.btn.import_all"] = ("📥 Імпорт усіх баз", "📥 Import All", "📥 Importuj bazy"),
            ["db.btn.save"] = ("💾 Зберегти", "💾 Save", "💾 Zapisz"),
            ["db.btn.add_die"] = ("+ Додати матрицю", "+ Add Die", "+ Dodaj matrycę"),
            ["db.btn.add_punch"] = ("+ Додати пуансон", "+ Add Punch", "+ Dodaj stempel"),
            ["db.btn.add_press"] = ("+ Додати прес", "+ Add Press Brake", "+ Dodaj prasę"),
            ["db.btn.open_macros"] = ("⚙ Відкрити Макроси SW", "⚙ Open SW Macros", "⚙ Otwórz Makra SW"),
            ["db.tab.catalogs"] = ("📦 Матеріали та профілі (12)", "📦 Materials & Profiles (12)", "📦 Materiały i profile (12)"),
            ["db.tab.dies"] = ("📐 Матриці листогиба", "📐 Press Brake Dies", "📐 Matryce prasy"),
            ["db.tab.punches"] = ("🔻 Пуансони", "🔻 Punches", "🔻 Stemple"),
            ["db.tab.presses"] = ("🏭 Листогиби / Преси", "🏭 Press Brakes", "🏭 Prasy krawędziowe"),
            ["db.tab.presets"] = ("🖨 Пресети друку та SW", "🖨 Print & SW Presets", "🖨 Presety druku i SW"),
            ["db.lbl.select_cat"] = ("Оберіть базу для редагування:", "Select catalog to edit:", "Wybierz katalog do edycji:"),
            ["db.sec.print_presets"] = ("Пресети друку (Друк / PDF)", "Print Presets (Print / PDF)", "Presety druku (Druk / PDF)"),
            ["db.sec.sw_presets"] = ("Пресети властивостей SolidWorks", "SolidWorks Property Presets", "Presety właściwości SolidWorks"),
            ["db.col.angle"] = ("Кут (°)", "Angle (°)", "Kąt (°)"),
            ["db.col.max_tm"] = ("Макс. т/м", "Max t/m", "Maks. t/m"),
            ["db.col.model"] = ("Модель", "Model", "Model"),
            ["db.col.tonnage_map"] = ("Зусилля S:P (напр. 1.5:14; 2.0:20)", "Tonnage S:P (e.g. 1.5:14; 2.0:20)", "Siła S:P (np. 1.5:14; 2.0:20)"),
            ["db.col.kind"] = ("Тип профілю", "Profile Kind", "Typ profilu"),
            ["db.col.neck_d"] = ("Шия глиб.", "Neck Depth", "Głęb. szyi"),
            ["db.col.neck_h"] = ("Шия вис.", "Neck Height", "Wys. szyi"),
            ["db.col.offset_x"] = ("Зміщ. X", "Offset X", "Przes. X"),
            ["db.col.cnc"] = ("ЧПУ / Контролер", "CNC Controller", "Sterownik CNC"),
            ["db.col.force_t"] = ("Зусилля (т)", "Force (t)", "Siła (t)"),
            ["db.col.max_len"] = ("Макс. L (мм)", "Max L (mm)", "Maks. L (mm)"),
            ["db.col.daylight"] = ("Хід (мм)", "Daylight (mm)", "Skok (mm)"),
            ["db.col.beam_h"] = ("Балка H", "Beam H", "Belka H"),
            ["db.col.beam_d"] = ("Балка D", "Beam D", "Belka D"),
            ["db.col.rules_cnt"] = ("Правил", "Rules", "Reguł"),
            ["db.col.rules_summary"] = ("Властивості у пресеті", "Properties in Preset", "Właściwości w presecie"),
            ["db.col.cutout_spec"] = ("Категорія | Виріз | Примітка | Крок", "Category | Cutout | Note | Pitch", "Kategoria | Wycięcie | Uwaga | Skok"),
            ["db.col.bearing_meta"] = ("Серія | C (кН)", "Series | C (kN)", "Seria | C (kN)"),
            ["db.col.base_min"] = ("Т_осн (хв)", "Base (min)", "T_podst (min)"),
            ["db.col.aux_min"] = ("Т_доп (хв)", "Aux (min)", "T_pom (min)"),
            ["db.col.mach_grp"] = ("Група (0..7)", "Group (0..7)", "Grupa (0..7)"),
            ["db.status.ready"] = ("Готово до редагування. Подвійний клік по клітинці — зміна значення.", "Ready. Double-click any cell to edit values.", "Gotowe. Kliknij dwukrotnie komórkę, aby edytować."),
            ["db.status.hint"] = ("Ctrl+F — пошук • Ctrl+Z / Ctrl+Y — скасування • Підтримується математика у клітинках", "Ctrl+F — search • Ctrl+Z / Ctrl+Y — undo/redo • Inline math supported", "Ctrl+F — szukaj • Ctrl+Z / Ctrl+Y — cofnij/ponów • Obsługa matematyki w polach"),
            ["db.status.saved_cat"] = ("✔ Збережено позицій у каталозі: {0}", "✔ Saved catalog items: {0}", "✔ Zapisano pozycji w katalogu: {0}"),
            ["db.status.saved_tooling"] = ("✔ Інструмент збережено: матриць — {0}, пуансонів — {1}, пресів — {2}", "✔ Tooling saved: {0} dies, {1} punches, {2} press brakes", "✔ Zapisano narzędzia: matryc — {0}, stempli — {1}, pras — {2}"),
            ["db.status.saved_presets"] = ("✔ Пресети збережено ({0} шт.)", "✔ Presets saved ({0})", "✔ Presety zapisane ({0} szt.)"),
            ["db.status.exported"] = ("✔ Експортовано {0} файлів баз у {1}", "✔ Exported {0} database files to {1}", "✔ Wyeksportowano {0} plików baz do {1}"),
            ["db.status.imported"] = ("✔ Імпортовано {0} файлів баз. Усі вкладки оновлено.", "✔ Imported {0} database files. All tabs refreshed.", "✔ Zaimportowano {0} plików baz. Odświeżono wszystkie zakładki."),
            ["cat.panel_cutouts"] = ("Кабельні вводи та вирізи шаф", "Cable Glands & Panel Cutouts", "Dławnice kablowe i wycięcia szaf"),
            ["cat.bearings"] = ("Підшипники (ISO / ГОСТ)", "Bearings (ISO / GOST)", "Łożyska (ISO / GOST)"),
            ["cat.labor_ops"] = ("Операції та норми мехобробки", "Machining Operations & Times", "Operacje i normy obróbki"),
            ["db.tab.materials"] = ("🧱 Матеріали", "🧱 Materials", "🧱 Materiały"),
            ["db.tab.profiles"] = ("📏 Прокат і профілі", "📏 Profiles & Tubes", "📏 Profile i rury"),
            ["db.tab.bending"] = ("📐 Листогиб", "📐 Press Brake", "📐 Prasa krawędziowa"),
            ["db.tab.refs"] = ("🔩 Довідники та пресети", "🔩 References & Presets", "🔩 Katalogi i presety"),
            ["db.desc.materials"] = ("Єдина база матеріалів: автоматично використовується в K-факторі, розрахунку ваги прокату та Конструкторі шаф.", "Unified materials library: automatically feeds K-Factor, Rolled Metal Weight, and Cabinet Builder.", "Jednolita baza materiałów: automatycznie zasila K-Factor, Masę hutniczą i Konstruktor szaf."),
            ["db.desc.profiles"] = ("Єдина база труб, швелерів і сходинок: використовується у калькуляторах Воріт, Сходів та Перил.", "Unified tubes, channels, and treads library: feeds Gates, Stairs, and Railings calculators.", "Jednolita baza rur, ceowników i stopni: zasila kalkulatory Bram, Schodów i Balustrad."),
            ["db.btn.add_mat"] = ("+ Додати матеріал", "+ Add Material", "+ Dodaj materiał"),
            ["db.btn.add_prof"] = ("+ Додати профіль", "+ Add Profile", "+ Dodaj profil"),
            ["db.col.density"] = ("Щільність (кг/м³)", "Density (kg/m³)", "Gęstość (kg/m³)"),
            ["db.col.def_t"] = ("Товщ. (мм)", "Def. t (mm)", "Grubość (mm)"),
            ["db.col.flange"] = ("Припуск (мм)", "Flange (mm)", "Zapas (mm)"),
            ["db.col.is_metal"] = ("Метал", "Metal", "Metal"),
            ["db.col.role"] = ("Призначення", "Role", "Przeznaczenie"),
            ["db.col.mass_unit"] = ("Маса (кг/м або кг/м²)", "Mass (kg/m or kg/m²)", "Masa (kg/m lub kg/m²)"),
            ["db.lbl.role_filter"] = ("Призначення:", "Role:", "Przeznaczenie:"),
            ["db.role.all"] = ("Всі профілі", "All profiles", "Wszystkie profile"),
            ["db.role.universal"] = ("Універсальний", "Universal", "Uniwersalny"),
            ["db.role.gate_frame"] = ("Рама воріт", "Gate frame", "Rama bramy"),
            ["db.role.gate_post"] = ("Стовпи воріт", "Gate posts", "Słupy bramy"),
            ["db.role.stringer"] = ("Косоури сходів", "Stair stringers", "Belki schodowe"),
            ["db.role.tread"] = ("Сходинки", "Stair treads", "Stopnie"),
            ["db.role.handrail"] = ("Поручні перил", "Railing handrails", "Poręcze"),
            ["db.role.rail_post"] = ("Стійки перил", "Railing posts", "Słupki balustrad"),
            ["db.btn.dedupe"] = ("🧹 Прибрати дублі", "🧹 Remove Duplicates", "🧹 Usuń duplikaty"),
            ["db.status.dedupe_none"] = ("✔ Дублікатів не знайдено.", "✔ No duplicates found.", "✔ Nie znaleziono duplikatów."),
            ["db.status.dedupe_done"] = ("🧹 Видалено дублів: {0} (Ctrl+Z — повернути, 💾 Зберегти — зафіксувати).", "🧹 Removed duplicates: {0} (Ctrl+Z to undo, 💾 Save to persist).", "🧹 Usunięto duplikatów: {0} (Ctrl+Z aby cofnąć, 💾 Zapisz aby zapisać)."),

            // SolidWorks .sldmat Material Library Cleaner (SW Doctor Tab 3)
            ["sldmat.tab"] = ("🧹 Очищувач .sldmat", "🧹 .sldmat Cleaner", "🧹 Czyszczenie .sldmat"),
            ["sldmat.lbl.file"] = ("Файл бази матеріалів (.sldmat):", "Material database (.sldmat):", "Plik bazy materiałów (.sldmat):"),
            ["sldmat.btn.browse"] = ("📂 Обрати .sldmat…", "📂 Browse .sldmat…", "📂 Wybierz .sldmat…"),
            ["sldmat.btn.scan"] = ("🔍 Сканувати", "🔍 Scan", "🔍 Skanuj"),
            ["sldmat.chk.cross_cat"] = ("Шукати дублі між різними категоріями", "Find duplicates across different categories", "Szukaj duplikatów między kategoriami"),
            ["sldmat.chk.fuzzy"] = ("Нечіткий пошук (регістр, пробіли, кирилиця/латиниця)", "Fuzzy match (case, spaces, Cyrillic/Latin lookalikes)", "Dopasowanie rozmyte (wielkość liter, spacje, cyrylica/łacina)"),
            ["sldmat.chk.empty_cat"] = ("Видаляти порожні категорії", "Remove empty categories", "Usuń puste kategorie"),
            ["sldmat.btn.sel_dups"] = ("Обрати рекомендовані дублі", "Select recommended duplicates", "Zaznacz zalecane duplikaty"),
            ["sldmat.btn.unsel_all"] = ("Зняти всі", "Uncheck all", "Odznacz wszystko"),
            ["sldmat.btn.save_copy"] = ("💾 Зберегти копію як…", "💾 Save Copy As…", "💾 Zapisz kopię jako…"),
            ["sldmat.btn.clean"] = ("🧹 Очистити файл (з .bak)", "🧹 Clean File (with .bak)", "🧹 Wyczyść plik (z .bak)"),
            ["sldmat.col.del"] = ("Видал.", "Delete", "Usuń"),
            ["sldmat.col.cat"] = ("Категорія", "Category", "Kategoria"),
            ["sldmat.col.props"] = ("Властив.", "Props", "Właśc."),
            ["sldmat.col.match"] = ("Тип збігу", "Match Type", "Typ dopasowania"),
            ["sldmat.col.rec"] = ("Порада", "Advice", "Zalecenie"),
            ["sldmat.match.exact"] = ("Точний дубль", "Exact duplicate", "Dokładny duplikat"),
            ["sldmat.match.fuzzy"] = ("Регістр / пробіли / лат-кир", "Case / spaces / lookalike", "Wielkość / spacje / homoglipy"),
            ["sldmat.rec.keep"] = ("★ Залишити", "★ Keep", "★ Zostaw"),
            ["sldmat.rec.del"] = ("🗑 Дубль", "🗑 Duplicate", "🗑 Duplikat"),
            ["sldmat.status.ready"] = ("Оберіть файл .sldmat (знайдений із SolidWorks або вручну) та натисніть «Сканувати».", "Select a .sldmat file (auto-detected from SolidWorks or browse) and click Scan.", "Wybierz plik .sldmat (wykryty z SolidWorks lub ręcznie) i kliknij Skanuj."),
            ["sldmat.status.scanned"] = ("Матеріалів: {0} • Груп дублів: {1} • Позначено на видалення: {2} • Порожніх категорій: {3}", "Materials: {0} • Duplicate groups: {1} • Marked to delete: {2} • Empty categories: {3}", "Materiałów: {0} • Grup duplikatów: {1} • Do usunięcia: {2} • Pustych kategorii: {3}"),
            ["sldmat.status.nothing"] = ("Нічого не позначено для видалення (дублікатів або порожніх категорій немає).", "Nothing is marked for deletion (no duplicates or empty categories).", "Nic nie zaznaczono do usunięcia (brak duplikatów ani pustych kategorii)."),
            ["sldmat.status.done"] = ("✔ Готово! Видалено матеріалів: {0}, порожніх категорій: {1}. Бекап: {2}", "✔ Done! Removed materials: {0}, empty categories: {1}. Backup: {2}", "✔ Gotowe! Usunięto materiałów: {0}, pustych kategorii: {1}. Kopia: {2}"),
            ["sldmat.err.no_file"] = ("Оберіть існуючий файл бази матеріалів SolidWorks (.sldmat).", "Select an existing SolidWorks material database (.sldmat) file.", "Wybierz istniejący plik bazy materiałów SolidWorks (.sldmat)."),
            ["sldmat.confirm.clean"] = ("Видалити {0} позначених дублів у файлі «{1}»?\n(При перезаписі автоматично створиться резервна копія .bak)", "Delete {0} checked duplicate entries in \"{1}\"?\n(An automatic .bak backup will be created before overwriting)", "Usunąć {0} zaznaczonych duplikatów w pliku „{1}”?\n(Przed nadpisaniem zostanie utworzona kopia zapasowa .bak)"),
        };
    }
}
