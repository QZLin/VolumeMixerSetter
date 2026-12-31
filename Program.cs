using CommandLine;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using VolumeMixerSetter;

static class Program
{
    [Verb("volume", HelpText = "Set application volume from 0 to 100.")]
    public class VolumeOptions
    {
        [Value(0, MetaName = "target", Required = true, HelpText = "Process ID or process name.")]
        public string Target { get; set; } = "";

        [Value(1, MetaName = "value", Required = true, HelpText = "Volume percentage from 0 to 100.")]
        public float Value { get; set; }

        [Option("all", Default = false, HelpText = "Apply to all processes matching the target name.")]
        public bool All { get; set; }
    }

    [Verb("mute", HelpText = "Mute an application.")]
    public class MuteOptions : TargetOptions { }

    [Verb("unmute", HelpText = "Unmute an application.")]
    public class UnmuteOptions : TargetOptions { }

    [Verb("toggle-mute", HelpText = "Toggle an application's mute state.")]
    public class ToggleMuteOptions : TargetOptions { }

    [Verb("get", HelpText = "Get application volume and mute status.")]
    public class GetOptions : TargetOptions
    {
        [Option("json", Default = false, HelpText = "Output JSON.")]
        public bool Json { get; set; }
    }

    public class TargetOptions
    {
        [Value(0, MetaName = "target", Required = true, HelpText = "Process ID or process name.")]
        public string Target { get; set; } = "";

        [Option("all", Default = false, HelpText = "Apply to all processes matching the target name.")]
        public bool All { get; set; }
    }

    [Verb("list", HelpText = "List active application audio sessions.")]
    public class ListOptions
    {
        [Option("json", Default = false, HelpText = "Output JSON.")]
        public bool Json { get; set; }
    }

    [Verb("set-default", HelpText = "Set the default render audio device.")]
    public class SetDefaultOptions
    {
        [Value(0, MetaName = "device-name", Required = true, HelpText = "Full or partial device name.")]
        public string DeviceName { get; set; } = "";
    }

    [Verb("get-default", HelpText = "Get the default render audio device.")]
    public class GetDefaultOptions
    {
        [Option("json", Default = false, HelpText = "Output JSON.")]
        public bool Json { get; set; }
    }

    static int Main(string[] args)
    {
        return Parser.Default
            .ParseArguments<VolumeOptions, MuteOptions, UnmuteOptions, ToggleMuteOptions, GetOptions, ListOptions, SetDefaultOptions, GetDefaultOptions>(args)
            .MapResult(
                (VolumeOptions o) => SetVolume(o.Target, o.Value, o.All),
                (MuteOptions o) => SetMute(o.Target, true, o.All),
                (UnmuteOptions o) => SetMute(o.Target, false, o.All),
                (ToggleMuteOptions o) => ToggleMute(o.Target, o.All),
                (GetOptions o) => GetStatus(o.Target, o.All, o.Json),
                (ListOptions o) => ListSessions(o.Json),
                (SetDefaultOptions o) => SetDefault(o.DeviceName),
                (GetDefaultOptions o) => GetDefault(o.Json),
                _ => 1);
    }

    private static IReadOnlyList<int> ResolveTargets(string target, bool all)
    {
        if (int.TryParse(target, out int pid) && pid > 0)
        {
            try
            {
                using Process process = Process.GetProcessById(pid);
                return new[] { process.Id };
            }
            catch (ArgumentException)
            {
                return Array.Empty<int>();
            }
        }

        string name = target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? target[..^4]
            : target;

        Process[] processes = Process.GetProcessesByName(name);
        try
        {
            if (processes.Length == 0)
                return Array.Empty<int>();
            if (all)
                return processes.Select(p => p.Id).Distinct().ToArray();
            return new[] { processes[0].Id };
        }
        finally
        {
            foreach (Process process in processes)
                process.Dispose();
        }
    }

    private static int SetVolume(string target, float value, bool all)
    {
        if (value < 0 || value > 100)
            return Error("volume must be between 0 and 100");

        var pids = ResolveTargets(target, all);
        if (pids.Count == 0)
            return Error($"target not found: {target}");

        foreach (int pid in pids)
            VolumeMixer.SetApplicationVolume(pid, value);
        return 0;
    }

    private static int SetMute(string target, bool mute, bool all)
    {
        var pids = ResolveTargets(target, all);
        if (pids.Count == 0)
            return Error($"target not found: {target}");

        foreach (int pid in pids)
            VolumeMixer.SetApplicationMute(pid, mute);
        return 0;
    }

    private static int ToggleMute(string target, bool all)
    {
        var pids = ResolveTargets(target, all);
        if (pids.Count == 0)
            return Error($"target not found: {target}");

        foreach (int pid in pids)
        {
            bool? mute = VolumeMixer.GetApplicationMute(pid);
            if (mute.HasValue)
                VolumeMixer.SetApplicationMute(pid, !mute.Value);
        }
        return 0;
    }

    private static int GetStatus(string target, bool all, bool json)
    {
        bool isPid = int.TryParse(target, out int requestedPid) && requestedPid > 0;
        var pids = ResolveTargets(target, all || !isPid);
        if (pids.Count == 0)
            return Error($"target not found: {target}");

        var statuses = new List<VolumeMixerSession>();
        foreach (int pid in pids)
        {
            VolumeMixerSession? status = VolumeMixer.GetApplicationStatus(pid);
            if (status == null)
            {
                if (!all && isPid)
                    return Error($"target has no active audio session: {pid}");
                continue;
            }
            statuses.Add(status);
            if (!all)
                break;
        }

        if (statuses.Count == 0)
            return Error($"target has no active audio session: {target}");

        if (json)
        {
            Console.WriteLine(JsonSerializer.Serialize(statuses, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));
        }
        else
        {
            foreach (VolumeMixerSession status in statuses)
                Console.WriteLine($"{status.Pid}\t{status.ProcessName}\t{status.Volume:F0}\t{(status.Muted ? "true" : "false")}");
        }
        return 0;
    }

    private static int ListSessions(bool json)
    {
        IReadOnlyList<VolumeMixerSession> sessions = VolumeMixer.ListSessions();
        if (json)
        {
            Console.WriteLine(JsonSerializer.Serialize(sessions, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            }));
            return 0;
        }

        foreach (var session in sessions)
            Console.WriteLine($"{session.Pid}\t{session.ProcessName}\t{session.Volume:F0}\t{(session.Muted ? "muted" : "unmuted")}");
        return 0;
    }

    private static int SetDefault(string deviceName)
    {
        if (VolumeMixer.SetDefaultAudioDevice(deviceName))
            return 0;
        return Error($"audio device not found: {deviceName}");
    }

    private static int GetDefault(bool json)
    {
        AudioDeviceInfo? device = VolumeMixer.GetDefaultAudioDevice();
        if (device == null)
            return Error("could not get the default audio device");

        if (json)
        {
            Console.WriteLine(JsonSerializer.Serialize(device, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));
        }
        else
        {
            Console.WriteLine(device.Name);
        }
        return 0;
    }

    private static int Error(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}
