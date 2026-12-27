using Newtonsoft.Json;

namespace DdoLauncher.Models;

public class LaunchGroup
{
    [JsonProperty("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

    [JsonProperty("name")]
    public string Name { get; set; } = "";

    [JsonProperty("slots")]
    public List<GroupSlot> Slots { get; set; } = new();

    [JsonProperty("launchDelayMs")]
    public int LaunchDelayMs { get; set; } = 3000;
}
