# VolumeMixerSetter

VolumeMixerSetter is a Windows command-line utility for reading or changing an
application's audio-session volume and mute state. You can identify an
application by process ID or process name.

## Download

Download the `VolumeMixerSetter-<tag>-win-x64.zip` asset from the
[GitHub Releases](https://github.com/QZLin/VolumeMixerSetter/releases) page,
then extract it and run `VolumeMixerSetter.exe` from a command prompt or
PowerShell window. The release is a self-contained Windows x64 build and does
not require a separate .NET runtime installation.

## Usage

```text
VolumeMixerSetter.exe volume <target> <value> [--all]
VolumeMixerSetter.exe mute <target> [--all]
VolumeMixerSetter.exe unmute <target> [--all]
VolumeMixerSetter.exe toggle-mute <target> [--all]
VolumeMixerSetter.exe get <target> [--all] [--json]
VolumeMixerSetter.exe list [--json]
VolumeMixerSetter.exe set-default <device-name>
VolumeMixerSetter.exe get-default [--json]
```

Examples:

```powershell
# Set process 1234 volume to 50 percent
.\VolumeMixerSetter.exe volume 1234 50

# Mute, unmute, or toggle process 1234
.\VolumeMixerSetter.exe mute 1234
.\VolumeMixerSetter.exe unmute 1234
.\VolumeMixerSetter.exe toggle-mute 1234

# Get volume and mute state as tab-separated values
.\VolumeMixerSetter.exe get 1234
# Request JSON when consuming the status programmatically
.\VolumeMixerSetter.exe get 1234 --json

# Apply by process name to every matching process
.\VolumeMixerSetter.exe volume musicplayer 50 --all

# List active mixer sessions as text or JSON
.\VolumeMixerSetter.exe list
.\VolumeMixerSetter.exe list --json

# Set the default Windows output device
.\VolumeMixerSetter.exe set-default "Speakers"

# Get the current default output device
.\VolumeMixerSetter.exe get-default
```

`get` outputs tab-separated PID, process name, volume percentage, and mute
status by default. `--json` outputs an array with `pid`, `processName`,
`volume`, and `muted` fields. `get-default` prints the device name by default;
`--json` includes its name and device ID.

The target process must have an active Windows audio session for its volume or
mute state to be available. With `get --all`, processes without an active audio
session are skipped; an error is returned if none of the matching processes has
an active session. When `get` is used with a process name and without `--all`,
it returns the first matching process that has an active session.

## Build

Build on Windows with the .NET 10 SDK and Visual Studio MSBuild:

```powershell
msbuild VolumeMixerSetter.csproj /restore /t:Publish /p:Configuration=Release /p:RuntimeIdentifier=win-x64 /p:SelfContained=true /p:PublishDir=artifacts/publish/
```

## Releases

Pushing a Git tag starts the GitHub Actions release workflow. It builds and
packages the self-contained Windows x64 application, then attaches the ZIP to
a GitHub Release for that tag. The workflow can also be run manually to verify
the build and packaging steps.
