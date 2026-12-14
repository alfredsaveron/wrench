using System.Text.Json.Serialization;

namespace Wrench.Models;

public sealed class AppConfig
{
    [JsonPropertyName("hotkey")]
    public string Hotkey { get; set; } = "F8";

    [JsonPropertyName("typingDelayMs")]
    public int TypingDelayMs { get; set; } = 35;

    [JsonPropertyName("onlyTargetProcess")]
    public string OnlyTargetProcess { get; set; } = string.Empty;

    [JsonPropertyName("presets")]
    public List<PresetItem> Presets { get; set; } = [];
}
