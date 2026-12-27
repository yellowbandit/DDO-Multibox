using Newtonsoft.Json;

namespace DdoLauncher.Models;

public class CharacterInfo
{
    [JsonProperty("name")]
    public string Name { get; set; } = "";

    [JsonProperty("race")]
    public string Race { get; set; } = "";

    [JsonProperty("classes")]
    public string Classes { get; set; } = "";

    [JsonProperty("totalLevel")]
    public int TotalLevel { get; set; }

    [JsonIgnore]
    public string SummaryLabel
    {
        get
        {
            var s = string.IsNullOrEmpty(Classes) ? Name : $"{Name} ({Classes})";
            return TotalLevel > 0 ? $"{s}, Lv{TotalLevel}" : s;
        }
    }

    public override string ToString() => SummaryLabel;
}
