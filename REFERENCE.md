# DdoLauncher — Complete Reference

## Project Overview

WPF .NET 8 app (DdoLauncher.csproj) for launching and managing multiple Dungeons & Dragons Online (DDO) client instances (multi-boxing). Uses Newtonsoft.Json for config serialization. Config stored at `%LOCALAPPDATA%\DdoLauncher\config.json`.

**Target:** `net8.0-windows`, **NuGet deps:** Newtonsoft.Json 13.0.4 only.

**Compile:** `dotnet build` (or VS Build). **No test framework** (manual testing only).

---

## Project Structure (source files only, excluding Backup/)

### Models/
- `AppSettings.cs` — Root config: GameDirectory, MasterPrefsPath, SlavePrefsPath, Accounts, Groups, WindowLayouts, window filters, margin/monitor settings
- `AccountModel.cs` — Account: Id, Label, Username, Password, SubscriptionName, DisplayName, PrefsPath, ServerName, Characters (List<CharacterInfo>). Has Clone()
- `CharacterInfo.cs` — Name, Race, Classes, TotalLevel. Computed SummaryLabel, ToString()->SummaryLabel
- `LaunchGroup.cs` — Id, Name, Slots (List<GroupSlot>), LaunchDelayMs
- `GroupSlot.cs` — AccountId, CharacterName, ServerName, IsMaster, UseManualPlacement, ManualX/Y/Width/Height, OverridePrefsPath
- `WindowLayout.cs` — WindowRect (Left, Top, Width, Height), MonitorDisplay (Index, Name, IsPrimary, Work*)

### Native/
- `NativeMethods.cs` — All Win32 P/Invoke: user32.dll (EnumWindows, MoveWindow, GetWindowRect, GetClientRect, ClientToScreen, GetWindowLong, SetWindowLong, SetWindowPos, AdjustWindowRectEx, ShowWindow, SetForegroundWindow, FindWindow, etc.), monitor APIs. Constants: GWL_STYLE=-16, GWL_EXSTYLE=-20, SWP_*, WS_*, SW_*, MONITOR_*

### Services/
- `ConfigService.cs` — JSON config load/save at `%LOCALAPPDATA%\DdoLauncher\config.json`. Methods: Load(), Save(), AddAccount(), DeleteAccount(), FindAccount(), AddGroup(), DeleteGroup()
- `DdoAuthService.cs` — GLS SOAP authentication
- `DdoLaunchService.cs` — DDO client launching (either via ddolauncher.exe + dndclient.ini or direct GLS auth + cmd-line args), window detection
- `WindowDetectionHelper.cs` — PID/class/title matching helpers
- `WindowManagerService.cs` — Window enumeration (EnumerateDdoWindows), layout (CaptureLayout, ApplyLayout), auto-tiling (CalculateGrid, AutoTileSlaves, ApplyPositions, ArrangeMasterOnMonitor, ArrangeSlavesOnMonitor), window chrome stripping

### ViewModels/
- `ViewModelBase.cs` — Base with INotifyPropertyChanged, SetProperty, RelayCommand, AsyncRelayCommand
- `MainViewModel.cs` — Main orchestrator, Config, WinMgr, Launcher properties, navigation (NavigateTo), InstanceCount, StatusText
- `DashboardViewModel.cs` — Wizard flow: GameDirectory, MasterPrefsPath, CheckSetup(), HasSetup, ShowWizard/ShowDashboard. BrowseGameDir() uses Microsoft.Win32.OpenFolderDialog. BrowseMasterPrefs() uses OpenFileDialog. Commands: SetGameDirCommand, SetMasterPrefsCommand, QuickLaunchCommand, OpenTeamsCommand, GoToTeamsCommand
- `TeamsViewModel.cs` + `TeamCardViewModel.cs` — Team list management. TeamCardViewModel has Group reference, LaunchMasterCommand, LaunchSlavesCommand. TeamsViewModel has Add/Edit/Delete commands, Refresh()
- `MatrixViewModel.cs` — Account list management. SelectedAccount, SelectedAccountCharacters, HasSelectedAccount, HasSelectedAccountCharacters. Commands: Add/Edit/Delete/Clone/QuickLaunch
- `VirtualWindowsViewModel.cs` — Virtual window canvas, AutoTile(), CaptureLayout(), RefreshWindows()
- `PreferencesViewModel.cs` — Preferences editing

### Views/
- `MainWindow.xaml/.cs` — Window shell with navigation
- `DashboardView.xaml/.cs` — Setup wizard / dashboard
- `TeamsView.xaml/.cs` — Team cards with launch buttons
- `TeamEditorWindow.xaml/.cs` — **Dialog** (modal) for editing team slots
- `MatrixView.xaml/.cs` — Account list with CRUD + character panel
- `AccountEditorWindow.xaml/.cs` — **Dialog** (modal) for adding/editing accounts + characters
- `VirtualWindowsView.xaml/.cs` — Canvas with window thumbnails
- `PreferencesView.xaml/.cs` — Settings editing
- `TeamEditorWindow.xaml/.cs` — Modal dialog for team slot editing OR just TeamEditorWindow

