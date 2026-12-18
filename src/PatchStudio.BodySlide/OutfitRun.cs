// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using PatchStudio.BodySlide.Helper;
using PatchStudio.Core.Modlists;
using PatchStudio.Tools;

namespace PatchStudio.BodySlide;

/// <summary>Builds outfits with BodySlide's code in PatchStudio's helper, from the modlist's files where they are.</summary>
/// <param name="data">The modlist's data.</param>
/// <param name="cache">Where runs' folders are made.</param>
/// <param name="helper">The helper; null for PatchStudio's own.</param>
public sealed class OutfitRun(GameData data, string cache, string? helper = null)
{
    private static readonly Lazy<string> Code = new(() =>
    {
        using var library = File.OpenRead(Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "patchstudio-bodyslide.dll" : "libpatchstudio-bodyslide.so"));
        return Convert.ToHexStringLower(SHA256.HashData(library))[..16];
    });

    /// <summary>Tells BodySlide's code from any other version of it, which may build differently.</summary>
    public static string Version => Code.Value;

    /// <param name="builds">The outfits.</param>
    /// <param name="output">The folder to write into, as if it were the data folder.</param>
    /// <param name="started">Told how many outfits were started.</param>
    /// <param name="log">Given what the helper says as it goes; null for nowhere.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>Each outfit, with why it was not built: empty when its data is gone or the helper crashed on it, null when it was built.</returns>
    /// <exception cref="ToolFailedException">The helper does not start.</exception>
    public IReadOnlyList<(OutfitBuild Build, string? Reason)> Build(IReadOnlyList<OutfitBuild> builds, string output, Action<int>? started = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(builds);
        var done = new Dictionary<OutfitBuild, string?>();
        var asked = new Queue<IReadOnlyList<OutfitBuild>>();
        asked.Enqueue([.. builds.Where(b => BuildRequests.Of(data, b) is not null)]);
        while (asked.TryDequeue(out var some))
        {
            if (some.Count == 0)
            {
                continue;
            }
            var before = done.Count;
            var (ended, underway) = Once(some, output, count => started?.Invoke(before + count), log, cancel);
            foreach (var (build, reason) in ended)
            {
                done[build] = reason;
            }
            // it crashed on one of those it had begun: each by itself, the others together
            if (some.Count == 1 && ended.Count == 0)
            {
                done[some[0]] = "";
                continue;
            }
            foreach (var build in underway)
            {
                asked.Enqueue([build]);
            }
            asked.Enqueue([.. some.Where(b => !done.ContainsKey(b) && !underway.Contains(b))]);
        }
        return [.. builds.Select(b => (b, done.GetValueOrDefault(b, "")))];
    }

    private (Dictionary<OutfitBuild, string?> Ended, HashSet<OutfitBuild> Underway) Once(IReadOnlyList<OutfitBuild> builds, string output, Action<int> started, ToolLog? log, CancellationToken cancel)
    {
        var run = Directory.CreateDirectory(Path.Combine(cache, "runs", Guid.NewGuid().ToString("N"))).FullName;
        log?.Name(output, ToolFolder.Output);
        log?.Name(run, ToolFolder.Temp);
        try
        {
            var (request, record) = (Path.Combine(run, "request"), Path.Combine(run, "log"));
            using (var file = File.Create(request))
            {
                JsonSerializer.Serialize(file, BuildRequests.Of(data, output, [.. builds.Select(b => BuildRequests.Of(data, b)!)]), BuildRequestJson.Default.BuildRequest);
            }
            var (exit, printed) = ToolProcess.Run(
                BuildRequests.Helper(helper, [request, record], run),
                _ =>
                {
                    started(Read(record).Count(l => l[0] == "start"));
                    return null;
                },
                log: log,
                cancel: cancel);
            var (ended, underway) = (new Dictionary<OutfitBuild, string?>(), new HashSet<OutfitBuild>());
            foreach (var line in Read(record))
            {
                var build = builds[int.Parse(line[1], CultureInfo.InvariantCulture)];
                if (line[0] == "start")
                {
                    underway.Add(build);
                    continue;
                }
                underway.Remove(build);
                ended[build] = line[0] == "built" ? null : line.ElementAtOrDefault(2) ?? "";
            }
            return exit == 0 || ended.Count > 0 || underway.Count > 0 ? (ended, underway) : throw new ToolFailedException(printed, printed);
        }
        finally
        {
            Directory.Delete(run, recursive: true);
        }
    }

    // whole lines only
    private static List<string[]> Read(string log)
    {
        if (!File.Exists(log))
        {
            return [];
        }
        using var file = new StreamReader(new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
        var text = file.ReadToEnd();
        return [.. text[..(text.LastIndexOf('\n', StringComparison.Ordinal) + 1)].Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r').Split(' ', 3))];
    }
}
