using System.Windows.Input;

namespace SimplePstViewer;

public static class AppCommands
{
    public static readonly RoutedUICommand ExportPdf = new("Export to PDF", nameof(ExportPdf), typeof(AppCommands));
    public static readonly RoutedUICommand Exit = new("Exit", nameof(Exit), typeof(AppCommands));
}
