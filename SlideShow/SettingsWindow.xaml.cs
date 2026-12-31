using System.IO;
using System.Security;
using System.Windows;
using Microsoft.Win32;

namespace SlideShow;

public partial class SettingsWindow : Window
{
    private readonly Settings _settings = Settings.Load();

    public SettingsWindow()
    {
        InitializeComponent();

        FolderBox.Text = _settings.Folder;
        SecondsBox.Text = _settings.Seconds.ToString();
        ZoomButton.IsChecked = _settings.Zoom;
        FitButton.IsChecked = !_settings.Zoom;
        MenuBox.IsChecked = ExplorerMenu.IsOn;
        MenuBox.Checked += MenuBox_Changed;
        MenuBox.Unchecked += MenuBox_Changed;

        var version = typeof(App).Assembly.GetName().Version!.ToString(3);
        AboutText.Text = $"Pro Slide Show {version} · Developed by Justin Klutka";
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose a folder of images" };
        if (Directory.Exists(FolderBox.Text))
            dialog.InitialDirectory = FolderBox.Text;

        if (dialog.ShowDialog(this) == true)
            FolderBox.Text = dialog.FolderName;
    }

    private void MenuBox_Changed(object sender, RoutedEventArgs e)
    {
        ShowError(null);
        try
        {
            ExplorerMenu.Set(MenuBox.IsChecked == true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            ShowError("The right-click menu couldn't be changed. Windows denied access to the setting.");
        }
        MenuBox.IsChecked = ExplorerMenu.IsOn;
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        ShowError(null);

        if (!double.TryParse(SecondsBox.Text, out var seconds)
            || !(seconds >= Settings.MinSeconds && seconds <= Settings.MaxSeconds))
        {
            ShowError($"Seconds per image must be a number from {Settings.MinSeconds} to {Settings.MaxSeconds}.");
            return;
        }

        _settings.Folder = FolderBox.Text.Trim().Trim('"');
        _settings.Seconds = seconds;
        _settings.Zoom = ZoomButton.IsChecked == true;
        _settings.Save();

        ShowError(SlideShowWindow.Run(_settings.Folder, null, seconds, _settings.Zoom, owner: this));
    }

    private void ShowError(string? message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
    }
}
