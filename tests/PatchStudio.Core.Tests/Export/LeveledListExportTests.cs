// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;
using Fo4 = Mutagen.Bethesda.Fallout4;
using Sk = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Export;

public sealed class LeveledListExportTests
{
    [Fact]
    public void AddsToSkyrimLeveledNpcAndSpellLists()
    {
        using var tree = new TempTree();
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        var bandit = master.Npcs.AddNew("Bandit");
        var flames = master.Spells.AddNew("Flames");
        var npcs = master.LeveledNpcs.AddNew("LCharBandit");
        var spells = master.LeveledSpells.AddNew("LSpellFire");
        Edit[] edits =
        [
            new Edit(npcs.FormKey, new DistributeItem(bandit.FormKey, Level: 4, Count: 2)),
            new Edit(spells.FormKey, new DistributeItem(flames.FormKey, Level: 9)),
        ];

        using var patch = Export(tree, master, GameRelease.SkyrimSE, edits);

        var npcEntry = ((Sk.ISkyrimModGetter)patch).LeveledNpcs.ShouldHaveSingleItem().Entries!.ShouldHaveSingleItem().Data!;
        (npcEntry.Reference.FormKey, npcEntry.Level, npcEntry.Count).ShouldBe((bandit.FormKey, (short)4, (short)2));
        var spellEntry = ((Sk.ISkyrimModGetter)patch).LeveledSpells.ShouldHaveSingleItem().Entries!.ShouldHaveSingleItem().Data!;
        (spellEntry.Reference.FormKey, spellEntry.Level, spellEntry.Count).ShouldBe((flames.FormKey, (short)9, (short)1));
    }

    [Fact]
    public void AddsToFallout4LeveledNpcLists()
    {
        using var tree = new TempTree();
        var master = new Fo4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fo4.Fallout4Release.Fallout4);
        var raider = master.Npcs.AddNew("Raider");
        var npcs = master.LeveledNpcs.AddNew("LCharRaider");

        using var patch = Export(tree, master, GameRelease.Fallout4, [new Edit(npcs.FormKey, new DistributeItem(raider.FormKey, Level: 7))]);

        var entry = ((Fo4.IFallout4ModGetter)patch).LeveledNpcs.ShouldHaveSingleItem().Entries!.ShouldHaveSingleItem().Data!;
        (entry.Reference.FormKey, entry.Level, entry.Count).ShouldBe((raider.FormKey, (short)7, (short)1));
    }

    // the edits exported to a plugin of their own over a game holding only the master, all of them carried
    private static IModDisposeGetter Export(TempTree tree, IMod master, GameRelease release, IReadOnlyList<Edit> edits)
    {
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(release, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(release));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var records = resolver.Resolve(edits.Select(e => e.Target), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(release, data.LoadOrder, GameLanguage.Of(data.Source));
        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        var result = Exporter.Export(plan, records, modlist, tree.Path("out"), "Studio", groupOf: null);
        plan.Unexpressed.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        return ModFactory.ImportGetter(new ModPath(tree.Path("out/Studio.esp")), release);
    }
}
