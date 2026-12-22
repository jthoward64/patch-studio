// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Modlists.Archives;
using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Modlists.VirtualFiles;

namespace PatchStudio.Core.Modlists;

/// <summary>Everything the game loads for a modlist: loose files over archives, and the plugins in load order.</summary>
public sealed class GameData
{
    private readonly ConcurrentDictionary<string, Lazy<IGameArchive>> _openArchives = [with(StringComparer.Ordinal)];
    // by the file read from, taken before its first open, so a file changed after that never matches what was read
    private readonly ConcurrentDictionary<string, FileStamp?> _stamps;
    private readonly Lazy<DataFolderTree> _tree;
    private readonly Lazy<DataFileSystem> _fileSystem;
    private readonly Lazy<Mutagen.Bethesda.Strings.Language> _language;
    private readonly Lazy<Reading.PluginGroups> _pluginGroups;

    private GameData(DataSource source, DataFileIndex loose, PluginLoadOrder loadOrder, ArchiveIndex archives, ConcurrentDictionary<string, FileStamp?> stamps)
    {
        Source = source;
        _stamps = stamps;
        Loose = loose;
        LoadOrder = loadOrder;
        Archives = archives;
        _tree = new(() => new DataFolderTree(this));
        _fileSystem = new(() => new DataFileSystem(this));
        _language = new(() => Games.GameLanguage.Of(source));
        _pluginGroups = new(() => new Reading.PluginGroups(this));
    }

    /// <summary>The language the game plays in, read from its INI files once.</summary>
    public Mutagen.Bethesda.Strings.Language Language => _language.Value;

    public DataSource Source { get; }

    /// <summary>The labels of each plugin's top-level groups, each plugin's read on first ask.</summary>
    public Reading.PluginGroups PluginGroups => _pluginGroups.Value;

    public DataFileIndex Loose { get; }

    public PluginLoadOrder LoadOrder { get; }

    public ArchiveIndex Archives { get; }

    /// <summary>The data folder as the game sees it, for Mutagen to read plugins from; built on first use.</summary>
    public DataFileSystem FileSystem => _fileSystem.Value;

    /// <summary>Every file the game sees, by folder; built on first use.</summary>
    internal DataFolderTree Tree => _tree.Value;

    /// <returns>Every file the game sees in the folder, and with nested the folders under it, at its winning source; archives themselves are left out.</returns>
    /// <param name="folder">Relative to the data folder; either separator, any case; <c>""</c> for the whole data folder.</param>
    /// <param name="nested">Whether files in the folders under it count too.</param>
    public IEnumerable<string> FilesUnder(string folder, bool nested = true) => Tree.FilesUnder(DataPath.Normalize(folder), nested).Select(f => f.Path);

    /// <param name="source">Where the modlist's files are.</param>
    /// <param name="progress">Told each step as it starts.</param>
    public static GameData Load(DataSource source, IProgress<OpenStage>? progress = null)
    {
        progress?.Report(OpenStage.ScanningFiles);
        var loose = DataFileIndex.Build(source);
        var stamps = PluginsAndArchives(loose);
        progress?.Report(OpenStage.ReadingLoadOrder);
        var loadOrder = PluginLoadOrder.Build(source, loose);
        progress?.Report(OpenStage.IndexingArchives);
        var archives = ArchiveIndex.Build(source, loose, loadOrder);
        Logged(source, loose, loadOrder, archives);
        return new GameData(source, loose, loadOrder, archives, stamps);
    }

    /// <summary>The modlist read again as it is now, from what this one read of the plugins and archives that did not change.</summary>
    /// <param name="source">Where the modlist's files are now.</param>
    public GameData ReadAgain(DataSource source)
    {
        var loose = DataFileIndex.Build(source);
        var stamps = PluginsAndArchives(loose);
        var changed = ChangedFiles();
        var loadOrder = LoadOrder.For(source, loose, changed);
        var archives = Archives.For(source, loose, loadOrder, changed);
        Logged(source, loose, loadOrder, archives);
        return new GameData(source, loose, loadOrder, archives, stamps);
    }

