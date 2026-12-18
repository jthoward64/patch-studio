// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Tests.Support;

/// <summary>An MO2 instance over a Skyrim SE game whose <c>Skyrim.esm</c> defines the given keywords, opened with every built patcher.</summary>
public sealed class SkyrimMo2 : IDisposable
{
    private readonly List<SkyrimMod> _plugins = [];

    // mod names in load order, plugin-bearing or not
    private readonly List<string> _mods = [];

    public SkyrimMo2(params string[] keywords)
    {
        foreach (var keyword in keywords)
        {
            Master.Keywords.AddNew(keyword);
        }
    }

    public TempTree Tree { get; } = new();

    public SkyrimMod Master { get; } = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    public FormKey Keyword(string editorId) => Master.Keywords.Single(k => k.EditorID == editorId).FormKey;

    /// <summary>A plugin of its own mod, written by <see cref="Write"/>; later mods win.</summary>
    public SkyrimMod Mod(string name) => Plugin(ModKey.FromFileName(name + ".esp"));

    /// <summary>A plugin of any name in a mod named after it, written by <see cref="Write"/>; later mods win.</summary>
    public SkyrimMod Plugin(ModKey key)
    {
        var mod = new SkyrimMod(key, SkyrimRelease.SkyrimSE);
        _plugins.Add(mod);
        _mods.Add(key.Name);
        return mod;
    }

    /// <summary>A loose file in a mod of its own, such as a framework's settings.</summary>
    public void Files(string mod, string path, string contents) => Tree.File(Loose(mod, path), contents);

    /// <summary>A loose binary file in a mod of its own, such as a mesh.</summary>
    public void Files(string mod, string path, byte[] contents) => Tree.File(Loose(mod, path), contents);

    public Modlist Write()
    {
        var ini = TestMo2.Instance(Tree, string.Concat(Enumerable.Reverse(_mods).Select(m => $"+{m}\n")));
        Master.WriteToBinary(Tree.Path("game/Data/Skyrim.esm"));
        foreach (var mod in _plugins)
        {
            Tree.Dir($"MO2/mods/{mod.ModKey.Name}");
            // a framework's keywords can sit below 0x800 as real plugins' do, though nothing here makes the plugin need a master; and a light
            // plugin can make form IDs it cannot hold, as broken real ones do
            mod.WriteToBinary(Tree.Path($"MO2/mods/{mod.ModKey.Name}/{mod.ModKey.FileName}"), new BinaryWriteParameters
            {
                LowerRangeDisallowedHandler = new NoCheckIfLowerRangeDisallowed(),
                FormIDCompaction = FormIDCompactionOption.NoCheck,
            });
        }
        Tree.File("MO2/profiles/P/plugins.txt", string.Concat(_plugins.Select(m => $"*{m.ModKey.FileName}\n")));
        return Modlist.Discovered(new Mo2Profile(ini, "P"));
    }

    /// <summary>A session over the modlist with its armors listed, as the project view opens one.</summary>
    /// <param name="modlist">The modlist.</param>
    /// <param name="project">The project.</param>
    /// <param name="options">How to open it; with mesh shape and every patcher suggesting when null.</param>
    public static ProjectSession Open(Modlist modlist, Project project, SessionOptions? options = null)
    {
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), project, Path.Combine(Path.GetDirectoryName(((Mo2Profile)modlist.Source).Instance)!, "project"), BuiltPatchers.All, options: options ?? SessionOptions.Default with { MeshShape = true });
        var armor = session.Records.Kind("Armor");
        session.Contexts(armor, session.Records.Catalog(armor).Records);
        return session;
    }

    public void Dispose() => Tree.Dispose();

    private string Loose(string mod, string path)
    {
        if (!_mods.Contains(mod))
        {
            _mods.Add(mod);
        }
        return $"MO2/mods/{mod}/{path}";
    }
}
