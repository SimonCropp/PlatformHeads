using System.Drawing.Imaging;

/// <summary>
/// The bar as it is drawn, a picture for each state. It draws no text, so no font makes them differ
/// between machines, and the module initializer keeps the process at 96 DPI.
/// </summary>
[TUnit.Core.Executors.STAThreadExecutor]
public class PaletteScrollBarSnapshotTests
{
    const int length = 200;

    static readonly ScrollBarPalette dark = new(
        Track: Color.FromArgb(32, 32, 32),
        Part: Color.FromArgb(140, 140, 140),
        Hot: Color.FromArgb(212, 212, 212));

    static readonly ScrollBarPalette light = new(
        Track: Color.FromArgb(240, 240, 240),
        Part: Color.FromArgb(110, 110, 110),
        Hot: Color.FromArgb(32, 32, 32));

    [Test]
    [MethodDataSource(nameof(Cases))]
    public Task Draws(string layout, string state) =>
        VerifyBar(layout, state, dark);

    [Test]
    [Arguments("Vertical")]
    [Arguments("Horizontal")]
    [Arguments("Mirrored")]
    public Task DrawsLight(string layout) =>
        VerifyBar(layout, "HotThumb", light);

    public static IEnumerable<(string, string)> Cases()
    {
        string[] states =
        [
            // Nothing under the pointer, at each end and between them
            "Start", "Middle", "End",
            // The pointer over each part in turn
            "HotBackArrow", "HotBeforeThumb", "HotThumb", "HotAfterThumb", "HotForwardArrow",
            // Held, with the pointer gone elsewhere, which lights nothing it passes over
            "HeldArrowPointerOnThumb",
            // Under the pointer, part way between two values
            "Dragging",
            // And no further than the track goes
            "DraggedPastTheEnd",
            "Released", "Left",
            // The thumb fills the track, is at its least, and has no track to be in
            "Fits", "LeastThumb", "Short"
        ];
        foreach (var layout in new[] { "Vertical", "Horizontal", "Mirrored" })
        {
            foreach (var state in states)
            {
                yield return (layout, state);
            }
        }
    }

    static async Task VerifyBar(string layout, string state, ScrollBarPalette palette)
    {
        // Drawn before anything is awaited, as the control has to stay on its thread
        using var stream = new MemoryStream();
        using (var bar = Create(layout, palette))
        {
            // Off centre, or a mirrored bar is the same picture as one that is not
            bar.Apply(100, 40, 20);
            Put(bar, state);
            using var bitmap = new Bitmap(bar.Width, bar.Height);
            bar.DrawToBitmap(bitmap, bar.ClientRectangle);
            bitmap.Save(stream, ImageFormat.Png);
        }

        stream.Position = 0;
        await Verify(stream, "png");
    }

    static TestScrollBar Create(string layout, ScrollBarPalette palette)
    {
        if (layout == "Vertical")
        {
            return new(() => palette)
            {
                Height = length
            };
        }

        var bar = new TestScrollBar(() => palette, Orientation.Horizontal)
        {
            Width = length
        };
        if (layout == "Mirrored")
        {
            bar.RightToLeft = RightToLeft.Yes;
        }

        return bar;
    }

    static void Put(TestScrollBar bar, string state)
    {
        switch (state)
        {
            case "Start":
                bar.Apply(100, 40, 0);
                break;
            case "Middle":
                break;
            case "End":
                bar.Apply(100, 40, 60);
                break;
            case "HotBackArrow":
                Over(bar, ScrollBarPart.BackArrow);
                break;
            case "HotBeforeThumb":
                Over(bar, ScrollBarPart.BeforeThumb);
                break;
            case "HotThumb":
                Over(bar, ScrollBarPart.Thumb);
                break;
            case "HotAfterThumb":
                Over(bar, ScrollBarPart.AfterThumb);
                break;
            case "HotForwardArrow":
                Over(bar, ScrollBarPart.ForwardArrow);
                break;
            case "HeldArrowPointerOnThumb":
                bar.Press(PointOn(bar, ScrollBarPart.ForwardArrow));
                Over(bar, ScrollBarPart.Thumb);
                break;
            case "Dragging":
                // Few values, so that the nearest one is a long way from the pointer
                bar.Apply(4, 2, 0);
                Drag(bar, 18);
                break;
            case "DraggedPastTheEnd":
                Drag(bar, 10_000);
                break;
            case "Released":
                Drag(bar, 20);
                bar.Release();
                break;
            case "Left":
                Over(bar, ScrollBarPart.Thumb);
                bar.PointerLeaves();
                break;
            case "Fits":
                bar.Apply(40, 40, 0);
                break;
            case "LeastThumb":
                bar.Apply(100_000, 40, 50_000);
                break;
            case "Short":
                bar.Size = new(24, 24);
                break;
            default:
                throw new($"Unknown state: {state}");
        }
    }

    static void Over(TestScrollBar bar, ScrollBarPart part) =>
        bar.MoveTo(PointOn(bar, part));

    static void Drag(TestScrollBar bar, int by)
    {
        var start = PointOn(bar, ScrollBarPart.Thumb);
        bar.Press(start);
        if (bar.RightToLeft == RightToLeft.Yes)
        {
            by = -by;
        }

        if (bar.Width > bar.Height)
        {
            start.X += by;
        }
        else
        {
            start.Y += by;
        }

        bar.MoveTo(start);
    }

    static Point PointOn(TestScrollBar bar, ScrollBarPart part)
    {
        var middle = Math.Min(bar.Width, bar.Height) / 2;
        for (var i = 0; i < length; i++)
        {
            var point = bar.Width > bar.Height ? new Point(i, middle) : new Point(middle, i);
            if (bar.Hit(point) == part)
            {
                return point;
            }
        }

        throw new($"Nothing on the bar is {part}");
    }
}
