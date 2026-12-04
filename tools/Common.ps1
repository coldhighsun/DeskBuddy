# Shared by Build-Installer.ps1 and Build-Portable.ps1: dot-source it (. (Join-Path $PSScriptRoot 'Common.ps1')) after
# $ErrorActionPreference is set. It defines $root and $project and the helpers below.

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src\DeskBuddy.App\DeskBuddy.App.csproj"

# Reads the version MinVer computes from the git tags (v1.2.3).
function Get-AppVersion {
    $version = (dotnet msbuild $project -restore -t:MinVer -getProperty:Version -nologo).Trim()
    if (-not $version) {
        throw "Could not read the version from $project."
    }

    return $version
}

# Deletes the given folders, so files removed from the project do not end up in a package.
function Clear-Folder([string[]]$Path) {
    foreach ($dir in $Path) {
        if (Test-Path $dir) {
            Remove-Item -Recurse -Force $dir
        }
    }
}

# Publishes the app for win-x64 in Release into a folder; $Arguments are extra dotnet publish arguments.
function Publish-App([string]$OutputDir, [string[]]$Arguments, [string]$What = "") {
    dotnet publish $project -c Release -r win-x64 @Arguments -o $OutputDir
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed$(if ($What) { " ($What)" })."
    }
}
