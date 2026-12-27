using Newtonsoft.Json;
using DdoLauncher.Models;

namespace DdoLauncher.Services;

public class ConfigService
{
    private readonly string _configPath;
    private AppSettings _settings = new();

    public AppSettings Settings => _settings;

    public ConfigService()
    {
        string appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DdoLauncher");
        Directory.CreateDirectory(appData);
        _configPath = Path.Combine(appData, "config.json");
    }

    public void Load()
    {
        if (File.Exists(_configPath))
        {
            try
            {
                string json = File.ReadAllText(_configPath);
                _settings = JsonConvert.DeserializeObject<AppSettings>(json) ?? new AppSettings();
            }
            catch
            {
                _settings = new AppSettings();
            }
        }
    }

    public void Save()
    {
        string json = JsonConvert.SerializeObject(_settings, Formatting.Indented);
        File.WriteAllText(_configPath, json);
    }

    public AccountModel AddAccount(AccountModel account)
    {
        _settings.Accounts.Add(account);
        Save();
        return account;
    }

    public void DeleteAccount(string id)
    {
        _settings.Accounts.RemoveAll(a => a.Id == id);
        foreach (var g in _settings.Groups)
            g.Slots.RemoveAll(s => s.AccountId == id);
        Save();
    }

    public AccountModel FindAccount(string id) =>
        _settings.Accounts.FirstOrDefault(a => a.Id == id) ?? new AccountModel { Label = "Deleted Account" };

    public LaunchGroup AddGroup(LaunchGroup group)
    {
        _settings.Groups.Add(group);
        Save();
        return group;
    }

    public void DeleteGroup(string id)
    {
        _settings.Groups.RemoveAll(g => g.Id == id);
        Save();
    }

    public string GetLauncherPath()
    {
        if (string.IsNullOrWhiteSpace(_settings.GameDirectory))
            return "";
        return Path.Combine(_settings.GameDirectory, _settings.ClientExe);
    }

    public string GetDndClientIniPath()
    {
        if (string.IsNullOrWhiteSpace(_settings.GameDirectory))
            return "";
        return Path.Combine(_settings.GameDirectory, "dndclient.ini");
    }

    public string GetDdoDocumentsFolder()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Dungeons and Dragons Online");
    }
}
