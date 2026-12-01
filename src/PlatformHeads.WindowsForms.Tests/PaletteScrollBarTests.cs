/// <summary>
/// The bar's presses, drags and wheel, driven without the mouse of whoever runs the tests.
/// </summary>
[TUnit.Core.Executors.STAThreadExecutor]
public class PaletteScrollBarTests
{
    static readonly ScrollBarPalette dark = new(
        Track: Color.FromArgb(32, 32, 32),
        Part: Color.FromArgb(140, 140, 140),
        Hot: Color.FromArgb(212, 212, 212));

    static readonly ScrollBarPalette light = new(
        Track: Color.FromArgb(240, 240, 240),
        Part: Color.FromArgb(110, 110, 110),
        Hot: Color.FromArgb(32, 32, 32));

    [Test]
    public async Task ArrowsStepAndReport()
    {
        using var bar = Bar(value: 10);
        var moves = Moves(bar);
        bar.Press(new(5, bar.Height - 3));
        bar.Release();
        bar.Press(new(5, 3));
        bar.Release();
        await Assert.That(moves).IsEquivalentTo([11, 10], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ArrowsStopAtTheEnds()
    {
        using var bar = Bar(value: 0);
        var moves = Moves(bar);
        bar.Press(new(5, 3));
        bar.Release();
        await Assert.That(moves).IsEmpty();

        bar.Apply(100, 20, 80);
        bar.Press(new(5, bar.Height - 3));
        bar.Release();
        await Assert.That(moves).IsEmpty();
    }

    [Test]
    public async Task AHeldArrowRepeatsOnlyWhileThePointerIsOnIt()
    {
        using var bar = Bar(value: 10);
        bar.Press(new(5, 3));
        bar.Repeat();
        await Assert.That(bar.Value).IsEqualTo(8);

        bar.MoveTo(new(500, 3));
        bar.Repeat();
        await Assert.That(bar.Value).IsEqualTo(8);
    }

    [Test]
    public async Task AHeldTrackPagesUntilTheThumbReachesThePointer()
    {
        using var bar = Bar(value: 0);
        var point = new Point(5, bar.Height / 2);
        bar.Press(point);
        await Assert.That(bar.Value).IsEqualTo(20);

        for (var i = 0; i < 20; i++)
        {
            bar.Repeat();
        }

        await Assert.That(bar.Hit(point)).IsEqualTo(ScrollBarPart.Thumb);
    }

    [Test]
    public async Task TheThumbDragsToBothEnds()
    {
        using var bar = Bar(value: 0);
        var grab = new Point(5, bar.Width + 5);
        await Assert.That(bar.Hit(grab)).IsEqualTo(ScrollBarPart.Thumb);

        bar.Press(grab);
        bar.MoveTo(new(5, 10_000));
        await Assert.That(bar.Value).IsEqualTo(80);

        bar.MoveTo(new(5, -10_000));
        await Assert.That(bar.Value).IsEqualTo(0);
    }

    // The thumb's middle comes to the pointer, both ways along the track, and is then dragged.
    [Test]
    [Arguments(Orientation.Vertical, false)]
    [Arguments(Orientation.Horizontal, false)]
    [Arguments(Orientation.Horizontal, true)]
    public async Task ShiftOnTheTrackBringsTheThumbThere(Orientation orientation, bool mirrored)
    {
        using var bar = new TestScrollBar(() => dark, orientation)
        {
            RightToLeft = mirrored ? RightToLeft.Yes : RightToLeft.No,
            Size = new(400, 400)
        };
        bar.Apply(10_000, 100, 0);
        var moves = Moves(bar);

        Point At(int along)
        {
            if (mirrored)
            {
                return new(bar.Width - 1 - along, 5);
            }

            if (orientation == Orientation.Horizontal)
            {
                return new(along, 5);
            }

            return new(5, along);
        }

        var middle = At(200);
        await Assert.That(bar.Hit(middle)).IsEqualTo(ScrollBarPart.AfterThumb);
        bar.PressWithShift(middle);
        await Assert.That(moves.Count).IsEqualTo(1);
        await Assert.That(bar.Value).IsBetween(4900, 5000);
        await Assert.That(bar.Hit(middle)).IsEqualTo(ScrollBarPart.Thumb);

        // Held, it moves nothing by itself, and follows the pointer.
        bar.Repeat();
        await Assert.That(moves.Count).IsEqualTo(1);
        bar.MoveTo(At(300));
        await Assert.That(bar.Value).IsGreaterThan(7000);
        bar.Release();

        // Back along the track, and past the end.
        bar.PressWithShift(middle);
        await Assert.That(bar.Value).IsBetween(4900, 5000);
        bar.Release();
        bar.PressWithShift(At(399 - Math.Min(bar.Width, bar.Height)));
        await Assert.That(bar.Value).IsEqualTo(bar.MaxValue);
        bar.Release();
    }

    // What moved it, an arrow or the track still a line or a page when cut short by the end.
    [Test]
    public async Task AMoveSaysWhatMadeIt()
    {
        using var bar = Bar(value: 30);
        var moves = new List<ScrollMove>();
        bar.Scrolled += moves.Add;

        void Press(Point point)
        {
            bar.Press(point);
            bar.Release();
        }

        var back = new Point(5, 3);
        var on = new Point(5, bar.Height - 3);
        var pageBack = new Point(5, bar.Width + 1);
        var pageOn = new Point(5, bar.Height - bar.Width - 2);
        Press(back);
        Press(on);
        Press(pageBack);
        Press(pageOn);
        bar.Apply(100, 20, 70);
        Press(pageOn);
        Press(on);
        Press(pageOn);
        bar.Apply(100, 20, 0);
        Press(back);
        bar.PressWithShift(pageOn);
        bar.Release();
        bar.Wheel(120);
        bar.Apply(100, 20, 0);
        bar.Press(new(5, bar.Width + 5));
        bar.MoveTo(new(5, 10_000));
        bar.Release();

        List<ScrollMove> expected =
        [
            new(29, ScrollKind.LineBack),
            new(30, ScrollKind.LineOn),
            new(10, ScrollKind.PageBack),
            new(30, ScrollKind.PageOn),
            new(80, ScrollKind.PageOn),
            new(80, ScrollKind.Position),
            new(77, ScrollKind.Position),
            new(80, ScrollKind.Position)
        ];
        await Assert.That(moves).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ShiftElsewhereIsAPress()
    {
        using var bar = Bar(value: 10);
        bar.PressWithShift(new(5, 3));
        bar.Repeat();
        bar.Release();
        await Assert.That(bar.Value).IsEqualTo(8);

        bar.Apply(100, 20, 0);
        var grab = new Point(5, bar.Width + 5);
        await Assert.That(bar.Hit(grab)).IsEqualTo(ScrollBarPart.Thumb);
        bar.PressWithShift(grab);
        await Assert.That(bar.Value).IsEqualTo(0);
        bar.MoveTo(new(5, 10_000));
        await Assert.That(bar.Value).IsEqualTo(80);
    }

    // The small deltas of a touchpad, each less than a step.
    [Test]
    public async Task PartWheelNotchesAddUp()
    {
        using var bar = Bar(value: 10);
        for (var i = 0; i < 12; i++)
        {
            bar.Wheel(-10);
        }

        await Assert.That(bar.Value).IsEqualTo(13);
    }

    [Test]
    public async Task ApplyClampsAndDoesNotReport()
    {
        using var bar = Bar(value: 0);
        var moves = Moves(bar);
        bar.Apply(100, 20, 500);
        await Assert.That(bar.Value).IsEqualTo(80);
        await Assert.That(moves).IsEmpty();
    }

    /// <summary>
    /// What the native bar does not do: the pointer is nowhere near, and the arrows are drawn. In the
    /// palette as it is by then, rather than as it was when the bar was made.
    /// </summary>
    [Test]
    public async Task ArrowsAreDrawnWithThePointerElsewhereInThePaletteOfTheMoment()
    {
        var palette = dark;
        using var bar = new TestScrollBar(() => palette)
        {
            Height = 400
        };
        bar.Apply(100, 20, 10);
        foreach (var current in new[] { dark, light })
        {
            palette = current;
            using var bitmap = new Bitmap(bar.Width, bar.Height);
            bar.DrawToBitmap(bitmap, bar.ClientRectangle);
            var middle = bar.Width / 2;
            await Assert.That(bitmap.GetPixel(middle, middle)).IsEqualTo(current.Part);
            await Assert.That(bitmap.GetPixel(middle, bar.Height - 1 - middle)).IsEqualTo(current.Part);
            await Assert.That(bitmap.GetPixel(0, bar.Height / 2)).IsEqualTo(current.Track);
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AHorizontalBarStepsPagesAndDrags(bool mirrored)
    {
        using var bar = Horizontal(40, mirrored);
        var moves = Moves(bar);
        bar.Press(At(bar, bar.Width - 3));
        bar.Release();
        bar.Press(At(bar, 3));
        bar.Release();
        bar.Press(At(bar, bar.Width - bar.Height - 3));
        bar.Release();
        bar.Press(At(bar, bar.Height + 3));
        bar.Release();
        await Assert.That(moves).IsEquivalentTo([41, 40, 60, 40], TUnit.Assertions.Enums.CollectionOrdering.Matching);

        var middle = At(bar, bar.Width / 2);
        await Assert.That(bar.Hit(middle)).IsEqualTo(ScrollBarPart.Thumb);
        bar.Press(middle);
        bar.MoveTo(At(bar, 10_000));
        await Assert.That(bar.Value).IsEqualTo(80);

        // Off to the side of the bar, which is not along it
        bar.MoveTo(new(At(bar, -10_000).X, 5_000));
        await Assert.That(bar.Value).IsEqualTo(0);
    }

    [Test]
    public async Task EachWayRoundKeepsItsThickness()
    {
        using var vertical = Bar(0);
        vertical.Size = new(300, 300);
        using var horizontal = Horizontal(0);
        horizontal.Size = new(300, 300);
        await Assert.That(vertical.Size).IsEqualTo(new(SystemInformation.VerticalScrollBarWidth, 300));
        await Assert.That(horizontal.Size).IsEqualTo(new(300, SystemInformation.HorizontalScrollBarHeight));
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AHorizontalBarDrawsItsArrowsAndThumb(bool mirrored)
    {
        using var bar = Horizontal(0, mirrored);
        using var bitmap = new Bitmap(bar.Width, bar.Height);
        bar.DrawToBitmap(bitmap, bar.ClientRectangle);
        var middle = bar.Height / 2;
        await Assert.That(bitmap.GetPixel(middle, middle)).IsEqualTo(dark.Part);
        await Assert.That(bitmap.GetPixel(bar.Width - 1 - middle, middle)).IsEqualTo(dark.Part);
        await Assert.That(Pixel(bar.Height + 10)).IsEqualTo(dark.Part);
        await Assert.That(Pixel(bar.Width - bar.Height - 10)).IsEqualTo(dark.Track);

        Color Pixel(int along) =>
            bitmap.GetPixel(At(bar, along).X, middle);
    }

    /// <summary>
    /// The sideways wheel, as the message a touchpad sends. Right is towards the end, or away from it
    /// where the bar starts at the right, and a vertical bar leaves it alone.
    /// </summary>
    [Test]
    [Arguments(120, false, 43)]
    [Arguments(-120, false, 37)]
    [Arguments(120, true, 37)]
    public async Task ATiltMovesAHorizontalBar(int delta, bool mirrored, int expected)
    {
        using var bar = Horizontal(40, mirrored);
        SendMessage(bar.Handle, 0x020E, delta << 16, 0);
        await Assert.That(bar.Value).IsEqualTo(expected);

        using var vertical = Bar(40);
        SendMessage(vertical.Handle, 0x020E, delta << 16, 0);
        await Assert.That(vertical.Value).IsEqualTo(40);
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    static extern nint SendMessage(nint window, uint message, nint wide, nint @long);

    /// <summary>
    /// A point that far from the end the bar starts at.
    /// </summary>
    static Point At(TestScrollBar bar, int along)
    {
        if (bar.RightToLeft == RightToLeft.Yes)
        {
            return new(bar.Width - 1 - along, 5);
        }

        return new(along, 5);
    }

    static TestScrollBar Horizontal(int value, bool mirrored = false)
    {
        var bar = new TestScrollBar(() => dark, Orientation.Horizontal)
        {
            Width = 400
        };
        if (mirrored)
        {
            bar.RightToLeft = RightToLeft.Yes;
        }

        bar.Apply(100, 20, value);
        return bar;
    }

    static TestScrollBar Bar(int value)
    {
        var bar = new TestScrollBar(() => dark)
        {
            Height = 400
        };
        bar.Apply(100, 20, value);
        return bar;
    }

    static List<int> Moves(TestScrollBar bar)
    {
        List<int> moves = [];
        bar.Scrolled += _ => moves.Add(_.Value);
        return moves;
    }
}
