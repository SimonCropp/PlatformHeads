namespace PlatformHeads;

/// <summary>
/// The colours a <see cref="PaletteScrollBar" /> is drawn in, from an app's own palette.
/// </summary>
/// <param name="Track">Behind the arrows and the thumb.</param>
/// <param name="Part">The arrows and the thumb at rest.</param>
/// <param name="Hot">Whichever of them is under the pointer or pressed.</param>
public sealed record ScrollBarPalette(
    Color Track,
    Color Part,
    Color Hot);
