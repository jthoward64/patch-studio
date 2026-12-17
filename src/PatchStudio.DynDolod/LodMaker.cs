// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.DynDolod;

/// <summary>Runs TexGen and then DynDOLOD for a layer of a project: over the modlist and the layers below, into the project's
/// exported mod.</summary>
/// <param name="session">The project.</param>
/// <param name="program">DynDOLOD.</param>
/// <param name="cache">The folder they run in, which keeps a copy of them between runs.</param>
/// <param name="host">As <see cref="ToolCache.Hold"/> takes it.</param>
/// <param name="ask">Asks the user about a message, and waits: the text of the button to press; null to stop.</param>
public sealed class LodMaker(ProjectSession session, LodProgram program, string cache, Func<string, IWindowsHost> host, Func<LodQuestion, string?> ask)
{
    // less left on the drive, and the last files may not be whole
    private const long Room = 64L << 20;

    private const string Ini = "Skyrim";

    private const string Medium = "Medium";

    private static readonly string[] Qualities = ["Low", Medium, "High"];

    /// <summary>What its layers name their generator by.</summary>
    public static string Generator { get; } = ToolGenerator.Of("dyndolod");

    /// <summary>Makes the detail with no window shown, and puts the files into the mod whole or not at all.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="progress">Told what it is at.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the layer is to take; until it does, it counts as not built.</returns>
    /// <exception cref="LodFailedException">It gave nothing.</exception>
    /// <exception cref="ProblemException">A file of a layer below is gone or changed, or a file in the mod is in the way.</exception>
    /// <exception cref="MountException">The data folder cannot be mounted, or what serves it stopped.</exception>
    public LodOutcome Run(string layer, string mod, IProgress<LodStage>? progress = null, CancellationToken cancel = default) => Go(layer, mod, shown: false, progress, cancel).Outcome!;

    /// <summary>Opens TexGen and then DynDOLOD for the user to set up as they are, over what a run would be over.</summary>
    /// <returns>The settings as the user left them, and what they made when both were run to the end; until the layer takes it, it counts as not built.</returns>
    /// <inheritdoc cref="Run"/>
    public (LodSettings Settings, LodOutcome? Outcome) SetUp(string layer, string mod, IProgress<LodStage>? progress = null, CancellationToken cancel = default) =>
        Go(layer, mod, shown: true, progress, cancel);

