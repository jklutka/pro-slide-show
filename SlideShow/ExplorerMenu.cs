using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace SlideShow;

/// <summary>
/// Turns the app's entries in File Explorer's right-click menu on and off.
/// The installer creates the same entries (see Installer/Package.wxs) and removes them on uninstall,
/// so any change to their names or commands has to be made in both places.
/// </summary>
public static class ExplorerMenu
{
    // Windows ignores an entry that has this value. Hiding entries this way, instead of deleting them,
    // means an upgrade doesn't bring back a menu the user turned off.
    private const string HiddenValue = "LegacyDisable";

    private const string FolderEntry = @"Software\Classes\Directory\shell\SlideShow";

    private static IEnumerable<(string Key, string Text, string Argument)> Entries =>
    [
        (FolderEntry, "Start slide show", @"%1\."),
        (@"Software\Classes\Directory\Background\shell\SlideShow", "Start slide show", @"%V\."),
        .. ImageFiles.Extensions.Select(extension =>
            ($@"Software\Classes\SystemFileAssociations\{extension}\shell\SlideShow", "Start slide show from here", "%1")),
    ];

    public static bool IsOn
    {
        get
        {
            using var entry = Registry.CurrentUser.OpenSubKey(FolderEntry);
            return entry is not null && entry.GetValue(HiddenValue) is null;
        }
    }

    public static void Set(bool on)
    {
        foreach (var (key, text, argument) in Entries)
        {
            if (on)
            {
                using var entry = Registry.CurrentUser.CreateSubKey(key);
                entry.SetValue(null, text);
                entry.SetValue("Icon", Environment.ProcessPath!);
                entry.SetValue("MultiSelectModel", "Single");
                using var command = entry.CreateSubKey("command");
                command.SetValue(null, $"\"{Environment.ProcessPath}\" \"{argument}\"");
                entry.DeleteValue(HiddenValue, throwOnMissingValue: false);
            }
            else
            {
                using var entry = Registry.CurrentUser.OpenSubKey(key, writable: true);
                entry?.SetValue(HiddenValue, "");
            }
        }

        // Tells File Explorer to pick up the change straight away.
        const int associationsChanged = 0x08000000;
        SHChangeNotify(associationsChanged, 0, 0, 0);
    }

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int eventId, uint flags, nint item1, nint item2);
}
