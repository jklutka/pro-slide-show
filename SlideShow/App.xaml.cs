using System.IO;
using System.Windows;

namespace SlideShow;

public partial class App : Application
{
    private void App_Startup(object sender, StartupEventArgs e)
    {
        // File Explorer passes the folder or image that was right-clicked.
        // Started any other way, the app opens its settings window.
        if (e.Args.Length > 0)
            ShowFrom(e.Args[0]);
        else
            new SettingsWindow().ShowDialog();

        Shutdown();
    }

    private static void ShowFrom(string argument)
    {
        // Explorer's command adds "\." to folders, so that a drive root's trailing
        // backslash can't escape the closing quote. GetFullPath tidies it away.
        var path = Path.GetFullPath(argument);
        var isFile = File.Exists(path);
        var folder = isFile ? Path.GetDirectoryName(path)! : path;

        var settings = Settings.Load();
        var error = SlideShowWindow.Run(folder, isFile ? path : null, settings.Seconds, settings.Zoom, owner: null);
        if (error is not null)
            MessageBox.Show(error, "Pro Slide Show", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
