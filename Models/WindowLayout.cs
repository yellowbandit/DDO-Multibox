using Newtonsoft.Json;

namespace DdoLauncher.Models;

public class WindowRect
{
    [JsonProperty("left")]
    public int Left { get; set; }

    [JsonProperty("top")]
    public int Top { get; set; }

    [JsonProperty("width")]
    public int Width { get; set; }

    [JsonProperty("height")]
    public int Height { get; set; }
}

public class MonitorDisplay
{
    public int Index { get; set; }
    public string Name { get; set; } = "";
    public bool IsPrimary { get; set; }
    public int WorkLeft { get; set; }
    public int WorkTop { get; set; }
    public int WorkWidth { get; set; }
    public int WorkHeight { get; set; }
}