### Styles/
- `Theme.xaml` — Color brushes (BgDark, BgMedium, NeonCyan, HotPink, etc.)
- `Styles.xaml` — Control styles: DarkComboBox (custom ControlTemplate, needed ItemTemplate fix), DarkTextBox, DarkDataGrid, DarkScrollBar, buttons (Base, Cyan, Pink, Panic), etc.

### Other
- `App.xaml` — Merges Theme.xaml + Styles.xaml
- `Converters.cs` — InvertBoolConverter, IsNotNullConverter, NullToBoolConverter, InstanceCountConverter
- `GlobalUsings.cs` — System, System.Collections.Generic, System.IO, System.Linq, System.Threading, System.Threading.Tasks, System.Windows

---

## All Fixes Applied (chronological with what worked/didn't)

### 1. Team Editor — Account ComboBox display showing type names

**Problem:** DarkComboBox custom ControlTemplate broke `DisplayMemberPath="Label"`, so ComboBox showed "DdoLauncher.Models.AccountModel" instead of account labels.

**Solution that worked:** Replaced `DisplayMemberPath="Label"` with explicit `ItemTemplate` containing a DataTemplate with TextBlock `Text="{Binding Label}"`.

**File:** `Views/TeamEditorWindow.xaml:79-91`

**Current state:** Works. Account dropdown shows labels via ItemTemplate.

### 2. Team Editor — Account ComboBox not saving AccountId

**Problem:** DataGrid editing-lifecycle wasn't committing the ComboBox's SelectedValue to the GroupSlot.AccountId when the user selected an account.

**Solution that worked:** Added `DropDownClosed="AccountCombo_DropDownClosed"` event handler that explicitly sets `slot.AccountId = cb.SelectedValue` and refreshes sibling character combo via `UpdateCharacterComboSource(cb)`.

**File:** `Views/TeamEditorWindow.xaml.cs:54-61`

**Current state:** Works. AccountId is saved reliably.

### 3. Team Editor — CharacterName not persisting

**Problem:** TextBox bindings weren't committing on DataGrid row edit end.

