namespace PlatformHeads;

/// <summary>
/// UI Automation's <c>IRawElementProviderSimple</c>. Declared here, with the others, rather than taken
/// from UIAutomationProvider: that is WPF's, and its WindowsBase is not the one an app with no WPF
/// has, which every app that took this package would be warned of.
/// </summary>
[ComImport]
[ComVisible(true)]
[Guid("d6dd68d1-86fd-4332-8666-9abedea2d24c")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IUiaSimple
{
    int ProviderOptions { get; }

    [return: MarshalAs(UnmanagedType.IUnknown)]
    object? GetPatternProvider(int pattern);

    [return: MarshalAs(UnmanagedType.Struct)]
    object? GetPropertyValue(int property);

    IUiaSimple? HostProvider { get; }
}
