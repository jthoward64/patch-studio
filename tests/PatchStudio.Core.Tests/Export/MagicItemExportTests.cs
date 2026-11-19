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
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Export;

public sealed class MagicItemExportTests
{
    [Fact]
    public void ReadsAndWritesSkyrimSpellsScrollsAndEnchantmentsCostsAndChargeWithACostHeldAsTheGamesSignedNumber()
    {
        using var tree = new TempTree();
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Base.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var flames = master.Spells.AddNew("Flames");
        flames.BaseCost = uint.MaxValue;
        flames.ChargeTime = 0.5f;
        var scroll = master.Scrolls.AddNew("FlamesScroll");
        var fiery = master.ObjectEffects.AddNew("EnchFire");
        fiery.EnchantmentAmount = 10;
        tree.Dir("game/Data");
        Skyrim.SkyrimModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        Edit[] edits =
        [
            new Edit(flames.FormKey, new SetField(RecordField.BaseCost, 25)),
            new Edit(flames.FormKey, new SetField(RecordField.ChargeTime, 1.5)),
            new Edit(scroll.FormKey, new SetField(RecordField.BaseCost, -2)),
            new Edit(scroll.FormKey, new SetField(RecordField.ChargeTime, 0.25)),
            new Edit(scroll.FormKey, new SetField(RecordField.Weight, 0.5)),
            new Edit(fiery.FormKey, new SetField(RecordField.BaseCost, 7)),
            new Edit(fiery.FormKey, new SetField(RecordField.EnchantmentAmount, 300)),
            new Edit(fiery.FormKey, new SetField(RecordField.ChargeTime, 2)),
        ];

        var (records, path) = Export(tree, edits);

        (records[flames.FormKey].Field(RecordField.BaseCost), records[flames.FormKey].Field(RecordField.ChargeTime)).ShouldBe((-1, 0.5));
        records[fiery.FormKey].Field(RecordField.EnchantmentAmount).ShouldBe(10);
        records[flames.FormKey].Field(RecordField.EnchantmentAmount).ShouldBeNull();
        using var patch = Skyrim.SkyrimMod.CreateFromBinaryOverlay(path, Skyrim.SkyrimRelease.SkyrimSE);
        var spell = patch.Spells.ShouldHaveSingleItem();
        (spell.BaseCost, spell.ChargeTime).ShouldBe((25u, 1.5f));
        var writtenScroll = patch.Scrolls.ShouldHaveSingleItem();
        (writtenScroll.BaseCost, writtenScroll.ChargeTime, writtenScroll.Weight).ShouldBe((uint.MaxValue - 1, 0.25f, 0.5f));
        var enchantment = patch.ObjectEffects.ShouldHaveSingleItem();
        (enchantment.EnchantmentCost, enchantment.EnchantmentAmount, enchantment.ChargeTime).ShouldBe((7u, 300, 2f));
    }

    [Fact]
    public void WritesASkyrimSpellsEffectsAsChangedKeepingTheConditionsOfItsOwn()
    {
        using var tree = new TempTree();
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Base.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var fire = master.MagicEffects.AddNew("Fire");
        var frost = master.MagicEffects.AddNew("Frost");
        var shock = master.MagicEffects.AddNew("Shock");
        var flames = master.Spells.AddNew("Flames");
        var condition = new Skyrim.ConditionFloat { CompareOperator = Skyrim.CompareOperator.GreaterThan, ComparisonValue = 10, Data = new Skyrim.GetLevelConditionData() };
        flames.Effects.AddRange(
        [
            new Skyrim.Effect { BaseEffect = fire.ToNullableLink(), Data = new Skyrim.EffectData { Magnitude = 10, Duration = 1 }, Conditions = [condition] },
            new Skyrim.Effect { BaseEffect = frost.ToNullableLink(), Data = new Skyrim.EffectData { Magnitude = 5 } },
        ]);
        tree.Dir("game/Data");
        Skyrim.SkyrimModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        Edit[] edits =
        [
            new Edit(flames.FormKey, new RemoveEffect(frost.FormKey)),
            new Edit(flames.FormKey, new AddEffect(shock.FormKey, 3, 1, 2, First: true)),
            new Edit(flames.FormKey, new SetEffectValues(fire.FormKey, 2, 4, null, 1.5f)),
        ];

        var (records, path) = Export(tree, edits);

        records[flames.FormKey].Effects.ShouldBe([new RecordEffect(fire.FormKey, 10, 0, 1, 0), new RecordEffect(frost.FormKey, 5, 0, 0, 1)]);
        records[flames.FormKey].Entries(RecordList.Effects).ShouldBe([fire.FormKey, frost.FormKey], ignoreOrder: true);
        using var patch = Skyrim.SkyrimMod.CreateFromBinaryOverlay(path, Skyrim.SkyrimRelease.SkyrimSE);
        var effects = patch.Spells.ShouldHaveSingleItem().Effects;
        effects.Select(e => (e.BaseEffect.FormKey, e.Data!.Magnitude, e.Data.Area, e.Data.Duration, e.Conditions.Count))
            .ShouldBe([(shock.FormKey, 3f, 1, 2, 0), (fire.FormKey, 3f, 4, 1, 1)]);
        effects[1].Conditions[0].ShouldBeAssignableTo<Skyrim.IConditionFloatGetter>()!.ComparisonValue.ShouldBe(10);
    }

    private static (Dictionary<FormKey, IRecordContext> Records, string Path) Export(TempTree tree, Edit[] edits)
    {
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.SkyrimSE, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var records = resolver.Resolve(edits.Select(e => e.Target).Distinct(), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source));
        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        plan.Unexpressed.ShouldBeEmpty();
        Exporter.Export(plan, records, modlist, tree.Path("out"), "Magic", groupOf: null).Problems.ShouldBeEmpty();
        return (records, tree.Path("out/Magic.esp"));
    }
}
