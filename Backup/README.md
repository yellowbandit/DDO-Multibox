# DDO Launcher

A third-party launcher for Dungeons & Dragons Online (DDO) that supports multi-account management, direct login, and multi-monitor window management.

## Features

- **Direct DDO Launch** - Bypass the default launcher by writing credentials directly to `dndclient.ini`
- **Multi-Account Management** - Save multiple accounts with credentials
- **Group Launching** - Launch entire groups of accounts with one click
- **Multi-Monitor Window Management** - Auto-arrange master/slave windows across monitors
- **Custom Window Layouts** - Save and restore manual window positions
- **Preference.ini Management** - Separate configs for master and slave instances
- **Test Function** - Built-in test launch for verification (use your own test account)

## How It Works

### Login Bypass
The program writes account credentials directly into `dndclient.ini` in the DDO game directory, then launches `DNDLauncher.exe`. The launcher reads this INI file and logs in directly without showing the default login screen. The INI file is restored from backup after launch.

### Preference.ini Handling
Before launching each instance, the program copies the selected preference file (master or slave) to `%USERPROFILE%\Documents\Dungeons and Dragons Online\userPreferences.ini`. The original file is backed up and restored when the program starts a different instance.

### Window Management
Uses Win32 API (`user32.dll`) via P/Invoke to find, move, and resize DDO windows. Windows are detected by class name ("DDO") or window title. The window manager can:
- Enumerate all DDO windows
- Arrange master on monitor 1, slaves on monitor 2
- Snap windows to a grid that avoids the taskbar
- Save/load custom window layouts

### Server List
Supports all DDO servers including newer ones: Argonnessen, Cannith, Ghallanda, Khyber, Orien, Sarlona, Thelanis, Wayfinder, Hardcore, Shadowdale [US], Thrane.

## Prerequisites

- Windows 10 or 11
- [.NET 8.0 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- DDO installed (with DNDLauncher.exe)

## Compiling

```bash
dotnet build -c Release
```

The executable will be in `DdoLauncher\bin\Release\net8.0-windows\DdoLauncher.exe`.

## Setup

1. Run the launcher and go to the **Settings** tab
2. Set your **DDO Game Directory** (e.g., `D:\Games\Dungeons and Dragons Online`)
3. Set the **Master preference.ini** path (for your main instance)
4. Set the **Slave preference.ini** path (for alt instances)
5. Click **Save Settings**

### Creating preference.ini files

You can create separate preference files for master and slave instances by copying `userPreferences.ini` from `%USERPROFILE%\Documents\Dungeons and Dragons Online\`:

- `preference_master.ini` - high graphics settings for main window
- `preference_slave.ini` - low graphics settings for alt windows

## Account Types

### New-style accounts (no subscription name)
- Leave the "Subscription" field blank
- Example: `your_username` / `your_password`

### Old-style accounts (with subscription name)
- Enter the subscription name as it appears in your account
- Example: "my ddo subscription 06/11/2007"

## Usage

1. **Accounts Tab** - Add your DDO accounts (username, password, optional subscription)
2. **Groups Tab** - Create groups with slots for master/slave characters
3. **Launch Tab** - Select a group and click "Launch Group"
4. **Window Manager Tab** - Arrange windows manually or auto-grid

### Test Function
Go to the Accounts tab and click the test launch button to verify the setup works.

## Configuration

Settings are saved to `%LOCALAPPDATA%\DdoLauncher\config.json`.

## Technical Notes

### DNDClient.INI Format
The program uses the standard DDO INI format:
```
ddogamedir: D:\Games\Dungeons and Dragons Online
exe: x64\dndclient64.exe
user: username
pass: password
subscription: SubscriptionName (optional)
server: ServerName
rename: DisplayName
character: CharacterName
$preferencesFile: C:\Users\...\userPreferences.ini
```

### Window Detection
DDO windows are detected by class name ("DDO") or window title containing "Dungeons and Dragons Online". The window list can be refreshed manually or auto-refreshes every 3 seconds.

## License

MIT
