namespace PlatformHeads;

/// <summary>
/// A scroll bar drawn by hand, whose arrows are always there. The theme Windows 11 gives
/// the native one has no arrow to draw until the pointer is over the bar, under any of its
/// subclasses, and painting one over it does not last: the fade as the pointer leaves is drawn
/// with no message to the control, so nothing hears that the arrow has gone.
/// <para>
/// A press is tracked with the mouse captured and a timer, so unlike the native bar it holds the
/// thread in no modal loop, and a <see cref="HeadForm"/> has no need of <see cref="HeadForm.ModalFrame"/>
/// while it is held. It asks for its palette each time it draws, so it follows a theme change once
/// it is invalidated, where a native bar waits for a restart.
/// </para>
/// </summary>
public class PaletteScrollBar : Control
{
    const int repeatDelay = 300;
    const int repeatInterval = 50;

    readonly Func<ScrollBarPalette> palette;
    readonly Orientation orientation;
    readonly System.Windows.Forms.Timer repeat = new();
    int total;
    int page = 1;
    ScrollBarPart hot;
    ScrollBarPart pressed;
    Point pointer;
    int grabbedAt;
    int wheel;
    ScrollBarAutomation? automation;

    /// <summary>
    /// Raised when the user moves the bar, and not by <see cref="Apply"/>. A line or a page is said
    /// to be one however near the end it stopped.
    /// </summary>
    public event Action<ScrollMove>? Scrolled;

    public PaletteScrollBar(Func<ScrollBarPalette> palette, Orientation orientation = Orientation.Vertical)
    {
        this.palette = palette;
        this.orientation = orientation;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        // A click is for the bar alone: the rows or the field being typed in keep the focus. Nor is
        // the second of two quick ones a double click, which would not be another step.
        SetStyle(ControlStyles.Selectable | ControlStyles.StandardDoubleClick, false);
        TabStop = false;
        AccessibleRole = AccessibleRole.ScrollBar;
        AccessibleName = orientation.ToString();
        FitThickness();
        repeat.Tick += (_, _) => Repeat();
    }

    /// <summary>
    /// How far along it is, from 0 to <see cref="MaxValue"/>.
    /// </summary>
    public int Value { get; private set; }

    /// <summary>
    /// How far an arrow moves. A notch of the wheel is three.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SmallChange { get; set; } = 1;

    public int MaxValue => Math.Max(0, total - page);

    /// <summary>
    /// What there is to scroll, how much of it shows, and where it is, all in whatever unit the app
    /// scrolls by. The value is clamped, and <see cref="Scrolled"/> is not raised.
    /// </summary>
    public void Apply(int total, int page, int value)
    {
        page = Math.Max(1, page);
        value = Math.Clamp(value, 0, Math.Max(0, total - page));
        if (this.total == total &&
            this.page == page &&
            Value == value)
        {
            return;
        }

        var moved = Value != value;
        this.total = total;
        this.page = page;
        Value = value;
        Invalidate();
        if (moved)
        {
            NotifyValue();
        }
    }

    internal bool Horizontal => orientation == Orientation.Horizontal;

    /// <summary>
    /// How thick Windows has a bar on the display it is on, whatever docks or rescales this one.
    /// </summary>
    int Thickness
    {
        get
        {
            if (Horizontal)
            {
                return SystemInformation.GetHorizontalScrollBarHeightForDpi(DeviceDpi);
            }

            return SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi);
        }
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        if (Horizontal)
        {
            base.SetBoundsCore(x, y, width, Thickness, specified | BoundsSpecified.Height);
            return;
        }

