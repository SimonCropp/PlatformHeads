namespace PlatformHeads;

/// <summary>
/// An arrow, the thumb, or the track on one side of it, to MSAA.
/// </summary>
sealed class ScrollBarPartAccessibleObject(PaletteScrollBar bar, ScrollBarPart part) :
    AccessibleObject
{
    public override string Name => bar.PartName(part);

    public override AccessibleObject Parent => bar.AccessibilityObject;

    public override AccessibleRole Role
    {
        get
        {
            if (part == ScrollBarPart.Thumb)
            {
                return AccessibleRole.Indicator;
            }

            return AccessibleRole.PushButton;
        }
    }

    public override AccessibleStates State
    {
        get
        {
            var state = AccessibleStates.None;
            if (!bar.Enabled)
            {
                state |= AccessibleStates.Unavailable;
            }

            if (bar.PartBounds(part).IsEmpty)
            {
                state |= AccessibleStates.Invisible;
            }

            return state;
        }
    }

    public override Rectangle Bounds
    {
        get
        {
            var bounds = bar.PartBounds(part);
            if (bounds.IsEmpty)
            {
                return Rectangle.Empty;
            }

            return bar.RectangleToScreen(bounds);
        }
    }

    public override string? DefaultAction
    {
        get
        {
            if (part == ScrollBarPart.Thumb)
            {
                return null;
            }

            return "Press";
        }
    }

    public override void DoDefaultAction()
    {
        if (bar.Enabled)
        {
            bar.Step(part);
        }
    }
}
