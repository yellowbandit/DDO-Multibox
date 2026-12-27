using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using DdoLauncher.Models;
using DdoLauncher.Services;

namespace DdoLauncher.Views;

public partial class TeamEditorWindow : Window
{
    private readonly ConfigService _config;
    private readonly LaunchGroup _group;
    private readonly ObservableCollection<GroupSlot> _slots = new();

    public ObservableCollection<AccountModel> Accounts { get; } = new();

    public TeamEditorWindow(Window owner, ConfigService config, LaunchGroup group)
    {
        InitializeComponent();
        Owner = owner;
        _config = config;
        _group = group;

        TeamNameBox.Text = group.Name;
        foreach (var a in config.Settings.Accounts)
            Accounts.Add(a);
        foreach (var slot in group.Slots)
        {
            var s = new GroupSlot
            {
                AccountId = slot.AccountId,
                CharacterName = slot.CharacterName,
                IsMaster = slot.IsMaster,
                OverridePrefsPath = slot.OverridePrefsPath,
                ServerName = slot.ServerName
            };
            if (!string.IsNullOrWhiteSpace(s.AccountId))
            {
                var acc = Accounts.FirstOrDefault(a => a.Id == s.AccountId);
                if (acc != null)
                {
                    if (string.IsNullOrWhiteSpace(s.ServerName))
                        s.ServerName = acc.ServerName;
                    if (string.IsNullOrWhiteSpace(s.OverridePrefsPath))
                        s.OverridePrefsPath = acc.PrefsPath;
                }
            }
            _slots.Add(s);
        }

        SlotsGrid.ItemsSource = _slots;
        SlotsGrid.LoadingRow += SlotsGrid_LoadingRow;
    }

    private void AddSlot_Click(object sender, RoutedEventArgs e)
    {
        _slots.Add(new GroupSlot());
    }

    private void RemoveSlot_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is GroupSlot slot)
            _slots.Remove(slot);
    }

    private void AccountCombo_DropDownClosed(object sender, System.EventArgs e)
    {
        if (sender is ComboBox cb && cb.DataContext is GroupSlot slot && cb.SelectedValue is string id)
        {
            slot.AccountId = id;
            var account = Accounts.FirstOrDefault(a => a.Id == id);
            if (account != null)
            {
                if (string.IsNullOrWhiteSpace(slot.ServerName))
                    slot.ServerName = account.ServerName;
                if (string.IsNullOrWhiteSpace(slot.OverridePrefsPath))
                    slot.OverridePrefsPath = account.PrefsPath;
            }
            UpdateCharacterComboSource(cb);
        }
    }

    private void CharacterCombo_DropDownOpened(object sender, System.EventArgs e)
    {
        SetCharacterComboItems(sender as ComboBox);
    }

    private void SlotsGrid_LoadingRow(object? sender, DataGridRowEventArgs e)
    {
        e.Row.Loaded += OnRowLoaded;
    }

    private void OnRowLoaded(object? sender, RoutedEventArgs e)
    {
        if (sender is not DataGridRow row) return;
        row.Loaded -= OnRowLoaded;
        PopulateRowCharacterCombo(row);
    }

    private void PopulateRowCharacterCombo(DataGridRow row)
    {
        if (row.DataContext is not GroupSlot slot) return;
        var combo = FindCharacterComboInRow(row);
        if (combo == null) return;
        var account = Accounts.FirstOrDefault(a => a.Id == slot.AccountId);
        combo.ItemsSource = account?.Characters;
    }

    private void UpdateCharacterComboSource(ComboBox accountCombo)
    {
        var cell = FindVisualParent<DataGridCell>(accountCombo);
        if (cell == null) return;
        var row = FindVisualParent<DataGridRow>(cell);
        if (row == null) return;
        PopulateRowCharacterCombo(row);
    }

    private void SetCharacterComboItems(ComboBox? combo)
    {
        if (combo == null || combo.DataContext is not GroupSlot slot) return;
        var account = Accounts.FirstOrDefault(a => a.Id == slot.AccountId);
        combo.ItemsSource = account?.Characters;
    }

    private static ComboBox? FindCharacterComboInRow(DataGridRow row)
    {
        var presenter = FindVisualChild<DataGridCellsPresenter>(row);
        if (presenter == null) return null;
        var charCell = presenter.ItemContainerGenerator.ContainerFromIndex(1) as DataGridCell;
        if (charCell == null) return null;
        return FindVisualChild<ComboBox>(charCell);
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T found) return found;
            var result = FindVisualChild<T>(child);
            if (result != null) return result;
        }
        return null;
    }

    private static T? FindVisualParent<T>(DependencyObject? child) where T : DependencyObject
    {
        while (child != null)
        {
            child = VisualTreeHelper.GetParent(child);
            if (child is T found) return found;
        }
        return null;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        // Force DataGrid to commit any pending ComboBox edits
        SlotsGrid.CommitEdit(DataGridEditingUnit.Row, true);

        if (string.IsNullOrWhiteSpace(TeamNameBox.Text))
        {
            MessageBox.Show(this, "Team name is required.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!_slots.Any(s => s.IsMaster))
        {
            MessageBox.Show(this, "At least one account must be marked as Master.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_slots.Any(s => string.IsNullOrWhiteSpace(s.CharacterName)))
        {
            MessageBox.Show(this, "Each slot needs a character selected.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _group.Name = TeamNameBox.Text.Trim();
        _group.Slots.Clear();
        foreach (var slot in _slots)
            _group.Slots.Add(slot);

        _config.Save();
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
