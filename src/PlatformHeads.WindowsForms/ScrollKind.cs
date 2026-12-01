namespace PlatformHeads;

/// <summary>
/// What of a <see cref="PaletteScrollBar"/> the user moved it by.
/// </summary>
public enum ScrollKind
{
    /// <summary>
    /// To a value: the thumb dragged, the track clicked with Shift held, the wheel, or a screen
    /// reader setting it.
    /// </summary>
    Position,
    LineBack,
    LineOn,
    PageBack,
    PageOn
}
