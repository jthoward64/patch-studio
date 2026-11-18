// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Export;

public sealed class WeaponStatsExportTests
{
    [Fact]
    public void ReadsAndWritesASkyrimWeaponsSpeedReachStaggerRangesAndCriticalDamage()
    {
        using var tree = new TempTree();
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Base.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var sword = master.Weapons.AddNew("Sword");
        sword.Data = new Skyrim.WeaponData { Speed = 1, Reach = 1, Stagger = 0.5f };
        sword.Critical = new Skyrim.CriticalData { Damage = 5 };
        var bare = master.Weapons.AddNew("Bare");
        tree.Dir("game/Data");
        Skyrim.SkyrimModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        Edit[] edits =
        [
            .. new[] { sword.FormKey, bare.FormKey }.SelectMany(w => new[]
            {
                new Edit(w, new SetField(RecordField.Speed, 1.25)),
                new Edit(w, new SetField(RecordField.Reach, 0.75)),
                new Edit(w, new SetField(RecordField.Stagger, 1.5)),
                new Edit(w, new SetField(RecordField.RangeMin, 100)),
                new Edit(w, new SetField(RecordField.RangeMax, 500)),
                new Edit(w, new SetField(RecordField.CritDamage, 20)),
                new Edit(w, new SetField(RecordField.CritChanceMult, 2)),
            }),
        ];

        var (records, path) = Export(tree, GameRelease.SkyrimSE, edits);

        var reader = new Func<RecordField, double?>(f => records[sword.FormKey].Field(f));
        (reader(RecordField.Speed), reader(RecordField.Reach), reader(RecordField.Stagger), reader(RecordField.CritDamage)).ShouldBe((1, 1, 0.5, 5));
        records[sword.FormKey].Field(RecordField.ActionPointCost).ShouldBeNull();
        using var patch = Skyrim.SkyrimMod.CreateFromBinaryOverlay(path, Skyrim.SkyrimRelease.SkyrimSE);
        patch.Weapons.Count.ShouldBe(2);
        foreach (var written in patch.Weapons)
        {
            (written.Data!.Speed, written.Data.Reach, written.Data.Stagger, written.Data.RangeMin, written.Data.RangeMax, written.Critical!.Damage)
                .ShouldBe((1.25f, 0.75f, 1.5f, 100f, 500f, (ushort)20));
            written.Critical.PercentMult.ShouldBe(2f);
        }
    }

    [Fact]
    public void ReadsAndWritesAFallout4WeaponsSpeedReachRangesActionPointCostAndAmmunition()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var tenMil = master.Ammunitions.AddNew("Ammo10mm");
        var shells = master.Ammunitions.AddNew("AmmoShotgunShell");
        var pistol = master.Weapons.AddNew("Pistol");
        pistol.Ammo.SetTo(tenMil);
        pistol.ActionPointCost = 20;
        tree.Dir("game/Data");
        Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        Edit[] edits =
        [
            new Edit(pistol.FormKey, new SetField(RecordField.Speed, 1.5)),
            new Edit(pistol.FormKey, new SetField(RecordField.Reach, 0.5)),
            new Edit(pistol.FormKey, new SetField(RecordField.RangeMin, 64)),
            new Edit(pistol.FormKey, new SetField(RecordField.RangeMax, 1024)),
            new Edit(pistol.FormKey, new SetField(RecordField.ActionPointCost, 25)),
            new Edit(pistol.FormKey, new SetLink(RecordLink.Ammo, shells.FormKey)),
            new Edit(pistol.FormKey, new SetField(RecordField.CritDamageMult, 3)),
            new Edit(pistol.FormKey, new SetField(RecordField.BashDamage, 12)),
        ];

        var (records, path) = Export(tree, GameRelease.Fallout4, edits);

        (records[pistol.FormKey].Link(RecordLink.Ammo), records[pistol.FormKey].Field(RecordField.ActionPointCost)).ShouldBe((tenMil.FormKey, 20));
        records[pistol.FormKey].Field(RecordField.Stagger).ShouldBeNull();
        using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(path, Fallout4.Fallout4Release.Fallout4);
        var written = patch.Weapons.ShouldHaveSingleItem();
        (written.Speed, written.Reach, written.MinRange, written.MaxRange, written.ActionPointCost, written.Ammo.FormKey)
            .ShouldBe((1.5f, 0.5f, 64f, 1024f, 25f, shells.FormKey));
        (written.CritDamageMult, written.SecondaryDamage).ShouldBe((3f, 12f));
    }

    private static (Dictionary<FormKey, IRecordContext> Records, string Path) Export(TempTree tree, GameRelease release, Edit[] edits)
    {
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(release, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(release));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kinds.Single(k => k.Name == "Keyword")));
        var records = resolver.Resolve(edits.Select(e => e.Target).Distinct(), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(release, data.LoadOrder, GameLanguage.Of(data.Source));
        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        plan.Unexpressed.ShouldBeEmpty();
        Exporter.Export(plan, records, modlist, tree.Path("out"), "Stats", groupOf: null).Problems.ShouldBeEmpty();
        return (records, tree.Path("out/Stats.esp"));
    }
}
