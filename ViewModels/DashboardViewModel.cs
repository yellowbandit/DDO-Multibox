using System.Windows.Input;
using DdoLauncher.Models;

namespace DdoLauncher.ViewModels;

public class DashboardViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private bool _hasSetup;
    private bool _showWizard = true;

    public bool HasSetup
    {
        get => _hasSetup;
        set => SetProperty(ref _hasSetup, value);
    }

    public bool ShowWizard
    {
        get => _showWizard;
        set => SetProperty(ref _showWizard, value);
    }

    public bool ShowDashboard => !ShowWizard;

    public int InstanceCount => _main.InstanceCount;
    public string StatusText => _main.StatusText;

    public ICommand SetGameDirCommand { get; }
    public ICommand SetMasterPrefsCommand { get; }
    public ICommand QuickLaunchCommand { get; }
    public ICommand OpenTeamsCommand { get; }
    public ICommand GoToTeamsCommand { get; }

    public string GameDirectory
    {
        get => _main.Config.Settings.GameDirectory;
        set
        {
            _main.Config.Settings.GameDirectory = value;
            _main.Config.Save();
            OnPropertyChanged();
            CheckSetup();
        }
    }

    public string MasterPrefsPath
    {
        get => _main.Config.Settings.MasterPrefsPath;
        set
        {
            _main.Config.Settings.MasterPrefsPath = value;
            _main.Config.Save();
            OnPropertyChanged();
            CheckSetup();
        }
    }

    public DashboardViewModel()
    {
        _main = null!;
        SetGameDirCommand = new RelayCommand(_ => BrowseGameDir());
        SetMasterPrefsCommand = new RelayCommand(_ => BrowseMasterPrefs());
        QuickLaunchCommand = new RelayCommand(_ => { });
        OpenTeamsCommand = new RelayCommand(_ => _main.NavigateTo(typeof(Views.MatrixView)));
        GoToTeamsCommand = new RelayCommand(_ => _main.NavigateTo(typeof(Views.TeamsView)));
    }

    public DashboardViewModel(MainViewModel main) : this()
    {
        _main = main;
        CheckSetup();
    }

    private void BrowseGameDir()
    {
        try
        {
            var dlg = new Microsoft.Win32.OpenFolderDialog
            {
                Title = "Select DDO game directory",
                InitialDirectory = GameDirectory
            };
            if (dlg.ShowDialog() == true)
                GameDirectory = dlg.FolderName;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Browse failed: {ex.Message}", "Error",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private void BrowseMasterPrefs()
    {
        try
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "INI files|*.ini|All files|*.*",
                Title = "Select master preferences.ini",
                FileName = MasterPrefsPath
            };
            if (dlg.ShowDialog() == true)
                MasterPrefsPath = dlg.FileName;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Browse failed: {ex.Message}", "Error",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    public void CheckSetup()
    {
        HasSetup = !string.IsNullOrWhiteSpace(_main.Config.Settings.GameDirectory)
                && !string.IsNullOrWhiteSpace(_main.Config.Settings.MasterPrefsPath);
        ShowWizard = !HasSetup && _main.Config.Settings.Accounts.Count == 0;
        OnPropertyChanged(nameof(ShowDashboard));
    }
}
