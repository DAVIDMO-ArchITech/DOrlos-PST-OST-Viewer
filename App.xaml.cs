using System.Windows;
using System.Windows.Threading;

namespace SimplePstViewer;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnUnhandledException;
        base.OnStartup(e);
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(MainWindow, $"Something went wrong:\n\n{e.Exception.Message}", "D.Orlo's Simple PST OST Viewer",
                        MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