    /// <summary>Where the files are on disk that are no longer as they were when first read, of those read so far, every plugin and archive among them.</summary>
    internal IReadOnlySet<string> ChangedFiles() =>
        _stamps.AsParallel().Where(s => FileStamp.Of(s.Key) != s.Value).Select(s => s.Key).ToHashSet(StringComparer.Ordinal);

    // the files the load order is read from, stamped before they are
    private static ConcurrentDictionary<string, FileStamp?> PluginsAndArchives(DataFileIndex loose)
    {
        var files = loose.Files.Where(f => !f.Path.Contains('/', StringComparison.Ordinal) && Read.Contains(Path.GetExtension(f.Path))).Select(f => f.FullPath);
        return new(files.AsParallel().Select(f => KeyValuePair.Create(f, FileStamp.Of(f))), StringComparer.Ordinal);
    }

    private static readonly HashSet<string> Read = [with(StringComparer.OrdinalIgnoreCase), ".esm", ".esp", ".esl", ".bsa", ".ba2"];

    /// <summary>The same data without the named mods, from what this one scanned and read: its loose files, its plugins' masters and, while the same
    /// archives load, their contents.</summary>
    public GameData Excluding(IEnumerable<string> modNames)
    {
        var source = Source.Excluding(modNames);
        var loose = Loose.ForLayersOf(source);
        var loadOrder = LoadOrder.For(source, loose);
        var archives = Archives.For(source, loose, loadOrder);
        Logged(source, loose, loadOrder, archives);
        return new GameData(source, loose, loadOrder, archives, _stamps);
    }

    private static void Logged(DataSource source, DataFileIndex loose, PluginLoadOrder loadOrder, ArchiveIndex archives)
    {
        var log = Log.For("Modlist");
        var (mods, active) = (source.Mods.Count(), loadOrder.Active.Count());
        log.DataLoaded(source.Release, source.Layers.Count, mods, loose.Count, active, loadOrder.Plugins.Count, archives.Archives.Count, archives.Count);
        foreach (var plugin in loadOrder.Dropped)
        {
            log.PluginDropped(plugin.ModKey.FileName, plugin.Problem);
        }
        foreach (var archive in archives.Unreadable)
        {
            log.ArchiveUnreadable(archive.FullPath);
        }
    }

    /// <param name="path">Relative to the data folder; either separator, any case.</param>
    /// <param name="file">The winning file; a loose file beats every archive.</param>
    public bool TryGet(string path, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out GameFile? file)
    {
        file = Loose.TryGet(path, out var loose) ? new GameFile(loose.Path, loose)
            : Archives.TryGet(path, out var archived) ? new GameFile(archived.Path, archived)
            : null;
        return file is not null;
    }

    /// <param name="path">Relative to the data folder; either separator, any case.</param>
    /// <returns>Every file at the path, lowest priority first: each archive's, then each layer's loose one, so the winner last.</returns>
    public IReadOnlyList<GameFile> Providers(string path) =>
        [.. Archives.All(path).Select(a => new GameFile(a.Path, a)), .. Loose.All(path).Select(l => new GameFile(l.Path, l))];

    /// <param name="path">Relative to the data folder; either separator, any case.</param>
    /// <returns>Where the loose file is on disk; null when the data folder lacks it, or has it only in an archive.</returns>
    public string? LoosePath(string path) => Loose.TryGet(path, out var loose) ? loose.FullPath : null;

    /// <summary>Every file the game sees, each at its winning source.</summary>
    public IEnumerable<GameFile> Files =>
        Archives.Files.Where(a => !Loose.TryGet(a.Path, out _)).Select(a => new GameFile(a.Path, a))
            .Concat(Loose.Files.Select(l => new GameFile(l.Path, l)));

