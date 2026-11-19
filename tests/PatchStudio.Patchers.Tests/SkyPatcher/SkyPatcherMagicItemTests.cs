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
        writer.Write(new WriteRequest(edits, records, _modlist, output.Root, "Costs", "Costs", _master.ModKey)).Problems.ShouldBeEmpty();

        foreach (var folder in new[] { "spell", "enchantment" })
        {
            var file = $"{Root}/{folder}/Costs/Skyrim.esm.ini";
            _modlist.Files[file] = string.Join('\n', output.Lines(file));
        }
        Changes(flames).ShouldBe(spellChanges, ignoreOrder: true);
        Changes(fiery).ShouldBe(enchantmentChanges, ignoreOrder: true);
    }
}
