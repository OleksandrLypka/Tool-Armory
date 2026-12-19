using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class DxfStudioWindow : Window
    {
        private DxfDocument _currentDoc = new();
        private double _zoom = 1.0;
        private Point _panOffset = new Point(0, 0);
        private bool _isDragging = false;
        private Point _lastDragPoint;
        private bool _isLoaded = false;

        public DxfStudioWindow()
        {
            InitializeComponent();
            LoadSample(0);
            Loaded += (_, _) =>
            {
                _isLoaded = true;
                ExecuteCurrentCode();
            };
            CanvasContainer.SizeChanged += (_, _) => RenderDxf();
        }

        private void SampleCombo_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded) return;
            LoadSample(SampleCombo.SelectedIndex);
            ExecuteCurrentCode();
        }

        private void LoadSample(int idx)
        {
            CodeBox.Text = idx switch
            {
                0 =>
Loc.T("cs.x0218"),

                1 =>
Loc.T("cs.x0220"),

                _ =>
Loc.T("cs.x0219")
            };
        }

        private void CopyPrompt_Click(object sender, RoutedEventArgs e)
        {
            string prompt =
                Loc.T("cs.x0686") +
                Loc.T("cs.x0398");
            Clipboard.SetText(prompt);
            StatusText.Text = Loc.T("cs.x1491");
        }

        private void CodeBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F5)
            {
                e.Handled = true;
                ExecuteCurrentCode();
            }
        }

        private void RunCode_Click(object sender, RoutedEventArgs e) => ExecuteCurrentCode();

        private void PasteAndRun_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    CodeBox.Text = Clipboard.GetText();
                    ExecuteCurrentCode();
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = "❌ " + ex.Message;
            }
        }

        private void ExecuteCurrentCode()
        {
            var res = EzdxfCodeInterpreter.Execute(CodeBox.Text);
            _currentDoc = res.Document;
            _zoom = 1.0;
            _panOffset = new Point(0, 0);

            if (!res.Success)
            {
                StatusText.Text = Loc.T("cs.x1483", res.Error);
                StatusText.Foreground = Brushes.DarkRed;
            }
            else if (_currentDoc.Entities.Count == 0)
            {
                StatusText.Text = Loc.T("cs.x1433");
                StatusText.Foreground = Brushes.DarkOrange;
            }
            else
            {
                StatusText.Text = Loc.T("cs.x1457", _currentDoc.Entities.Count);
                StatusText.Foreground = new SolidColorBrush(Color.FromRgb(0x15, 0x80, 0x3D));
            }

            RenderDxf();
        }

        private void SaveDxf_Click(object sender, RoutedEventArgs e)
        {
            if (_currentDoc.Entities.Count == 0)
            {
                ExecuteCurrentCode();
                if (_currentDoc.Entities.Count == 0)
                {
                    MessageBox.Show(this, Loc.T("cs.x0717"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            var saved = SettingsStore.Load();
            var dlg = new SaveFileDialog
            {
                Filter = "AutoCAD DXF (*.dxf)|*.dxf",
                DefaultExt = ".dxf",
                FileName = "Figure.dxf"
            };
            if (!string.IsNullOrWhiteSpace(saved.DxfStudioLastSaveFolder) && Directory.Exists(saved.DxfStudioLastSaveFolder))
                dlg.InitialDirectory = saved.DxfStudioLastSaveFolder;

            if (dlg.ShowDialog(this) != true) return;
            try
            {
                SimpleDxfEngine.WriteDxf(dlg.FileName, _currentDoc);
                SettingsStore.Update(s => s.DxfStudioLastSaveFolder = System.IO.Path.GetDirectoryName(dlg.FileName) ?? "");
                StatusText.Text = Loc.T("cs.x1486", dlg.FileName);
                StatusText.Foreground = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenDxfPreview_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "AutoCAD DXF (*.dxf)|*.dxf" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                _currentDoc = SimpleDxfEngine.ReadDxf(dlg.FileName);
                _zoom = 1.0;
                _panOffset = new Point(0, 0);
                StatusText.Text = Loc.T("cs.x1488", System.IO.Path.GetFileName(dlg.FileName), _currentDoc.Entities.Count);
                RenderDxf();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenInFixer_Click(object sender, RoutedEventArgs e)
        {
            if (_currentDoc.Entities.Count == 0)
                ExecuteCurrentCode();
            if (_currentDoc.Entities.Count == 0)
            {
                MessageBox.Show(this, Loc.T("dxffix.err.nodxf"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            WindowManager.ShowOrReplace(() => new DxfFixerWindow(_currentDoc, "AI_DXF_Studio.dxf"));
        }

        private void FitView_Click(object sender, RoutedEventArgs e)
        {
            _zoom = 1.0;
            _panOffset = new Point(0, 0);
            RenderDxf();
        }

        private void RedrawOption_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoaded) RenderDxf();
        }

        private static Brush AciToBrush(int aci) => aci switch
        {
            1 => new SolidColorBrush(Color.FromRgb(0xF8, 0x71, 0x71)), // Red
            2 => new SolidColorBrush(Color.FromRgb(0xFA, 0xCC, 0x15)), // Yellow
            3 => new SolidColorBrush(Color.FromRgb(0x4A, 0xDE, 0x80)), // Green
            4 => new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8)), // Cyan
            5 => new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA)), // Blue
            6 => new SolidColorBrush(Color.FromRgb(0xE8, 0x79, 0xF9)), // Magenta
            _ => new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC))  // White
        };

        private void RenderDxf()
        {
            PreviewCanvas.Children.Clear();
            double cw = CanvasContainer.ActualWidth;
            double ch = CanvasContainer.ActualHeight;
            if (cw < 60 || ch < 60) return;

            var (minX, minY, maxX, maxY) = _currentDoc.GetBounds();
            double w = Math.Max(1.0, maxX - minX);
            double h = Math.Max(1.0, maxY - minY);
            BoundsInfoText.Text = Loc.T("cs.x0439", $"{w:0.#}", $"{h:0.#}", _currentDoc.Entities.Count);

            double baseScale = Math.Min((cw - 60) / w, (ch - 60) / h);
            double scale = baseScale * _zoom;
            double midX = (minX + maxX) / 2.0;
            double midY = (minY + maxY) / 2.0;

            double ToX(double x) => cw / 2.0 + (x - midX) * scale + _panOffset.X;
            double ToY(double y) => ch / 2.0 - (y - midY) * scale + _panOffset.Y;

            // Optional CAD grid + axes
            if (ShowGridCheck?.IsChecked == true)
            {
                var axisBrush = new SolidColorBrush(Color.FromArgb(0x55, 0x64, 0x74, 0x8B));
                double ox = ToX(0), oy = ToY(0);
                PreviewCanvas.Children.Add(new Line { X1 = 0, Y1 = oy, X2 = cw, Y2 = oy, Stroke = axisBrush, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 4 } });
                PreviewCanvas.Children.Add(new Line { X1 = ox, Y1 = 0, X2 = ox, Y2 = ch, Stroke = axisBrush, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 4 } });
            }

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
                            FontSize = Math.Clamp(t.Height * scale, 9, 28)
                        };
                        Canvas.SetLeft(tb, ToX(t.X));
                        Canvas.SetTop(tb, ToY(t.Y) - tb.FontSize);
                        PreviewCanvas.Children.Add(tb);
                        break;
                    }
                }
            }
        }

        private void Canvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            _zoom = Math.Clamp(_zoom * (e.Delta > 0 ? 1.15 : 0.85), 0.15, 15.0);
            RenderDxf();
        }

        private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed || e.MiddleButton == MouseButtonState.Pressed)
            {
                _isDragging = true;
                _lastDragPoint = e.GetPosition(CanvasContainer);
                CanvasContainer.CaptureMouse();
                CanvasContainer.Cursor = Cursors.SizeAll;
            }
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isDragging)
            {
                var cur = e.GetPosition(CanvasContainer);
                _panOffset.X += cur.X - _lastDragPoint.X;
                _panOffset.Y += cur.Y - _lastDragPoint.Y;
                _lastDragPoint = cur;
                RenderDxf();
            }
        }

        private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                CanvasContainer.ReleaseMouseCapture();
                CanvasContainer.Cursor = Cursors.Hand;
            }
        }
    }
}
