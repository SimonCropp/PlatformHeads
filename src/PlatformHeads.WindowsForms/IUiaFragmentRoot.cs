namespace PlatformHeads;

/// <summary>
/// UI Automation's <c>IRawElementProviderFragmentRoot</c>.
/// </summary>
[ComImport]
[ComVisible(true)]
[Guid("620ce2a5-ab8f-40a9-86cb-de3c75599b58")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IUiaFragmentRoot
{
    IUiaFragment? ElementProviderFromPoint(double x, double y);

    IUiaFragment? GetFocus();
}
