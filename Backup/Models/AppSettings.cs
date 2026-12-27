using Newtonsoft.Json;

namespace DdoLauncher.Models;

public class AppSettings
{
    [JsonProperty("gameDirectory")]
    public string GameDirectory { get; set; } = "";

    [JsonProperty("masterPrefsPath")]
    public string MasterPrefsPath { get; set; } = "";

    [JsonProperty("slavePrefsPath")]
    public string SlavePrefsPath { get; set; } = "";

    [JsonProperty("accounts")]
    public List<AccountModel> Accounts { get; set; } = new();

    [JsonProperty("groups")]
    public List<LaunchGroup> Groups { get; set; } = new();

    [JsonProperty("windowLayouts")]
    public Dictionary<string, WindowRect> WindowLayouts { get; set; } = new();

    [JsonProperty("autoLayoutMonitor")]
    public int AutoLayoutMonitor { get; set; }

    [JsonProperty("launcherExe")]
    public string ClientExe { get; set; } = "";

    [JsonProperty("defaultLaunchDelay")]
    public int DefaultLaunchDelay { get; set; } = 3000;

    [JsonProperty("marginPixels")]
    public int MarginPixels { get; set; } = 20;

    [JsonProperty("masterMonitor")]
    public int MasterMonitor { get; set; } = 1;

    [JsonProperty("slaveMonitor")]
    public int SlaveMonitor { get; set; } = 2;

    [JsonProperty("windowRefreshInterval")]
    public int WindowRefreshInterval { get; set; } = 3000;

    [JsonProperty("windowClassFilter")]
    public string WindowClassFilter { get; set; } = "DDO";

    [JsonProperty("windowTitleFilter")]
    public string WindowTitleFilter { get; set; } = "Dungeons and Dragons Online";
}
