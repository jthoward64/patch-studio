// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Tests.Support;

namespace PatchStudio.Manual.Shots;

/// <summary>A Mod Organizer 2 instance of made-up mods over the real game, whose own plugins and archives are linked in.</summary>
internal sealed class SampleGame : IDisposable
{
    private readonly TempTree _tree = new();
    private readonly string _name;
    private readonly string _ini;
    private readonly List<string> _linkedPlugins = [];
    private readonly List<IModGetter> _plugins = [];

    // in load order, plugin-bearing or not
    private readonly List<string> _mods = [];

    /// <param name="name">Mod Organizer 2's name for the game.</param>
    /// <param name="folder">The link to the game's data folder among the manual's games.</param>
    /// <param name="ini">The base name of the game's INI files.</param>
    /// <param name="official">The game's own files to link, as patterns.</param>
    public SampleGame(string name, string folder, string ini, params IReadOnlyList<string> official)
    {
        (_name, _ini) = (name, ini);
        Data = Path.Combine(Links("games"), folder);
        var data = _tree.Dir("game/Data");
        foreach (var file in official.SelectMany(p => Directory.EnumerateFiles(Data, p)))
        {
            File.CreateSymbolicLink(Path.Combine(data, Path.GetFileName(file)), file);
        }
    }

    /// <summary>The game's own data folder.</summary>
    public string Data { get; }

    /// <summary>A file of the app's settings for this modlist.</summary>
    /// <summary>Where projects opened on it are made.</summary>
    public string Projects => _tree.Path("projects");

    public string Settings(string name) => Path.Combine(_tree.Dir("settings"), name);

    /// <summary>Links a real mod in, below the made-up ones when called before they are added.</summary>
    public void Link(LinkedMod mod)
    {
        var target = Path.Combine(Links("mods"), mod.Folder);
        if (!Directory.Exists(target))
        {
            throw new DirectoryNotFoundException($"needs {mod.Page} {mod.Version}: link its folder as manual/mods/{mod.Folder}");
        }
        if (mod.Scripts)
        {
            _tree.File("FO4Edit/FO4Edit.exe");
            Directory.CreateSymbolicLink(Path.Combine(_tree.Dir("FO4Edit/Edit Scripts"), mod.Folder), target);
            return;
        }
        _mods.Add(mod.Folder);
        Directory.CreateSymbolicLink(Path.Combine(_tree.Dir("MO2/mods"), mod.Folder), target);
        _linkedPlugins.AddRange(Directory.EnumerateFiles(target, "*.es?").Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal));
    }

    /// <summary>Adds a plugin in a mod named after it, written by <see cref="Write"/>; later mods win.</summary>
    public void Add(IModGetter plugin)
    {
        _plugins.Add(plugin);
        Mod(plugin.ModKey.Name);
    }

    /// <summary>A loose file of a mod.</summary>
    public void Put(string mod, string path, byte[] contents)
    {
        Mod(mod);
        _tree.File($"MO2/mods/{mod}/{path}", contents);
    }

    /// <summary>An empty stand-in for a program, among those a mod manager installed; the folder they are in.</summary>
    public string Program(string path)
    {
        _tree.File($"apps/{path}");
        return _tree.Path("apps");
    }

    /// <summary>A folder for what a run keeps.</summary>
    public string Cache(string name) => _tree.Dir($"cache/{name}");

    public Modlist Write()
    {
        var order = Directory.EnumerateFiles(_tree.Path("game/Data"), "*.esm").Select(f => ModKey.FromFileName(Path.GetFileName(f))).Concat(_plugins.Select(p => p.ModKey)).ToList();
        foreach (var plugin in _plugins)
        {
            plugin.WriteToBinary(_tree.Path($"MO2/mods/{plugin.ModKey.Name}/{plugin.ModKey.FileName}"), new BinaryWriteParameters { MastersListOrdering = new MastersListOrderingByLoadOrder(order) });
        }
        _tree.File("MO2/profiles/P/modlist.txt", string.Concat(Enumerable.Reverse(_mods).Select(m => $"+{m}\n")));
        _tree.File("MO2/profiles/P/plugins.txt", string.Concat(_linkedPlugins.Concat(_plugins.Select(p => p.ModKey.FileName.String)).Select(p => $"*{p}\n")));
        _tree.File("MO2/profiles/P/settings.ini", "[General]\nLocalSettings=true\n");
        var archives = new DirectoryInfo(_tree.Path("game/Data")).EnumerateFiles("* - *.b*").Select(f => f.Name).Where(n => n.StartsWith(_ini, StringComparison.Ordinal)).Order(StringComparer.Ordinal);
        _tree.File($"MO2/profiles/P/{_ini}.ini", $"[Archive]\nsResourceArchiveList={string.Join(", ", archives)}\n");
        var instance = _tree.File("MO2/ModOrganizer.ini", $"""
            [General]
            gameName={_name}
            gamePath=@ByteArray({("Z:" + _tree.Path("game")).Replace("/", @"\\", StringComparison.Ordinal)})
            [customExecutables]
            size=1
            1\binary=Z:{_tree.Path("FO4Edit/FO4Edit.exe")}
            """);
        return Modlist.Discovered(new Mo2Profile(instance, "P"));
    }

    public void Dispose() => _tree.Dispose();

    private static string Links(string folder) =>
        Path.Combine(Environment.GetEnvironmentVariable("MANUAL") ?? throw new InvalidOperationException("MANUAL is not set; run manual/shots.sh"), folder);

    private void Mod(string name)
    {
        if (!_mods.Contains(name))
        {
            _tree.Dir($"MO2/mods/{name}");
            _mods.Add(name);
        }
    }
}
