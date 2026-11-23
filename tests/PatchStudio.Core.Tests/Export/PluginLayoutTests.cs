// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class PluginLayoutTests
{
    private const int ModCount = 300;

    [Fact]
    public void ShapeCountsTheMastersOnePluginWouldNeedAndThePluginsASplitTakes()
    {
        using var tree = new TempTree();
        var setup = Setup(tree, ModCount);

        var shape = setup.Writer.Shape(setup.Request("Split"));

        shape.Masters.ShouldBe(ModCount);
        shape.OverMasters.ShouldBeTrue();
        shape.Plugins.ShouldBe(2);
        shape.NewRecords.ShouldBe(1);
        shape.LightCapacity.ShouldBeGreaterThan(0);
        shape.OverLight.ShouldBeFalse();
    }

    [Fact]
    public void SplitWritesLightPluginsWithinTheMasterLimitEachModsOverridesTogetherAndNewRecordsInTheFirst()
    {
        using var tree = new TempTree();
        var setup = Setup(tree, ModCount);

        var result = setup.Writer.Laid(new PluginLayout(Split: true, Light: true)).Write(setup.Request("Split"));

        result.Files.ShouldBe(["Split.esp", "Split 2.esp"]);
        using var first = Read(tree, "Split.esp");
        using var second = Read(tree, "Split 2.esp");
        var keyword = first.Keywords.ShouldHaveSingleItem();
        keyword.EditorID.ShouldBe("PS_Split");
        second.Keywords.ShouldBeEmpty();
        foreach (var part in new[] { first, second })
        {
            part.ModHeader.Flags.HasFlag(SkyrimModHeader.HeaderFlag.Small).ShouldBeTrue();
            part.ModHeader.MasterReferences.Count.ShouldBeLessThanOrEqualTo(PluginLayout.MasterLimit);
            part.ModHeader.MasterReferences.Select(m => m.Master).ShouldBe(part.Armors.Select(a => a.FormKey.ModKey).OrderBy(m => m.FileName.String, StringComparer.Ordinal).Concat(part == second ? [first.ModKey] : []));
            part.Armors.ShouldAllBe(a => a.Name!.String == "Renamed" && a.Keywords!.Single().FormKey == keyword.FormKey);
        }
        first.Armors.Concat(second.Armors).Select(a => a.FormKey).Order().ShouldBe(setup.Armors.Order());
    }

    [Fact]
    public void LightRenumbersNewRecordsOutsideTheRangeAndKeepsLinksToThem()
    {
        using var tree = new TempTree();
        var setup = Setup(tree, 2, keywordId: _ => 0xFFFFFF);

        var result = setup.Writer.Laid(new PluginLayout(Light: true)).Write(setup.Request("Light"));

        result.Files.ShouldBe(["Light.esp"]);
        using var patch = Read(tree, "Light.esp");
        patch.ModHeader.Flags.HasFlag(SkyrimModHeader.HeaderFlag.Small).ShouldBeTrue();
        var keyword = patch.Keywords.ShouldHaveSingleItem();
        keyword.FormKey.ID.ShouldBeLessThanOrEqualTo(0xFFFu);
        patch.Armors.ShouldAllBe(a => a.Keywords!.Single().FormKey == keyword.FormKey);
    }

    [Fact]
    public void SpreadPutsNewRecordsTooManyForOneLightPluginInSeveralAndTheOverridesAfterThem()
    {
        using var tree = new TempTree();
        var probe = Setup(tree, 1);
        var capacity = probe.Writer.Shape(probe.Request("Spread")).LightCapacity;
        var ids = new Dictionary<string, uint>();
        var setup = Setup(tree, 1, keywordId: k => ids.TryGetValue(k, out var id) ? id : ids[k] = 0xFFFFFF - (uint)ids.Count, keywords: capacity + 5);

        var shape = setup.Writer.Shape(setup.Request("Spread"));
        var result = setup.Writer.Laid(new PluginLayout(Light: true, SpreadNew: true)).Write(setup.Request("Spread"));

        shape.OverLight.ShouldBeTrue();
        result.Files.ShouldBe(["Spread.esp", "Spread 2.esp", "Spread 3.esp"]);
        var parts = result.Files.Select(f => Read(tree, f)).ToList();
        try
        {
            parts.ShouldAllBe(p => p.ModHeader.Flags.HasFlag(SkyrimModHeader.HeaderFlag.Small));
            parts[0].Keywords.Count.ShouldBe(capacity);
            parts[1].Keywords.Count.ShouldBe(5);
            var defined = parts.SelectMany(p => p.Keywords).ToDictionary(k => k.FormKey);
            defined.Keys.ShouldAllBe(k => k.ID <= 0xFFFu);
            var armor = parts[2].Armors.ShouldHaveSingleItem();
            armor.Keywords!.Select(k => k.FormKey).ShouldAllBe(k => defined.ContainsKey(k));
            parts[2].ModHeader.MasterReferences.Select(m => m.Master).ShouldBe([setup.Armors[0].ModKey, parts[0].ModKey, parts[1].ModKey]);
        }
        finally
        {
            parts.ForEach(p => p.Dispose());
        }
    }

    [Fact]
    public void WithoutALayoutOneFullPluginIsWritten()
    {
        using var tree = new TempTree();
        var setup = Setup(tree, 3);

        setup.Writer.Write(setup.Request("One")).Files.ShouldBe(["One.esp"]);

        using var patch = Read(tree, "One.esp");
        patch.ModHeader.Flags.HasFlag(SkyrimModHeader.HeaderFlag.Small).ShouldBeFalse();
        patch.Armors.Count.ShouldBe(3);
    }

    private sealed record Setting(EspWriter Writer, IReadOnlyList<FormKey> Armors, Func<string, WriteRequest> Request);

    // mods each defining one armor, every armor renamed and given the export's own keywords
    private static Setting Setup(TempTree tree, int mods, Func<string, uint>? keywordId = null, int keywords = 1)
    {
        var root = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var names = Enumerable.Range(1, mods).Select(i => $"Mod{i:D3}").ToList();
        var armors = new List<FormKey>();
        foreach (var name in names)
        {
            var mod = new SkyrimMod(ModKey.FromFileName($"{name}.esp"), SkyrimRelease.SkyrimSE);
            armors.Add(mod.Armors.AddNew($"{name}Armor").FormKey);
            tree.Dir($"{root}/{name}");
            mod.WriteToBinary(tree.Path($"{root}/{name}/{name}.esp"));
        }
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", string.Concat(names.Select(n => $"*{n}.esp\n")));
        var data = GameData.Load(TestAmethyst.Profile(tree, string.Concat(names.AsEnumerable().Reverse().Select(n => $"+{n}\n"))));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var defined = Enumerable.Range(0, keywords).Select(i => i == 0 ? "PS_Split" : $"PS_Split{i}").ToList();
        Edit[] edits =
        [
            .. armors.SelectMany(a => defined.Select(k => new Edit(a, new AddKeyword(new RuntimeKeyword(k))))),
            .. armors.Select(a => new Edit(a, new SetName("Renamed"))),
        ];
        var records = resolver.Resolve(armors, [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source), keywordIds: keywordId);
        return new Setting(writer, armors, name => new WriteRequest(edits, records, modlist, tree.Path("out"), name));
    }

    private static ISkyrimModDisposableGetter Read(TempTree tree, string file) =>
        SkyrimMod.CreateFromBinaryOverlay(tree.Path($"out/{file}"), SkyrimRelease.SkyrimSE);
}
