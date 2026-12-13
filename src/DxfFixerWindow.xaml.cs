using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class DxfFixerWindow : Window
    {
        private DxfDocument _originalDoc = new();
        private DxfDocument _currentDoc = new();
        private DxfAuditReport _currentReport = new();
        private DxfIssue _selectedIssue;
        private string _sourcePath = "";
        private string _sourceTitle = "";
        private bool _isFixedState = false;

        private double _zoom = 1.0;
        private Point _panOffset = new Point(0, 0);
        private bool _isDragging = false;
        private Point _lastDragPoint;
        private bool _isLoaded = false;

        public DxfFixerWindow()
        {
            InitializeComponent();
            LoadSavedOptions();
            Loaded += (_, _) =>
            {
                _isLoaded = true;
                UpdateLegend();
                RenderDxf();
            };
            CanvasContainer.SizeChanged += (_, _) => RenderDxf();
        }

        public DxfFixerWindow(DxfDocument doc, string sourceTitle = "AI DXF Studio") : this()
        {
            if (doc != null && doc.Entities.Count > 0)
            {
                _originalDoc = doc.Clone();
                _currentDoc = doc.Clone();
                _sourceTitle = string.IsNullOrWhiteSpace(sourceTitle) ? "Figure.dxf" : sourceTitle;
                _sourcePath = "";
                _isFixedState = false;
                Loaded += (_, _) =>
                {
                    FileInfoText.Text = $"{_sourceTitle} ({_currentDoc.Entities.Count})";
                    RunAnalyze();
                };
            }
        }

        private void LoadSavedOptions()
        {
            var s = SettingsStore.Load();
            StitchTolBox.Text = s.DxfFixStitchTolMm.ToString("0.###", CultureInfo.InvariantCulture);
            MicroTolBox.Text = s.DxfFixMicroTolMm.ToString("0.###", CultureInfo.InvariantCulture);
            DupTolBox.Text = s.DxfFixDupTolMm.ToString("0.###", CultureInfo.InvariantCulture);
            TrimTolBox.Text = s.DxfFixTrimOvershootMm.ToString("0.###", CultureInfo.InvariantCulture);

            StitchCheck.IsChecked = s.DxfFixStitchOpen;
            RemoveDupCheck.IsChecked = s.DxfFixRemoveDuplicates;
            RemoveMicroCheck.IsChecked = s.DxfFixRemoveMicro;
            TrimOvershootCheck.IsChecked = s.DxfFixTrimOvershoots;
            RemoveTextCheck.IsChecked = s.DxfFixRemoveTexts;
            MoveOriginCheck.IsChecked = s.DxfFixMoveToOrigin;

            HoleTargetDiaBox.Text = s.DxfFixHoleTargetDiaMm.ToString("0.###", CultureInfo.InvariantCulture);
            HoleMaxDiaBox.Text = s.DxfFixHoleMaxDiaMm.ToString("0.###", CultureInfo.InvariantCulture);
            HoleLayerBox.Text = s.DxfFixHoleLayer ?? "GRAV";
            MergeCountersinkCheck.IsChecked = s.DxfFixMergeCountersinks;
        }

        private DxfFixOptions ReadOptions()
        {
            return new DxfFixOptions
            {
                StitchToleranceMm = ParsePositive(StitchTolBox.Text, 0.25),
                MicroSegmentToleranceMm = ParsePositive(MicroTolBox.Text, 0.05),
                DuplicateToleranceMm = ParsePositive(DupTolBox.Text, 0.02),
                TrimOvershootMm = ParsePositive(TrimTolBox.Text, 1.0),
                StitchOpenContours = StitchCheck.IsChecked == true,
                RemoveDuplicates = RemoveDupCheck.IsChecked == true,
                RemoveMicroEntities = RemoveMicroCheck.IsChecked == true,
                TrimShortOvershoots = TrimOvershootCheck.IsChecked == true,
                RemoveTexts = RemoveTextCheck.IsChecked == true,
                MoveToOrigin = MoveOriginCheck.IsChecked == true
            };
        }

        private void SaveOptions()
        {
            if (!_isLoaded) return;
            var opt = ReadOptions();
            SettingsStore.Update(s =>
            {
                s.DxfFixStitchTolMm = opt.StitchToleranceMm;
                s.DxfFixMicroTolMm = opt.MicroSegmentToleranceMm;
                s.DxfFixDupTolMm = opt.DuplicateToleranceMm;
                s.DxfFixTrimOvershootMm = opt.TrimOvershootMm;
                s.DxfFixStitchOpen = opt.StitchOpenContours;
                s.DxfFixRemoveDuplicates = opt.RemoveDuplicates;
                s.DxfFixRemoveMicro = opt.RemoveMicroEntities;
                s.DxfFixTrimOvershoots = opt.TrimShortOvershoots;
                s.DxfFixRemoveTexts = opt.RemoveTexts;
                s.DxfFixMoveToOrigin = opt.MoveToOrigin;
                s.DxfFixHoleTargetDiaMm = ParsePositive(HoleTargetDiaBox.Text, 1.0);
                s.DxfFixHoleMaxDiaMm = ParsePositive(HoleMaxDiaBox.Text, 40.0);
                s.DxfFixHoleLayer = (HoleLayerBox.Text ?? "").Trim();
                s.DxfFixMergeCountersinks = MergeCountersinkCheck.IsChecked == true;
            });
        }

        private static double ParsePositive(string raw, double fallback)
        {
            string norm = (raw ?? "").Trim().Replace(',', '.');
            return double.TryParse(norm, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v >= 0 ? v : fallback;
        }

        private void OptionBox_LostFocus(object sender, RoutedEventArgs e)
        {
            SaveOptions();
            if (_currentDoc.Entities.Count > 0) RunAnalyze();
        }

        private void OptionCheck_Changed(object sender, RoutedEventArgs e)
        {
            SaveOptions();
        }

        private void Window_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                e.Effects = files != null && files.Any(f => f.EndsWith(".dxf", StringComparison.OrdinalIgnoreCase))
                    ? DragDropEffects.Copy
                    : DragDropEffects.None;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            string dxf = files?.FirstOrDefault(f => f.EndsWith(".dxf", StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(dxf))
                LoadDxfFile(dxf);
        }

        private void OpenDxf_Click(object sender, RoutedEventArgs e)
        {
            var saved = SettingsStore.Load();
            var dlg = new OpenFileDialog
            {
                Filter = "AutoCAD DXF (*.dxf)|*.dxf",
                Title = Loc.T("dxffix.btn.open")
            };
            if (!string.IsNullOrWhiteSpace(saved.DxfFixLastFolder) && Directory.Exists(saved.DxfFixLastFolder))
                dlg.InitialDirectory = saved.DxfFixLastFolder;

            if (dlg.ShowDialog(this) != true) return;
            LoadDxfFile(dlg.FileName);
        }

        private void LoadDxfFile(string path)
        {
            try
            {
                var doc = SimpleDxfEngine.ReadDxf(path);
                _originalDoc = doc.Clone();
                _currentDoc = doc;
                _sourcePath = path;
                _sourceTitle = System.IO.Path.GetFileName(path);
                _isFixedState = false;
                _selectedIssue = null;
                _zoom = 1.0;
                _panOffset = new Point(0, 0);
                ResetOriginalBtn.IsEnabled = false;

                string dir = System.IO.Path.GetDirectoryName(path) ?? "";
                if (!string.IsNullOrEmpty(dir))
                    SettingsStore.Update(s => s.DxfFixLastFolder = dir);

                FileInfoText.Text = $"{path}  ({_currentDoc.Entities.Count})";
                RunAnalyze();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadBrokenSample_Click(object sender, RoutedEventArgs e)
        {
            var doc = DxfFixerEngine.CreateBrokenSample();
            _originalDoc = doc.Clone();
            _currentDoc = doc;
            _sourcePath = "";
            _sourceTitle = "BrokenFlange_Sample.dxf";
            _isFixedState = false;
            _selectedIssue = null;
            _zoom = 1.0;
            _panOffset = new Point(0, 0);
            ResetOriginalBtn.IsEnabled = false;
            FileInfoText.Text = $"{_sourceTitle}  ({_currentDoc.Entities.Count})";
            RunAnalyze();
        }

        private void Analyze_Click(object sender, RoutedEventArgs e)
        {
            SaveOptions();
            RunAnalyze();
        }

        private void RunAnalyze(string fixDetail = null)
        {
            var opt = ReadOptions();
            _currentReport = DxfFixerEngine.Analyze(_currentDoc, opt);
            _selectedIssue = null;
            ApplyIssueFilter();
            UpdateStatusBanner(fixDetail);
            UpdateLegend();
            RenderDxf();
        }

        private void AutoFix_Click(object sender, RoutedEventArgs e)
        {
            if (_currentDoc.Entities.Count == 0)
            {
                MessageBox.Show(this, Loc.T("dxffix.err.nodxf"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SaveOptions();
            var opt = ReadOptions();
            var res = DxfFixerEngine.Fix(_currentDoc, opt);
            _currentDoc = res.FixedDocument;
            _currentReport = res.AfterReport;
            _isFixedState = true;
            _selectedIssue = null;
            ResetOriginalBtn.IsEnabled = _originalDoc.Entities.Count > 0;

            var summaryParts = new List<string>();
            if (res.GapsClosed > 0) summaryParts.Add(Loc.T("dxffix.stat.gaps", res.GapsClosed));
            if (res.ContoursStitched > 0) summaryParts.Add(Loc.T("dxffix.stat.stitched", res.ContoursStitched));
            if (res.DuplicatesRemoved > 0) summaryParts.Add(Loc.T("dxffix.stat.dups", res.DuplicatesRemoved));
            if (res.OvershootsTrimmed > 0) summaryParts.Add(Loc.T("dxffix.stat.trimmed", res.OvershootsTrimmed));
            if (res.MicroEntitiesRemoved > 0) summaryParts.Add(Loc.T("dxffix.stat.micro", res.MicroEntitiesRemoved));
            if (res.TextsRemoved > 0) summaryParts.Add(Loc.T("dxffix.stat.texts", res.TextsRemoved));
            if (res.ShiftedToOrigin) summaryParts.Add(Loc.T("dxffix.stat.origin"));

            string detail = summaryParts.Count > 0
                ? $"{Loc.T("dxffix.stat.prefix")}: {string.Join(" · ", summaryParts)}"
                : Loc.T("dxffix.stat.nothing");

            ApplyIssueFilter();
            UpdateStatusBanner(detail);
            UpdateLegend();
            RenderDxf();
        }

        private void ConvertHolesTo1Mm_Click(object sender, RoutedEventArgs e)
        {
            if (_currentDoc.Entities.Count == 0)
            {
                MessageBox.Show(this, Loc.T("dxffix.err.nodxf"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SaveOptions();
            double targetDia = Math.Max(0.2, ParsePositive(HoleTargetDiaBox.Text, 1.0));
            double maxDia = ParsePositive(HoleMaxDiaBox.Text, 40.0);
            var holeOpt = new DxfHoleEngraveOptions
            {
                TargetDiameterMm = targetDia,
                MinSourceDiameterMm = targetDia + 0.05,
                MaxSourceDiameterMm = maxDia,
                TargetLayer = (HoleLayerBox.Text ?? "").Trim(),
                TargetColorIndex = 2,
                MergeConcentricCountersinks = MergeCountersinkCheck.IsChecked == true
            };

            var res = DxfFixerEngine.ConvertHolesToEngravingMarks(_currentDoc, holeOpt);
            _currentDoc = res.Document;
            _isFixedState = true;
            ResetOriginalBtn.IsEnabled = _originalDoc.Entities.Count > 0;

            string msg = res.HolesConverted > 0
                ? Loc.T("dxffix.holes.done", res.HolesConverted, $"{targetDia:0.##}", res.ConcentricMerged)
                : Loc.T("dxffix.holes.none", maxDia > 0 ? $"≤ Ø{maxDia:0.#}" : "all");

            RunAnalyze(msg);
        }

        private void ResetOriginal_Click(object sender, RoutedEventArgs e)
        {
            if (_originalDoc.Entities.Count == 0) return;
            _currentDoc = _originalDoc.Clone();
            _isFixedState = false;
            ResetOriginalBtn.IsEnabled = false;
            _zoom = 1.0;
            _panOffset = new Point(0, 0);
            RunAnalyze();
        }

        private void SaveFixed_Click(object sender, RoutedEventArgs e)
        {
            if (_currentDoc.Entities.Count == 0)
            {
                MessageBox.Show(this, Loc.T("dxffix.err.nodxf"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string defaultName = "Fixed.dxf";
            string initialDir = SettingsStore.Load().DxfFixLastFolder;
            if (!string.IsNullOrWhiteSpace(_sourcePath))
            {
                string stem = System.IO.Path.GetFileNameWithoutExtension(_sourcePath);
                defaultName = stem + "_fixed.dxf";
                initialDir = System.IO.Path.GetDirectoryName(_sourcePath) ?? initialDir;
            }
            else if (!string.IsNullOrWhiteSpace(_sourceTitle))
            {
                string stem = System.IO.Path.GetFileNameWithoutExtension(_sourceTitle);
                defaultName = stem + "_fixed.dxf";
            }

            var dlg = new SaveFileDialog
            {
                Filter = "AutoCAD DXF (*.dxf)|*.dxf",
                DefaultExt = ".dxf",
                FileName = defaultName
            };
            if (!string.IsNullOrWhiteSpace(initialDir) && Directory.Exists(initialDir))
                dlg.InitialDirectory = initialDir;

            if (dlg.ShowDialog(this) != true) return;
            try
            {
                SimpleDxfEngine.WriteDxf(dlg.FileName, _currentDoc);
                SettingsStore.Update(s => s.DxfFixLastFolder = System.IO.Path.GetDirectoryName(dlg.FileName) ?? "");
                StatusDetailText.Text = Loc.T("dxffix.saved", dlg.FileName);
                StatusDetailText.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateStatusBanner(string detail)
        {
            if (_currentDoc.Entities.Count == 0)
            {
                StatusBanner.Background = ThemeManager.AdaptiveBrush("#F1F5F9", "#162032");
                StatusBanner.BorderBrush = ThemeManager.AdaptiveBrush("#CBD5E1", "#334155");
                StatusHeadlineText.Foreground = ThemeManager.AdaptiveBrush("#334155", "#CBD5E1");
                StatusHeadlineText.Text = Loc.T("dxffix.status.empty");
            }
            else if (_currentReport.IsLaserReady)
            {
                StatusBanner.Background = ThemeManager.AdaptiveBrush("#ECFDF5", "#052E16");
                StatusBanner.BorderBrush = ThemeManager.AdaptiveBrush("#86EFAC", "#166534");
                StatusHeadlineText.Foreground = ThemeManager.AdaptiveBrush("#166534", "#86EFAC");
                StatusHeadlineText.Text = Loc.T("dxffix.status.clean", _currentReport.ClosedContourCount, _currentReport.TotalEntities);
            }
            else
            {
                StatusBanner.Background = ThemeManager.AdaptiveBrush("#FFF7ED", "#431407");
                StatusBanner.BorderBrush = ThemeManager.AdaptiveBrush("#FDBA74", "#C2410C");
                StatusHeadlineText.Foreground = ThemeManager.AdaptiveBrush("#9A3412", "#FDBA74");
                StatusHeadlineText.Text = Loc.T("dxffix.status.issues",
                    _currentReport.CriticalIssueCount,
                    _currentReport.OpenEndpointCount,
                    _currentReport.IntersectionCount,
                    _currentReport.DuplicateCount);
            }

            if (!string.IsNullOrWhiteSpace(detail))
            {
                StatusDetailText.Text = detail;
                StatusDetailText.Visibility = Visibility.Visible;
            }
            else
            {
                StatusDetailText.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateLegend()
        {
            LegendOpenText.Text = $"🔴 {Loc.T("dxffix.issue.open")}: {_currentReport.OpenEndpointCount}";
            LegendIntText.Text = $"🟠 {Loc.T("dxffix.issue.intersect")}: {_currentReport.IntersectionCount}";
            LegendDupText.Text = $"🟡 {Loc.T("dxffix.issue.duplicate")}: {_currentReport.DuplicateCount}";
            LegendMicroText.Text = $"⚪ {Loc.T("dxffix.issue.micro")}: {_currentReport.MicroEntityCount}";
        }

        private void IssueFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoaded) ApplyIssueFilter();
        }

        private void ApplyIssueFilter()
        {
            int idx = IssueFilterCombo?.SelectedIndex ?? 0;
            IEnumerable<DxfIssue> items = _currentReport.Issues;
            if (idx == 1) items = items.Where(i => i.Kind == DxfIssueKind.OpenEndpoint);
            else if (idx == 2) items = items.Where(i => i.Kind == DxfIssueKind.Intersection);
            else if (idx == 3) items = items.Where(i => i.Kind == DxfIssueKind.Duplicate || i.Kind == DxfIssueKind.MicroEntity);
            IssuesGrid.ItemsSource = items.ToList();
        }

        private void IssuesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IssuesGrid.SelectedItem is not DxfIssue issue) return;
            _selectedIssue = issue;
            ZoomToPoint(issue.X, issue.Y);
        }

        private void ZoomToPoint(double targetX, double targetY)
        {
            double cw = CanvasContainer.ActualWidth;
            double ch = CanvasContainer.ActualHeight;
            if (cw < 60 || ch < 60) return;

            var (minX, minY, maxX, maxY) = _currentDoc.GetBounds();
            double w = Math.Max(1.0, maxX - minX);
            double h = Math.Max(1.0, maxY - minY);
            double baseScale = Math.Min((cw - 60) / w, (ch - 60) / h);
            double midX = (minX + maxX) / 2.0;
            double midY = (minY + maxY) / 2.0;

            _zoom = Math.Max(_zoom, 3.5);
            double scale = baseScale * _zoom;
            _panOffset = new Point(-(targetX - midX) * scale, (targetY - midY) * scale);
            RenderDxf();
        }

        private void FitView_Click(object sender, RoutedEventArgs e)
        {
            _zoom = 1.0;
            _panOffset = new Point(0, 0);
            _selectedIssue = null;
            RenderDxf();
        }

        private void RedrawOption_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoaded) RenderDxf();
        }

        private static Brush AciToBrush(int aci) => aci switch
        {
            1 => new SolidColorBrush(Color.FromRgb(0xF8, 0x71, 0x71)),
            2 => new SolidColorBrush(Color.FromRgb(0xFA, 0xCC, 0x15)),
            3 => new SolidColorBrush(Color.FromRgb(0x4A, 0xDE, 0x80)),
            4 => new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8)),
            5 => new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA)),
            6 => new SolidColorBrush(Color.FromRgb(0xE8, 0x79, 0xF9)),
            _ => new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC))
        };

        private void RenderDxf()
        {
            PreviewCanvas.Children.Clear();
            double cw = CanvasContainer.ActualWidth;
            double ch = CanvasContainer.ActualHeight;
            if (cw < 60 || ch < 60) return;

            if (_currentDoc.Entities.Count == 0)
            {
                BoundsInfoText.Text = Loc.T("dxffix.bounds.empty");
                var hint = new TextBlock
                {
                    Text = Loc.T("dxffix.drop_hint"),
                    Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)),
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold
                };
                Canvas.SetLeft(hint, Math.Max(20, cw / 2.0 - 210));
                Canvas.SetTop(hint, ch / 2.0 - 12);
                PreviewCanvas.Children.Add(hint);
                return;
            }

            var (minX, minY, maxX, maxY) = _currentDoc.GetBounds();
            double w = Math.Max(1.0, maxX - minX);
            double h = Math.Max(1.0, maxY - minY);
            string tag = _isFixedState ? $" [{Loc.T("dxffix.tag.fixed")}]" : "";
            BoundsInfoText.Text = Loc.T("cs.x0239", $"{w:0.#}", $"{h:0.#}", Loc.T("dxffix.bounds.ents"), _currentDoc.Entities.Count, tag);

            double baseScale = Math.Min((cw - 60) / w, (ch - 60) / h);
            double scale = baseScale * _zoom;
            double midX = (minX + maxX) / 2.0;
            double midY = (minY + maxY) / 2.0;

            double ToX(double x) => cw / 2.0 + (x - midX) * scale + _panOffset.X;
            double ToY(double y) => ch / 2.0 - (y - midY) * scale + _panOffset.Y;

            // Optional axes
            if (ShowGridCheck?.IsChecked == true)
            {
                var axisBrush = new SolidColorBrush(Color.FromArgb(0x55, 0x64, 0x74, 0x8B));
                double ox = ToX(0), oy = ToY(0);
                PreviewCanvas.Children.Add(new Line { X1 = 0, Y1 = oy, X2 = cw, Y2 = oy, Stroke = axisBrush, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 4 } });
                PreviewCanvas.Children.Add(new Line { X1 = ox, Y1 = 0, X2 = ox, Y2 = ch, Stroke = axisBrush, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 4 } });
            }

            // Draw DXF entities
            foreach (var ent in _currentDoc.Entities)
            {
                var brush = AciToBrush(ent.ColorIndex);
                switch (ent)
                {
                    case DxfLine l:
                        PreviewCanvas.Children.Add(new Line
                        {
                            X1 = ToX(l.X1), Y1 = ToY(l.Y1),
                            X2 = ToX(l.X2), Y2 = ToY(l.Y2),
                            Stroke = brush, StrokeThickness = 1.6
                        });
                        break;

                    case DxfCircle c:
                    {
                        double rPx = Math.Max(1, c.Radius * scale);
                        var el = new Ellipse { Width = rPx * 2, Height = rPx * 2, Stroke = brush, StrokeThickness = 1.6 };
                        Canvas.SetLeft(el, ToX(c.Cx) - rPx);
                        Canvas.SetTop(el, ToY(c.Cy) - rPx);
                        PreviewCanvas.Children.Add(el);
                        break;
                    }

                    case DxfArc a:
                    {
                        var pts = SimpleDxfEngine.SampleArc(a, 32);
                        var pl = new Polyline { Stroke = brush, StrokeThickness = 1.6 };
                        foreach (var p in pts) pl.Points.Add(new Point(ToX(p.X), ToY(p.Y)));
                        PreviewCanvas.Children.Add(pl);
                        break;
                    }

                    case DxfPolyline p when p.Points.Count >= 2:
                    {
                        var pl = new Polyline { Stroke = brush, StrokeThickness = 1.6 };
                        foreach (var pt in p.Points) pl.Points.Add(new Point(ToX(pt.X), ToY(pt.Y)));
                        if (p.IsClosed) pl.Points.Add(new Point(ToX(p.Points[0].X), ToY(p.Points[0].Y)));
                        PreviewCanvas.Children.Add(pl);
                        break;
                    }

                    case DxfText t:
                    {
                        var tb = new TextBlock
                        {
                            Text = t.Text,
                            Foreground = brush,
                            FontSize = Math.Clamp(t.Height * scale, 9, 26)
                        };
                        Canvas.SetLeft(tb, ToX(t.X));
                        Canvas.SetTop(tb, ToY(t.Y) - tb.FontSize);
                        PreviewCanvas.Children.Add(tb);
                        break;
                    }
                }
            }

            // Draw problem markers
            if (ShowMarkersCheck?.IsChecked == true && _currentReport.Issues.Count > 0)
            {
                var redBrush = new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44));
                var orangeBrush = new SolidColorBrush(Color.FromRgb(0xFB, 0x92, 0x3C));
                var yellowBrush = new SolidColorBrush(Color.FromRgb(0xFA, 0xCC, 0x15));
                var grayBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0));

                foreach (var issue in _currentReport.Issues)
                {
                    if (issue.Kind == DxfIssueKind.TextEntity) continue;
                    double px = ToX(issue.X);
                    double py = ToY(issue.Y);
                    if (px < -30 || px > cw + 30 || py < -30 || py > ch + 30) continue;

                    switch (issue.Kind)
                    {
                        case DxfIssueKind.OpenEndpoint:
                        {
                            var ring = new Ellipse { Width = 14, Height = 14, Stroke = redBrush, StrokeThickness = 2.0, Fill = new SolidColorBrush(Color.FromArgb(0x40, 0xEF, 0x44, 0x44)) };
                            Canvas.SetLeft(ring, px - 7);
                            Canvas.SetTop(ring, py - 7);
                            PreviewCanvas.Children.Add(ring);
                            break;
                        }
                        case DxfIssueKind.Intersection:
                        {
                            const double r = 7;
                            PreviewCanvas.Children.Add(new Line { X1 = px - r, Y1 = py - r, X2 = px + r, Y2 = py + r, Stroke = orangeBrush, StrokeThickness = 2.4 });
                            PreviewCanvas.Children.Add(new Line { X1 = px - r, Y1 = py + r, X2 = px + r, Y2 = py - r, Stroke = orangeBrush, StrokeThickness = 2.4 });
                            break;
                        }
                        case DxfIssueKind.Duplicate:
                        {
                            var rect = new Rectangle { Width = 12, Height = 12, Stroke = yellowBrush, StrokeThickness = 2.0, StrokeDashArray = new DoubleCollection { 2, 1 } };
                            Canvas.SetLeft(rect, px - 6);
                            Canvas.SetTop(rect, py - 6);
                            PreviewCanvas.Children.Add(rect);
                            break;
                        }
                        case DxfIssueKind.MicroEntity:
                        {
                            var dot = new Ellipse { Width = 9, Height = 9, Stroke = grayBrush, StrokeThickness = 1.6 };
                            Canvas.SetLeft(dot, px - 4.5);
                            Canvas.SetTop(dot, py - 4.5);
                            PreviewCanvas.Children.Add(dot);
                            break;
                        }
                    }
                }

                // Selected issue target crosshair
                if (_selectedIssue != null)
                {
                    double sx = ToX(_selectedIssue.X);
                    double sy = ToY(_selectedIssue.Y);
                    var cyan = new SolidColorBrush(Color.FromRgb(0x22, 0xD3, 0xEE));
                    var halo = new Ellipse { Width = 28, Height = 28, Stroke = cyan, StrokeThickness = 2.4, StrokeDashArray = new DoubleCollection { 3, 2 } };
                    Canvas.SetLeft(halo, sx - 14);
                    Canvas.SetTop(halo, sy - 14);
                    PreviewCanvas.Children.Add(halo);
                    PreviewCanvas.Children.Add(new Line { X1 = sx - 20, Y1 = sy, X2 = sx + 20, Y2 = sy, Stroke = cyan, StrokeThickness = 1.2 });
                    PreviewCanvas.Children.Add(new Line { X1 = sx, Y1 = sy - 20, X2 = sx, Y2 = sy + 20, Stroke = cyan, StrokeThickness = 1.2 });
                }
            }
        }

        private void Canvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            double factor = e.Delta > 0 ? 1.18 : 1.0 / 1.18;
            _zoom = Math.Clamp(_zoom * factor, 0.1, 80.0);
            RenderDxf();
        }

        private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed || e.MiddleButton == MouseButtonState.Pressed)
            {
                _isDragging = true;
                _lastDragPoint = e.GetPosition(CanvasContainer);
                CanvasContainer.CaptureMouse();
            }
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;
            var cur = e.GetPosition(CanvasContainer);
            _panOffset = new Point(_panOffset.X + (cur.X - _lastDragPoint.X), _panOffset.Y + (cur.Y - _lastDragPoint.Y));
            _lastDragPoint = cur;
            RenderDxf();
        }

        private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                CanvasContainer.ReleaseMouseCapture();
            }
        }
    }
}
