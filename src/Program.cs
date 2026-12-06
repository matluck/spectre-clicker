namespace MouseRecorder;

internal static class Program
{
    /// <summary>Also referenced by the installer (AppMutex) so it can ask to close the app before uninstalling.</summary>
    public const string MutexName = "SpectreClicker_SingleInstance_7c2e9b1a";

    [STAThread]
    private static void Main()
    {
        // One instance only: two hooks or two hotkey owners would interfere with each other.
        using var mutex = new Mutex(true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show("Spectre Clicker läuft bereits.", "Spectre Clicker",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, _) =>
            MessageBox.Show("Ein unerwarteter Fehler ist aufgetreten.", "Spectre Clicker",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
