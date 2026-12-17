using System.Drawing.Imaging;

public static class ModuleInitializer
{
    /// <summary>
    /// For every thread, not only the one that runs this: the one argument overload covers only the
    /// calling thread, which leaves every test thread showing WinForms' dialog on the desktop of
    /// whoever is running the tests, and waiting for a click.
    /// </summary>
    [ModuleInitializer]
    public static void Initialize()
    {
        VerifierSettings.AddExtraSettings(_ => _.OmitTrailingIndentSpace = true);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException, threadScope: false);
        FormsApp.Configure(HighDpiMode.DpiUnaware, SystemColorMode.Classic);
        // Effectively the same pixels: at the default 0.98, a mostly flat picture hides a lost arrow.
        VerifierSettings.UseSsimForPng(0.9999);
        WarmPngEncoder();
    }

    /// <summary>
    /// System.Drawing publishes its encoder cache before it fills it, so a snapshot test saving its
    /// first PNG beside another on a parallel thread can find no encoder and throw
    /// ArgumentNullException for 'encoder'. One save here fills it before any test runs.
    /// </summary>
    static void WarmPngEncoder()
    {
        using var bitmap = new Bitmap(1, 1);
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
    }
}
