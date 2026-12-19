using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ToolArmory
{
    public partial class ShortcutsWindow : Window
    {
        public ShortcutsWindow(Window owner = null)
        {
            InitializeComponent();
            if (owner != null && owner != this && owner.IsLoaded)
                Owner = owner;
            else
                WindowStartupLocation = WindowStartupLocation.CenterScreen;

            BuildGroups();
            PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape || e.Key == Key.F1)
                {
                    Close();
                    e.Handled = true;
                }
            };
        }

        public static void OpenOrFocus(Window owner = null)
        {
            var existing = Application.Current?.Windows.OfType<ShortcutsWindow>().FirstOrDefault();
            if (existing != null)
            {
                existing.Activate();
                return;
            }
            var win = new ShortcutsWindow(owner);
            win.Show();
        }

        private void BuildGroups()
        {
            GroupsPanel.Children.Clear();

            AddGroup(Loc.T("hk.grp.global"), new[]
            {
                ("F1", Loc.T("hk.d.f1")),
                ("Ctrl + Z", Loc.T("hk.d.undo")),
                ("Ctrl + Y  /  Ctrl + Shift + Z", Loc.T("hk.d.redo")),
                ("Ctrl + F", Loc.T("hk.d.find")),
                ("Alt + Home", Loc.T("hk.d.home")),
                ("Ctrl + C", Loc.T("hk.d.copy")),
                ("2200-750 + Enter/Tab", Loc.T("hk.d.inline_math")),
                ("Ctrl + Shift + L  /  Pause", Loc.T("hk.d.layout_fix"))
            });

            AddGroup(Loc.T("hk.grp.wardrobe"), new[]
            {
                (Loc.T("hk.k.lmb_drag"), Loc.T("hk.d.ward_drag")),
                ("Shift + " + Loc.T("hk.k.drag"), Loc.T("hk.d.ward_snap")),
                (Loc.T("hk.k.rmb"), Loc.T("hk.d.ward_del"))
            });

            AddGroup(Loc.T("hk.grp.cal_proj"), new[]
            {
                ("Ctrl + " + Loc.T("hk.k.click"), Loc.T("hk.d.cal_multi")),
                ("Shift + " + Loc.T("hk.k.click"), Loc.T("hk.d.cal_range")),
                ("Enter", Loc.T("hk.d.proj_enter"))
            });

            AddGroup(Loc.T("hk.grp.graphics"), new[]
            {
                ("F5", Loc.T("hk.d.dxf_run")),
                (Loc.T("hk.k.wheel_drag"), Loc.T("hk.d.zoom_pan")),
                ("+  /  -  /  0  /  1  /  Esc", Loc.T("hk.d.img_prev"))
            });
        }

        private void AddGroup(string title, (string Keys, string Desc)[] rows)
        {
            var hdr = new TextBlock
            {
                Text = title,
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, GroupsPanel.Children.Count == 0 ? 0 : 12, 0, 5)
            };
            hdr.SetResourceReference(TextBlock.ForegroundProperty, "TaAccentText");
            GroupsPanel.Children.Add(hdr);

            foreach (var (keys, desc) in rows)
            {
                var grid = new Grid { Margin = new Thickness(0, 2, 0, 3) };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(195) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var keyBadge = new Border
                {
                    CornerRadius = new CornerRadius(4),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(7, 2, 7, 2),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center
                };
                keyBadge.SetResourceReference(Border.BackgroundProperty, "TaSurfaceAlt");
                keyBadge.SetResourceReference(Border.BorderBrushProperty, "TaBorder");

                var keyText = new TextBlock
                {
                    Text = keys,
                    FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold
                };
                keyText.SetResourceReference(TextBlock.ForegroundProperty, "TaText");
                keyBadge.Child = keyText;
                Grid.SetColumn(keyBadge, 0);
                grid.Children.Add(keyBadge);

                var descText = new TextBlock
                {
                    Text = desc,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                };
                descText.SetResourceReference(TextBlock.ForegroundProperty, "TaText");
                Grid.SetColumn(descText, 2);
                grid.Children.Add(descText);

                GroupsPanel.Children.Add(grid);
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
