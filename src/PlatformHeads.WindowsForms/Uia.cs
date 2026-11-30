namespace PlatformHeads;

/// <summary>
/// The parts of UIAutomationCore a provider needs, and its numbers for things.
/// </summary>
static class Uia
{
    public const int RootObject = -25;
    public const int AppendRuntimeId = 3;

    /// <summary>
    /// A server side provider, answered on the thread that made it whichever thread of the client
    /// asks.
    /// </summary>
    public const int ServerSideOnItsThread = 0x1 | 0x20;

    public const int InvokePattern = 10000;
    public const int RangeValuePattern = 10003;

    public const int ControlType = 30003;
    public const int Name = 30005;
    public const int IsKeyboardFocusable = 30009;
    public const int IsEnabled = 30010;
    public const int AutomationId = 30011;
    public const int IsControlElement = 30016;
    public const int IsContentElement = 30017;
    public const int IsOffscreen = 30022;
    public const int OrientationProperty = 30023;
    public const int RangeValueValue = 30047;

    public const int Button = 50000;
    public const int ScrollBar = 50014;
    public const int Thumb = 50027;

    public const int Parent = 0;
    public const int NextSibling = 1;
    public const int PreviousSibling = 2;
    public const int FirstChild = 3;
    public const int LastChild = 4;

    public static COMException NotEnabled() =>
        new("The scroll bar is disabled", unchecked((int) 0x80040200));

    [DllImport("UIAutomationCore.dll", EntryPoint = "UiaReturnRawElementProvider")]
    public static extern nint Return(nint window, nint wide, nint @long, IUiaSimple? provider);

    [DllImport("UIAutomationCore.dll", EntryPoint = "UiaHostProviderFromHwnd")]
    public static extern int HostProvider(nint window, out IUiaSimple? provider);

    [DllImport("UIAutomationCore.dll", EntryPoint = "UiaClientsAreListening")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ClientsAreListening();

    [DllImport("UIAutomationCore.dll", EntryPoint = "UiaRaiseAutomationPropertyChangedEvent")]
    public static extern int RaisePropertyChanged(
        IUiaSimple provider,
        int property,
        [MarshalAs(UnmanagedType.Struct)] object old,
        [MarshalAs(UnmanagedType.Struct)] object @new);
}
