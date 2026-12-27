using System.Collections.ObjectModel;
using System.Windows;
using DdoLauncher.Models;

namespace DdoLauncher.Views;

public partial class AccountEditorWindow : Window
{
    private readonly ObservableCollection<CharacterInfo> _chars = new();
    private bool _isEditing;

    public AccountModel? Result { get; private set; }

    public AccountEditorWindow(Window owner, AccountModel? account = null)
    {
        InitializeComponent();
        Owner = owner;
        CharactersList.ItemsSource = _chars;

        if (account != null)
        {
            Title = "Edit Account";
            LabelBox.Text = account.Label;
            UsernameBox.Text = account.Username;
            PasswordBox.Password = account.Password;
            DisplayNameBox.Text = account.DisplayName;
            SubscriptionBox.Text = account.SubscriptionName;
            ServerBox.Text = account.ServerName;
            PrefsPathBox.Text = account.PrefsPath;
            foreach (var c in account.Characters)
                _chars.Add(new CharacterInfo
                {
                    Name = c.Name,
                    Race = c.Race,
                    Classes = c.Classes,
                    TotalLevel = c.TotalLevel
                });
        }
        else
        {
            Title = "Add Account";
        }
    }

    private void BrowsePrefs_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "INI files|*.ini|All files|*.*",
            Title = "Select preferences.ini"
        };
        if (dlg.ShowDialog() == true)
            PrefsPathBox.Text = dlg.FileName;
    }

    private void CharactersList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        bool has = CharactersList.SelectedItem != null;
        EditCharButton.IsEnabled = has;
        DeleteCharButton.IsEnabled = has;
    }

    private void AddChar_Click(object sender, RoutedEventArgs e)
    {
        _isEditing = false;
        CharNameBox.Text = "";
        CharRaceBox.Text = "";
        CharClassesBox.Text = "";
        CharLevelBox.Text = "";
        CharEditor.Visibility = Visibility.Visible;
        CharNameBox.Focus();
    }

    private void EditChar_Click(object sender, RoutedEventArgs e)
    {
        if (CharactersList.SelectedItem is not CharacterInfo ci) return;
        _isEditing = true;
        CharNameBox.Text = ci.Name;
        CharRaceBox.Text = ci.Race;
        CharClassesBox.Text = ci.Classes;
        CharLevelBox.Text = ci.TotalLevel.ToString();
        CharEditor.Visibility = Visibility.Visible;
        CharNameBox.Focus();
    }

    private void DeleteChar_Click(object sender, RoutedEventArgs e)
    {
        if (CharactersList.SelectedItem is CharacterInfo ci)
            _chars.Remove(ci);
    }

    private void CancelCharEdit_Click(object sender, RoutedEventArgs e)
    {
        CharEditor.Visibility = Visibility.Collapsed;
    }

    private void SaveChar_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CharNameBox.Text)) return;

        int.TryParse(CharLevelBox.Text, out int level);

        if (_isEditing && CharactersList.SelectedItem is CharacterInfo existing)
        {
            existing.Name = CharNameBox.Text.Trim();
            existing.Race = CharRaceBox.Text.Trim();
            existing.Classes = CharClassesBox.Text.Trim();
            existing.TotalLevel = level;
        }
        else
        {
            _chars.Add(new CharacterInfo
            {
                Name = CharNameBox.Text.Trim(),
                Race = CharRaceBox.Text.Trim(),
                Classes = CharClassesBox.Text.Trim(),
                TotalLevel = level
            });
        }

        CharEditor.Visibility = Visibility.Collapsed;
        CharactersList.SelectedItem = null;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(LabelBox.Text))
        {
            MessageBox.Show(this, "Label is required.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(UsernameBox.Text))
        {
            MessageBox.Show(this, "Username is required.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Result = new AccountModel
        {
            Id = "",
            Label = LabelBox.Text.Trim(),
            Username = UsernameBox.Text.Trim(),
            Password = PasswordBox.Password,
            DisplayName = string.IsNullOrWhiteSpace(DisplayNameBox.Text)
                ? UsernameBox.Text.Trim()
                : DisplayNameBox.Text.Trim(),
            SubscriptionName = SubscriptionBox.Text.Trim(),
            ServerName = ServerBox.Text,
            PrefsPath = PrefsPathBox.Text.Trim(),
            Characters = _chars.ToList()
        };
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
