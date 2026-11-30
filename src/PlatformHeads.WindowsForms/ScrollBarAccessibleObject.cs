namespace PlatformHeads;

/// <summary>
/// A <see cref="PaletteScrollBar"/> to MSAA, which is what a screen reader that does not use UI
/// Automation for a WinForms window reads. <see cref="ScrollBarAutomation"/> is the other.
/// </summary>
sealed class ScrollBarAccessibleObject(PaletteScrollBar bar) :
    Control.ControlAccessibleObject(bar)
{
    readonly ScrollBarPartAccessibleObject[] parts =
        [.. PaletteScrollBar.Parts.Select(_ => new ScrollBarPartAccessibleObject(bar, _))];

    /// <summary>
    /// How far along as a percentage, as the native bar has it.
    /// </summary>
    public override string? Value
    {
        get
        {
            if (bar.MaxValue == 0)
            {
                return "0";
            }

            return ((int) (100L * bar.Value / bar.MaxValue)).ToString();
        }
        set
        {
            if (bar.Enabled &&
                int.TryParse(value, out var percent))
            {
                percent = Math.Clamp(percent, 0, 100);
                bar.MoveBy((int) Math.Round(percent * (double) bar.MaxValue / 100) - bar.Value);
            }
        }
    }

    public override int GetChildCount() => parts.Length;

    public override AccessibleObject? GetChild(int index)
    {
        if (index < 0 || index >= parts.Length)
        {
            return null;
        }

        return parts[index];
    }
}
