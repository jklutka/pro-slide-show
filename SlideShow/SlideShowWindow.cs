using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SlideShow;

/// <summary>The full-screen show. Ends on a closing screen that stays until the user presses Esc.</summary>
public sealed class SlideShowWindow : Window
{
    private static readonly Duration FadeTime = TimeSpan.FromMilliseconds(500);

    private readonly List<string> _files;
    private readonly bool _zoom;
    private readonly DispatcherTimer _timer;

    // Each new image fades in on the layer that isn't currently showing, on top of the other one.
    private readonly Border[] _layers;
    private int _topLayer;

    // The image being shown or loaded. One past the last image means the closing screen.
    private int _index;
    private int _request;
    private bool _paused;
    private bool _anyShown;

    // True if the show ended because none of the files could be decoded.
    private bool _nothingReadable;

    /// <summary>
    /// Runs a show of every image in a folder and returns once it ends.
    /// It begins at <paramref name="firstFile"/> if given, and appears on the owner's monitor,
    /// or the one the mouse is on if there is no owner.
    /// </summary>
    /// <returns>A message for the user if there was nothing to show; otherwise null.</returns>
    public static string? Run(string folder, string? firstFile, double seconds, bool zoom, Window? owner)
    {
        List<string> files;
        try
        {
            files = ImageFiles.Find(folder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return "That folder can't be opened. Check that it exists and that you have access to it.";
        }

        if (files.Count == 0)
            return "There are no images in that folder.";

        var first = files.FindIndex(f =>
            string.Equals(Path.GetFileName(f), Path.GetFileName(firstFile), StringComparison.OrdinalIgnoreCase));

        var show = new SlideShowWindow(files, Math.Max(first, 0), TimeSpan.FromSeconds(seconds), zoom) { Owner = owner };
        show.ShowDialog();
        if (!show._nothingReadable)
            return null;
        return first > 0
            ? "Neither that image nor any after it could be opened."
            : "None of the images in that folder could be opened.";
    }

    private SlideShowWindow(List<string> files, int first, TimeSpan interval, bool zoom)
    {
        _files = files;
        _index = first;
        _zoom = zoom;
        _layers = [NewLayer(), NewLayer()];
        _timer = new DispatcherTimer { Interval = interval };
        _timer.Tick += (_, _) => Move(1);

        Title = "Pro Slide Show";
        Background = Brushes.Black;
        Cursor = Cursors.None;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Content = new Grid { Children = { _layers[0], _layers[1] } };

        SourceInitialized += (_, _) => FillMonitor();
        ContentRendered += (_, _) =>
        {
            Activate();
            Show(_index, 1);
        };
        Closed += (_, _) =>
        {
            _request++; // Abandons any image still loading.
            _timer.Stop();
            KeepScreenOn(false);
        };
    }

    private void FillMonitor()
    {
        // Maximizing fills whichever monitor the window is on, so put it on the right one first.
        Point spot;
        if (Owner is not null)
        {
            spot = Owner.PointToScreen(new Point(Owner.ActualWidth / 2, Owner.ActualHeight / 2));
        }
        else
        {
            GetCursorPos(out var cursor);
            spot = new Point(cursor.X, cursor.Y);
        }

        const uint noZOrder = 0x4, noActivate = 0x10;
        SetWindowPos(new WindowInteropHelper(this).Handle, 0, (int)spot.X, (int)spot.Y, 1, 1, noZOrder | noActivate);
        WindowState = WindowState.Maximized;
    }

    private static Border NewLayer() => new() { Background = Brushes.Black, ClipToBounds = true, Opacity = 0 };

    private bool AtEnd => _index == _files.Count;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.Key)
        {
            case Key.Escape:
                Close();
                break;
            case Key.Right:
                Move(1);
                break;
            case Key.Left:
                Move(-1);
                break;
            case Key.Space when !e.IsRepeat && !AtEnd:
                _paused = !_paused;
                _timer.IsEnabled = !_paused;
                break;
        }
    }

    /// <summary>Goes to the next (1) or previous (-1) image, stopping at either end of the show.</summary>
    private void Move(int step)
    {
        var target = _index + step;
        if (target >= 0 && target <= _files.Count)
            Show(target, step);
    }

    /// <summary>Shows the image at an index, passing over any that can't be read in the given direction.</summary>
    private async void Show(int index, int step)
    {
        var request = ++_request;
        _timer.Stop();

        var dpi = VisualTreeHelper.GetDpi(this);
        var screen = new Size(ActualWidth * dpi.DpiScaleX, ActualHeight * dpi.DpiScaleY);

        for (; index >= 0 && index < _files.Count; index += step)
        {
            _index = index;
            var path = _files[index];

            // Holding down an arrow key queues loads faster than they finish, so skip any that are already out of date.
            var image = await Task.Run(() =>
                request == Volatile.Read(ref _request) ? ImageFiles.Load(path, screen, _zoom) : null);
            if (request != _request)
                return; // The user moved on, or closed the show, while this was loading.

            if (image is not null)
            {
                _anyShown = true;
                KeepScreenOn(true);
                FadeIn(CreateImage(image));
                if (!_paused)
                    _timer.Start();
                return;
            }
        }

        if (index < 0)
        {
            Show(0, 1); // Nothing readable further back, so settle on the first image that is.
        }
        else if (_anyShown)
        {
            _index = _files.Count;
            KeepScreenOn(false); // The closing screen may be left up for hours; let the display sleep as usual.
            FadeIn(CreateClosingScreen());
        }
        else
        {
            _nothingReadable = true;
            Close();
        }
    }

    private Image CreateImage(BitmapSource source)
    {
        var image = new Image
        {
            Source = source,
            Stretch = _zoom ? Stretch.UniformToFill : Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        return image;
    }

    private Viewbox CreateClosingScreen() => new()
    {
        // Scales the text to the same proportion of any screen.
        Width = ActualWidth * 0.6,
        Child = new TextBlock
        {
            Text = "That's all folks.",
            FontFamily = new FontFamily("Segoe Script, Segoe UI"),
            Foreground = Brushes.White,
        },
    };

    private void FadeIn(UIElement content)
    {
        var below = _layers[_topLayer];
        _topLayer = 1 - _topLayer;
        var above = _layers[_topLayer];

        Panel.SetZIndex(below, 0);
        Panel.SetZIndex(above, 1);
        above.Child = content;
        above.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, FadeTime));
    }

    private static void KeepScreenOn(bool on)
    {
        const uint continuous = 0x80000000, systemRequired = 0x1, displayRequired = 0x2;
        SetThreadExecutionState(on ? continuous | systemRequired | displayRequired : continuous);
    }

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out ScreenPoint point);

    [StructLayout(LayoutKind.Sequential)]
    private struct ScreenPoint
    {
        public int X, Y;
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
}
