namespace PlatformHeads;

/// <summary>
/// UI Automation's <c>IRangeValueProvider</c>.
/// </summary>
[ComImport]
[ComVisible(true)]
[Guid("36dc7aef-33e6-4691-afe1-2be7274b3d33")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IUiaRangeValue
{
    void SetValue(double value);

    double Value { get; }

    bool IsReadOnly
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }

    double Maximum { get; }

    double Minimum { get; }

    double LargeChange { get; }

    double SmallChange { get; }
}
