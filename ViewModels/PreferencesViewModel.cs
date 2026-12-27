using System.Windows.Input;
using DdoLauncher.Models;

namespace DdoLauncher.ViewModels;

public class PreferencesViewModel : ViewModelBase
{
    private readonly MainViewModel _main;

    public string GameDirectory
    {
        get => _main.Config.Settings.GameDirectory;
        set
        {
            _main.Config.Settings.GameDirectory = value;
            _main.Config.Save();
            OnPropertyChanged();
        }
    }

    public string ClientExe
    {
        get => _main.Config.Settings.ClientExe;
        set
        {
            _main.Config.Settings.ClientExe = value;
            _main.Config.Save();
            OnPropertyChanged();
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
        }
    }

    public string SlavePrefsPath
    {
        get => _main.Config.Settings.SlavePrefsPath;
        set
        {
            _main.Config.Settings.SlavePrefsPath = value;
            _main.Config.Save();
            OnPropertyChanged();
        }
    }

    public int MasterMonitor
    {
        get => _main.Config.Settings.MasterMonitor;
        set
        {
            _main.Config.Settings.MasterMonitor = value;
            _main.Config.Save();
            OnPropertyChanged();
        }
    }

    public int SlaveMonitor
    {
        get => _main.Config.Settings.SlaveMonitor;
        set
        {
            _main.Config.Settings.SlaveMonitor = value;
            _main.Config.Save();
            OnPropertyChanged();
        }
    }

    public int MarginPixels
    {
        get => _main.Config.Settings.MarginPixels;
        set
        {
            _main.Config.Settings.MarginPixels = value;
            _main.Config.Save();
            OnPropertyChanged();
        }
    }

    public int DefaultLaunchDelay
    {
        get => _main.Config.Settings.DefaultLaunchDelay;
        set
        {
            _main.Config.Settings.DefaultLaunchDelay = value;
            _main.Config.Save();
            OnPropertyChanged();
        }
    }

    public ICommand BrowseGameDirCommand { get; }
    public ICommand BrowseMasterPrefsCommand { get; }
    public ICommand BrowseSlavePrefsCommand { get; }
    public ICommand SaveCommand { get; }

    public PreferencesViewModel()
    {
        _main = null!;
        BrowseGameDirCommand = new RelayCommand(_ => BrowseGameDir());
        BrowseMasterPrefsCommand = new RelayCommand(_ => BrowseMasterPrefs());
        BrowseSlavePrefsCommand = new RelayCommand(_ => BrowseSlavePrefs());
        SaveCommand = new RelayCommand(_ => Save());
    }

    public PreferencesViewModel(MainViewModel main) : this()
    {
        _main = main;
    }

    private void BrowseGameDir()
    {
        try
        {
            using var dlg = new System.Windows.Forms.FolderBrowserDialog();
            dlg.Description = "Select DDO game directory";
            if (!string.IsNullOrWhiteSpace(GameDirectory))
                dlg.SelectedPath = GameDirectory;
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                GameDirectory = dlg.SelectedPath;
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

    private void BrowseSlavePrefs()
    {
        try
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "INI files|*.ini|All files|*.*",
                Title = "Select slave preferences.ini",
                FileName = SlavePrefsPath
            };
            if (dlg.ShowDialog() == true)
                SlavePrefsPath = dlg.FileName;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Browse failed: {ex.Message}", "Error",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private void Save()
    {
        _main.Config.Save();
    }
}
