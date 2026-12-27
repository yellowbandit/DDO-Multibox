using System.Collections.ObjectModel;
using System.Windows.Input;
using DdoLauncher.Models;
using DdoLauncher.Services;

namespace DdoLauncher.ViewModels;

public class VirtualWindowsViewModel : ViewModelBase
{
    public MainViewModel Main => _main;
    private readonly MainViewModel _main;
    private DetectedWindow? _selectedWindow;

    public ObservableCollection<DetectedWindow> Windows { get; } = new();

    public DetectedWindow? SelectedWindow
    {
        get => _selectedWindow;
        set => SetProperty(ref _selectedWindow, value);
    }

    public bool HasWindows => Windows.Count > 0;

    public ICommand RefreshCommand { get; }
    public ICommand RestoreCommand { get; }
    public ICommand AutoTileCommand { get; }
    public ICommand CaptureLayoutCommand { get; }
    public ICommand ApplyLayoutCommand { get; }

    public VirtualWindowsViewModel()
    {
        _main = null!;
        RefreshCommand = new RelayCommand(_ => RefreshWindows());
        RestoreCommand = new RelayCommand(_ => RestoreSelected());
        AutoTileCommand = new RelayCommand(_ => AutoTile());
        CaptureLayoutCommand = new RelayCommand(_ => CaptureLayout());
        ApplyLayoutCommand = new RelayCommand(_ => ApplyLayout());
    }

    public VirtualWindowsViewModel(MainViewModel main) : this()
    {
        _main = main;
        RefreshWindows();
    }

    private bool _refreshing;
    public void RefreshWindows()
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            Windows.Clear();
            var windows = _main.WinMgr.EnumerateDdoWindows();
            foreach (var w in windows)
                Windows.Add(w);
            OnPropertyChanged(nameof(HasWindows));
        }
        finally { _refreshing = false; }
    }

    private void RestoreSelected()
    {
        if (SelectedWindow == null) return;
        _main.WinMgr.RestoreWindow(SelectedWindow.Handle);
        _main.WinMgr.BringToForeground(SelectedWindow.Handle);
    }

    private void AutoTile()
    {
        var windows = _main.WinMgr.EnumerateDdoWindows();
        if (windows.Count == 0) return;
        int monitorIdx = _main.Config.Settings.SlaveMonitor - 1;
        _main.WinMgr.AutoTileSlaves(monitorIdx, windows);
        RefreshWindows();
    }

    private void CaptureLayout()
    {
        var windows = _main.WinMgr.EnumerateDdoWindows();
        if (windows.Count == 0) return;
        _main.WinMgr.CaptureLayout(windows);
    }

    private void ApplyLayout()
    {
        var windows = _main.WinMgr.EnumerateDdoWindows();
        if (windows.Count == 0) return;
        _main.WinMgr.ApplyLayout(windows);
        RefreshWindows();
    }
}
