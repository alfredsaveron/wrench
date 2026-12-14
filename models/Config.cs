using System.Text.Json.Serialization;

namespace Wrench.Models;

public sealed class AppConfig
{
    [JsonPropertyName("hotkey")]
    public string Hotkey { get; set; } = "F8";

    [JsonPropertyName("presets")]
    public List<PresetItem> Presets { get; set; } = [];
}
