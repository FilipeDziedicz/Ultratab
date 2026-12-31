namespace Ultratab.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\Ultratab.Desktop.WindowGroup", out var created);
        if (!created)
        {
            MessageBox.Show(
                "Ultratab is already running.",
                "Ultratab",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, args) => RestoreAndReport(args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                RestoreAndReport(exception);
            }
        };

        Application.Run(new Ui.TabBarForm());
    }

    private static void RestoreAndReport(Exception exception)
    {
        try
        {
            Ui.TabBarForm.RestoreAllGroupedWindows();
        }
        catch
        {
            // Best effort: the user still needs to see the original error.
        }

        MessageBox.Show(
            "Ultratab hit an error and tried to show the grouped windows again.\n\n" + exception.Message,
            "Ultratab",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
