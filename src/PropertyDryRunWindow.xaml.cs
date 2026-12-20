using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ToolArmory
{
    public partial class PropertyDryRunWindow : Window
    {
        public class DryRunRowView
        {
            public string FileName { get; set; } = "";
            public string FilePath { get; set; } = "";
            public BitmapSource FileIcon => SolidWorksThumbnailHelper.GetFileIcon(string.IsNullOrWhiteSpace(FilePath) ? FileName : FilePath);
            public string Scope { get; set; } = "";
            public string PropertyName { get; set; } = "";
            public string BeforeValue { get; set; } = "";
            public string AfterValue { get; set; } = "";
            public string ActionLabel { get; set; } = "";
            public string Note { get; set; } = "";
            public bool IsWarning { get; set; }
            public Brush RowBackground => IsWarning
                ? ThemeManager.AdaptiveBrush("#FEF3C7", "#422006")
                : Brushes.Transparent;
        }

        private readonly List<DryRunRowView> _rows;

        public PropertyDryRunWindow(IReadOnlyList<PropertyDryRunEntry> entries)
        {
            InitializeComponent();

            var list = entries ?? Array.Empty<PropertyDryRunEntry>();
            _rows = list.Select(e => new DryRunRowView
            {
                FileName = e.FileName,
                FilePath = e.FilePath,
                Scope = e.Scope,
                PropertyName = e.PropertyName,
                BeforeValue = e.BeforeValue,
                AfterValue = e.AfterValue,
                ActionLabel = e.ActionLabel,
                Note = e.Note,
                IsWarning = e.IsWarning
            }).ToList();

            PreviewGrid.ItemsSource = _rows;

            int changeCount = _rows.Count(r => !r.IsWarning || r.AfterValue != "-");
            int warnCount = _rows.Count(r => r.IsWarning);
            int fileCount = _rows.Select(r => r.FileName).Distinct(StringComparer.OrdinalIgnoreCase).Count();

            SummaryText.Text = string.Format(Loc.T("swmacro.dryrun.summary"), changeCount, fileCount, warnCount);
            ApplyNowBtn.IsEnabled = changeCount > 0;
        }

        private void CopyTsv_Click(object sender, RoutedEventArgs e)
        {
            var sb = new StringBuilder();
            sb.AppendLine("File\tScope\tProperty\tBefore\tAfter\tAction\tNote");
            foreach (var r in _rows)
                sb.AppendLine($"{r.FileName}\t{r.Scope}\t{r.PropertyName}\t{r.BeforeValue}\t{r.AfterValue}\t{r.ActionLabel}\t{r.Note}");
            Clipboard.SetText(sb.ToString());
        }

        private void ApplyNow_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
