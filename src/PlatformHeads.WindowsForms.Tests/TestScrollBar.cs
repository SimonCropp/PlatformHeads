/// <summary>
/// A <see cref="PaletteScrollBar"/> a test presses, drags and holds itself, where the mouse and the
/// timer would.
/// </summary>
sealed class TestScrollBar(Func<ScrollBarPalette> palette, Orientation orientation = Orientation.Vertical) :
    PaletteScrollBar(palette, orientation)
{
    public new void Press(Point point) =>
        base.Press(point);

    public new void PressWithShift(Point point) =>
        base.PressWithShift(point);

    public new void MoveTo(Point point) =>
        base.MoveTo(point);

    public new void Release() =>
        base.Release();

    public void PointerLeaves() =>
        OnMouseLeave(EventArgs.Empty);

    public new void Repeat() =>
        base.Repeat();
}
