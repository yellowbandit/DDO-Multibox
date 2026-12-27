using System.Windows;
using System.Windows.Threading;

namespace DdoLauncher;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            var ex = args.ExceptionObject as Exception;
            ShowError("Fatal", ex);
        };

        DispatcherUnhandledException += (_, args) =>
        {
            ShowError("UI", args.Exception);
            args.Handled = true;
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            args.SetObserved();
        };
    }

    private static void ShowError(string title, Exception? ex)
    {
        var sb = new System.Text.StringBuilder();
        while (ex != null)
        {
            sb.AppendLine($"[{ex.GetType().Name}] {ex.Message}");
            sb.AppendLine();
            ex = ex.InnerException;
        }
        MessageBox.Show(sb.ToString(), $"{title} Error", MessageBoxButton.OK, MessageBoxImage.Error);
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DdoLauncher_crash.txt"),
            sb.ToString());
    }
}
