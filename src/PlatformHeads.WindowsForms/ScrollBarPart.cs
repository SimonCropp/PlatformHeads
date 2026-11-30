namespace PlatformHeads;

/// <summary>
/// The parts of a <see cref="PaletteScrollBar"/> the pointer can be over or have pressed, from the
/// end it starts at: the top of a vertical one, and the left of a horizontal one or the right where
/// the app reads right to left.
/// </summary>
public enum ScrollBarPart
{
    None,
    BackArrow,
    BeforeThumb,
    Thumb,
    AfterThumb,
    ForwardArrow
}
