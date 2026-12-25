// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

/// <summary>SkyPatcher's spell, scroll, enchantment, ingestible and ingredient folders: costs, charge and effects.</summary>
public sealed class SkyPatcherMagicItemTests
{
    private const string Root = "SKSE/Plugins/SkyPatcher";

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly TestModlist _modlist;

    public SkyPatcherMagicItemTests()
    {
        _modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        _modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = """
            [Patcher]
            iEnableSpellPatching=1
            iEnableScrollPatching=1
            iEnableEnchantmentPatching=1
            iEnableIngestiblePatching=1
            iEnableIngredientPatching=1
            """;
    }

    private static string Pipe(IMajorRecordGetter record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";

    private IRuntimeLayer Layer() => BuiltPatchers.Open("skypatcher", _modlist).RuntimeLayers.ShouldHaveSingleItem();

    private IReadOnlyList<Change> Changes(IMajorRecordGetter record) => [.. Layer().ExpandDeclared(_modlist.Context(record)).Select(e => e.Change)];

    [Fact]
    public void SpellsScrollsAndEnchantmentsTakeACostAChargeTimeAndAnEnchantmentsChargeAsStoiAndStofReadThem()
    {
        var flames = _master.Spells.AddNew("Flames");
        var sparks = _master.Spells.AddNew("Sparks");
        var scroll = _master.Scrolls.AddNew("FlamesScroll");
        var fiery = _master.ObjectEffects.AddNew("EnchFire");
        _modlist.Files[$"{Root}/spell/a.ini"] = string.Join('\n',
            $"filterBySpells={Pipe(flames)}:baseCost= 12.7:chargeTime=0.5s",
            $"filterBySpells={Pipe(sparks)}:baseCost=cheap:chargeTime=.:BaseCost=9");
        _modlist.Files[$"{Root}/scroll/a.ini"] = $"filterByScrolls={Pipe(scroll)}:baseCost=-3:chargeTime=2";
        _modlist.Files[$"{Root}/enchantment/a.ini"] = $"filterByEnchs={Pipe(fiery)}:baseCost=40:enchantmentAmount=99999999999:chargeTime=1.25";

        Changes(flames).ShouldBe([new SetField(RecordField.BaseCost, 12), new SetField(RecordField.ChargeTime, 0.5)], ignoreOrder: true);
        Changes(sparks).ShouldBeEmpty();
        Changes(scroll).ShouldBe([new SetField(RecordField.BaseCost, -3), new SetField(RecordField.ChargeTime, 2)], ignoreOrder: true);
        Changes(fiery).ShouldBe([new SetField(RecordField.BaseCost, 40), new SetField(RecordField.ChargeTime, 1.25)], ignoreOrder: true);
    }

    [Fact]
    public void WritesASpellsAndAnEnchantmentsCostsAndChargeAsSkyPatcherReadsThemBack()
    {
        var flames = _master.Spells.AddNew("Flames");
        var fiery = _master.ObjectEffects.AddNew("EnchFire");
        var writer = BuiltPatchers.Open("skypatcher", _modlist).Writers.ShouldHaveSingleItem();
        var records = new Dictionary<FormKey, IRecordContext> { [flames.FormKey] = _modlist.Context(flames), [fiery.FormKey] = _modlist.Context(fiery) };
        Change[] spellChanges = [new SetField(RecordField.BaseCost, 14), new SetField(RecordField.ChargeTime, 0.25)];
        Change[] enchantmentChanges = [new SetField(RecordField.BaseCost, 3), new SetField(RecordField.EnchantmentAmount, 500), new SetField(RecordField.ChargeTime, 1)];
        Edit[] edits = [.. spellChanges.Select(c => new Edit(flames.FormKey, c)), .. enchantmentChanges.Select(c => new Edit(fiery.FormKey, c))];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, _modlist, new FolderFiles(output.Root), "Costs")).Problems.ShouldBeEmpty();

