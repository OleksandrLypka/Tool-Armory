using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace ToolArmory
{
    /// <summary>
    /// Generates a formatted OpenXML Word document (.docx) for the Current Projects list
    /// in both Manager and Engineer/Worker modes, with semantic status/priority/deadline colors
    /// and optional per-project checklist breakdowns. Zero external dependencies.
    /// </summary>
    public static class DocxProjectReportWriter
    {
        public static void Export(
            string filePath,
            IList<ProjectRecord> projects,
            bool isManagerMode,
            string managerName,
            string assigneeFilter,
            bool includeChecklists)
        {
            if (File.Exists(filePath)) File.Delete(filePath);

            ProjectRecord.ForceLightVisuals = true;
            try
            {
                using var zip = ZipFile.Open(filePath, ZipArchiveMode.Create);
                AddZipEntry(zip, "[Content_Types].xml", ContentTypesXml);
                AddZipEntry(zip, "_rels/.rels", RootRelsXml);
                AddZipEntry(zip, "word/_rels/document.xml.rels", DocRelsXml);
                AddZipEntry(zip, "word/styles.xml", StylesXml);
                AddZipEntry(zip, "word/document.xml",
                    BuildDocumentXml(projects ?? new List<ProjectRecord>(), isManagerMode, managerName, assigneeFilter, includeChecklists));
            }
            finally
            {
                ProjectRecord.ForceLightVisuals = false;
            }
        }

        private static void AddZipEntry(ZipArchive zip, string entryName, string content)
        {
            var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
            using var stream = entry.Open();
            using var writer = new StreamWriter(stream, Encoding.UTF8);
            writer.Write(content);
        }

        private static string BuildDocumentXml(
            IList<ProjectRecord> projects,
            bool isManagerMode,
            string managerName,
            string assigneeFilter,
            bool includeChecklists)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n");
            sb.Append("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">\n");
            sb.Append("  <w:body>\n");

            // 1. Document Title
            string title = isManagerMode
                ? Loc.T("proj.docx.title_mgr")
                : Loc.T("proj.docx.title_wrk");

            sb.Append(Paragraph(title, bold: true, szHalfPt: 30, colorHex: "0F172A", spaceBefore: 0, spaceAfter: 60));

            // Subtitle metadata
            var metaParts = new List<string> { $"{Loc.T("proj.docx.generated")}: {DateTime.Now:dd.MM.yyyy HH:mm}" };
            if (isManagerMode && !string.IsNullOrWhiteSpace(managerName))
                metaParts.Add($"{Loc.T("proj.mgr.name")} {managerName.Trim()}");
            if (!string.IsNullOrWhiteSpace(assigneeFilter))
                metaParts.Add($"{Loc.T("proj.docx.col.assignee")}: {assigneeFilter}");
            sb.Append(Paragraph(string.Join("   |   ", metaParts), bold: false, szHalfPt: 18, colorHex: "64748B", spaceBefore: 0, spaceAfter: 160));

            // 2. KPI Summary Strip
            int total = projects.Count;
            int inProg = projects.Count(p => p.Status == ProjectStatus.InProgress);
            int review = projects.Count(p => p.Status == ProjectStatus.Review);
            int waiting = projects.Count(p => p.Status == ProjectStatus.OnHold || p.Status == ProjectStatus.Clarifying);
            int done = projects.Count(p => p.Status == ProjectStatus.Done);
            int overdue = projects.Count(p => p.IsOverdue);

            sb.Append(BuildKpiTable(total, inProg, review, waiting, done, overdue));
            sb.Append(Paragraph("", szHalfPt: 10, spaceBefore: 0, spaceAfter: 120));

            // 3. Summary Table of all projects
            sb.Append(Paragraph(Loc.T("proj.docx.sec.summary"), bold: true, szHalfPt: 24, colorHex: "1E40AF", spaceBefore: 40, spaceAfter: 100));
            sb.Append(BuildSummaryTable(projects, isManagerMode));

            // 4. Optional detailed checklists per project
            if (includeChecklists && projects.Count > 0)
            {
                sb.Append(Paragraph(Loc.T("proj.docx.sec.details"), bold: true, szHalfPt: 24, colorHex: "1E40AF", spaceBefore: 240, spaceAfter: 100));

                int idx = 1;
                foreach (var p in projects)
                {
                    sb.Append(BuildProjectDetailBlock(p, idx++, isManagerMode));
                }
            }

            // A4 portrait, 0.55 in margins (usable width ≈ 10322 dxa)
            sb.Append("    <w:sectPr>\n");
            sb.Append("      <w:pgSz w:w=\"11906\" w:h=\"16838\"/>\n");
            sb.Append("      <w:pgMar w:top=\"792\" w:right=\"792\" w:bottom=\"792\" w:left=\"792\"/>\n");
            sb.Append("    </w:sectPr>\n");
            sb.Append("  </w:body>\n");
            sb.Append("</w:document>");
            return sb.ToString();
        }

        private static string BuildKpiTable(int total, int inProg, int review, int waiting, int done, int overdue)
        {
            var cells = new List<(string label, string val, string bg, string fg, string border)>
            {
                (Loc.T("proj.docx.kpi.total"), total.ToString(), "F1F5F9", "0F172A", "CBD5E1"),
                (Loc.T("proj.status.inprogress"), inProg.ToString(), "EFF6FF", "1D4ED8", "BFDBFE"),
                (Loc.T("proj.status.review"), review.ToString(), "FFFBEB", "B45309", "FDE68A"),
                (Loc.T("proj.status.done"), done.ToString(), "F0FDF4", "15803D", "BBF7D0")
            };
            if (waiting > 0)
                cells.Add((Loc.T("proj.status.onhold"), waiting.ToString(), "F5F3FF", "6D28D9", "DDD6FE"));
            if (overdue > 0)
                cells.Add((Loc.T("proj.docx.kpi.overdue"), overdue.ToString(), "FEF2F2", "B91C1C", "FECACA"));

            int colW = 10300 / cells.Count;
            var sb = new StringBuilder();
            sb.Append("    <w:tbl>\n");
            sb.Append("      <w:tblPr>\n");
            sb.Append($"        <w:tblW w:w=\"{colW * cells.Count}\" w:type=\"dxa\"/>\n");
            sb.Append("        <w:tblCellMar><w:top w:w=\"80\" w:type=\"dxa\"/><w:bottom w:w=\"80\" w:type=\"dxa\"/><w:left w:w=\"100\" w:type=\"dxa\"/><w:right w:w=\"100\" w:type=\"dxa\"/></w:tblCellMar>\n");
            sb.Append("      </w:tblPr>\n");
            sb.Append("      <w:tblGrid>\n");
            foreach (var _ in cells) sb.Append($"        <w:gridCol w:w=\"{colW}\"/>\n");
            sb.Append("      </w:tblGrid>\n");
            sb.Append("      <w:tr><w:trPr><w:cantSplit/></w:trPr>\n");

            foreach (var c in cells)
            {
                sb.Append("        <w:tc><w:tcPr>\n");
                sb.Append($"          <w:tcW w:w=\"{colW}\" w:type=\"dxa\"/>\n");
                sb.Append(CellBorders(c.border, sz: 6));
                sb.Append($"          <w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"{c.bg}\"/>\n");
                sb.Append("        </w:tcPr>\n");
                sb.Append(Paragraph(c.val, bold: true, szHalfPt: 28, colorHex: c.fg, align: "center", spaceBefore: 0, spaceAfter: 20));
                sb.Append(Paragraph(c.label, bold: false, szHalfPt: 16, colorHex: c.fg, align: "center", spaceBefore: 0, spaceAfter: 0));
                sb.Append("        </w:tc>\n");
            }

            sb.Append("      </w:tr>\n");
            sb.Append("    </w:tbl>\n");
            return sb.ToString();
        }

        private static string BuildSummaryTable(IList<ProjectRecord> projects, bool isManagerMode)
        {
            // Total width = 10300 dxa
            int[] widths = { 500, 3150, 1550, 1150, 1300, 1450, 1200 };
            string personColHeader = isManagerMode
                ? Loc.T("proj.docx.col.assignee")
                : Loc.T("proj.docx.col.manager");

            string[] headers =
            {
                "№",
                Loc.T("proj.docx.col.project"),
                personColHeader,
                Loc.T("proj.docx.col.priority"),
                Loc.T("proj.docx.col.status"),
                Loc.T("proj.docx.col.deadline"),
                Loc.T("proj.docx.col.progress")
            };

            var sb = new StringBuilder();
            sb.Append("    <w:tbl>\n");
            sb.Append("      <w:tblPr>\n");
            sb.Append("        <w:tblW w:w=\"10300\" w:type=\"dxa\"/>\n");
            sb.Append("        <w:tblBorders>\n");
            sb.Append("          <w:top w:val=\"single\" w:sz=\"6\" w:space=\"0\" w:color=\"CBD5E1\"/>\n");
            sb.Append("          <w:bottom w:val=\"single\" w:sz=\"6\" w:space=\"0\" w:color=\"CBD5E1\"/>\n");
            sb.Append("          <w:left w:val=\"single\" w:sz=\"6\" w:space=\"0\" w:color=\"CBD5E1\"/>\n");
            sb.Append("          <w:right w:val=\"single\" w:sz=\"6\" w:space=\"0\" w:color=\"CBD5E1\"/>\n");
            sb.Append("          <w:insideH w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"E2E8F0\"/>\n");
            sb.Append("          <w:insideV w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"E2E8F0\"/>\n");
            sb.Append("        </w:tblBorders>\n");
            sb.Append("        <w:tblCellMar><w:top w:w=\"70\" w:type=\"dxa\"/><w:bottom w:w=\"70\" w:type=\"dxa\"/><w:left w:w=\"85\" w:type=\"dxa\"/><w:right w:w=\"85\" w:type=\"dxa\"/></w:tblCellMar>\n");
            sb.Append("      </w:tblPr>\n");
            sb.Append("      <w:tblGrid>\n");
            foreach (int w in widths) sb.Append($"        <w:gridCol w:w=\"{w}\"/>\n");
            sb.Append("      </w:tblGrid>\n");

            // Header row
            sb.Append("      <w:tr><w:trPr><w:tblHeader/><w:cantSplit/></w:trPr>\n");
            for (int i = 0; i < headers.Length; i++)
            {
                sb.Append("        <w:tc><w:tcPr>\n");
                sb.Append($"          <w:tcW w:w=\"{widths[i]}\" w:type=\"dxa\"/>\n");
                sb.Append("          <w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"1E3A8A\"/>\n");
                sb.Append("        </w:tcPr>\n");
                sb.Append(Paragraph(headers[i], bold: true, szHalfPt: 18, colorHex: "FFFFFF", align: i == 0 || i >= 3 ? "center" : "left", spaceBefore: 0, spaceAfter: 0));
                sb.Append("        </w:tc>\n");
            }
            sb.Append("      </w:tr>\n");

            // Data rows
            int num = 1;
            foreach (var p in projects)
            {
                string rowBg = (num % 2 == 0) ? "F8FAFC" : "FFFFFF";
                string statusBg = StripHash(p.StatusCardBackground);
                string statusFg = StripHash(p.StatusBadgeForeground);
                string prioBg = p.HasPriorityBadge ? StripHash(p.PriorityBadgeBackground) : rowBg;
                string prioFg = p.HasPriorityBadge ? StripHash(p.PriorityBadgeForeground) : "475569";
                string dlBg = p.HasDeadlineBadge ? StripHash(p.DeadlineBadgeBackground) : rowBg;
                string dlFg = p.HasDeadlineBadge ? StripHash(p.DeadlineBadgeForeground) : "64748B";

                string personVal = isManagerMode
                    ? (string.IsNullOrWhiteSpace(p.Assignee) ? "—" : p.Assignee.Trim())
                    : (string.IsNullOrWhiteSpace(p.AssignedBy) ? "—" : p.AssignedBy.Trim());

                string dlText = p.Deadline.HasValue ? p.DeadlineBadge : "—";
                int pct = p.TotalCount > 0 ? (int)Math.Round(p.DoneCount * 100.0 / p.TotalCount) : 0;
                string progText = p.HasTimeLogged
                    ? $"{p.ProgressBadge} ({pct}%)\n{p.TimeBadge}"
                    : $"{p.ProgressBadge} ({pct}%)";

                sb.Append("      <w:tr><w:trPr><w:cantSplit/></w:trPr>\n");

                // Col 0: #
                sb.Append(SimpleCell(widths[0], num.ToString(), rowBg, "475569", bold: true, align: "center"));

                // Col 1: Project Name + Client
                sb.Append("        <w:tc><w:tcPr>\n");
                sb.Append($"          <w:tcW w:w=\"{widths[1]}\" w:type=\"dxa\"/>\n");
                sb.Append($"          <w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"{rowBg}\"/>\n");
                sb.Append("        </w:tcPr>\n");
                sb.Append(Paragraph(string.IsNullOrWhiteSpace(p.Name) ? "—" : p.Name, bold: true, szHalfPt: 19, colorHex: "0F172A", spaceBefore: 0, spaceAfter: string.IsNullOrWhiteSpace(p.Client) ? 0 : 20));
                if (!string.IsNullOrWhiteSpace(p.Client))
                    sb.Append(Paragraph(p.Client, bold: false, szHalfPt: 16, colorHex: "64748B", spaceBefore: 0, spaceAfter: 0));
                sb.Append("        </w:tc>\n");

                // Col 2: Assignee / Manager
                sb.Append(SimpleCell(widths[2], personVal, rowBg, "1E40AF", bold: !string.IsNullOrWhiteSpace(personVal) && personVal != "—"));

                // Col 3: Priority
                sb.Append(SimpleCell(widths[3], p.PriorityBadge, prioBg, prioFg, bold: p.HasPriorityBadge, align: "center"));

                // Col 4: Status
                sb.Append(SimpleCell(widths[4], p.StatusBadge, statusBg, statusFg, bold: true, align: "center"));

                // Col 5: Deadline
                sb.Append(SimpleCell(widths[5], dlText, dlBg, dlFg, bold: p.HasDeadlineBadge, align: "center"));

                // Col 6: Progress
                sb.Append(SimpleCell(widths[6], progText, rowBg, pct == 100 && p.TotalCount > 0 ? "15803D" : "0F172A", bold: true, align: "center"));

                sb.Append("      </w:tr>\n");
                num++;
            }

            sb.Append("    </w:tbl>\n");
            return sb.ToString();
        }

        private static string BuildProjectDetailBlock(ProjectRecord p, int index, bool isManagerMode)
        {
            string bg = StripHash(p.StatusCardBackground);
            string fg = StripHash(p.StatusBadgeForeground);
            string accent = StripHash(p.StatusAccentBrush);
            string border = StripHash(p.StatusCardBorder);

            int pct = p.TotalCount > 0 ? (int)Math.Round(p.DoneCount * 100.0 / p.TotalCount) : 0;

            var sb = new StringBuilder();

            // Header card (1-cell table with thick colored left stripe)
            sb.Append("    <w:tbl>\n");
            sb.Append("      <w:tblPr>\n");
            sb.Append("        <w:tblW w:w=\"10300\" w:type=\"dxa\"/>\n");
            sb.Append("        <w:tblCellMar><w:top w:w=\"80\" w:type=\"dxa\"/><w:bottom w:w=\"80\" w:type=\"dxa\"/><w:left w:w=\"140\" w:type=\"dxa\"/><w:right w:w=\"120\" w:type=\"dxa\"/></w:tblCellMar>\n");
            sb.Append("      </w:tblPr>\n");
            sb.Append("      <w:tblGrid><w:gridCol w:w=\"10300\"/></w:tblGrid>\n");
            sb.Append("      <w:tr><w:trPr><w:cantSplit/></w:trPr>\n");
            sb.Append("        <w:tc><w:tcPr>\n");
            sb.Append("          <w:tcW w:w=\"10300\" w:type=\"dxa\"/>\n");
            sb.Append("          <w:tcBorders>\n");
            sb.Append($"            <w:top w:val=\"single\" w:sz=\"6\" w:space=\"0\" w:color=\"{border}\"/>\n");
            sb.Append($"            <w:bottom w:val=\"single\" w:sz=\"6\" w:space=\"0\" w:color=\"{border}\"/>\n");
            sb.Append($"            <w:left w:val=\"single\" w:sz=\"24\" w:space=\"0\" w:color=\"{accent}\"/>\n");
            sb.Append($"            <w:right w:val=\"single\" w:sz=\"6\" w:space=\"0\" w:color=\"{border}\"/>\n");
            sb.Append("          </w:tcBorders>\n");
            sb.Append($"          <w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"{bg}\"/>\n");
            sb.Append("        </w:tcPr>\n");

            sb.Append(Paragraph($"{index}. {p.Name}   —   {p.StatusBadge} ({p.ProgressBadge}, {pct}%)", bold: true, szHalfPt: 22, colorHex: fg, spaceBefore: 0, spaceAfter: 30));

            var meta = new List<string>();
            if (!string.IsNullOrWhiteSpace(p.Client)) meta.Add($"{Loc.T("proj.lbl.client")} {p.Client}");
            if (!string.IsNullOrWhiteSpace(p.Assignee)) meta.Add($"{Loc.T("proj.docx.col.assignee")}: {p.Assignee}");
            if (!string.IsNullOrWhiteSpace(p.AssignedBy)) meta.Add($"{Loc.T("proj.mgr.name")} {p.AssignedBy}");
            if (p.HasPriorityBadge) meta.Add($"{Loc.T("proj.lbl.priority")} {p.PriorityBadge}");
            if (p.Deadline.HasValue) meta.Add($"{Loc.T("proj.lbl.deadline")} {p.Deadline.Value:dd.MM.yyyy} ({p.DeadlineBadge})");
            if (p.HasTimeLogged) meta.Add($"{Loc.T("proj.time.report_lbl")}: {ProjectRecord.FormatDuration(p.TotalTimeMinutes)}");
            if (meta.Count > 0)
                sb.Append(Paragraph(string.Join("   |   ", meta), bold: false, szHalfPt: 17, colorHex: "334155", spaceBefore: 0, spaceAfter: string.IsNullOrWhiteSpace(p.Notes) ? 0 : 30));

            if (!string.IsNullOrWhiteSpace(p.Notes))
                sb.Append(Paragraph($"{Loc.T("proj.lbl.notes")} {p.Notes}", bold: false, szHalfPt: 17, colorHex: "475569", spaceBefore: 0, spaceAfter: 0));

            sb.Append("        </w:tc>\n");
            sb.Append("      </w:tr>\n");
            sb.Append("    </w:tbl>\n");

            var defItems = p.Items.Where(x => !x.IsCustom).ToList();
            var custItems = p.Items.Where(x => x.IsCustom).ToList();

            if (defItems.Count > 0)
            {
                sb.Append(Paragraph(Loc.T("proj.sec.default"), bold: true, szHalfPt: 18, colorHex: "1E40AF", spaceBefore: 80, spaceAfter: 40));
                foreach (var it in defItems)
                    sb.Append(BuildChecklistParagraph(it));
            }

            if (custItems.Count > 0)
            {
                sb.Append(Paragraph(Loc.T("proj.sec.custom"), bold: true, szHalfPt: 18, colorHex: "166534", spaceBefore: 80, spaceAfter: 40));
                foreach (var it in custItems)
                    sb.Append(BuildChecklistParagraph(it));
            }

            sb.Append(Paragraph("", szHalfPt: 10, spaceBefore: 0, spaceAfter: 120));
            return sb.ToString();
        }

        private static string BuildChecklistParagraph(ChecklistEntry it)
        {
            string box = it.IsDone ? "☑ " : "☐ ";
            string boxColor = it.IsDone ? "15803D" : "64748B";
            string textColor = it.IsDone ? "475569" : "0F172A";

            var sb = new StringBuilder();
            sb.Append("    <w:p>\n");
            sb.Append("      <w:pPr><w:ind w:left=\"240\"/><w:spacing w:before=\"15\" w:after=\"15\"/></w:pPr>\n");
            sb.Append($"      <w:r><w:rPr><w:b/><w:sz w:val=\"18\"/><w:color w:val=\"{boxColor}\"/></w:rPr><w:t xml:space=\"preserve\">{Escape(box)}</w:t></w:r>\n");
            sb.Append($"      <w:r><w:rPr><w:sz w:val=\"18\"/><w:color w:val=\"{textColor}\"/></w:rPr><w:t>{Escape(it.Text)}</w:t></w:r>\n");
            if (!string.IsNullOrWhiteSpace(it.Note))
            {
                sb.Append($"      <w:r><w:rPr><w:i/><w:sz w:val=\"17\"/><w:color w:val=\"64748B\"/></w:rPr><w:t xml:space=\"preserve\">  —  {Escape(it.Note)}</w:t></w:r>\n");
            }
            sb.Append("    </w:p>\n");
            return sb.ToString();
        }

        private static string SimpleCell(int widthDxa, string text, string bgHex, string fgHex, bool bold = false, string align = "left")
        {
            var sb = new StringBuilder();
            sb.Append("        <w:tc><w:tcPr>\n");
            sb.Append($"          <w:tcW w:w=\"{widthDxa}\" w:type=\"dxa\"/>\n");
            sb.Append($"          <w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"{bgHex}\"/>\n");
            sb.Append("          <w:vAlign w:val=\"center\"/>\n");
            sb.Append("        </w:tcPr>\n");
            sb.Append(Paragraph(text, bold: bold, szHalfPt: 17, colorHex: fgHex, align: align, spaceBefore: 0, spaceAfter: 0));
            sb.Append("        </w:tc>\n");
            return sb.ToString();
        }

        private static string Paragraph(
            string text,
            bool bold = false,
            int szHalfPt = 20,
            string colorHex = "0F172A",
            string align = "left",
            int spaceBefore = 0,
            int spaceAfter = 40)
        {
            var sb = new StringBuilder();
            sb.Append("    <w:p>\n");
            sb.Append($"      <w:pPr><w:jc w:val=\"{align}\"/><w:spacing w:before=\"{spaceBefore}\" w:after=\"{spaceAfter}\"/></w:pPr>\n");
            if (!string.IsNullOrEmpty(text))
            {
                sb.Append("      <w:r><w:rPr>");
                if (bold) sb.Append("<w:b/>");
                sb.Append($"<w:sz w:val=\"{szHalfPt}\"/><w:color w:val=\"{colorHex}\"/></w:rPr>");
                sb.Append($"<w:t xml:space=\"preserve\">{Escape(text)}</w:t></w:r>\n");
            }
            sb.Append("    </w:p>\n");
            return sb.ToString();
        }

        private static string CellBorders(string colorHex, int sz = 6) =>
            "          <w:tcBorders>\n" +
            $"            <w:top w:val=\"single\" w:sz=\"{sz}\" w:space=\"0\" w:color=\"{colorHex}\"/>\n" +
            $"            <w:bottom w:val=\"single\" w:sz=\"{sz}\" w:space=\"0\" w:color=\"{colorHex}\"/>\n" +
            $"            <w:left w:val=\"single\" w:sz=\"{sz}\" w:space=\"0\" w:color=\"{colorHex}\"/>\n" +
            $"            <w:right w:val=\"single\" w:sz=\"{sz}\" w:space=\"0\" w:color=\"{colorHex}\"/>\n" +
            "          </w:tcBorders>\n";

        private static string StripHash(string hex) =>
            string.IsNullOrWhiteSpace(hex) ? "FFFFFF" : hex.TrimStart('#');

        private static string Escape(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Replace("&", "&amp;")
                       .Replace("<", "&lt;")
                       .Replace(">", "&gt;")
                       .Replace("\"", "&quot;")
                       .Replace("'", "&apos;");
        }

        private const string ContentTypesXml = @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Types xmlns=""http://schemas.openxmlformats.org/package/2006/content-types"">
  <Default Extension=""rels"" ContentType=""application/vnd.openxmlformats-package.relationships+xml""/>
  <Default Extension=""xml"" ContentType=""application/xml""/>
  <Override PartName=""/word/document.xml"" ContentType=""application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml""/>
  <Override PartName=""/word/styles.xml"" ContentType=""application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml""/>
</Types>";

        private const string RootRelsXml = @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
  <Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"" Target=""word/document.xml""/>
</Relationships>";

        private const string DocRelsXml = @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
  <Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"" Target=""styles.xml""/>
</Relationships>";

        private const string StylesXml = @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<w:styles xmlns:w=""http://schemas.openxmlformats.org/wordprocessingml/2006/main"">
  <w:docDefaults>
    <w:rPrDefault>
      <w:rPr>
        <w:rFonts w:ascii=""Calibri"" w:hAnsi=""Calibri"" w:cs=""Calibri""/>
        <w:sz w:val=""20""/>
        <w:szCs w:val=""20""/>
        <w:lang w:val=""uk-UA""/>
      </w:rPr>
    </w:rPrDefault>
  </w:docDefaults>
</w:styles>";
    }
}
