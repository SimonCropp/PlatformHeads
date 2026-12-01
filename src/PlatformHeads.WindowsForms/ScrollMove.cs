namespace PlatformHeads;

/// <summary>
/// The user moving a <see cref="PaletteScrollBar"/>.
/// </summary>
/// <param name="Value">How far along it now is.</param>
/// <param name="Kind">
/// How it got there, for an app whose own line or page is not just <see cref="PaletteScrollBar.SmallChange"/>
/// or what shows.
/// </param>
public readonly record struct ScrollMove(int Value, ScrollKind Kind);
