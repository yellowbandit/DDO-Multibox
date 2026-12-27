using Newtonsoft.Json;

namespace DdoLauncher.Models;

public class GroupSlot
{
    [JsonProperty("accountId")]
    public string AccountId { get; set; } = "";

    [JsonProperty("characterName")]
    public string CharacterName { get; set; } = "";

    [JsonProperty("serverName")]
    public string ServerName { get; set; } = "";

    [JsonProperty("isMaster")]
    public bool IsMaster { get; set; }

    [JsonProperty("useManualPlacement")]
    public bool UseManualPlacement { get; set; }

    [JsonProperty("manualX")]
    public int ManualX { get; set; }

    [JsonProperty("manualY")]
    public int ManualY { get; set; }

    [JsonProperty("manualWidth")]
    public int ManualWidth { get; set; }

    [JsonProperty("manualHeight")]
    public int ManualHeight { get; set; }

    [JsonProperty("overridePrefsPath")]
    public string OverridePrefsPath { get; set; } = "";
}
