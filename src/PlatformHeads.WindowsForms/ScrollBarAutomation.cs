namespace PlatformHeads;

/// <summary>
/// A <see cref="PaletteScrollBar"/> to UI Automation, which Narrator reads. Without it the bar is a
/// nameless pane there, whatever <see cref="Control.AccessibleRole"/> says: WinForms answers only for
/// the controls it draws itself, and what a control says of itself goes to the older MSAA alone.
/// </summary>
[ComVisible(true)]
sealed class ScrollBarAutomation(PaletteScrollBar bar) :
    IUiaSimple,
    IUiaFragment,
    IUiaFragmentRoot,
    IUiaRangeValue
{
    ScrollBarPartAutomation[]? parts;

    // Made once, since a client compares the elements it is given
    ScrollBarPartAutomation[] Parts =>
        parts ??= [.. PaletteScrollBar.Parts.Select(_ => new ScrollBarPartAutomation(bar, this, _))];

    public ScrollBarPartAutomation? Part(int index)
    {
        if (index < 0 || index >= Parts.Length)
        {
            return null;
        }

        return Parts[index];
    }

    // The bar's thread answers, whichever thread of the client asked
    public int ProviderOptions => Uia.ServerSideOnItsThread;

    public IUiaSimple? HostProvider
    {
        get
        {
            Marshal.ThrowExceptionForHR(Uia.HostProvider(bar.Handle, out var provider));
            return provider;
        }
    }

    public object? GetPatternProvider(int patternId)
    {
        if (patternId == Uia.RangeValuePattern)
        {
            return this;
        }

        return null;
    }

    public object? GetPropertyValue(int propertyId)
    {
        if (propertyId == Uia.ControlType)
        {
            return Uia.ScrollBar;
        }

        if (propertyId == Uia.Name)
        {
            return bar.AccessibleName;
        }

        if (propertyId == Uia.AutomationId)
        {
            return bar.Name;
        }

        if (propertyId == Uia.OrientationProperty)
        {
            // One across and two down, where nought is neither
            var orientation = bar.Horizontal ? 1 : 2;
            return orientation;
        }

        // The fields and the rows are read and the bar stepped over, as a native one is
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

    // Both from the window
    public UiaRect BoundingRectangle => default;

    public int[]? GetRuntimeId() => null;

    public IUiaFragmentRoot FragmentRoot => this;

    public object[]? GetEmbeddedFragmentRoots() => null;

    public void SetFocus()
    {
    }

    public IUiaFragment? GetFocus() => null;

    public IUiaFragment? Navigate(int direction) =>
        direction switch
        {
            Uia.FirstChild => Parts[0],
            Uia.LastChild => Parts[^1],
            _ => null
        };

    public IUiaFragment ElementProviderFromPoint(double x, double y)
    {
        var part = bar.Hit(bar.PointToClient(new((int) x, (int) y)));
        if (Part(Array.IndexOf(PaletteScrollBar.Parts, part)) is { } found)
        {
            return found;
        }

        return this;
    }

    public double Value => bar.Value;

    public double Minimum => 0;

    public double Maximum => bar.MaxValue;

    public double SmallChange => bar.SmallChange;

    public double LargeChange => bar.PageSize;

    public bool IsReadOnly => !bar.Enabled;

    public void SetValue(double value)
    {
        if (!bar.Enabled)
        {
            throw Uia.NotEnabled();
        }

        // Not a number is neither below the one nor above the other
        if (!(value >= 0 && value <= bar.MaxValue))
        {
            throw new ArgumentException("Outside the range of the scroll bar", nameof(value));
        }

        bar.MoveBy((int) Math.Round(value) - bar.Value);
    }

    double raised = bar.Value;

    public void RaiseValue()
    {
        var old = raised;
        raised = bar.Value;
        if (Uia.ClientsAreListening())
        {
            Uia.RaisePropertyChanged(this, Uia.RangeValueValue, old, raised);
        }
    }

    public nint Answer(nint wide, nint @long) =>
        Uia.Return(bar.Handle, wide, @long, this);

    /// <summary>
    /// Lets go of what a client was handed, as the window goes.
    /// </summary>
    public static void Release(nint window) =>
        Uia.Return(window, 0, 0, null);
}
