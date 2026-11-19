// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Export;

public sealed class DescriptionExportTests
{
    [Fact]
    public void ReadsWritesAndImportsTheDescriptionsSkyrimRecordsKeepAndRefusesOneWhereTheyKeepNone()
    {
        using var tree = new TempTree();
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Base.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var armor = master.Armors.AddNew("Plate");
        armor.Description = "Heavy";
        var perk = master.Perks.AddNew("Perk");
        var misc = master.MiscItems.AddNew("Misc");
        tree.Dir("game/Data");
        Skyrim.SkyrimModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.SkyrimSE, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var records = resolver.Resolve([armor.FormKey, perk.FormKey, misc.FormKey], [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        Edit[] edits = [new Edit(armor.FormKey, new SetDescription("Lighter")), new Edit(perk.FormKey, new SetDescription("Learned"))];
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source));

        records[armor.FormKey].Trait(RecordTrait.Description).ShouldBe("Heavy");
        records[misc.FormKey].Trait(RecordTrait.Description).ShouldBeNull();
        writer.CanExpress(new Edit(misc.FormKey, new SetDescription("Junk")), records[misc.FormKey]).ShouldBeFalse();
        EffectiveContext.Of(records[armor.FormKey], [edits[0]], modlist).Trait(RecordTrait.Description).ShouldBe("Lighter");
        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        plan.Unexpressed.ShouldBeEmpty();
        Exporter.Export(plan, records, modlist, tree.Path("out"), "Described", groupOf: null).Problems.ShouldBeEmpty();

        using var patch = Skyrim.SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Described.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        patch.Armors.ShouldHaveSingleItem().Description?.String.ShouldBe("Lighter");
        patch.Perks.ShouldHaveSingleItem().Description.String.ShouldBe("Learned");
        RecordDiff.Of(armor, patch.Armors.First(), RecordReaders.For(GameRelease.SkyrimSE), RecordMutators.For(GameRelease.SkyrimSE), out var carried)
            .ShouldBe([new Edit(armor.FormKey, new SetDescription("Lighter"))]);
        carried.ShouldBeEmpty();
    }

    [Fact]
    public void ReadsAndSetsTheDescriptionsFallout4RecordsKeep()
    {
        var mod = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var book = mod.Books.AddNew("Book");
        var misc = mod.MiscItems.AddNew("Misc");
        var (reader, mutator) = (RecordReaders.For(GameRelease.Fallout4), RecordMutators.For(GameRelease.Fallout4));

        mutator.HasDescription(book).ShouldBeTrue();
        mutator.HasDescription(misc).ShouldBeFalse();
        mutator.SetDescription(book, "Read me");
        reader.Trait(book, RecordTrait.Description).ShouldBe("Read me");
        Should.Throw<NotSupportedException>(() => mutator.SetDescription(misc, "No"));
    }
}
