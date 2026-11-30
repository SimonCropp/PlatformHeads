namespace PlatformHeads;

/// <summary>
/// An arrow, the thumb, or the track on one side of it, to UI Automation. Always the five of them,
/// with one that has no room off screen, as the native bar has them.
/// </summary>
[ComVisible(true)]
sealed class ScrollBarPartAutomation(PaletteScrollBar bar, ScrollBarAutomation root, ScrollBarPart part) :
    IUiaSimple,
    IUiaFragment,
    IUiaInvoke
{
    int Index => Array.IndexOf(PaletteScrollBar.Parts, part);

    public int ProviderOptions => root.ProviderOptions;

    public IUiaSimple? HostProvider => null;

    public object? GetPatternProvider(int patternId)
    {
        if (patternId == Uia.InvokePattern &&
            part != ScrollBarPart.Thumb)
        {
            return this;
        }

        return null;
    }

    public object? GetPropertyValue(int propertyId)
    {
        if (propertyId == Uia.ControlType)
        {
            var type = part == ScrollBarPart.Thumb ? Uia.Thumb : Uia.Button;
            return type;
        }

        if (propertyId == Uia.Name)
        {
            return bar.PartName(part);
        }

        if (propertyId == Uia.AutomationId)
        {
            return part.ToString();
        }

        if (propertyId == Uia.IsEnabled)
        {
            return bar.Enabled;
        }

        if (propertyId == Uia.IsOffscreen)
        {
            return bar.PartBounds(part).IsEmpty;
        }

        if (propertyId == Uia.IsContentElement ||
            propertyId == Uia.IsKeyboardFocusable)
        {
            return false;
        }

        if (propertyId == Uia.IsControlElement)
        {
            return true;
        }

        return null;
    }

    public UiaRect BoundingRectangle
    {
        get
        {
            var bounds = bar.PartBounds(part);
            if (bounds.IsEmpty)
            {
                return default;
            }

            var screen = bar.RectangleToScreen(bounds);
            return new()
            {
                Left = screen.X,
                Top = screen.Y,
                Width = screen.Width,
                Height = screen.Height
            };
        }
    }

    public int[] GetRuntimeId() => [Uia.AppendRuntimeId, (int) part];

    public IUiaFragmentRoot FragmentRoot => root;

    public object[]? GetEmbeddedFragmentRoots() => null;

    public void SetFocus()
    {
    }

    public IUiaFragment? Navigate(int direction) =>
        direction switch
        {
            Uia.Parent => root,
            Uia.NextSibling => root.Part(Index + 1),
            Uia.PreviousSibling => root.Part(Index - 1),
            _ => null
        };

    public void Invoke()
    {
        if (!bar.Enabled)
        {
            throw Uia.NotEnabled();
        }

        bar.Step(part);
    }
}
