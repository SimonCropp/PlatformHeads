using System.Windows.Automation;

/// <summary>
/// What a screen reader is told of the bar: through UI Automation, as a client on another thread
/// asks a bar in a real window, and through MSAA.
/// </summary>
[NotInParallel(nameof(PaletteScrollBarAccessibilityTests))]
public class PaletteScrollBarAccessibilityTests
{
    static readonly ScrollBarPalette palette = new(Color.Black, Color.Gray, Color.White);

    [Test]
    public Task ItIsAScrollBarWithARange() =>
        WithBar(async (element, _) =>
        {
            var range = Range(element).Current;
            await Assert.That(element.Current.ControlType).IsEqualTo(ControlType.ScrollBar);
            await Assert.That(element.Current.Name).IsEqualTo("Vertical");
            await Assert.That(element.Current.AutomationId).IsEqualTo("bar");
            await Assert.That(element.Current.Orientation).IsEqualTo(OrientationType.Vertical);
            await Assert.That(element.Current.IsContentElement).IsFalse();
            await Assert.That(range.Value).IsEqualTo(40);
            await Assert.That(range.Minimum).IsEqualTo(0);
            await Assert.That(range.Maximum).IsEqualTo(80);
            await Assert.That(range.SmallChange).IsEqualTo(1);
            await Assert.That(range.LargeChange).IsEqualTo(20);
            await Assert.That(range.IsReadOnly).IsFalse();
        });

    [Test]
    [Arguments(Orientation.Vertical, false, "Line up,Page up,Position,Page down,Line down")]
    [Arguments(Orientation.Horizontal, false, "Column left,Page left,Position,Page right,Column right")]
    [Arguments(Orientation.Horizontal, true, "Column right,Page right,Position,Page left,Column left")]
    public Task ItsPartsAreNamedAndInOrder(Orientation orientation, bool mirrored, string names) =>
        WithBar(
            async (element, _) =>
            {
                var parts = Parts(element);
                await Assert.That(string.Join(',', parts.Select(_ => _.Current.Name))).IsEqualTo(names);
                await Assert.That(string.Join(',', parts.Select(_ => _.Current.ControlType.ProgrammaticName.Split('.')[1])))
                    .IsEqualTo("Button,Button,Thumb,Button,Button");
                await Assert.That(element.Current.Orientation.ToString()).IsEqualTo(orientation.ToString());
                await Assert.That(parts.Select(_ => string.Join('.', _.GetRuntimeId())).Distinct().Count()).IsEqualTo(5);
                await Assert.That(TreeWalker.RawViewWalker.GetParent(parts[2])).IsEqualTo(element);
                await Assert.That(TreeWalker.RawViewWalker.GetPreviousSibling(parts[2])).IsEqualTo(parts[1]);
                await Assert.That(TreeWalker.RawViewWalker.GetLastChild(element)).IsEqualTo(parts[4]);
            },
            orientation,
            mirrored);

    /// <summary>
    /// The parts cover the bar end to end, and what is at the middle of each is that part.
    /// </summary>
    [Test]
    [Arguments(Orientation.Vertical, false)]
    [Arguments(Orientation.Horizontal, false)]
    [Arguments(Orientation.Horizontal, true)]
    public Task EachPartIsWhereItIsDrawn(Orientation orientation, bool mirrored) =>
        WithBar(
            async (element, bar) =>
            {
                var whole = element.Current.BoundingRectangle;
                var length = 0d;
                foreach (var part in Parts(element))
                {
                    var bounds = part.Current.BoundingRectangle;
                    length += Math.Max(bounds.Width, bounds.Height) * Math.Min(bounds.Width, bounds.Height);
                    var middle = new Point((int) (bounds.X + bounds.Width / 2), (int) (bounds.Y + bounds.Height / 2));
                    var hit = bar.Invoke(() => bar.Hit(bar.PointToClient(middle)));
                    await Assert.That(hit.ToString()).IsEqualTo(part.Current.AutomationId);
                    var accessible = bar.Invoke(() => bar.AccessibilityObject.HitTest(middle.X, middle.Y)!.Name);
                    await Assert.That(accessible).IsEqualTo(part.Current.Name);
                    var name = bar.Invoke(() => Property(Provider(bar, "ElementProviderFromPoint", (double) middle.X, (double) middle.Y), nameProperty));
                    await Assert.That(name).IsEqualTo(part.Current.Name);
                }

                await Assert.That(length).IsEqualTo(whole.Width * whole.Height);
            },
            orientation,
            mirrored);

