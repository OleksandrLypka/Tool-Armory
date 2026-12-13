using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace ToolArmory
{
    public partial class CatalogEditorDialog : Window
    {
        private readonly string _catalogKey;
        private readonly ObservableCollection<CatalogEntry> _items = new();
        private UndoRedoController _undo;

        public CatalogEditorDialog(string catalogKey, Window owner = null)
        {
            InitializeComponent();
            Owner = owner;
            _catalogKey = catalogKey;

            if (EditableCatalogStore.Schemas.TryGetValue(catalogKey, out var schema))
            {
                string titleLabel = Loc.T(schema.TitleKey).TrimEnd(':');
                HeaderText.Text = $"{Loc.T("cat.win.title")}: {titleLabel}";

                ConfigureColumn(Val1Col, schema.Value1Header);
                ConfigureColumn(Val2Col, schema.Value2Header);
                ConfigureColumn(Val3Col, schema.Value3Header);
                ConfigureColumn(TextCol, schema.TextHeader);
            }
            else
            {
                HeaderText.Text = Loc.T("cat.win.title");
            }

            foreach (var it in EditableCatalogStore.GetItems(catalogKey))
                _items.Add(it);

            ItemsGrid.ItemsSource = _items;
            ItemsGrid.CellEditEnding += (_, _) => Dispatcher.BeginInvoke(new Action(() => _undo?.Record()));
            _undo = UndoRedoManager.Attach(this, CaptureSnapshot, RestoreSnapshot);
        }

        private string CaptureSnapshot() => JsonSerializer.Serialize(_items.ToList());

        private void RestoreSnapshot(string json)
        {
            var restored = JsonSerializer.Deserialize<List<CatalogEntry>>(json);
            if (restored == null) return;
            _items.Clear();
            foreach (var it in restored) _items.Add(it);
        }

        private static void ConfigureColumn(DataGridColumn col, string header)
        {
            if (string.IsNullOrWhiteSpace(header))
            {
                col.Visibility = Visibility.Collapsed;
            }
            else
            {
                col.Visibility = Visibility.Visible;
                col.Header = header;
            }
        }

        public static bool Edit(string catalogKey, Window owner)
        {
            var dlg = new CatalogEditorDialog(catalogKey, owner);
            return dlg.ShowDialog() == true;
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var sample = _items.LastOrDefault();
            var entry = new CatalogEntry
            {
                Name = Loc.T("cat.new_item"),
                Value1 = sample?.Value1 ?? 1.0,
                Value2 = sample?.Value2 ?? 0,
                Value3 = sample?.Value3 ?? 0
            };
            _items.Add(entry);
            ItemsGrid.SelectedItem = entry;
            ItemsGrid.ScrollIntoView(entry);
            _undo?.Record();
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (ItemsGrid.SelectedItem is not CatalogEntry entry) return;
            _items.Remove(entry);
            _undo?.Record();
        }

        private void MoveUp_Click(object sender, RoutedEventArgs e)
        {
            int idx = ItemsGrid.SelectedIndex;
            if (idx <= 0) return;
            _items.Move(idx, idx - 1);
            ItemsGrid.SelectedIndex = idx - 1;
            _undo?.Record();
        }

        private void MoveDown_Click(object sender, RoutedEventArgs e)
        {
            int idx = ItemsGrid.SelectedIndex;
            if (idx < 0 || idx >= _items.Count - 1) return;
            _items.Move(idx, idx + 1);
            ItemsGrid.SelectedIndex = idx + 1;
            _undo?.Record();
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, Loc.T("cat.reset.confirm"), Title,
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            var defs = EditableCatalogStore.ResetToDefaults(_catalogKey);
            _items.Clear();
            foreach (var it in defs) _items.Add(it);
            _undo?.Record();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ItemsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
                ItemsGrid.CommitEdit(DataGridEditingUnit.Row, true);
            }
            catch { }

            if (_items.Count == 0 || !_items.Any(x => !string.IsNullOrWhiteSpace(x.Name)))
            {
                MessageBox.Show(this, Loc.T("cat.err.empty"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            EditableCatalogStore.SaveItems(_catalogKey, _items);
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