    private (LodSettings Settings, LodOutcome? Outcome) Go(string layer, string mod, bool shown, IProgress<LodStage>? progress, CancellationToken cancel)
    {
        var settings = session.Project.Layers.First(l => l.Id == layer).Lod ?? LodSettings.Default;
        if (!program.IsWhole)
        {
            throw new LodFailedException(LodFailure.NoTexGen);
        }
        var built = new BuiltMod(mod);
        built.Repair();
        session.BuiltFolder = mod;
        WholeBuilds.ThrowIfEdited(built, layer);
        using var kept = ToolCache.Hold(cache, host) ?? throw new LodFailedException(LodFailure.Running);
        if (!kept.Host.Installed)
        {
            throw new LodFailedException(LodFailure.NoWine);
        }

        progress?.Report(LodStage.Preparing);
        var known = LodInputs.Of(session.Records.Data);
        var print = LodInputs.Print(session, layer);
        var app = new LodCopy(program, Path.Combine(kept.Root, "app"), cancel);
        var order = known.Data.LoadOrder.Active.Select(p => p.ModKey).ToList();
        var plugins = BelowPlugins.Write(session.PluginBelow(layer), order, known.Data.Language, kept.Run("below"));
        File.WriteAllLines(Path.Combine(kept.Run("ini"), "plugins.txt"), order.Select(p => p.FileName.String).Concat(plugins).Select(p => "*" + p));
        WriteIni(known.Data.Source, kept.Run("ini"));
        kept.Host.Prepare(shown ? ProgramWindows.Drawn : ProgramWindows.Undrawn, cancel: cancel);
        var made = LayerFolder.In(session.LayerRoot);
        try
        {
            List<string> errors;
            using (var pinned = new LayerPins(session.FilesBelow(layer)))
            {
                var files = Files(known.Data, [.. pinned.Files, .. plugins.Select(p => (p, new FolderFile(Path.Combine(kept.Run("below"), p))))]);
                var (preset, texGen) = (program.Preset(), program.TexGenPreset());
                var (presetFile, texGenFile) = (LodFolders.Preset(app.Folder, "Default"), LodFolders.Preset(app.Folder, "TexGen"));
                new LodPreset(texGen.Over(settings.TexGen), []).Write(texGenFile, "TexGen");
                // it starts with the one of this name
                var asked = preset.With(settings, known.Worlds);
                asked.Write(presetFile, "DynDOLOD");
                progress?.Report(shown ? LodStage.Open : LodStage.Textures);
                var textures = Ran(kept, app, "TexGen", shown ? null : [("TfrmTexGen", "Start")], "Exit TexGen", files, cancel);

                progress?.Report(shown ? LodStage.Open : LodStage.Detail);
                var detail = Ran(kept, app, "DynDOLOD", shown ? null : Steps(asked), "Save and Exit", Over(files, In(app.TexGenOutput)), cancel);
                if (shown)
                {
                    settings = LodPreset.Read(Saved(app, presetFile)).Over(LodPreset.Read(texGenFile), preset, texGen, known.Worlds);
                    if (!textures.Finished || !detail.Finished)
                    {
                        return (settings, null);
                    }
                }
                errors = [.. textures.Errors, .. detail.Errors];
            }
            if (new DriveInfo(app.Folder).AvailableFreeSpace < Room)
            {
                throw new LodFailedException(LodFailure.NoRoom);
            }

            progress?.Report(LodStage.Taking);
            var all = In(app.TexGenOutput).Concat(In(app.Output)).GroupBy(f => f.Path, StringComparer.OrdinalIgnoreCase).Select(f => f.Last()).ToList();
            foreach (var (path, file) in all)
            {
                cancel.ThrowIfCancellationRequested();
                var target = Path.Combine(made.Location, path);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(file.Real, target);
            }
            var part = BuiltPart.Of(Guid.NewGuid().ToString("N"), made.Location, all.Select(f => f.Path)) with { Layer = layer };
            WholeBuilds.Place(built, session.Project.Id, part, made.Location);
            var run = new LayerRun(
                Generator, program.Version(),
                new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    [LayerRun.BuiltSetting] = part.Recipe,
                    [LodStatus.Asked] = LodStatus.PrintOf(settings),
                    [LodStatus.Read] = print,
                },
                DateTimeOffset.Now);
            return (settings, new(new GeneratedStep("DynDOLOD", EspWriter.Id, run, []), all.Count, [.. known.Left.Where(l => !l.Equals(Path.GetFileName(mod), StringComparison.OrdinalIgnoreCase))], errors));
        }
        finally
        {
            made.Discard();
            app.Clear();
        }
    }

    private static List<(string Window, string Button)> Steps(LodPreset preset)
    {
        List<(string, string)> steps = [("TfrmDynDOLOD", "Advanced >>>")];
        if (preset.Rules.Count == 0)
        {
            var quality = preset.Options.GetValueOrDefault(LodPreset.Quality);
            steps.Add(("TfrmDynDOLODAdvanced", Qualities.Contains(quality, StringComparer.Ordinal) ? quality! : Medium));
        }
        steps.Add(("TfrmDynDOLODAdvanced", "OK"));
        return steps;
    }

    // it saves one when it starts its work, and another when the user says to
    private static string Saved(LodCopy app, string started) =>
        new[] { started, LodFolders.Preset(app.Folder, "Preset") }.Where(File.Exists).MaxBy(File.GetLastWriteTimeUtc)!;

    // without steps the user goes through its windows
    private LodLog Ran(
        ToolCache kept, LodCopy app, string name, IReadOnlyList<(string Window, string Button)>? steps, string last, List<(string Path, FolderFile File)> files, CancellationToken cancel)
    {
        var run = name.ToUpperInvariant();
        var game = Path.Combine(session.Records.Data.Source.GameDirectory, "SkyrimSE.exe");
        using var mounted = ModlistFolder.Mount(
            files, kept.Run(run), kept.Run(run + "-written"), File.Exists(game) ? [(Path.GetFileName(game), new FolderFile(game))] : []);
        string Folder(string path) => Named(kept, path);
        var exe = Path.Combine(app.Folder, name + "x64.exe");
        string[] arguments = ["-sse", $"-d:{Folder(mounted.Folder)}", $"-m:{Folder(kept.Run("ini"))}", $"-p:{Folder(kept.Run("ini"))}plugins.txt", $"-t:{Folder(kept.Run("temp"))}"];
        var presser = new LodPresser(name, steps ?? [], last, question =>
        {
            cancel.ThrowIfCancellationRequested();
            return ask(question) ?? throw new OperationCanceledException();
        });
        try
        {
            if (steps is null)
            {
                ToolProcess.Run(kept.Host.Command(kept.Host.PathOf(exe), arguments), cancel: cancel);
            }
            else
            {
                // it takes the folder of what starts it for a mod manager's, and refuses to write in it
                WindowedProgram.Run(kept.Host, kept.Run("starter"), exe, arguments, presser.Next, _ => presser.IsStuck ? presser.Answered ?? "" : null, cancel);
            }
        }
        catch (ToolFailedException failed)
        {
            throw new LodFailedException(LodFailure.Stopped, failed.Message);
        }
        var said = LodLog.Read(LodFolders.Log(app.Folder, name), LodFolders.DebugLog(app.Folder, name));
        return steps is null || (presser.Ended && said.Finished) ? said : throw new LodFailedException(LodFailure.Stopped, presser.Answered ?? said.Last);
    }

    // a folder has to end as one
    private static string Named(ToolCache kept, string folder)
    {
        var named = kept.Host.PathOf(folder);
        return named + (named.Contains('\\', StringComparison.Ordinal) ? '\\' : '/');
    }

    private static List<(string Path, FolderFile File)> Files(GameData data, List<(string Path, FolderFile File)> over) => Over(
        data.FilesUnder("").Concat(data.Archives.Archives.Select(a => a.Path)).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(p => (Path: p, Real: data.LoosePath(p))).Where(f => f.Real is not null).Select(f => (f.Path, new FolderFile(f.Real!))),
        over);

    private static List<(string Path, FolderFile File)> Over(IEnumerable<(string Path, FolderFile File)> files, IReadOnlyList<(string Path, FolderFile File)> over)
    {
        var taken = over.Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. files.Where(f => !taken.Contains(f.Path)), .. over];
    }

    private static List<(string Path, FolderFile File)> In(string folder) => Directory.Exists(folder)
        ? [.. Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(f => (Path.GetRelativePath(folder, f).Replace('\\', '/'), new FolderFile(f)))]
        : [];

    // the names it looks for; the game's defaults stand in for the user's
    private static void WriteIni(DataSource source, string folder)
    {
        var files = source.IniFiles.Where(File.Exists).ToList();
        foreach (var file in files.Where(f => Path.GetFileName(f).EndsWith("_Default.ini", StringComparison.OrdinalIgnoreCase)))
        {
            File.Copy(file, Path.Combine(folder, $"{Ini}.ini"), overwrite: true);
        }
        foreach (var file in files.Where(f => !Path.GetFileName(f).EndsWith("_Default.ini", StringComparison.OrdinalIgnoreCase)))
        {
            File.Copy(file, Path.Combine(folder, Path.GetFileName(file).EndsWith("Custom.ini", StringComparison.OrdinalIgnoreCase) ? $"{Ini}Custom.ini" : $"{Ini}.ini"), overwrite: true);
            if (Path.Combine(Path.GetDirectoryName(file)!, $"{Ini}Prefs.ini") is var screen && File.Exists(screen))
            {
                File.Copy(screen, Path.Combine(folder, $"{Ini}Prefs.ini"), overwrite: true);
            }
        }
        foreach (var missing in new[] { $"{Ini}.ini", $"{Ini}Prefs.ini" }.Select(n => Path.Combine(folder, n)).Where(f => !File.Exists(f)))
        {
            File.WriteAllText(missing, "");
        }
    }
}
