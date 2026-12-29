// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.DynDolod;

/// <summary>One run of programs that make things for far away, over the modlist and the layers below one of a project, into the project's exported mod.</summary>
internal sealed class LodRun : IDisposable
{
    // less left on the drive, and the last files may not be whole
    private const long Room = 64L << 20;

    private readonly ProjectSession _session;
    private readonly string _layer;
    private readonly string _mod;
    private readonly BuiltMod _built;
    private readonly ToolCache _kept;
    private readonly LodInputs.Known _known;
    private readonly string _print;
    private readonly LayerPins _pinned;
    private readonly LodSources _sources;
    private static readonly (string Flag, ToolFolder Kind)[] Folders = [("-o:", ToolFolder.Output), ("-t:", ToolFolder.Temp)];

    private readonly List<FolderReads> _reads = [];
    private readonly HashSet<string> _alsoFiles = [with(StringComparer.OrdinalIgnoreCase)], _alsoFolders = [with(StringComparer.OrdinalIgnoreCase)];

    /// <param name="session">The project.</param>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="kept">The folder they run in, as <see cref="Hold"/> gives it.</param>
    /// <param name="sources">What they read.</param>
    /// <param name="windows">What becomes of their windows; null when they are no Windows programs.</param>
    /// <param name="log">Given what they say as they go; null for nowhere.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="LodFailedException">What Windows programs run with could not be set up.</exception>
    public LodRun(ProjectSession session, string layer, string mod, ToolCache kept, LodSources sources, ProgramWindows? windows, ToolLog? log, CancellationToken cancel)
    {
        (_session, _layer, _mod, _kept, _sources, _built, Log) = (session, layer, mod, kept, sources, session.BuildInto(mod), log);
        WholeBuilds.ThrowIfEdited(_built, layer);
        _known = LodInputs.Of(session.Records.Data);
        _print = LodInputs.Print(session, layer, sources);
        var order = _known.Data.LoadOrder.Active.Select(p => p.ModKey).ToList();
        var plugins = BelowPlugins.Write(session.PluginBelow(layer), order, _known.Data.Language, kept.Run("below"));
        Plugins = [.. order.Select(p => p.FileName.String), .. plugins];
        File.WriteAllLines(Path.Combine(Settings, "plugins.txt"), Plugins.Select(p => "*" + p));
        ProgramIni.Write(_known.Data.Source, Settings);
        if (windows is { } needed)
        {
            try
            {
                kept.Host.Prepare(needed, cancel: cancel);
            }
            catch (ToolFailedException failed)
            {
                throw new LodFailedException(LodFailure.Stopped, failed);
            }
        }
        _pinned = new LayerPins(session.FilesBelow(layer));
        Files = Shown(_known.Data, [.. _pinned.Files, .. plugins.Select(p => (p, new FolderFile(Path.Combine(kept.Run("below"), p))))]);
    }

    /// <summary>Given what they say as they go; null for nowhere.</summary>
    public ToolLog? Log { get; }

    /// <summary>What the mod has of the layer's last run; null for nothing.</summary>
    public BuiltPart? Built => _built.Parts.GetValueOrDefault(BuiltPart.KeyOf(_layer));

    /// <summary>The modlist without the mods that hold earlier output.</summary>
    public GameData Data => _known.Data;

    /// <summary>The names of the plugins, in load order, those of the layers below last.</summary>
    public IReadOnlyList<string> Plugins { get; }

    /// <summary>The worlds that can have distant detail.</summary>
    public IReadOnlyList<string> Worlds => _known.Worlds;

    /// <summary>The data folder they see.</summary>
    public List<(string Path, FolderFile File)> Files { get; }

    /// <summary>The folder of the INI files and <c>plugins.txt</c>.</summary>
    public string Settings => _kept.Run("ini");

    /// <summary>Takes the folder they run in, and makes sure they can.</summary>
    /// <param name="cache">The folder.</param>
    /// <param name="host">As <see cref="ToolCache.Hold"/> takes it.</param>
    /// <exception cref="LodFailedException">Another PatchStudio has it, or Wine is not installed.</exception>
    public static ToolCache Hold(string cache, Func<string, IWindowsHost>? host)
    {
        var kept = ToolCache.Hold(cache, host) ?? throw new LodFailedException(LodFailure.Running);
        if (host is null || kept.Host.Installed)
        {
            return kept;
        }
        kept.Dispose();
        throw new LodFailedException(LodFailure.NoWine);
    }

    /// <summary>Runs one of them to its end.</summary>
    /// <param name="exe">The program.</param>
    /// <param name="files">The data folder it sees.</param>
    /// <param name="more">Its arguments but for the game's folders.</param>
    /// <param name="act">As <see cref="WindowedProgram.Run"/> takes it; null for the user to go through its windows.</param>
    /// <param name="stuck">What it stands still at, asked every moment; null while it does not.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>What it looked at, which the layer is made from too.</returns>
    public FolderReads Start(string exe, List<(string Path, FolderFile File)> files, IReadOnlyList<string> more, Func<IReadOnlyList<ToolWindow>, ToolAction?>? act, Func<string?> stuck, CancellationToken cancel)
    {
        var run = Path.GetFileNameWithoutExtension(exe).ToUpperInvariant();
        using var mounted = Mount(run, files);
        string[] arguments = ["-sse", $"-d:{PathOf(mounted.Folder)}", $"-m:{PathOf(Settings)}", $"-p:{PathOf(Settings)}plugins.txt", .. more];
        Log?.Name(PathOf(mounted.Folder), ToolFolder.Data);
        Log?.Name(PathOf(Settings), ToolFolder.Settings);
        Log?.Name(PathOf(Path.GetDirectoryName(exe)!), ToolFolder.Program);
        foreach (var (flag, kind) in Folders)
        {
            foreach (var folder in more.Where(a => a.StartsWith(flag, StringComparison.Ordinal)))
            {
                Log?.Name(folder[flag.Length..], kind);
            }
        }
        try
        {
            if (act is null)
            {
                ToolProcess.Run(_kept.Host.Command(_kept.Host.PathOf(exe), arguments), log: Log, cancel: cancel);
            }
            else
            {
                // DynDOLOD takes the folder of what starts it for a mod manager's, and refuses to write in it
                WindowedProgram.Run(_kept.Host, _kept.Run("starter"), exe, arguments, act, _ => stuck(), Log, cancel);
            }
        }
        catch (ToolFailedException failed)
        {
            throw new LodFailedException(LodFailure.Stopped, failed);
        }
        return Note(mounted);
    }

