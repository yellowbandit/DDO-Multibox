using Newtonsoft.Json;

namespace DdoLauncher.Models;

public class AccountModel
{
    [JsonProperty("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

    [JsonProperty("label")]
    public string Label { get; set; } = "";

    [JsonProperty("username")]
    public string Username { get; set; } = "";

    [JsonProperty("password")]
    public string Password { get; set; } = "";

    [JsonProperty("subscriptionName")]
    public string SubscriptionName { get; set; } = "";

    [JsonProperty("displayName")]
    public string DisplayName { get; set; } = "";

    [JsonProperty("prefsPath")]
    public string PrefsPath { get; set; } = "";

    [JsonProperty("serverName")]
    public string ServerName { get; set; } = "";

    [JsonProperty("characters")]
    public List<CharacterInfo> Characters { get; set; } = new();

    [JsonIgnore]
    public bool HasSubscription => !string.IsNullOrWhiteSpace(SubscriptionName);

    public AccountModel Clone() => new()
    {
        Id = Id,
        Label = Label,
        Username = Username,
        Password = Password,
        SubscriptionName = SubscriptionName,
        DisplayName = DisplayName,
        PrefsPath = PrefsPath,
        ServerName = ServerName,
        Characters = Characters.Select(c => new CharacterInfo
        {
            Name = c.Name,
            Race = c.Race,
            Classes = c.Classes,
            TotalLevel = c.TotalLevel
        }).ToList()
    };
}
