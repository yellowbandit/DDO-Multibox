using System.Collections.ObjectModel;
using System.Windows.Input;
using DdoLauncher.Models;
using DdoLauncher.Services;

namespace DdoLauncher.ViewModels;

public class NavItem
{
    public string Label { get; set; } = "";
    public string Icon { get; set; } = "";
    public Type PageType { get; set; } = null!;
    public bool IsSelected { get; set; }
}

public class MainViewModel : ViewModelBase
{
    private readonly ConfigService _config;
    private readonly DdoLaunchService _launcher;
    private readonly WindowManagerService _winMgr;
    private readonly DdoAuthService _auth;

    private object? _currentPage;
    private NavItem? _selectedNav;
    private string _statusText = "Ready";
    private int _instanceCount;
    private bool _isPanicking;

    public ConfigService Config => _config;
    public DdoLaunchService Launcher => _launcher;
    public WindowManagerService WinMgr => _winMgr;
    public DdoAuthService Auth => _auth;

    public ObservableCollection<NavItem> NavItems { get; } = new();

    public object? CurrentPage
    {
        get => _currentPage;
        set => SetProperty(ref _currentPage, value);
    }

    public NavItem? SelectedNav
    {
        get => _selectedNav;
        set
        {
            if (SetProperty(ref _selectedNav, value) && value != null)
                CurrentPage = Activator.CreateInstance(value.PageType);
        }
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public int InstanceCount
    {
        get => _instanceCount;
        set => SetProperty(ref _instanceCount, value);
    }

    public bool IsPanicking
    {
        get => _isPanicking;
        set => SetProperty(ref _isPanicking, value);
    }

    public ICommand NavCommand { get; }
    public ICommand PanicCommand { get; }
    public ICommand RefreshCommand { get; }

    public MainViewModel()
    {
        _config = new ConfigService();
        _config.Load();
        _auth = new DdoAuthService();
        _launcher = new DdoLaunchService(_config);
        _winMgr = new WindowManagerService(_config);

        NavCommand = new RelayCommand(Navigate);
        PanicCommand = new AsyncRelayCommand(_ => PanicAsync());
        RefreshCommand = new RelayCommand(_ => RefreshStatus());

        NavItems.Add(new NavItem { Label = "Dashboard", Icon = "🏠", PageType = typeof(Views.DashboardView) });
        NavItems.Add(new NavItem { Label = "Character Teams", Icon = "👥", PageType = typeof(Views.TeamsView) });
        NavItems.Add(new NavItem { Label = "Account Matrix", Icon = "📋", PageType = typeof(Views.MatrixView) });
        NavItems.Add(new NavItem { Label = "Virtual Windows", Icon = "🪟", PageType = typeof(Views.VirtualWindowsView) });
        NavItems.Add(new NavItem { Label = "Preferences", Icon = "⚙", PageType = typeof(Views.PreferencesView) });

        SelectedNav = NavItems[0];

        var refreshTimer = new System.Windows.Threading.DispatcherTimer();
        refreshTimer.Interval = TimeSpan.FromSeconds(3);
        refreshTimer.Tick += (_, _) => RefreshStatus();
        refreshTimer.Start();

        RefreshStatus();
    }

    public void NavigateTo(Type pageType)
    {
        foreach (var n in NavItems)
        {
            if (n.PageType == pageType)
            {
                n.IsSelected = true;
                SelectedNav = n;
            }
            else
            {
                n.IsSelected = false;
            }
        }
    }

    private void Navigate(object? parameter)
    {
        if (parameter is NavItem item)
        {
            foreach (var n in NavItems) n.IsSelected = false;
            item.IsSelected = true;
            SelectedNav = item;
        }
    }

    private void RefreshStatus()
    {
        try
        {
            var windows = _winMgr.EnumerateDdoWindows();
            InstanceCount = windows.Count;
            StatusText = $"{InstanceCount} instance(s) detected";
        }
        catch
        {
            StatusText = "Status check failed";
        }
    }

    public async Task PanicAsync()
    {
        IsPanicking = true;
        StatusText = "PANIC: Killing all DDO instances...";

        await Task.Run(() =>
        {
            foreach (var proc in System.Diagnostics.Process.GetProcessesByName("dndclient64"))
            {
                try { proc.Kill(); } catch { }
            }
            foreach (var proc in System.Diagnostics.Process.GetProcessesByName("dndclient"))
            {
                try { proc.Kill(); } catch { }
            }
        });

        await Task.Delay(2000);
        RefreshStatus();
        IsPanicking = false;
    }
}
