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
VolumeMixerSetter get <PID> (--mute | --volume)
VolumeMixerSetter set <PID> <value> (--mute | --volume)
```

Examples:

```powershell
# Read volume (reported as a percentage) for process ID 1234
.\VolumeMixerSetter.exe get 1234 --volume

# Set process 1234 volume to 50 percent
.\VolumeMixerSetter.exe set 1234 50 --volume

# Read mute state or mute process 1234 (1 = muted, 0 = unmuted)
.\VolumeMixerSetter.exe get 1234 --mute
.\VolumeMixerSetter.exe set 1234 1 --mute

# Use a process name instead of a PID
.\VolumeMixerSetter.exe get --process_name musicplayer --volume
```

Use `--help` for command-line help. For process-name lookups with multiple
matching processes, `-z` selects the duplicate-handling action:
`SELECT_FIRST`, `SELECT_LAST`, `SELECT_ALL`, or `SELECT_NONE`.

The target process must have an active Windows audio session for its volume or
mute state to be available.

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