    /// <summary>Shows one of them a data folder.</summary>
    /// <param name="name">What its folders are called, once for each time one runs.</param>
    /// <param name="files">The data folder.</param>
    public ModlistFolder Mount(string name, List<(string Path, FolderFile File)> files)
    {
        var game = Path.Combine(_session.Records.Data.Source.GameDirectory, "SkyrimSE.exe");
        return ModlistFolder.Mount(files, _kept.Run(name), _kept.Run(name + "-written"), File.Exists(game) ? [(Path.GetFileName(game), new FolderFile(game))] : []);
    }

    /// <summary>Takes what one looked at there for what the layer is made from.</summary>
    public FolderReads Note(ModlistFolder shown)
    {
        var reads = shown.Reads();
        _reads.Add(reads);
        return reads;
    }

    /// <summary>Takes files and folders an earlier run looked at, whose output this one uses, for what the layer is made from.</summary>
    public void Note(IEnumerable<string> files, IEnumerable<string> folders)
    {
        _alsoFiles.UnionWith(files);
        _alsoFolders.UnionWith(folders);
    }

    /// <summary>A folder as their arguments name it, ending as one.</summary>
    public string PathOf(string folder)
    {
        var named = _kept.Host.PathOf(folder);
        return named + (named.Contains('\\', StringComparison.Ordinal) ? '\\' : '/');
    }

    /// <summary>As the other, with all the files in these folders, of which the last wins.</summary>
    /// <inheritdoc cref="Take(string, string, string, IReadOnlyCollection{KeyValuePair{string, FolderFile}}, IReadOnlyList{string}, CancellationToken)"/>
    public LodOutcome Take(string name, string generator, string version, IReadOnlyList<string> outputs, IReadOnlyList<string> messages, CancellationToken cancel) =>
        Take(name, generator, version, outputs.SelectMany(In).GroupBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToDictionary(f => f.Key, f => f.Last().File, StringComparer.OrdinalIgnoreCase), messages, cancel);

    /// <summary>Puts what they made into the mod, whole or not at all.</summary>
    /// <param name="name">What the layer's step is called.</param>
    /// <param name="generator">What its layers name their generator by.</param>
    /// <param name="version">The program's.</param>
    /// <param name="files">The files, by path in the data folder; one still where the mod has it stays.</param>
    /// <param name="messages">Errors and warnings along the way.</param>
    /// <param name="cancel">Stops it.</param>
    public LodOutcome Take(string name, string generator, string version, IReadOnlyCollection<KeyValuePair<string, FolderFile>> files, IReadOnlyList<string> messages, CancellationToken cancel)
    {
        _pinned.Dispose();
        if (new DriveInfo(_kept.Root).AvailableFreeSpace < Room)
        {
            throw new LodFailedException(LodFailure.NoRoom);
        }
        var made = LayerFolder.In(_session.LayerRoot);
        try
        {
            var part = NextBuild.Part(_layer, files, Built, _mod, made.Location, cancel);
            WholeBuilds.Place(_built, _session.Project.Id, part, made.Location);
            var run = new LayerRun(
                generator, version,
                new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    [LayerRun.BuiltSetting] = part.Recipe,
                    [LodStatus.Read] = _print,
                },
                DateTimeOffset.Now);
            var (_, read, folders) = LodInputs.Noted(_sources, _reads);
            run = run with { Inputs = _session.FileInputsBelow([.. read.Union(_alsoFiles, StringComparer.OrdinalIgnoreCase)], [.. folders.Union(_alsoFolders, StringComparer.OrdinalIgnoreCase)], _layer) };
            return new(new GeneratedStep(name, EspWriter.Id, run, []), files.Count, [.. _known.Left.Where(l => !l.Equals(Path.GetFileName(_mod), StringComparison.OrdinalIgnoreCase))], messages);
        }
        finally
        {
            made.Discard();
        }
    }

    public void Dispose() => _pinned.Dispose();

    private static List<(string Path, FolderFile File)> Shown(GameData data, List<(string Path, FolderFile File)> over) => Over(
        data.FilesUnder("").Concat(data.Archives.Archives.Select(a => a.Path)).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(p => (Path: p, Real: data.LoosePath(p))).Where(f => f.Real is not null).Select(f => (f.Path, new FolderFile(f.Real!))),
        over);

    /// <summary>The files with others over those at the same paths.</summary>
    public static List<(string Path, FolderFile File)> Over(IEnumerable<(string Path, FolderFile File)> files, IReadOnlyList<(string Path, FolderFile File)> over)
    {
        var taken = over.Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. files.Where(f => !taken.Contains(f.Path)), .. over];
    }

    /// <summary>The files in a folder, by their path in it.</summary>
    public static List<(string Path, FolderFile File)> In(string folder) => Directory.Exists(folder)
        ? [.. Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(f => (Path.GetRelativePath(folder, f).Replace('\\', '/'), new FolderFile(f)))]
        : [];
}
