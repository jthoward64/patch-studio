// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

/// <summary>A field a layer carries takes its place among the Edits in layer order, with the value that layer stores.</summary>
public sealed class CarriedLayerOrderTests
{
    [Fact]
    public void AMaskOnACarriedFieldHoldsWhateverValueTheLayerStores()
    {
        using var tree = new TempTree();
        var (master, hood) = Master();
        var masked = Carrying("high", Armor(hood, 20), "Weight") with { Mask = [new MaskEntry(hood.FormKey, new CarryField("Weight", "other"))] };
        var session = Open(tree, master, Two(Carrying("low", Armor(hood, 10), "Weight"), masked));

        Exported(session, tree).Armors.Single().Weight.ShouldBe(10f);
    }

    [Fact]
    public void ThePluginBelowALayerCarriesTheLowerLayersValueOfAFieldBothCarry()
    {
        using var tree = new TempTree();
        var (master, hood) = Master();
        var session = Open(tree, master, Two(Carrying("low", Armor(hood, 10), "Weight"), Carrying("high", Armor(hood, 20), "Weight")));

        ((ISkyrimModGetter)session.PluginBelow("high").Plugin).Armors.Single().Weight.ShouldBe(10f);
    }

    [Fact]
    public void WhatALayerReadsBelowChangesWithTheValueALowerLayerCarries()
    {
        using var tree = new TempTree();
        var (master, hood) = Master();
        string Below(float weight) =>
            Open(tree, master, Two(Carrying("low", Armor(hood, weight), "Weight"), new RulesLayer("high", "high", EspWriter.Id))).EditsBelow("high", new HashSet<string> { "Armor" });

        Below(20).ShouldNotBe(Below(10));
    }

    [Fact]
    public void ARunGivingAnotherValueForTheSameFieldChangesTheRecordAndOneGivingTheSameDoesNot()
    {
        using var tree = new TempTree();
        var (master, hood) = Master();
        var session = Open(tree, master, Project.New("P", null));
        GeneratedStep Step(float weight) =>
            new("Mine", EspWriter.Id, LayerRun.Imported("import:plugin", new Dictionary<string, object>()), [new AddRule(new Rule(new FormIs(hood.FormKey), [new CarryField("Weight")]))]) { Carried = [Armor(hood, weight)] };
        session.Generate("g", Step(10));

        session.Rerun("g", Step(10)).Changed.ShouldBeEmpty();
        session.Rerun("g", Step(20)).Changed.ShouldBe([hood.FormKey]);
        Exported(session, tree).Armors.Single().Weight.ShouldBe(20f);
    }

    [Fact]
    public void AMultiplyAboveACarriedFieldMultipliesTheCarriedValue()
    {
        using var tree = new TempTree();
        var (master, hood) = Master();
        var session = Open(tree, master, Two(Carrying("low", Armor(hood, 10), "Weight"), Hand("high", hood.FormKey, new MultiplyField(RecordField.Weight, 2))));

        Exported(session, tree).Armors.Single().Weight.ShouldBe(20f);
    }

    [Fact]
    public void AnEffectAddedAboveCarriedEffectsKeepsTheCarriedEffects()
    {
        using var tree = new TempTree();
        var (master, spell, fire, frost, shock) = Spells();
        spell.Effects.Add(Effect(fire, 10));
        var carried = spell.DeepCopy();
        carried.Effects.Clear();
        carried.Effects.Add(Effect(frost, 50));
        var session = Open(tree, master, Two(Carrying("low", carried, "Effects"), Hand("high", spell.FormKey, new AddEffect(shock, 5, 0, 0))));

        Exported(session, tree).Spells.Single().Effects.Select(e => (e.BaseEffect.FormKey, e.Data?.Magnitude)).ShouldBe([(frost, 50f), (shock, 5f)]);
    }

    [Fact]
    public void AnEffectAddedAboveFewerCarriedEffectsExports()
    {
        using var tree = new TempTree();
        var (master, spell, fire, frost, shock) = Spells();
        spell.Effects.Add(Effect(fire, 10));
        spell.Effects.Add(Effect(frost, 20));
        var carried = spell.DeepCopy();
        carried.Effects.RemoveAt(1);
        var session = Open(tree, master, Two(Carrying("low", carried, "Effects"), Hand("high", spell.FormKey, new AddEffect(shock, 5, 0, 0))));

        Exported(session, tree).Spells.Single().Effects.Select(e => e.BaseEffect.FormKey).ShouldBe([fire, shock]);
    }

    [Fact]
    public void AFieldCarriedAboveALowerLayersEditWins()
    {
        using var tree = new TempTree();
        var (master, hood) = Master();
        var session = Open(tree, master, Two(Hand("low", hood.FormKey, new SetField(RecordField.Weight, 5)), Carrying("high", Armor(hood, 20), "Weight")));

        Exported(session, tree).Armors.Single().Weight.ShouldBe(20f);
    }

    private static (SkyrimMod Master, Armor Hood) Master()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        hood.Weight = 30;
        return (master, hood);
    }

    private static (SkyrimMod Master, Spell Spell, FormKey Fire, FormKey Frost, FormKey Shock) Spells()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        return (master, master.Spells.AddNew("Spell"), master.MagicEffects.AddNew("Fire").FormKey, master.MagicEffects.AddNew("Frost").FormKey, master.MagicEffects.AddNew("Shock").FormKey);
    }

    private static Effect Effect(FormKey effect, float magnitude)
    {
        var made = new Effect { Data = new EffectData { Magnitude = magnitude } };
        made.BaseEffect.SetTo(effect);
        return made;
    }

    private static Armor Armor(Armor hood, float weight)
    {
        var copy = hood.DeepCopy();
        copy.Weight = weight;
        return copy;
    }

    private static RulesLayer Hand(string id, FormKey record, Change change) => new(id, id, EspWriter.Id, [new Rule(new FormIs(record), [change])], []);

    private static RulesLayer Carrying(string id, IMajorRecordGetter stored, string field) =>
        CarriedValues.Named(Hand(id, stored.FormKey, new CarryField(field)) with { Run = LayerRun.Imported("import:plugin", new Dictionary<string, object>()), Carried = [stored] });

    private static Project Two(RulesLayer low, RulesLayer high) => new("P", null, [low, high], [new LayerItem(low.Id), new LayerItem(high.Id)]);

    private static ISkyrimModGetter Exported(ProjectSession session, TempTree tree)
    {
        _ = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");
        using var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        return (ISkyrimModGetter)written.DeepCopy();
    }

    private static ProjectSession Open(TempTree tree, SkyrimMod master, Project project)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        return new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), project, tree.Path("project"), []);
    }
}
