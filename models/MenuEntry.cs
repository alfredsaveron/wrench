namespace Wrench.Models;

internal sealed class MenuRow
{
    public Rectangle Bounds { get; init; }
    public int? KeyNumber { get; init; }
    public PresetItem? Preset { get; init; }
    public string Label { get; init; } = string.Empty;
    public bool IsSeparator { get; init; }
    public Action? Action { get; init; }

    public bool IsInteractive => !IsSeparator && (Preset is not null || Action is not null);
}
