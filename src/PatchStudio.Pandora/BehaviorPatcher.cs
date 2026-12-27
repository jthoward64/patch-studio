// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using PatchStudio.Contract.Projects;
using PatchStudio.Core;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.Pandora;

/// <summary>Runs Pandora for a layer of a project: over the modlist and the layers below, into the project's exported mod.</summary>
/// <param name="session">The project.</param>
/// <param name="cache">Where runs' folders are made.</param>
public sealed class BehaviorPatcher(ProjectSession session, string cache)
{
    // its notes to itself beside what it makes
    private const string Notes = "Pandora_Engine/";

    private static readonly string Helper = Path.Combine(AppContext.BaseDirectory, "PatchStudio.Pandora.Helper" + (OperatingSystem.IsWindows() ? ".exe" : ""));

    /// <summary>What its layers name their generator by.</summary>
    public static string Generator { get; } = ToolGenerator.Of(ToolKind.Pandora);

    /// <summary>The version of Pandora in PatchStudio.</summary>
    public static string Version { get; } =
        typeof(BehaviorPatcher).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "Pandora").Value!;

    /// <summary>Applies the patches, and puts the files into the mod whole or not at all.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="log">Given what Pandora says as it goes; null for nowhere.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the layer is to take; until it does, it counts as not built.</returns>
    /// <exception cref="BehaviorFailedException">It gave nothing.</exception>
    /// <exception cref="ProblemException">A file of a layer below is gone or changed, or a file in the mod is in the way.</exception>
    /// <exception cref="MountException">The data folder cannot be mounted, or what serves it stopped.</exception>
    public BehaviorOutcome Run(string layer, string mod, ToolLog? log = null, CancellationToken cancel = default)
    {
        var patching = session.Project.Layers.First(l => l.Id == layer).Settings as BehaviorPatching ?? BehaviorPatching.Default;
        var built = session.BuildInto(mod);
        WholeBuilds.ThrowIfEdited(built, layer);

        var known = BehaviorInputs.Of(session.Records.Data);
        var (data, patches) = known;
        var applied = BehaviorPatches.Applied(patches, patching);
        var print = BehaviorInputs.Print(known, applied, session.FilesBelow(layer));
        using var staging = StagingFolder.In(Path.Combine(cache, "pandora"));
        var run = staging.Path;
        var made = LayerFolder.In(session.LayerRoot);
        try
        {
            var errors = Applied(data, applied, layer, run, made.Location, log, cancel);
            var files = Directory.EnumerateFiles(made.Location, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(made.Location, f).Replace('\\', '/'))
                .Where(f => !f.StartsWith(Notes, StringComparison.OrdinalIgnoreCase)).ToList();
            if (files.Count == 0)
            {
                throw new BehaviorFailedException("");
            }
            var part = BuiltPart.Of(Guid.NewGuid().ToString("N"), made.Location, files) with { Layer = layer };
            WholeBuilds.Place(built, session.Project.Id, part, made.Location);
            var ran = new LayerRun(
                Generator, Version, new Dictionary<string, object>(StringComparer.Ordinal) { [LayerRun.BuiltSetting] = part.Recipe, [BehaviorStatus.Read] = print }, DateTimeOffset.Now);
            return new(new GeneratedStep("Pandora", EspWriter.Id, ran, []), files.Count, errors);
        }
        finally
        {
            made.Discard();
        }
    }

    /// <param name="arguments">The helper's arguments.</param>
    /// <param name="folder">The folder it starts in.</param>
    internal static ToolCommand Command(IReadOnlyList<string> arguments, string folder) =>
        new(Helper, arguments, folder) { Environment = new Dictionary<string, string?> { [AppRuntime.Variable] = AppRuntime.Root } };

    /// <exception cref="BehaviorFailedException">It did not start, or was stopped.</exception>
    internal static (int Exit, string Printed) Started(ToolCommand command, ToolLog? log, CancellationToken cancel)
    {
        try
        {
            return ToolProcess.Run(command, log: log, cancel: cancel);
        }
        catch (ToolFailedException failed)
        {
            throw new BehaviorFailedException(failed);
        }
    }

    private List<string> Applied(Core.Modlists.GameData data, IReadOnlyList<BehaviorPatch> applied, string layer, string run, string output, ToolLog? log, CancellationToken cancel)
    {
        using var pinned = new LayerPins(session.FilesBelow(layer));
        var over = pinned.Files.Where(f => BehaviorInputs.Shows(f.Path)).ToList();
        var taken = over.Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var files = data.FilesUnder("").Where(f => BehaviorInputs.Shows(f) && !taken.Contains(f)).Select(f => (Path: f, Real: data.LoosePath(f))).Where(f => f.Real is not null)
            .Select(f => (f.Path, new FolderFile(f.Real!)))
            .Concat(applied.Select(p => ($"{p.Folder}/{Path.GetFileName(p.Info)}", new FolderFile(p.Info)))).Concat(over);
        using var shown = ModlistFolder.Mount(files, run, Directory.CreateDirectory(Path.Combine(run, "written")).FullName);
        var (list, problems) = (Path.Combine(run, "patches"), Path.Combine(run, "problems"));
        log?.Name(shown.Folder, ToolFolder.Data);
        log?.Name(output, ToolFolder.Output);
        log?.Name(run, ToolFolder.Temp);
        File.WriteAllLines(
            list, [.. applied.Select(p => Path.Combine(shown.Folder, p.Folder, Path.GetFileName(p.Info))), Path.Combine(AppContext.BaseDirectory, "pandora", BehaviorPatches.PandoraFolder, BehaviorPatches.Own, "info.xml")]);
        var (exit, printed) = Started(Command([shown.Folder, output, list, problems], run), log, cancel);
        List<string> errors = File.Exists(problems) ? [.. File.ReadLines(problems).Where(l => l.Length > 0).Select(l => l.Replace(shown.Folder + Path.DirectorySeparatorChar, "", StringComparison.Ordinal)).Distinct(StringComparer.Ordinal)] : [];
        return exit == 0 ? errors : throw new BehaviorFailedException(errors.Count > 0 ? errors[^1] : printed.Split('\n')[0].Trim());
    }
}
