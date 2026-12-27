using System.Diagnostics;
using System.Text;
using DdoLauncher.Models;
using DdoLauncher.Native;

namespace DdoLauncher.Services;

public class DdoLaunchService
{
    private readonly ConfigService _config;

    private static readonly string[] _clientExeCandidates = new[]
    {
        "x64\\dndclient64.exe",
        "dndclient64.exe",
        "dndclient.exe",
        "x64\\dndclient.exe",
        "clientlauncher.exe"
    };

    public DdoLaunchService(ConfigService config)
    {
        _config = config;
    }

    public string? FindClientExe()
    {
        string dir = _config.Settings.GameDirectory;
        if (string.IsNullOrWhiteSpace(dir)) return null;

        if (!string.IsNullOrWhiteSpace(_config.Settings.ClientExe))
        {
            string custom = Path.Combine(dir, _config.Settings.ClientExe);
            if (File.Exists(custom)
                && !custom.EndsWith("DNDLauncher.exe", StringComparison.OrdinalIgnoreCase)
                && !custom.EndsWith("DNDLauncher64.exe", StringComparison.OrdinalIgnoreCase))
                return custom;
        }

        foreach (var candidate in _clientExeCandidates)
        {
            string path = Path.Combine(dir, candidate);
            if (File.Exists(path)) return path;
        }

        return null;
    }

    public string? FindDdoLauncherExe()
    {
        // Search in DDO-ML folder first (the real ddolauncher.exe from DDO-ML)
        // NEVER search our own app directory to avoid recursive self-launch
        string[] searchPaths = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "ddo", "ddolauncher.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "ddo", "mainlauncheredit", "ddolauncher.exe"),
            Path.Combine(_config.Settings.GameDirectory, "ddolauncher.exe"),
        };

        foreach (var path in searchPaths)
        {
            if (File.Exists(path)) return Path.GetFullPath(path);
        }

