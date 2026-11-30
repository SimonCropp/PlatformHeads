namespace PlatformHeads;

/// <summary>
/// UI Automation's <c>IRawElementProviderFragment</c>.
/// </summary>
[ComImport]
[ComVisible(true)]
[Guid("f7063da8-8359-439c-9297-bbc5299a7d87")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IUiaFragment
{
    IUiaFragment? Navigate(int direction);

    [return: MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_I4)]
    int[]? GetRuntimeId();

    UiaRect BoundingRectangle { get; }

    [return: MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_UNKNOWN)]
    object[]? GetEmbeddedFragmentRoots();

    void SetFocus();

    IUiaFragmentRoot FragmentRoot { get; }
}
