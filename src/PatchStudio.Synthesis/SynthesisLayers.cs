// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Synthesis.Settings;
using PatchStudio.Tools;

namespace PatchStudio.Synthesis;

/// <summary>Where a Synthesis patcher's source is: a git repository, or a folder on disk.</summary>
/// <param name="Repository">The repository, as git clones it; null for a folder.</param>
/// <param name="Folder">The folder; null for a repository.</param>
/// <param name="Project">The project file, relative to the source.</param>
/// <param name="Commit">The commit to check out; the newest when null.</param>
/// <param name="Name">What the patcher is called.</param>
public sealed record PatcherSource(string? Repository, string? Folder, string Project, string? Commit, string Name)
{
    /// <summary>What a generated layer names the generator by.</summary>
    public string Generator => SynthesisGenerator.Of(Repository ?? Folder, Project);
}

/// <summary>A patcher ready to run: built, loaded, and what it was built from.</summary>
/// <param name="Source">Its source.</param>
/// <param name="Assembly">It, loaded.</param>
/// <param name="Version">The commit it was built from, or for a folder the build's own key.</param>
/// <param name="WritesToDisk">Whether it can write, move or delete files itself, as <see cref="PatcherScan"/> finds.</param>
public sealed record PreparedPatcher(PatcherSource Source, PatcherAssembly Assembly, string Version, bool WritesToDisk = false) : IDisposable
{
    public void Dispose() => Assembly.Dispose();
}

/// <summary>Synthesis patchers ready to run, and what the layers they made remember of them.</summary>
/// <param name="cache">Where checkouts and builds are kept.</param>
public sealed class SynthesisLayers(string cache)
{
    // the run setting marking a layer whose patcher can write to disk itself
    internal const string WritesToDisk = "writesToDisk";

    /// <summary>Whether the patcher that made the layer's run could write, move or delete files itself.</summary>
    public static bool Writes(LayerRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        return run.Settings.GetValueOrDefault(WritesToDisk) is "true";
    }

    /// <summary>Checks the source out, builds it and loads it.</summary>
    /// <param name="source">The patcher.</param>
    /// <param name="log">Given what git and the build say as they go; null for nowhere.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="PatcherBuildException">Git or the build failed.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "the prepared patcher owns the loaded assembly and unloads it")]
    public PreparedPatcher Prepare(PatcherSource source, ToolLog? log = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        var (folder, version) = source.Repository is { } repository
            ? GitCheckout.Fetch(repository, source.Commit, Path.Combine(cache, "git"), log, cancel)
            : (source.Folder!, "folder");
        source = source.Project.Length > 0 ? source : source with { Project = PatcherBuild.FindProject(folder) };
        var built = PatcherBuild.Build(folder, source.Project, Path.Combine(cache, "builds"), log, cancel);
        if (source.Folder is not null)
        {
            version = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(built))!);
        }
        return new PreparedPatcher(
            source with { Commit = source.Repository is null ? null : version }, PatcherAssembly.Load(built), version, PatcherScan.WritesToDisk(built, PatcherAssembly.IsHost));
    }

    /// <summary>The patcher's settings as JSON, its defaults when given none, as Synthesis writes them.</summary>
    /// <exception cref="SettingsFormatException">The settings do not read as the patcher's.</exception>
    public static string SettingsOf(PreparedPatcher patcher, string? json = null)
    {
        ArgumentNullException.ThrowIfNull(patcher);
        var reader = patcher.Assembly.Settings;
        return patcher.Assembly.SettingsTypes is [var type, ..] ? reader.Write(reader.Read(type, json)) : "";
    }

    /// <summary>The patcher's settings as a tree to edit, its defaults when given none; null when it has no settings.</summary>
    /// <exception cref="SettingsFormatException">The settings do not read as the patcher's.</exception>
    public static SettingNode? TreeOf(PreparedPatcher patcher, string? json = null)
    {
        ArgumentNullException.ThrowIfNull(patcher);
        return patcher.Assembly.SettingsTypes is [var type, ..] ? SettingsTree.Read(patcher.Assembly.Settings.Describe(type), SettingsOf(patcher, json)) : null;
    }

    /// <summary>The version a layer's patcher would run at now: for a repository, the commit its kept checkout last fetched; for a folder, its files
    /// as they stand. Null when that cannot be told, such as before the repository was ever checked out here.</summary>
    /// <param name="run">The layer's run.</param>
    /// <param name="cache">Where checkouts are kept.</param>
    public static string? CurrentVersion(LayerRun run, string cache)
    {
        ArgumentNullException.ThrowIfNull(run);
        if (!SynthesisGenerator.Makes(run.Generator) || run.Settings.GetValueOrDefault("project") is not string project)
        {
            return null;
        }
        return run.Settings.GetValueOrDefault("repository") is string repository ? GitCheckout.Fetched(repository, Path.Combine(cache, "git"))
            : run.Settings.GetValueOrDefault("folder") is string folder && Directory.Exists(folder) ? FolderVersions.Of(folder, project)
            : null;
    }

    /// <summary>Where a layer a patcher made came from, read back from its run's settings.</summary>
    /// <returns>Null for a layer no patcher made.</returns>
    public static PatcherSource? SourceOf(RulesLayer layer)
    {
        ArgumentNullException.ThrowIfNull(layer);
        if (layer.Run is not { } run || !SynthesisGenerator.Makes(run.Generator) || run.Settings.GetValueOrDefault("project") is not string project)
        {
            return null;
        }
        return new PatcherSource(run.Settings.GetValueOrDefault("repository") as string, run.Settings.GetValueOrDefault("folder") as string, project, null, layer.Name);
    }
}
