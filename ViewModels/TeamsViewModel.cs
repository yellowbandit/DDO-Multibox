using System.Collections.ObjectModel;
using System.Windows.Input;
using DdoLauncher.Models;
using DdoLauncher.Native;
using DdoLauncher.Services;

namespace DdoLauncher.ViewModels;

public class TeamCardViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private bool _isLaunching;
    private bool _isSelected;
    private string _statusMessage = "";

    public LaunchGroup Group { get; }
    public string Name => Group.Name;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
    public string MasterName => Group.Slots.FirstOrDefault(s => s.IsMaster)?.CharacterName ?? "";
    public string MasterAccount => _main.Config.FindAccount(Group.Slots.FirstOrDefault(s => s.IsMaster)?.AccountId ?? "").Label;
    public int SlaveCount => Group.Slots.Count(s => !s.IsMaster);
    public string SlotSummary => $"1 master + {SlaveCount} slave(s)";

    public bool IsLaunching
    {
        get => _isLaunching;
        set => SetProperty(ref _isLaunching, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ObservableCollection<string> LaunchLog { get; } = new();

    public ICommand LaunchMasterCommand { get; }
    public ICommand LaunchSlavesCommand { get; }

    public TeamCardViewModel(MainViewModel main, LaunchGroup group)
    {
        _main = main;
        Group = group;

        LaunchMasterCommand = new AsyncRelayCommand(async _ =>
        {
            LaunchLog.Clear();
            IsLaunching = true;
            StatusMessage = "Launching master...";
            var progress = new Progress<string>(msg =>
            {
                StatusMessage = msg;
                LaunchLog.Add(msg);
            });
            IntPtr hWnd = await _main.Launcher.LaunchMasterAsync(group, progress);
            if (hWnd != IntPtr.Zero)
            {
                StatusMessage = "Master launched";
                LaunchLog.Add("Master launched");
            }
            else
            {
                StatusMessage = "Master launch failed";
                LaunchLog.Add("Master launch failed");
            }
            IsLaunching = false;
        });

        LaunchSlavesCommand = new AsyncRelayCommand(async _ =>
        {
            LaunchLog.Clear();
            IsLaunching = true;
            StatusMessage = "Launching slaves...";
            var progress = new Progress<string>(msg =>
            {
                StatusMessage = msg;
                LaunchLog.Add(msg);
            });
            var handles = await _main.Launcher.LaunchSlavesAsync(group, progress);
            if (handles.Count > 0)
            {
                await Task.Delay(5000);
                _main.WinMgr.ArrangeSlavesOnMonitor(_main.Config.Settings.SlaveMonitor, handles);
                StatusMessage = $"{handles.Count} slave(s) launched";
                LaunchLog.Add($"{handles.Count} slave(s) launched and positioned");
            }
            else
            {
                StatusMessage = "No slaves launched";
                LaunchLog.Add("No slaves launched");
            }
            IsLaunching = false;
        });
    }
}

public class TeamsViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private TeamCardViewModel? _selectedTeam;

    public ObservableCollection<TeamCardViewModel> Teams { get; } = new();

    public TeamCardViewModel? SelectedTeam
    {
        get => _selectedTeam;
        set => SetProperty(ref _selectedTeam, value);
    }

    public bool HasTeams => Teams.Count > 0;

    public ICommand AddTeamCommand { get; }
    public ICommand EditTeamCommand { get; }
    public ICommand DeleteTeamCommand { get; }
    public ICommand DuplicateTeamCommand { get; }

    public TeamsViewModel()
    {
        _main = null!;
        AddTeamCommand = new RelayCommand(_ => AddTeam());
        EditTeamCommand = new RelayCommand(_ => EditTeam());
        DeleteTeamCommand = new RelayCommand(_ => DeleteTeam());
        DuplicateTeamCommand = new RelayCommand(_ => DuplicateTeam());
    }

    public TeamsViewModel(MainViewModel main) : this()
    {
        _main = main;
        Refresh();
    }

    public void Refresh()
    {
        Teams.Clear();
        foreach (var g in _main.Config.Settings.Groups)
            Teams.Add(new TeamCardViewModel(_main, g));
        OnPropertyChanged(nameof(HasTeams));
    }

    private void AddTeam()
    {
        string? name = Microsoft.VisualBasic.Interaction.InputBox(
            "Enter a name for the new team:", "New Team", "New Group");
        if (!string.IsNullOrWhiteSpace(name))
        {
            _main.Config.AddGroup(new LaunchGroup { Name = name });
            Refresh();
        }
    }

    private void EditTeam()
    {
        if (SelectedTeam == null) return;
        var win = new Views.TeamEditorWindow(
            Application.Current.MainWindow,
            _main.Config,
            SelectedTeam.Group);
        win.ShowDialog();
        if (win.DialogResult == true)
            Refresh();
    }

    private void DeleteTeam()
    {
        if (SelectedTeam == null) return;
        var result = MessageBox.Show(
            $"Delete team '{SelectedTeam.Name}'?",
            "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            _main.Config.DeleteGroup(SelectedTeam.Group.Id);
            Refresh();
        }
    }

    private void DuplicateTeam()
    {
        if (SelectedTeam == null) return;
        string? name = Microsoft.VisualBasic.Interaction.InputBox(
            "Enter a name for the duplicated team:", "Duplicate Team",
            SelectedTeam.Name + " (copy)");
        if (!string.IsNullOrWhiteSpace(name))
        {
            var clone = SelectedTeam.Group.CloneForNew(name);
            _main.Config.AddGroup(clone);
            Refresh();
        }
    }
}
