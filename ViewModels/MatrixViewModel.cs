using System.Collections.ObjectModel;
using System.Windows.Input;
using DdoLauncher.Models;
using DdoLauncher.Services;
using DdoLauncher.Views;

namespace DdoLauncher.ViewModels;

public class MatrixViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private AccountModel? _selectedAccount;

    public ObservableCollection<AccountModel> Accounts { get; } = new();

    public AccountModel? SelectedAccount
    {
        get => _selectedAccount;
        set
        {
            if (SetProperty(ref _selectedAccount, value))
            {
                OnPropertyChanged(nameof(SelectedAccountCharacters));
                OnPropertyChanged(nameof(HasSelectedAccount));
                OnPropertyChanged(nameof(HasSelectedAccountCharacters));
            }
        }
    }

    public bool HasAccounts => Accounts.Count > 0;
    public bool HasSelectedAccount => SelectedAccount != null;
    public bool HasSelectedAccountCharacters => SelectedAccountCharacters?.Count > 0;
    public List<CharacterInfo>? SelectedAccountCharacters => SelectedAccount?.Characters;

    public string AccountCount => $"{Accounts.Count} account(s)";

    public ICommand AddAccountCommand { get; }
    public ICommand EditAccountCommand { get; }
    public ICommand DeleteAccountCommand { get; }
    public ICommand CloneAccountCommand { get; }
    public ICommand QuickLaunchCommand { get; }

    public MatrixViewModel()
    {
        _main = null!;
        AddAccountCommand = new RelayCommand(_ => AddAccount());
        EditAccountCommand = new RelayCommand(_ => EditAccount());
        DeleteAccountCommand = new RelayCommand(_ => DeleteSelected());
        CloneAccountCommand = new RelayCommand(_ => CloneSelected());
        QuickLaunchCommand = new AsyncRelayCommand(_ => QuickLaunchAsync());
    }

    public MatrixViewModel(MainViewModel main) : this()
    {
        _main = main;
        Refresh();
    }

    public void Refresh()
    {
        Accounts.Clear();
        foreach (var a in _main.Config.Settings.Accounts)
            Accounts.Add(a);
        OnPropertyChanged(nameof(HasAccounts));
        OnPropertyChanged(nameof(AccountCount));
    }

    private void AddAccount()
    {
        var win = Application.Current.MainWindow;
        var dlg = new AccountEditorWindow(win);
        if (dlg.ShowDialog() == true && dlg.Result != null)
        {
            dlg.Result.Id = Guid.NewGuid().ToString("N")[..8];
            _main.Config.AddAccount(dlg.Result);
            Refresh();
        }
    }

    private void EditAccount()
    {
        if (SelectedAccount == null) return;
        var win = Application.Current.MainWindow;
        var dlg = new AccountEditorWindow(win, SelectedAccount);
        if (dlg.ShowDialog() == true && dlg.Result != null)
        {
            SelectedAccount.Label = dlg.Result.Label;
            SelectedAccount.Username = dlg.Result.Username;
            SelectedAccount.Password = dlg.Result.Password;
            SelectedAccount.DisplayName = dlg.Result.DisplayName;
            SelectedAccount.SubscriptionName = dlg.Result.SubscriptionName;
            SelectedAccount.ServerName = dlg.Result.ServerName;
            SelectedAccount.PrefsPath = dlg.Result.PrefsPath;
            SelectedAccount.Characters = dlg.Result.Characters;
            _main.Config.Save();
            Refresh();
        }
    }

    private void DeleteSelected()
    {
        if (SelectedAccount == null) return;
        var result = MessageBox.Show(
            $"Delete account '{SelectedAccount.Label}'? It will also be removed from any groups.",
            "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            _main.Config.DeleteAccount(SelectedAccount.Id);
            Refresh();
        }
    }

    private void CloneSelected()
    {
        if (SelectedAccount == null) return;
        var clone = SelectedAccount.Clone();
        clone.Id = Guid.NewGuid().ToString("N")[..8];
        clone.Label = SelectedAccount.Label + " (Copy)";
        _main.Config.AddAccount(clone);
        Refresh();
    }

    private async Task QuickLaunchAsync()
    {
        if (SelectedAccount == null) return;
        string prefs = SelectedAccount.PrefsPath;
        if (string.IsNullOrWhiteSpace(prefs))
            prefs = _main.Config.Settings.MasterPrefsPath;
        string server = SelectedAccount.ServerName;
        if (string.IsNullOrWhiteSpace(server))
            server = "Shadowdale [US]";
        await _main.Launcher.LaunchDdoDirectAsync(SelectedAccount, "", server, prefs);
    }
}
