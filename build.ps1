# Builds the app and its installer. Result: ProSlideShowSetup.msi, next to this script.
# Needs the .NET 10 SDK (or later).
$ErrorActionPreference = 'Stop'

$publish = "$PSScriptRoot\SlideShow\bin\publish"
if (Test-Path $publish) { Remove-Item $publish -Recurse }

dotnet publish "$PSScriptRoot\SlideShow" -c Release -o $publish
if ($LASTEXITCODE) { throw 'The app failed to build.' }

dotnet build "$PSScriptRoot\Installer" -c Release -o "$PSScriptRoot\Installer\bin\out"
if ($LASTEXITCODE) { throw 'The installer failed to build.' }

Copy-Item "$PSScriptRoot\Installer\bin\out\ProSlideShowSetup.msi" $PSScriptRoot
Write-Host "Built $PSScriptRoot\ProSlideShowSetup.msi"
