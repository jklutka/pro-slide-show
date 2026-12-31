using System.IO;
using System.Text.Json;

namespace SlideShow;

/// <summary>The user's choices, remembered between runs.</summary>
public sealed class Settings
{
    public const double MinSeconds = 1;
    public const double MaxSeconds = 3600;

    public string Folder { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
    public double Seconds { get; set; } = 5;

    /// <summary>True fills the screen and crops the overflow; false shows the whole image with borders.</summary>
    public bool Zoom { get; set; }

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SlideShow", "settings.json");

    public static Settings Load()
    {
        try
        {
            var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
            settings.Seconds = Math.Clamp(settings.Seconds, MinSeconds, MaxSeconds);
            return settings;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Settings();
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not being able to remember the settings shouldn't stop the show.
        }
    }
}
