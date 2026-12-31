# Pro Slide Show

A simple full-screen slide show for Windows. Point it at a folder and it shows every image in it.

**[Download the latest installer](https://github.com/jklutka/pro-slide-show/releases/latest/download/ProSlideShowSetup.msi)** (64-bit Windows)

The installer sets the app up for your account only, so it doesn't need an administrator. It isn't digitally signed, so Windows may warn about an unknown publisher. Running a newer installer upgrades the copy you have and keeps your settings. To uninstall, go to **Settings > Apps > Installed apps**.

## Using it

- **From File Explorer:** right-click a folder and choose **Start slide show**, or right-click an image and choose **Start slide show from here**. On Windows 11, both are under **Show more options**.
- **From the Start menu:** open Pro Slide Show to choose a folder and change the settings.

You can set how long each image stays up, and whether images fit the screen with borders or zoom to fill it. The settings window can also turn the right-click entries off.

| Key | Action |
| --- | --- |
| Esc | Exit |
| Space | Pause or resume |
| ← → | Previous or next image |

It opens JPEG, PNG, BMP, GIF (first frame only) and TIFF files. WebP, HEIC and AVIF files also work if Windows has the codecs for them. Subfolders aren't included.

## Building

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then run this in PowerShell:

```powershell
./build.ps1
```

It creates `ProSlideShowSetup.msi` in the same folder.

## Releasing a new version

1. Raise the version in `Directory.Build.props` and commit it.
2. Tag that commit with the same version and push both:

   ```powershell
   git tag v1.3.0
   git push origin main v1.3.0
   ```

GitHub Actions then builds the installer and publishes it as the latest release.

## Developer and license

Developed by Justin Klutka. Released under the [MIT License](LICENSE).