**Solution that worked:** Added `LostFocus` handler + `UpdateSourceTrigger=PropertyChanged`. Later changed to ComboBox-based character selector (see fix #6).

**File:** Now uses ComboBox instead of TextBox. `Views/TeamEditorWindow.xaml:98-101` has `CharacterName` binding with TwoWay and `UpdateSourceTrigger=PropertyChanged`.

### 4. Auto-Tile — Gaps between windows (chrome stripping)

**Problem:** DDO windows in Windowed mode have non-client chrome (title bar ~31px, borders ~8px), causing gaps and misalignment.

**Solution that worked:** Two-step approach in `ApplyPositions()`:
1. Strip ALL frame styles (WS_CAPTION, WS_BORDER, WS_THICKFRAME, WS_SYSMENU, WS_DLGFRAME, WS_MINIMIZEBOX, WS_MAXIMIZEBOX + extended WS_EX_CLIENTEDGE, WINDOWEDGE, DLGMODALFRAME, STATICEDGE, TOOLWINDOW) via SetWindowLong, force WS_POPUP + SWP_FRAMECHANGED
2. Measure remaining non-client area via GetWindowRect/GetClientRect/ClientToScreen and compensate MoveWindow call so CLIENT area fills grid cells exactly

**File:** `Services/WindowManagerService.cs:180-240`

**Window style constants added to** `Native/NativeMethods.cs:93-108`

**Current state:** Works. Windows tile without gaps.

### 5. Auto-Tile — Uneven grid distribution

**Problem:** Integer division truncated extra pixels, leaving gaps at edges.

**Solution that worked:** CalculateGrid now computes per-column widths and per-row heights with remainder distributed evenly across first N columns/rows.

**File:** `Services/WindowManagerService.cs:140-151`

**Current state:** Works. Pixels distributed evenly.

### 6. Team Editor — Character selector (ComboBox instead of TextBox)

**Problem:** Character name was a plain TextBox — no validation against account's actual characters.

**Solution that worked:** Replaced TextBox with ComboBox. ComboBox populated with `CharacterInfo` objects from the selected account. Uses `SelectedValuePath="Name"`, `SelectedValue="{Binding CharacterName}"`.

**File:** `Views/TeamEditorWindow.xaml:95-110`

**CharacterInfo model created at:** `Models/CharacterInfo.cs` — Name, Race, Classes, TotalLevel. SummaryLabel computed as `"Name (Classes), LvTotalLevel"`.

### 7. Team Editor — Character ComboBox showing empty (black box) on initial load

**Problem:** The character ComboBox had no ItemsSource when the DataGrid row first loaded. It was only populated in the `DropDownOpened` handler, so it appeared as an empty black box.

**Failed approaches:**
- `SlotsGrid.LoadingRow` with visual tree walking — **failed** because DataGridCellsPresenter isn't populated yet at LoadingRow time.
- Setting DataContext bindings differently — **failed** due to visual tree timing.

**Solution that worked:** Subscribe to `Row.Loaded` in the `LoadingRow` handler (`e.Row.Loaded += OnRowLoaded`). Row.Loaded fires after visual tree is fully built. Populate via visual tree walk from row → DataGridCellsPresenter → char cell (index 1) → ComboBox → set ItemsSource.

**File:** `Views/TeamEditorWindow.xaml.cs:68-87`

Also kept `DropDownOpened` handler as fallback refresh: `Views/TeamEditorWindow.xaml.cs:63-66`

**Current state:** Works. Character ComboBox shows saved character name immediately on load.

### 8. Team Editor — Account change refreshes character ComboBox

**Added:** `AccountCombo_DropDownClosed` now calls `UpdateCharacterComboSource(accountCombo)` to find the sibling character ComboBox and refresh its ItemsSource when account changes.

**File:** `Views/TeamEditorWindow.xaml.cs:54-61, 89-96`

### 9. Account Editor — Character management (NEW FEATURE)

**Added:** Full character management in AccountEditorWindow.
- ListBox with CharacterInfo items (SummaryLabel)
- Add/Edit/Delete buttons
- Inline editor panel: Name, Race, Classes, TotalLevel textboxes
- Characters saved to AccountModel.Characters list (JSON serialized)

**Files:**
- `Models/CharacterInfo.cs` — Full model (30 lines)
- `Models/AccountModel.cs:31-32` — Added `Characters` property + Clone copies characters
- `Views/AccountEditorWindow.xaml:73-113` — Characters section UI
- `Views/AccountEditorWindow.xaml.cs:9-161` — Full character management logic
- `ViewModels/MatrixViewModel.cs:82-98` — Characters persist on Save
- `Views/MatrixView.xaml:66-88` — Characters panel in Matrix view showing count column and detail panel

### 10. Dashboard View — Wizard buttons not working

**Problem:** DashboardView created during MainViewModel constructor (via `SelectedNav = NavItems[0]`), but `Application.Current.MainWindow` is null at that point. So DashboardView constructor couldn't find MainViewModel — DataContext was never set → command bindings silently failed.

**Original code that failed:** DataContext set in constructor:
```csharp
// BROKE because Application.Current.MainWindow was null
var main = Application.Current.MainWindow?.DataContext as MainViewModel;
if (main != null)
    DataContext = new DashboardViewModel(main);
```

**Solution that worked:** Moved DataContext logic to `Loaded` event handler (fires after MainWindow is fully available):
```csharp
Loaded += (_, _) =>
{
    if (DataContext is DashboardViewModel) return;  // IMPORTANT: check type, not null!
    var main = Application.Current.MainWindow?.DataContext as MainViewModel;
    if (main != null)
        DataContext = new DashboardViewModel(main);
};
```

**Critical detail:** The check must be `if (DataContext is DashboardViewModel) return;` NOT `if (DataContext != null) return;` because the DataGrid inherits MainWindow's DataContext (MainViewModel) through the visual tree, so it's never null.

**File:** `Views/DashboardView.xaml.cs:11-18`

### 11. Dashboard View — FolderBrowserDialog replaced

**Problem:** `System.Windows.Forms.FolderBrowserDialog` was unreliable in a WPF app.

**Solution:** Replaced with `Microsoft.Win32.OpenFolderDialog` (WPF-native, works reliably in .NET 8).

**File:** `ViewModels/DashboardViewModel.cs:79` (BrowseGameDir method)

---

## Key Integration Points

### TeamEditorWindow → AccountModel.Characters flow

1. AccountEditorWindow saves characters to AccountModel.Characters (List<CharacterInfo>)
2. MatrixViewModel.EditAccount copies characters from dialog result back to SelectedAccount
3. TeamEditorWindow reads from config.Accounts (Accounts collection = ObservableCollection<AccountModel>)
4. When account combo changes, AccountCombo_DropDownClosed: AccountId set + character combo refreshed from `Accounts.First(a => a.Id == slot.AccountId)?.Characters`
5. On row load (OnRowLoaded): character combo populated the same way

### Config persistence

- ConfigService loads from `%LOCALAPPDATA%\DdoLauncher\config.json`
- Save() serializes AppSettings to JSON
- AccountModel.Clone() copies Characters list (deep clone)
- DeleteAccount removes account from all groups' slots

### Launch flow

1. TeamCardViewModel.LaunchMasterCommand → DdoLaunchService.LaunchMasterAsync → WindowManagerService.ArrangeMasterOnMonitor
2. TeamCardViewModel.LaunchSlavesCommand → DdoLaunchService.LaunchSlavesAsync → WindowManagerService.ArrangeSlavesOnMonitor → AutoTileSlaves → CalculateGrid → ApplyPositions

---

## File Reference Index (current line numbers)

### Models/CharacterInfo.cs (30 lines)
- Line 20-27: SummaryLabel computed property
- Line 29: ToString() -> SummaryLabel

### Models/AccountModel.cs (55 lines)
- Line 31-32: Characters property
- Line 37-54: Clone() copies Characters

### Models/GroupSlot.cs (36 lines)
- Line 8: AccountId
- Line 11: CharacterName
- Line 17: IsMaster

### Views/TeamEditorWindow.xaml (147 lines)
- Line 77-93: Account column (ComboBox with DropDownClosed handler)
- Line 95-110: Character column (ComboBox with DropDownOpened handler)
- Line 79: Account ComboBox ItemsSource="{Binding Source={x:Reference _win}, Path=Accounts}"
- Line 80-81: SelectedValuePath="Id", SelectedValue="{Binding AccountId}"
- Line 100-101: Character ComboBox SelectedValuePath="Name", SelectedValue="{Binding CharacterName}"

### Views/TeamEditorWindow.xaml.cs (161 lines)
- Line 54-61: AccountCombo_DropDownClosed — sets slot.AccountId + refreshes character combo
- Line 63-66: CharacterCombo_DropDownOpened — fallback refresh
- Line 68-71: SlotsGrid_LoadingRow — hooks Row.Loaded
- Line 73-78: OnRowLoaded — populates character combo
- Line 80-87: PopulateRowCharacterCombo — walks visual tree from row
- Line 89-96: UpdateCharacterComboSource — walks up from account combo to row
- Line 98-103: SetCharacterComboItems — sets ItemsSource from account's Characters
- Line 105-112: FindCharacterComboInRow — visual tree walk helper
- Line 114-134: FindVisualChild / FindVisualParent — generic tree walk helpers

### Views/AccountEditorWindow.xaml (124 lines)
- Line 73-113: Characters section (ListBox, buttons, inline editor)
- Line 80: ListBox DisplayMemberPath="SummaryLabel"
- Line 93-113: CharEditor Border with Name, Race, Classes, Level textboxes

### Views/AccountEditorWindow.xaml.cs (161 lines)
- Line 56-61: CharactersList_SelectionChanged — enables Edit/Delete buttons
- Line 63-72: AddChar_Click — clears editor, shows panel
- Line 74-84: EditChar_Click — populates editor from selected CharacterInfo
- Line 86-90: DeleteChar_Click — removes from _chars
- Line 97-123: SaveChar_Click — saves or updates CharacterInfo
- Line 125-155: Save_Click — builds AccountModel.Result with Characters

### Views/DashboardView.xaml.cs (19 lines)
- Line 11-18: Loaded handler sets DataContext to DashboardViewModel

### ViewModels/DashboardViewModel.cs (121 lines)
- Line 75-92: BrowseGameDir() uses Microsoft.Win32.OpenFolderDialog
- Line 94-112: BrowseMasterPrefs() uses OpenFileDialog
- Line 59-67: Default constructor creates RelayCommands
- Line 69-73: MainViewModel constructor sets _main, calls CheckSetup()

### ViewModels/MatrixViewModel.cs (134 lines)
- Line 80-98: EditAccount — line 94 copies Characters from dialog result
- Line 30-33: SelectedAccountCharacters, HasSelectedAccount, HasSelectedAccountCharacters

### ViewModels/TeamsViewModel.cs (180 lines)
- Line 156-166: EditTeam — opens TeamEditorWindow as modal dialog

### Services/WindowManagerService.cs (354 lines)
- Line 129-178: CalculateGrid — remainder-distributed grid
- Line 180-240: ApplyPositions — chrome stripping + non-client compensation
- Line 241-262: CaptureLayout
- Line 264-281: ApplyLayout
- Line 283-292: AutoTileSlaves
- Line 294-312: ArrangeMasterOnMonitor
- Line 314-338: ArrangeSlavesOnMonitor

### Native/NativeMethods.cs (195 lines)
- Line 8-17: SWP_*, SW_* constants
- Line 93-108: GWL_*, WS_*, WS_EX_* constants
- Line 57-167: P/Invoke declarations + helpers

### Converters.cs (41 lines)
- Line 7-14: InvertBoolConverter
- Line 16-23: IsNotNullConverter
- Line 25-32: NullToBoolConverter
- Line 34-41: InstanceCountConverter
