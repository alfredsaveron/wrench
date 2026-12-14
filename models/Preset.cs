using System.Text.Json.Serialization;

namespace Wrench.Models;

public sealed class PresetItem
{
    private int _lastIndex = -1;

    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    [JsonPropertyName("texts")]
    public List<string> Texts { get; set; } = [];

    public string GetRandomText()
    {
        if (Texts.Count == 0)
        {
            return Text;
        }

        if (Texts.Count == 1)
        {
            return Texts[0];
        }

        int index;
        do
        {
            index = Random.Shared.Next(Texts.Count);
        } while (index == _lastIndex);

        _lastIndex = index;
        return Texts[index];
    }
}