        foreach (var folder in new[] { "spell", "enchantment" })
        {
            var file = $"{Root}/{folder}/Costs/Skyrim.esm.ini";
            _modlist.Files[file] = string.Join('\n', output.Lines(file));
        }
        Changes(flames).ShouldBe(spellChanges, ignoreOrder: true);
        Changes(fiery).ShouldBe(enchantmentChanges, ignoreOrder: true);
    }

    private static Effect Effect(IMagicEffectGetter effect, float magnitude, int area = 0, int duration = 0) =>
        new() { BaseEffect = effect.ToNullableLink(), Data = new EffectData { Magnitude = magnitude, Area = area, Duration = duration } };

    // the record as the layer's Edits leave it
    private IReadOnlyList<RecordEffect>? EffectsAfter(IMajorRecordGetter record) =>
        EffectiveContext.Of(_modlist.Context(record), Layer().ExpandDeclared(_modlist.Context(record)), _modlist).Effects;

    [Fact]
    public void SpellsClearRemoveAddAndChangeEffectsInPatchsOrderSkippingEntriesThatDoNotResolveOrThrow()
    {
        var fire = _master.MagicEffects.AddNew("Fire");
        var frost = _master.MagicEffects.AddNew("Frost");
        var shock = _master.MagicEffects.AddNew("Shock");
        var keyword = _master.Keywords.AddNew("NotAnEffect");
        var flames = _master.Spells.AddNew("Flames");
        flames.Effects.AddRange([Effect(fire, 10), Effect(frost, 5, duration: 3)]);
        _modlist.Files[$"{Root}/spell/a.ini"] = $"filterBySpells={Pipe(flames)}:clear=no"
            + $":mgefsToRemove={Pipe(frost)},{Pipe(keyword)}"
            + $":mgefsToAdd={Pipe(shock)}~3~2~1,{Pipe(fire)}~x~1~1,{Pipe(shock)}~1~1,{Pipe(keyword)}~1~1~1"
            + $":mgefsToChange={Pipe(fire)}~null~5~NULL~1.5,{Pipe(fire)}~abc,{Pipe(frost)}~9"
            + $":mgefsToChangeAdd={Pipe(shock)}~0.5~1";

        Changes(flames).ShouldBe(
        [
            new RemoveEffect(frost.FormKey),
            new AddEffect(shock.FormKey, 3, 1, 2),
            new SetEffectValues(fire.FormKey, null, null, 5, 1.5f),
            new AddToEffectValues(shock.FormKey, 0.5f, null, 1),
        ]);
        EffectsAfter(flames).ShouldBe([new RecordEffect(fire.FormKey, 15, 0, 5, 0), new RecordEffect(shock.FormKey, 3.5f, 1, 3, null)]);
    }

    [Fact]
    public void ASpellsAddedEffectWithAFifthPartGoesFirstAndTheFirstEffectChangesWhileAnIngestiblesStaysLast()
    {
        var fire = _master.MagicEffects.AddNew("Fire");
        var shock = _master.MagicEffects.AddNew("Shock");
        var flames = _master.Spells.AddNew("Flames");
        flames.Effects.Add(Effect(fire, 10));
        var potion = _master.Ingestibles.AddNew("Potion");
        potion.Effects.Add(Effect(fire, 10));
        const string Lines = ":mgefsToAdd={0}~3~2~1~first:mgefsToChangeFirst=2~null~7~0.5";
        _modlist.Files[$"{Root}/spell/a.ini"] = $"filterBySpells={Pipe(flames)}" + string.Format(System.Globalization.CultureInfo.InvariantCulture, Lines, Pipe(shock));
        _modlist.Files[$"{Root}/ingestible/a.ini"] = $"filterByAlchs={Pipe(potion)}" + string.Format(System.Globalization.CultureInfo.InvariantCulture, Lines, Pipe(shock));

        EffectsAfter(flames).ShouldBe([new RecordEffect(shock.FormKey, 1, 7, 2, null), new RecordEffect(fire.FormKey, 10, 0, 0, 0)]);
        EffectsAfter(potion).ShouldBe([new RecordEffect(fire.FormKey, 1, 7, 0, 0), new RecordEffect(shock.FormKey, 3, 1, 2, null)]);
    }

    [Fact]
    public void AnIngestiblesValueIsSetOnItsRecord()
    {
        var potion = _master.Ingestibles.AddNew("Potion");
        _modlist.Files[$"{Root}/ingestible/a.ini"] = $"filterByAlchs={Pipe(potion)}:value=40";

        Changes(potion).ShouldBe([new SetField(RecordField.Value, 40)]);
        Layer().Problems.ShouldBeEmpty();
    }

    [Fact]
    public void AnIngestiblesClearIsReadFromTheTokenNamedClearWhileASpellsTakesTheFirstKeyEndingInIt()
    {
        var fire = _master.MagicEffects.AddNew("Fire");
        var flames = _master.Spells.AddNew("Flames");
        flames.Effects.Add(Effect(fire, 10));
        var potion = _master.Ingestibles.AddNew("Potion");
        potion.Effects.Add(Effect(fire, 10));
        var root = _master.Ingredients.AddNew("Root");
        root.Effects.Add(Effect(fire, 10));
        _modlist.Files[$"{Root}/spell/a.ini"] = $"filterBySpells={Pipe(flames)}:xclear=yes:clear=no";
        _modlist.Files[$"{Root}/ingestible/a.ini"] = $"filterByAlchs={Pipe(potion)}:xclear=yes:clear=no";
        _modlist.Files[$"{Root}/ingredient/a.ini"] = $"filterByIngs={Pipe(root)}: clear = On ";

        Changes(flames).ShouldBe([new ClearEffects()]);
        Changes(potion).ShouldBeEmpty();
        Changes(root).ShouldBe([new ClearEffects()]);
    }

    [Fact]
    public void FilterByMgefsMatchesTheEffectsAsEarlierLinesLeaveThem()
    {
        var fire = _master.MagicEffects.AddNew("Fire");
        var frost = _master.MagicEffects.AddNew("Frost");
        var flames = _master.Spells.AddNew("Flames");
        flames.Effects.Add(Effect(fire, 10));
        var frostbite = _master.Spells.AddNew("Frostbite");
        frostbite.Effects.Add(Effect(frost, 10));
        var both = _master.Spells.AddNew("Both");
        both.Effects.AddRange([Effect(fire, 10), Effect(frost, 10)]);
        var unresolved = "Skyrim.esm|FFFFFE";
        _modlist.Files[$"{Root}/spell/a.ini"] = string.Join('\n',
            $"filterBySpells={Pipe(frostbite)}:mgefsToAdd={Pipe(fire)}~1~0~0",
            $"filterByMgefs={Pipe(fire)}:filterByMgefsExcluded={Pipe(frost)}:mgefsToChange={Pipe(fire)}~2",
            $"filterByMgefs={unresolved}:mgefsToChange={Pipe(fire)}~3",
            $"filterByMgefs={unresolved},{Pipe(frost)}:filterByMgefsOr={unresolved},{Pipe(fire)}:mgefsToChangeAdd={Pipe(frost)}~1");

        Changes(flames).ShouldBe([new SetEffectValues(fire.FormKey, 2, null, null)]);
        Changes(frostbite).ShouldBe([new AddEffect(fire.FormKey, 1, 0, 0), new AddToEffectValues(frost.FormKey, 1, null, null)]);
        Changes(both).ShouldBe([new AddToEffectValues(frost.FormKey, 1, null, null)]);
    }
}