    /// <summary>The file a data file is read from, its archive for an archived one, and that file's stamp as it was before first read this session.</summary>
    /// <param name="path">Relative to the data folder; either separator, any case.</param>
    /// <returns>Null when the data folder lacks it.</returns>
    public (string From, FileStamp? Stamp)? Stamp(string path) => TryGet(path, out var file) ? Stamp(file) : null;

    /// <summary>Takes these stamps as those before first read, for files this session has not read.</summary>
    /// <param name="paths">Relative to the data folder; either separator, any case.</param>
    /// <param name="before">Stamps by path on disk.</param>
    internal void Stamped(IEnumerable<string> paths, IReadOnlyDictionary<string, FileStamp?> before)
    {
        foreach (var path in paths)
        {
            if (TryGet(path, out var file) && FromOf(file) is var from && before.TryGetValue(from, out var stamp))
            {
                _stamps.TryAdd(from, stamp);
            }
        }
    }

    private (string From, FileStamp? Stamp) Stamp(GameFile file)
    {
        var from = FromOf(file);
        return (from, _stamps.GetOrAdd(from, FileStamp.Of));
    }

    private static string FromOf(GameFile file) => file.Source switch
    {
        DataFile loose => loose.FullPath,
        ArchivedFile archived => archived.Archive.FullPath,
    };

    public Stream OpenRead(GameFile file)
    {
        Stamp(file);
        return file.Source switch
        {
            DataFile loose => File.OpenRead(loose.FullPath),
            ArchivedFile archived => OpenArchive(archived.Archive).Open(archived.Path),
        };
    }

    /// <summary>Reads the start of a file, the rest not read where the file allows.</summary>
    /// <param name="file">The file.</param>
    /// <param name="start">Filled as far as the file goes.</param>
    /// <returns>How much was filled.</returns>
    internal int ReadStart(GameFile file, Span<byte> start)
    {
        Stamp(file);
        return file.Source switch
        {
            DataFile loose => ReadStart(loose, start),
            ArchivedFile archived => OpenArchive(archived.Archive).ReadStart(archived.Path, start),
        };
    }

    private static int ReadStart(DataFile file, Span<byte> start)
    {
        using var loose = File.OpenRead(file.FullPath);
        return loose.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
    }

    /// <summary>A DDS texture from its first mip level no wider or taller than asked, read into memory, the larger levels not read where the file allows.</summary>
    /// <param name="file">The texture.</param>
    /// <param name="maxSize">The largest width or height wanted.</param>
    public Stream OpenTexture(GameFile file, int maxSize)
    {
        Stamp(file);
        return file.Source switch
        {
            ArchivedFile archived => OpenArchive(archived.Archive).OpenTexture(archived.Path, maxSize),
            _ => TrimmedLoose(file, maxSize),
        };
    }

    /// <summary>What a DDS texture's header says, its pixels not read where the file allows; null when the file is not a DDS.</summary>
    /// <param name="file">The texture.</param>
    internal DdsFacts? TextureFacts(GameFile file)
    {
        Stamp(file);
        return file.Source switch
        {
            DataFile loose => LooseFacts(loose),
            ArchivedFile archived => OpenArchive(archived.Archive).Facts(archived.Path),
        };
    }

    private static DdsFacts? LooseFacts(DataFile file)
    {
        using var texture = File.OpenRead(file.FullPath);
        return DdsFacts.Read(texture);
    }

    private MemoryStream TrimmedLoose(GameFile file, int maxSize)
    {
        using var loose = OpenRead(file);
        return DdsTrim.From(loose, maxSize);
    }

    private IGameArchive OpenArchive(DataFile archive) =>
        _openArchives.GetOrAdd(archive.FullPath, path => new Lazy<IGameArchive>(() => GameArchives.Open(Source.Release, path))).Value;
}