    [Test]
    [Arguments("BackArrow", 39)]
    [Arguments("BeforeThumb", 20)]
    [Arguments("AfterThumb", 60)]
    [Arguments("ForwardArrow", 41)]
    public Task APartPressedMovesTheBarAndReports(string part, int expected) =>
        WithBar(async (element, bar) =>
        {
            List<int> moves = [];
            bar.Scrolled += _ => moves.Add(_.Value);
            var found = Parts(element).Single(_ => _.Current.AutomationId == part);
            ((InvokePattern) found.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
            await Assert.That(moves).IsEquivalentTo([expected]);
            await Assert.That(Range(element).Current.Value).IsEqualTo(expected);
        });

    [Test]
    public Task TheThumbIsNotPressed() =>
        WithBar(async (element, _) =>
            await Assert.That(Parts(element)[2].TryGetCurrentPattern(InvokePattern.Pattern, out var _)).IsFalse());

    [Test]
    public Task ItCanBeMovedToAValueInItsRange() =>
        WithBar(async (element, bar) =>
        {
            List<int> moves = [];
            bar.Scrolled += _ => moves.Add(_.Value);
            var range = Range(element);
            range.SetValue(80);
            range.SetValue(12.4);
            foreach (var outside in new[] { -1, 81, double.NaN })
            {
                await Assert.That(() => range.SetValue(outside)).Throws<ArgumentException>();
            }

            await Assert.That(moves).IsEquivalentTo([80, 12], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        });

    [Test]
    public Task ADisabledBarStaysWhereItIs() =>
        WithBar(async (element, bar) =>
        {
            bar.Invoke(() => bar.Enabled = false);
            var invoke = (InvokePattern) Parts(element)[0].GetCurrentPattern(InvokePattern.Pattern);
            await Assert.That(Range(element).Current.IsReadOnly).IsTrue();
            await Assert.That(() => Range(element).SetValue(1)).Throws<ElementNotEnabledException>();
            await Assert.That(() => invoke.Invoke()).Throws<ElementNotEnabledException>();
            // Past the client, which asks whether it is enabled before it asks for anything else
            await Assert.That(() => bar.Invoke(() => Provider(bar, "SetValue", 1d))).Throws<COMException>();
            bar.Invoke(() =>
            {
                bar.AccessibilityObject.Value = "100";
                bar.AccessibilityObject.GetChild(0)!.DoDefaultAction();
            });
            await Assert.That(bar.Value).IsEqualTo(40);
        });

    /// <summary>
    /// As the keys and the wheel move what is shown, which reaches the bar through Apply, and as the
    /// user moves the bar.
    /// </summary>
    [Test]
    public Task AMoveIsAnnounced() =>
        WithBar(async (element, bar) =>
        {
            using var values = new System.Collections.Concurrent.BlockingCollection<(double, double)>();
            AutomationPropertyChangedEventHandler changed = (_, e) => values.Add(((double) e.OldValue, (double) e.NewValue));
            Automation.AddAutomationPropertyChangedEventHandler(element, TreeScope.Element, changed, RangeValuePattern.ValueProperty);
            try
            {
                bar.Invoke(() => bar.Apply(100, 20, 50));
                await Assert.That(values.TryTake(out var applied, 5000)).IsTrue();
                await Assert.That(applied).IsEqualTo((40d, 50d));

                bar.Invoke(() => bar.Wheel(-120));
                await Assert.That(values.TryTake(out var wheeled, 5000)).IsTrue();
                await Assert.That(wheeled).IsEqualTo((50d, 53d));
            }
            finally
            {
                Automation.RemoveAutomationPropertyChangedEventHandler(element, changed);
            }
        });

    [Test]
    public Task MsaaHasItsPositionAndParts() =>
        WithBar(async (_, bar) =>
        {
            var read = bar.Invoke(() =>
            {
                var accessible = bar.AccessibilityObject;
                var parts = Enumerable.Range(0, accessible.GetChildCount()).Select(_ => accessible.GetChild(_)!);
                return $"{accessible.Role} {accessible.Name} {accessible.Value}: " +
                       string.Join(", ", parts.Select(_ => $"{_.Role} {_.Name} {_.State} {_.DefaultAction}"));
            });
            await Assert.That(read).IsEqualTo(
                "ScrollBar Vertical 50: PushButton Line up None Press, PushButton Page up None Press, " +
                "Indicator Position None , PushButton Page down None Press, PushButton Line down None Press");

            bar.Invoke(() => bar.AccessibilityObject.GetChild(3)!.DoDefaultAction());
            await Assert.That(bar.Value).IsEqualTo(60);
            bar.Invoke(() => bar.AccessibilityObject.Value = "25");
            await Assert.That(bar.Value).IsEqualTo(20);
        });

    /// <summary>
    /// At its start there is no track before the thumb, and where everything fits none either side.
    /// </summary>
    [Test]
    public Task APartWithNoRoomIsOffScreen() =>
        WithBar(async (element, bar) =>
        {
            bar.Invoke(() => bar.Apply(100, 20, 0));
            await Assert.That(Offscreen()).IsEqualTo("BeforeThumb");
            bar.Invoke(() => bar.Apply(20, 20, 0));
            await Assert.That(Offscreen()).IsEqualTo("BeforeThumb,AfterThumb");
            await Assert.That(bar.Invoke(() => bar.AccessibilityObject.Value)).IsEqualTo("0");
            await Assert.That(bar.Invoke(() => bar.AccessibilityObject.GetChild(1)!.State)).IsEqualTo(AccessibleStates.Invisible);

            string Offscreen() =>
                string.Join(',', Parts(element).Where(_ => _.Current.IsOffscreen).Select(_ => _.Current.AutomationId));
        });

    /// <summary>
    /// A window remade, as a change of right to left does, is another window to a client, and the
    /// bar answers for it too.
    /// </summary>
    [Test]
    public Task ARemadeWindowStillAnswers() =>
        WithBar(async (_, bar) =>
        {
            var handle = bar.Invoke(() =>
            {
                bar.RightToLeft = RightToLeft.Yes;
                typeof(Control)
                    .GetMethod("RecreateHandle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                    .Invoke(bar, null);
                return bar.Handle;
            });
            var element = AutomationElement.FromHandle(handle);
            await Assert.That(element.Current.ControlType).IsEqualTo(ControlType.ScrollBar);
            await Assert.That(Range(element).Current.Value).IsEqualTo(40);
        });

    const int nameProperty = 30005;

    /// <summary>
    /// What the bar hands UI Automation, asked directly. A client finds what is at a point only in
    /// a window that is on the screen, which this one is kept off.
    /// </summary>
    static object? Provider(PaletteScrollBar bar, string method, params object[] arguments)
    {
        var automation = typeof(PaletteScrollBar)
            .GetField("automation", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(bar)!;
        return Call(automation, method, arguments);
    }

    static object? Property(object? provider, int property) =>
        Call(provider!, "GetPropertyValue", property);

    static object? Call(object target, string method, params object[] arguments) =>
        target
            .GetType()
            .GetMethod(method)!
            .Invoke(target, System.Reflection.BindingFlags.DoNotWrapExceptions, null, arguments, null);

    static RangeValuePattern Range(AutomationElement element) =>
        (RangeValuePattern) element.GetCurrentPattern(RangeValuePattern.Pattern);

    static List<AutomationElement> Parts(AutomationElement element) =>
        [.. element.FindAll(TreeScope.Children, Condition.TrueCondition).Cast<AutomationElement>()];

    /// <summary>
    /// A bar in a window on a thread that pumps, as a client needs: it asks from this one, and waits.
    /// </summary>
    static async Task WithBar(
        Func<AutomationElement, PaletteScrollBar, Task> test,
        Orientation orientation = Orientation.Vertical,
        bool mirrored = false)
    {
        var shown = new TaskCompletionSource<(Form, PaletteScrollBar, nint)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                using var form = new Form
                {
                    StartPosition = FormStartPosition.Manual,
                    Location = new(-4000, -2000),
                    ClientSize = new(500, 500),
                    ShowInTaskbar = false
                };
                var bar = new PaletteScrollBar(() => palette, orientation)
                {
                    Name = "bar",
                    RightToLeft = mirrored ? RightToLeft.Yes : RightToLeft.No,
                    Size = new(400, 400)
                };
                bar.Apply(100, 20, 40);
                form.Controls.Add(bar);
                form.Shown += (_, _) => shown.SetResult((form, bar, bar.Handle));
                Application.Run(form);
            }
            catch (Exception exception)
            {
                shown.TrySetException(exception);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        var (window, made, handle) = await shown.Task;
        try
        {
            await Task.Run(() => test(AutomationElement.FromHandle(handle), made));
        }
        finally
        {
            window.BeginInvoke(window.Close);
            await Task.Run(thread.Join);
        }
    }
}
