// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Json;
using Newtonsoft.Json;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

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

/// <summary>What a patcher's run gave, and the modlist's own files it changed on disk through the data folder's links.</summary>
/// <param name="Step">What goes into the layer.</param>
/// <param name="Changed">The real files the run changed, by their path on disk.</param>
public sealed record SynthesisStep(GeneratedStep Step, IReadOnlyList<string> Changed);

/// <summary>Runs Synthesis patchers on a project as generated layers.</summary>
/// <param name="session">The project.</param>
/// <param name="cache">Where checkouts, builds and runs are kept.</param>
public sealed class SynthesisLayers(ProjectSession session, string cache)
{
    private static readonly JsonSerializerSettings Json = Settings();

    // the run setting marking a layer whose patcher can write to disk itself
    private const string WritesToDisk = "writesToDisk";

    /// <summary>Whether the patcher that made the layer's run could write, move or delete files itself.</summary>
    public static bool Writes(LayerRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        return run.Settings.GetValueOrDefault(WritesToDisk) is "true";
    }

    /// <summary>Whether patchers can be built here: a .NET SDK is on the path.</summary>
    public static bool Available => PatcherBuild.Sdk() is not null;

    /// <summary>Checks the source out, builds it and loads it.</summary>
    /// <exception cref="PatcherBuildException">Git or the build failed.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "the prepared patcher owns the loaded assembly and unloads it")]
    public PreparedPatcher Prepare(PatcherSource source, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        var (folder, version) = source.Repository is { } repository
            ? GitCheckout.Fetch(repository, source.Commit, Path.Combine(cache, "git"), cancel)
            : (source.Folder!, "folder");
        source = source.Project.Length > 0 ? source : source with { Project = PatcherBuild.FindProject(folder) };
        var built = PatcherBuild.Build(folder, source.Project, Path.Combine(cache, "builds"), cancel);
        if (source.Folder is not null)
        {
            version = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(built))!);
        }
        return new PreparedPatcher(
            source with { Commit = source.Repository is null ? null : version }, PatcherAssembly.Load(built), version, PatcherScan.WritesToDisk(built, PatcherAssembly.IsHost));
    }

    /// <summary>The patcher's settings as JSON, its defaults when given none, as Synthesis writes them.</summary>
    public static string SettingsOf(PreparedPatcher patcher, string? json = null)
    {
        ArgumentNullException.ThrowIfNull(patcher);
        return patcher.Assembly.SettingsTypes is [var type, ..] ? JsonConvert.SerializeObject(Read(type, json), Formatting.Indented, Json) : "";
    }

    /// <summary>Runs the patcher with the settings, as content for a new generated layer of the Plugin, or for the layer it ran into before: it starts
    /// from the enabled Plugin layers below written as its patch, over the modlist's files linked as its data folder, and the files it writes there go
    /// with the layer.</summary>
    /// <param name="patcher">The patcher.</param>
    /// <param name="settings">Its settings as JSON; its defaults when empty.</param>
    /// <param name="again">The layer it ran into before, whose records keep their FormKeys; null for a first run.</param>
    /// <param name="cancel">Handed to the patcher.</param>
    /// <exception cref="JsonException">The settings do not read as the patcher's settings.</exception>
    public SynthesisStep Run(PreparedPatcher patcher, string settings, string? again = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(patcher);
        patcher.Assembly.Settle(type => Read(type, settings));
        var project = session.Project;
        var folder = Path.Combine(cache, "runs", Guid.NewGuid().ToString("N"));
        var below = session.PluginBelow(again);
        var inputs = session.NewLayerInputs(again);
        var allocator = StableAllocator.For(
            project, session.Modlist.Release, again, below.Plugin.EnumerateMajorRecords().Select(r => r.FormKey).Where(k => k.ModKey == ProjectRecords.Plugin).Select(k => k.ID));
        try
        {
            using var output = SynthesisRun.Run(patcher.Assembly, session.Records.Data, LinkedData.For(session.Records.Data, cache), folder, allocator, below, cancel);
            var (actions, stored) = SynthesisContent.Of(output, session.Records.Data.Source.Release);
            var source = patcher.Source;
            Dictionary<string, object> remembered = new(StringComparer.Ordinal)
            {
                [source.Repository is null ? "folder" : "repository"] = source.Repository ?? source.Folder ?? "",
                ["project"] = source.Project,
                ["settings"] = settings,
            };
            if (patcher.WritesToDisk)
            {
                remembered[WritesToDisk] = "true";
            }
            var run = new LayerRun(source.Generator, patcher.Version, remembered, DateTimeOffset.Now) { Inputs = inputs };
            return new SynthesisStep(new GeneratedStep(source.Name, EspWriter.Id, run, actions) { Carried = stored, Files = output.Written }, output.Changed);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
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
            : run.Settings.GetValueOrDefault("folder") is string folder && Directory.Exists(folder) ? PatcherBuild.Version(folder, project)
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

    private static object Read(Type type, string? json) =>
        string.IsNullOrWhiteSpace(json) ? Activator.CreateInstance(type)! : JsonConvert.DeserializeObject(json, type, Json) ?? Activator.CreateInstance(type)!;

    private static JsonSerializerSettings Settings()
    {
        var settings = new JsonSerializerSettings();
        settings.AddMutagenConverters();
        settings.Converters.Add(new Newtonsoft.Json.Converters.StringEnumConverter());
        return settings;
    }
}