        return null;
    }

    public bool ValidateSetup(out string error)
    {
        error = "";
        if (FindDdoLauncherExe() != null) return true;

        string? client = FindClientExe();
        if (client != null) return true;

        error = $"No DDO client or ddolauncher.exe found.\nSet the correct game directory in Settings.";
        return false;
    }

    public async Task<Process?> LaunchDdoDirectAsync(AccountModel account, string characterName, string serverName, string prefsPath)
    {
        string dir = _config.Settings.GameDirectory;

        // Write dndclient.ini for reference
        WriteDndClientIni(account, characterName, serverName, prefsPath);

        // Try ddolauncher.exe first (same method DDO-ML uses)
        string? ddoLauncher = FindDdoLauncherExe();
        if (ddoLauncher != null)
        {
            return await LaunchViaDdoLauncher(ddoLauncher, account, characterName, serverName, prefsPath);
        }

        // Fallback: direct launch with own SOAP auth
        return await LaunchDirectAsync(account, characterName, serverName, prefsPath);
    }

    private async Task<Process?> LaunchViaDdoLauncher(string ddoLauncherPath, AccountModel account, string characterName, string serverName, string prefsPath)
    {
        string gameDir = _config.Settings.GameDirectory;

        string args = $"-s \"{serverName}\" -g \"{gameDir}\" -u \"{account.Username}\" -a \"{account.Password}\" -z \"{account.SubscriptionName}\"";
        if (!string.IsNullOrEmpty(prefsPath))
            args += $" -i \"{prefsPath}\"";
        args += " -d 1";

        try
        {
            var psi = new ProcessStartInfo(ddoLauncherPath, args)
            {
                WorkingDirectory = Path.GetDirectoryName(ddoLauncherPath),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var proc = Process.Start(psi);
            if (proc == null) return null;

            string output = await proc.StandardOutput.ReadToEndAsync();
            string error = await proc.StandardError.ReadToEndAsync();

            string[] lines = output.Split([ '\r', '\n' ], StringSplitOptions.RemoveEmptyEntries);
            string clientLine = lines.FirstOrDefault() ?? "";
            if (string.IsNullOrWhiteSpace(clientLine))
            {
                System.Diagnostics.Debug.WriteLine($"ddolauncher.exe failed: {error}");
                return null;
            }

            string[] parts = clientLine.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 1) return null;

            string clientPath = Path.Combine(gameDir, parts[0].Trim());
            if (!File.Exists(clientPath)) return null;

            string clientArgs = parts.Length > 1 ? parts[1] : "";
            if (!string.IsNullOrEmpty(characterName))
                clientArgs += $" -u {characterName}";
            if (!string.IsNullOrEmpty(prefsPath))
                clientArgs += $" --prefs \"{prefsPath}\"";

            var startPsi = new ProcessStartInfo(clientPath, clientArgs)
            {
                WorkingDirectory = gameDir,
                UseShellExecute = false
            };

            return Process.Start(startPsi);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ddolauncher.exe failed: {ex.Message}");
            return null;
        }
    }

    private async Task<Process?> LaunchDirectAsync(AccountModel account, string characterName, string serverName, string prefsPath)
    {
        string? clientPath = FindClientExe();
        string dir = _config.Settings.GameDirectory;

        var auth = new DdoAuthService();
        var authResult = await auth.LoginAsync(account.Username, account.Password);
        if (authResult == null)
            return null;

        string loginServer = "";
        string chatServer = "";
        var serverInfo = await auth.GetServerInfoAsync(serverName);
        if (serverInfo != null && !string.IsNullOrEmpty(serverInfo.LoginServer))
        {
            loginServer = serverInfo.LoginServer;
            chatServer = serverInfo.ChatServer;
        }
        else
        {
            string host = serverName switch
            {
                "Argonnessen" => "50.28.112.170",
                "Cannith" => "50.28.112.171",
                "Ghallanda" => "50.28.112.172",
                "Khyber" => "50.28.112.173",
                "Orien" => "50.28.112.174",
                "Sarlona" => "50.28.112.175",
                "Thelanis" => "50.28.112.176",
                "Wayfinder" => "50.28.112.177",
                "Hardcore" => "50.28.112.178",
                "Shadowdale [US]" => "50.28.112.179",
                "Thrane" => "50.28.112.180",
                _ => ""
            };
            loginServer = $"{host}:9003";
        }

        if (string.IsNullOrEmpty(loginServer))
            return null;

        var args = new List<string>
        {
            "-h", loginServer,
            "-a", authResult.SubscriptionName,
            "--glsticketdirect", authResult.Ticket,
            "--chatserver", string.IsNullOrEmpty(chatServer) ? loginServer : chatServer,
            "--language", "English",
            "--rodat", "on",
            "--gametype", "DDO",
            "--authserverurl", "https://gls-auth.ddo.com/GLS.AuthServer/Service.asmx",
            "--glsticketlifetime", "21600",
        };

        if (!string.IsNullOrEmpty(characterName))
        {
            args.Add("-u");
            args.Add(characterName);
        }

        args.Add("--prefs");
        args.Add(prefsPath);

        var psi = new ProcessStartInfo(clientPath ?? "")
        {
            WorkingDirectory = dir,
            UseShellExecute = false,
            Arguments = string.Join(" ", args.Select(a => a.Contains(' ') ? $"\"{a}\"" : a))
        };

        try
        {
            return Process.Start(psi);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Direct launch failed: {ex.Message}");
            return null;
        }
    }

    public void WriteDndClientIni(AccountModel account, string characterName, string serverName, string prefsPath)
    {
        string dir = _config.Settings.GameDirectory;
        if (string.IsNullOrWhiteSpace(dir)) return;

        string? exeRelPath = null;
        string? clientPath = FindClientExe();
        if (clientPath != null && clientPath.StartsWith(dir, StringComparison.OrdinalIgnoreCase))
            exeRelPath = clientPath[dir.Length..].TrimStart('\\');

        var sb = new StringBuilder();
        sb.AppendLine($"ddogamedir: {dir}");
        sb.AppendLine($"exe: {exeRelPath ?? "dndclient.exe"}");
        sb.AppendLine($"user: {account.Username}");
        sb.AppendLine($"pass: {account.Password}");
        sb.AppendLine($"listservers: 0");
        sb.AppendLine($"patch: 0");
        sb.AppendLine($"server: {serverName}");
        if (account.HasSubscription)
            sb.AppendLine($"subscription: {account.SubscriptionName}");
        sb.AppendLine($"outport: 0");
        sb.AppendLine($"datacenter: http://gls.ddo.com/GLS.DataCenterServer/Service.asmx");
        sb.AppendLine($"gamename: DDO");
        sb.AppendLine($"$authserver: https://gls-auth.ddo.com/GLS.AuthServer/Service.asmx");
        sb.AppendLine($"$patchserver: patch.ddo.com:5015");
        sb.AppendLine($"$configserver: http://gls.ddo.com/launcher/ddo/dndlauncher.server.config.xml");
        sb.AppendLine($"$LoginQueueURL: https://gls.ddo.com/GLS.AuthServer/LoginQueue.aspx");
        sb.AppendLine($"$preferencesFile: {prefsPath}");
        sb.AppendLine($"rename: {account.DisplayName}");
        if (!string.IsNullOrEmpty(characterName))
            sb.AppendLine($"character: {characterName}");

        string iniPath = Path.Combine(dir, "dndclient.ini");
        if (File.Exists(iniPath))
        {
            string backupPath = Path.Combine(dir, "backup", "dndclient_launcher_backup.ini");
            Directory.CreateDirectory(Path.GetDirectoryName(backupPath)!);
            File.Copy(iniPath, backupPath, true);
        }

        File.WriteAllText(iniPath, sb.ToString());
    }

    public async Task<IntPtr> LaunchMasterAsync(LaunchGroup group, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var masterSlot = group.Slots.FirstOrDefault(s => s.IsMaster);
        if (masterSlot == null)
        {
            progress?.Report("No master slot found in group");
            return IntPtr.Zero;
        }

        var account = _config.FindAccount(masterSlot.AccountId);
        if (string.IsNullOrWhiteSpace(account.Username))
        {
            progress?.Report("Master account not found");
            return IntPtr.Zero;
        }

        string prefsPath = ResolvePrefsPath(masterSlot, account);
        string serverName = ResolveServerName(masterSlot, account);
        string charName = masterSlot.CharacterName;

        progress?.Report($"Launching master: {account.Label}/{charName}...");

        var proc = await LaunchWithRetryAsync(account, charName, serverName, prefsPath, progress, ct);
        if (proc == null) return IntPtr.Zero;

        progress?.Report($"Master launched (PID: {proc.Id}), waiting for window...");

        var existing = SnapshotDdoWindowHandles();
        IntPtr hWnd = await WaitForNewWindowAsync(existing, new List<IntPtr>(), ct, TimeSpan.FromSeconds(120));

        if (hWnd != IntPtr.Zero)
            progress?.Report($"Master window detected");
        else
            progress?.Report("Warning: master window did not appear");

        return hWnd;
    }

    public async Task<List<IntPtr>> LaunchSlavesAsync(LaunchGroup group, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var slaveSlots = group.Slots.Where(s => !s.IsMaster).ToList();
        var handles = new List<IntPtr>();
        var existing = SnapshotDdoWindowHandles();

        foreach (var slot in slaveSlots)
        {
            ct.ThrowIfCancellationRequested();

            var account = _config.FindAccount(slot.AccountId);
            if (string.IsNullOrWhiteSpace(account.Username))
            {
                progress?.Report($"Skipping slave slot - account not found");
                continue;
            }

            string prefsPath = ResolvePrefsPath(slot, account);
            string serverName = ResolveServerName(slot, account);
            string charName = slot.CharacterName;

            progress?.Report($"Launching slave: {account.Label}/{charName}...");

            var proc = await LaunchWithRetryAsync(account, charName, serverName, prefsPath, progress, ct);
            if (proc == null) continue;

            progress?.Report($"Slave launched (PID: {proc.Id}), waiting for window...");

            IntPtr hWnd = await WaitForNewWindowAsync(existing, handles, ct, TimeSpan.FromSeconds(120));
            if (hWnd != IntPtr.Zero)
            {
                handles.Add(hWnd);
                progress?.Report($"Slave window detected");
            }
            else
            {
                progress?.Report($"Warning: window did not appear for {account.Label}");
            }
        }

        progress?.Report($"Detected {handles.Count} slave window(s)");
        return handles;
    }

    private string ResolvePrefsPath(GroupSlot slot, AccountModel account)
    {
        if (!string.IsNullOrWhiteSpace(slot.OverridePrefsPath))
            return slot.OverridePrefsPath;
        if (!string.IsNullOrWhiteSpace(account.PrefsPath))
            return account.PrefsPath;
        return _config.Settings.MasterPrefsPath;
    }

    private string ResolveServerName(GroupSlot slot, AccountModel account)
    {
        if (!string.IsNullOrWhiteSpace(slot.ServerName))
            return slot.ServerName;
        if (!string.IsNullOrWhiteSpace(account.ServerName))
            return account.ServerName;
        return "Shadowdale [US]";
    }

    private async Task<Process?> LaunchWithRetryAsync(AccountModel account, string charName, string serverName, string prefsPath, IProgress<string>? progress, CancellationToken ct)
    {
        int attempt = 0;
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            attempt++;
            var proc = await LaunchDdoDirectAsync(account, charName, serverName, prefsPath);
            if (proc != null) return proc;
            progress?.Report($"Attempt {attempt} failed, retrying in 5s...");
            try { await Task.Delay(5000, ct); } catch (OperationCanceledException) { throw; }
        }
    }

    private HashSet<IntPtr> SnapshotDdoWindowHandles()
    {
        var set = new HashSet<IntPtr>();
        NativeMethods.EnumWindows((hWnd, lParam) =>
        {
            if (!NativeMethods.IsWindowVisible(hWnd))
                return true;

            var classBuilder = new StringBuilder(256);
            NativeMethods.GetClassName(hWnd, classBuilder, 256);
            string className = classBuilder.ToString();

            var titleBuilder = new StringBuilder(256);
            NativeMethods.GetWindowText(hWnd, titleBuilder, 256);
            string title = titleBuilder.ToString();

            bool matches = false;
            if (!string.IsNullOrWhiteSpace(_config.Settings.WindowClassFilter) &&
                className.IndexOf(_config.Settings.WindowClassFilter, StringComparison.OrdinalIgnoreCase) >= 0)
                matches = true;
            if (!string.IsNullOrWhiteSpace(_config.Settings.WindowTitleFilter) &&
                title.IndexOf(_config.Settings.WindowTitleFilter, StringComparison.OrdinalIgnoreCase) >= 0)
                matches = true;

            if (matches)
                set.Add(hWnd);

            return true;
        }, IntPtr.Zero);
        return set;
    }

    private async Task<IntPtr> WaitForNewWindowAsync(HashSet<IntPtr> existing, List<IntPtr> alreadyFound, CancellationToken ct, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
        {
            await Task.Delay(250, ct);

            IntPtr found = IntPtr.Zero;
            NativeMethods.EnumWindows((hWnd, lParam) =>
            {
                if (!NativeMethods.IsWindowVisible(hWnd))
                    return true;

                if (existing.Contains(hWnd) || alreadyFound.Contains(hWnd))
                    return true;

                var classBuilder = new StringBuilder(256);
                NativeMethods.GetClassName(hWnd, classBuilder, 256);
                string className = classBuilder.ToString();

                var titleBuilder = new StringBuilder(256);
                NativeMethods.GetWindowText(hWnd, titleBuilder, 256);
                string title = titleBuilder.ToString();

                bool matches = false;
                if (!string.IsNullOrWhiteSpace(_config.Settings.WindowClassFilter) &&
                    className.IndexOf(_config.Settings.WindowClassFilter, StringComparison.OrdinalIgnoreCase) >= 0)
                    matches = true;
                if (!string.IsNullOrWhiteSpace(_config.Settings.WindowTitleFilter) &&
                    title.IndexOf(_config.Settings.WindowTitleFilter, StringComparison.OrdinalIgnoreCase) >= 0)
                    matches = true;

                if (matches)
                {
                    found = hWnd;
                    return false;
                }

                return true;
            }, IntPtr.Zero);

            if (found != IntPtr.Zero)
                return found;
        }

        return IntPtr.Zero;
    }
}
