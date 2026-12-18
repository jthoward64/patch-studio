// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Text.Json;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core;
using PatchStudio.Core.Modlists.ModManagers;

namespace PatchStudio.Synthesis;

/// <summary>A patcher in one of Synthesis's groups.</summary>
/// <param name="Key">Which patcher it is.</param>
/// <param name="Name">What Synthesis calls it.</param>
/// <param name="On">Whether the group runs it.</param>
public sealed record PipelinePatcher(SynthesisPatcherKey Key, string Name, bool On);

/// <summary>One of Synthesis's groups, which writes the output of its patchers into one plugin.</summary>
/// <param name="Plugin">The plugin it writes.</param>
/// <param name="Patchers">Its patchers, in order.</param>
public sealed record PipelineGroup(ModKey Plugin, IReadOnlyList<PipelinePatcher> Patchers);

/// <summary>The groups Synthesis runs for a game, as its <c>PipelineSettings.json</c> has them.</summary>
public static class SynthesisPipeline
{
    private const string Program = "Synthesis.exe";

    /// <summary>The file Synthesis keeps its groups in.</summary>
    public const string Settings = "PipelineSettings.json";

    // what each file held, read again once it changes
    private static readonly ConcurrentDictionary<(string Path, GameRelease Release), (DateTime Written, IReadOnlyList<PipelineGroup> Groups)> Read = [];

    /// <summary>The settings of the Synthesis the mod manager runs, else of one in the folders mod managers install programs in; null when there is none with settings.</summary>
    /// <param name="executables">The programs the mod manager runs.</param>
    /// <param name="applications">The folders mod managers install programs in.</param>
    public static string? Find(IEnumerable<string> executables, IEnumerable<string> applications) =>
        executables.Where(e => Path.GetFileName(e).Equals(Program, StringComparison.OrdinalIgnoreCase)).Select(Path.GetDirectoryName)
            .Concat(applications.Where(Directory.Exists).SelectMany(Directory.EnumerateDirectories))
            .OfType<string>()
            .Where(f => File.Exists(Path.Combine(f, Program)))
            .Select(f => Path.Combine(f, Settings))
            .FirstOrDefault(File.Exists);

    /// <summary>The groups of the profile Synthesis has selected when it is for the game, else of every profile for it; none when the settings cannot be read.</summary>
    /// <param name="path">Synthesis's <see cref="Settings"/>.</param>
    /// <param name="release">The game.</param>
    public static IReadOnlyList<PipelineGroup> Groups(string path, GameRelease release)
    {
        var written = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : default;
        if (Read.TryGetValue((path, release), out var kept) && kept.Written == written)
        {
            return kept.Groups;
        }
        var groups = written == default ? [] : Untrusted.Try(() => Parse(path, release)) ?? [];
        Read[(path, release)] = (written, groups);
        return groups;
    }

    private static IReadOnlyList<PipelineGroup> Parse(string path, GameRelease release)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var selected = Untrusted.Try(() => SelectedProfile(Path.Combine(Path.GetDirectoryName(path) ?? "", "GuiSettings.json")));
        var profiles = document.RootElement.TryGetProperty("Profiles", out var all) && all.ValueKind == JsonValueKind.Array
            ? all.EnumerateArray().Where(p => p.Text("TargetRelease") is { } target && Enum.TryParse<GameRelease>(target, out var r) && r == release).ToList()
            : [];
        var chosen = profiles.Where(p => p.Text("ID") == selected).ToList() is { Count: > 0 } one ? one : profiles;
        return [.. chosen.SelectMany(p => GroupsOf(p, p.Flag("ExportAsMasterFiles") == true ? ModType.Master : ModType.Plugin))];
    }

    private static string? SelectedProfile(string path)
    {
        using var document = JsonElements.ParseFile(path);
        return document?.RootElement.Text("SelectedProfile");
    }

    private static IEnumerable<PipelineGroup> GroupsOf(JsonElement profile, ModType type) =>
        profile.TryGetProperty("Groups", out var groups) && groups.ValueKind == JsonValueKind.Array
            ? groups.EnumerateArray()
                .Where(g => g.Text("Name") is { Length: > 0 })
                .Select(g => new PipelineGroup(
                    ModKey.FromName(g.Text("Name"), type),
                    g.TryGetProperty("Patchers", out var patchers) && patchers.ValueKind == JsonValueKind.Array ? [.. patchers.EnumerateArray().Select(Patcher).OfType<PipelinePatcher>()] : []))
            : [];

    // a repository's or a solution's patcher; null for one that runs a program, which no layer stands in for
    private static PipelinePatcher? Patcher(JsonElement patcher)
    {
        var project = patcher.Text("SelectedProjectSubpath") ?? patcher.Text("ProjectSubpath") ?? "";
        var key = project.Length == 0 ? null
            : patcher.Text("RemoteRepoPath") is { Length: > 0 } repository ? SynthesisPatcherKey.OfRepository(repository, project)
            : patcher.Text("SolutionPath") is { Length: > 0 } solution && Untrusted.Try(() => Path.GetDirectoryName(WindowsPaths.ToHost(solution, null))) is { } folder
                ? SynthesisPatcherKey.OfFolder(folder, project)
            : null;
        var name = patcher.Text("Nickname") is { Length: > 0 } nickname ? nickname : Path.GetFileNameWithoutExtension(project.Replace('\\', '/'));
        return key is null ? null : new PipelinePatcher(key, name, patcher.Flag("On") ?? false);
    }
}
