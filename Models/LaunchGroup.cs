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

    public LaunchGroup CloneForNew(string newName)
    {
        return new LaunchGroup
        {
            Name = newName,
            Slots = Slots.Select(s => new GroupSlot
            {
                AccountId = s.AccountId,
                CharacterName = s.CharacterName,
                ServerName = s.ServerName,
                IsMaster = s.IsMaster,
                UseManualPlacement = s.UseManualPlacement,
                ManualX = s.ManualX,
                ManualY = s.ManualY,
                ManualWidth = s.ManualWidth,
                ManualHeight = s.ManualHeight,
                OverridePrefsPath = s.OverridePrefsPath
            }).ToList(),
            LaunchDelayMs = LaunchDelayMs
        };
    }
}