        base.SetBoundsCore(x, y, Thickness, height, specified | BoundsSpecified.Width);
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        FitThickness();
        Invalidate();
    }

    void FitThickness()
    {
        if (Horizontal)
        {
            Height = Thickness;
            return;
        }

        Width = Thickness;
    }

    /// <summary>
    /// A horizontal bar in a right to left app starts at the right, as the native one does, and
    /// everything along it is measured from there.
    /// </summary>
    bool Mirrored => Horizontal && RightToLeft == RightToLeft.Yes;

    int Length
    {
        get
        {
            if (Horizontal)
            {
                return Width;
            }

            return Height;
        }
    }

    int Breadth
    {
        get
        {
            if (Horizontal)
            {
                return Height;
            }

            return Width;
        }
    }

    /// <summary>
    /// How far along the bar a point is, from the end it starts at.
    /// </summary>
    int Along(Point point)
    {
        if (Mirrored)
        {
            return Width - 1 - point.X;
        }

        if (Horizontal)
        {
            return point.X;
        }

        return point.Y;
    }

    int ArrowLength => Math.Min(Breadth, Length / 2);

    int TrackLength => Length - 2 * ArrowLength;

    int ThumbLength
    {
        get
        {
            var share = (int) ((long) TrackLength * page / Math.Max(total, page));
            return Math.Min(TrackLength, Math.Max(share, LogicalToDeviceUnits(20)));
        }
    }

    int Travel => TrackLength - ThumbLength;

    int ThumbStart
    {
        get
        {
            if (pressed == ScrollBarPart.Thumb)
            {
                // Under the pointer rather than at the value, which moves a whole row at a time
                return Math.Clamp(Along(pointer) - grabbedAt, ArrowLength, ArrowLength + Travel);
            }

            return ArrowLength + (int) ((long) Travel * Value / Math.Max(1, MaxValue));
        }
    }

    public ScrollBarPart Hit(Point point)
    {
        if (!ClientRectangle.Contains(point))
        {
            return ScrollBarPart.None;
        }

        var along = Along(point);
        if (along < ArrowLength)
        {
            return ScrollBarPart.BackArrow;
        }

        if (along >= Length - ArrowLength)
        {
            return ScrollBarPart.ForwardArrow;
        }

        var start = ThumbStart;
        if (along < start)
        {
            return ScrollBarPart.BeforeThumb;
        }

        if (along >= start + ThumbLength)
        {
            return ScrollBarPart.AfterThumb;
        }

        return ScrollBarPart.Thumb;
    }

    protected void Press(Point point)
    {
        pointer = point;
        var part = Hit(point);
        grabbedAt = Along(point) - ThumbStart;
        pressed = part;
        hot = part;
        Invalidate();
        if (part is ScrollBarPart.None or ScrollBarPart.Thumb)
        {
            return;
        }

        Step(part);
        repeat.Interval = repeatDelay;
        repeat.Start();
    }

    /// <summary>
    /// A press with Shift held, which on the track brings the thumb's middle to the pointer and
    /// holds it there to drag, as the native bar does. On any other part it is a press.
    /// </summary>
    protected void PressWithShift(Point point)
    {
        if (Hit(point) is not (ScrollBarPart.BeforeThumb or ScrollBarPart.AfterThumb))
        {
            Press(point);
            return;
        }

        pressed = ScrollBarPart.Thumb;
        hot = ScrollBarPart.Thumb;
        grabbedAt = ThumbLength / 2;
        MoveTo(point);
    }

    protected void MoveTo(Point point)
    {
        pointer = point;
        if (pressed == ScrollBarPart.Thumb)
        {
            if (Travel > 0)
            {
                var offset = Math.Clamp(Along(point) - grabbedAt - ArrowLength, 0, Travel);
                // Rounded, so the last row is reached at the end of the track and not past it
                Set((int) (((long) offset * MaxValue + Travel / 2) / Travel), ScrollKind.Position);
            }

            Invalidate();
            return;
        }

        var part = Hit(point);
        if (hot != part)
        {
            hot = part;
            Invalidate();
        }
    }

    protected void Release()
    {
        repeat.Stop();
        if (pressed == ScrollBarPart.None)
        {
            return;
        }

        pressed = ScrollBarPart.None;
        hot = Hit(pointer);
        Invalidate();
    }

    /// <summary>
    /// What an arrow or the track does again while it is held, as long as the pointer is still on
    /// it. The track stops being under the pointer once the thumb has reached it.
    /// </summary>
    protected void Repeat()
    {
        repeat.Interval = repeatInterval;
        if (Hit(pointer) == pressed)
        {
            Step(pressed);
        }
    }

    /// <summary>
    /// A turn of the wheel, over the bar or over what it scrolls. What is short of one step is kept
    /// for the next, or the small deltas of a touchpad would each round to nothing.
    /// </summary>
    public void Wheel(int delta)
    {
        wheel -= delta * SmallChange * 3;
        var steps = wheel / SystemInformation.MouseWheelScrollDelta;
        wheel -= steps * SystemInformation.MouseWheelScrollDelta;
        Set(Value + steps, ScrollKind.Position);
    }

    /// <summary>
    /// The wheel tilted, or a touchpad swiped sideways, over a horizontal bar or over what it
    /// scrolls. Away from the start is a positive delta here and a negative one of
    /// <see cref="Wheel"/>, as it is in the messages.
    /// </summary>
    public void Tilt(int delta) =>
        Wheel(Mirrored ? delta : -delta);

    const int horizontalWheel = 0x020E;
    const int getObject = 0x003D;

    protected override void WndProc(ref Message m)
    {
        // Only the low half says which object, and a sender may not have extended its sign
        if (m.Msg == getObject &&
            (int) (long) m.LParam == Uia.RootObject)
        {
            automation ??= new(this);
            m.Result = automation.Answer(m.WParam, m.LParam);
            return;
        }

        // WinForms raises nothing for the sideways wheel
        if (m.Msg == horizontalWheel &&
            Horizontal)
        {
            Tilt((short) ((long) m.WParam >> 16));
            // Handled, or it goes on to the parent, which may scroll by it as well
            m.Result = 1;
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnRightToLeftChanged(EventArgs e)
    {
        base.OnRightToLeftChanged(e);
        Invalidate();
    }

    internal void Step(ScrollBarPart part)
    {
        switch (part)
        {
            case ScrollBarPart.BackArrow:
                Set(Value - SmallChange, ScrollKind.LineBack);
                break;
            case ScrollBarPart.ForwardArrow:
                Set(Value + SmallChange, ScrollKind.LineOn);
                break;
            case ScrollBarPart.BeforeThumb:
                Set(Value - page, ScrollKind.PageBack);
                break;
            case ScrollBarPart.AfterThumb:
                Set(Value + page, ScrollKind.PageOn);
                break;
        }
    }

    void Set(int value, ScrollKind kind)
    {
        value = Math.Clamp(value, 0, MaxValue);
        if (Value == value)
        {
            return;
        }

        Value = value;
        Invalidate();
        NotifyValue();
        Scrolled?.Invoke(new(value, kind));
    }

    /// <summary>
    /// What a screen reader is shown of the bar, from the end it starts at.
    /// </summary>
    internal static readonly ScrollBarPart[] Parts =
    [
        ScrollBarPart.BackArrow,
        ScrollBarPart.BeforeThumb,
        ScrollBarPart.Thumb,
        ScrollBarPart.AfterThumb,
        ScrollBarPart.ForwardArrow
    ];

    internal int PageSize => page;

    internal void MoveBy(int change) =>
        Set(Value + change, ScrollKind.Position);

    /// <summary>
    /// Where a part is on the control, and empty where it has no room.
    /// </summary>
    internal Rectangle PartBounds(ScrollBarPart part)
    {
        var start = ThumbStart;
        var end = start + ThumbLength;
        var last = Length - ArrowLength;
        var (from, to) = part switch
        {
            ScrollBarPart.BackArrow => (0, ArrowLength),
            ScrollBarPart.BeforeThumb => (ArrowLength, start),
            ScrollBarPart.Thumb => (start, end),
            ScrollBarPart.AfterThumb => (end, last),
            _ => (last, Length)
        };
        if (to <= from)
        {
            return Rectangle.Empty;
        }

        return Place(from, to - from, 0, Breadth);
    }

    /// <summary>
    /// As the native bar names them, by the way each moves what is on screen.
    /// </summary>
    internal string PartName(ScrollBarPart part)
    {
        if (part == ScrollBarPart.Thumb)
        {
            return "Position";
        }

        var back = part is ScrollBarPart.BackArrow or ScrollBarPart.BeforeThumb;
        var arrow = part is ScrollBarPart.BackArrow or ScrollBarPart.ForwardArrow;
        if (Horizontal)
        {
            var left = back != Mirrored;
            return $"{(arrow ? "Column" : "Page")} {(left ? "left" : "right")}";
        }

        return $"{(arrow ? "Line" : "Page")} {(back ? "up" : "down")}";
    }

    protected override AccessibleObject CreateAccessibilityInstance() =>
        new ScrollBarAccessibleObject(this);

    void NotifyValue()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
        // Only once something has asked for it, or every scroll of an app nothing is reading
        // would load UI Automation
        automation?.RaiseValue();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (automation is not null)
        {
            ScrollBarAutomation.Release(Handle);
            automation = null;
        }

        base.OnHandleDestroyed(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            if (ModifierKeys.HasFlag(Keys.Shift))
            {
                PressWithShift(e.Location);
            }
            else
            {
                Press(e.Location);
            }
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        MoveTo(e.Location);
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            Release();
        }

        base.OnMouseUp(e);
    }

    // The press ends with the capture too, however it went: a dialog that opened over the window
    // would otherwise leave an arrow repeating with no release to come.
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if (!Capture)
        {
            Release();
        }

        base.OnMouseCaptureChanged(e);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        if (!Visible)
        {
            Release();
            wheel = 0;
        }

        base.OnVisibleChanged(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        hot = ScrollBarPart.None;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        Wheel(e.Delta);
        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }

        base.OnMouseWheel(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        var colors = palette();
        graphics.Clear(colors.Track);
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var inset = LogicalToDeviceUnits(5);
        var thickness = Breadth - 2 * inset;
        if (thickness > 0 &&
            ThumbLength > 0)
        {
            using var brush = new SolidBrush(PartColor(colors, ScrollBarPart.Thumb));
            graphics.FillRoundedRectangle(brush, Place(ThumbStart, ThumbLength, inset, thickness), new(thickness, thickness));
        }

        DrawArrow(graphics, colors, ScrollBarPart.BackArrow, ArrowLength / 2f, -1);
        DrawArrow(graphics, colors, ScrollBarPart.ForwardArrow, Length - ArrowLength / 2f, 1);
    }

    /// <summary>
    /// Where something along the bar is drawn.
    /// </summary>
    Rectangle Place(int along, int length, int across, int thickness)
    {
        if (Mirrored)
        {
            return new(Width - along - length, across, length, thickness);
        }

        if (Horizontal)
        {
            return new(along, across, length, thickness);
        }

        return new(across, along, thickness, length);
    }

    void DrawArrow(Graphics graphics, ScrollBarPalette colors, ScrollBarPart part, float middle, int direction)
    {
        var across = Breadth / 2f;
        var half = Breadth * 0.24f;
        var rise = Breadth * 0.14f * direction;
        using var brush = new SolidBrush(PartColor(colors, part));
        graphics.FillPolygon(
            brush,
            PlacePoint(middle - rise, across - half),
            PlacePoint(middle - rise, across + half),
            PlacePoint(middle + rise, across));
    }

    PointF PlacePoint(float along, float across)
    {
        if (Mirrored)
        {
            return new(Width - along, across);
        }

        if (Horizontal)
        {
            return new(along, across);
        }

        return new(across, along);
    }

    Color PartColor(ScrollBarPalette colors, ScrollBarPart part)
    {
        if (pressed == part ||
            (pressed == ScrollBarPart.None && hot == part))
        {
            return colors.Hot;
        }

        return colors.Part;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            repeat.Dispose();
        }

        base.Dispose(disposing);
    }
}
