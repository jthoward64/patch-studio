// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Contract.Rules;
using Shouldly;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ManualEditsTests
{
    private static readonly EspWriter Writer = new(GameRelease.SkyrimSE, null!, Mutagen.Bethesda.Strings.Language.English);

    private static readonly TestModlist Skyrim = new(GameRelease.SkyrimSE);

    private static readonly TestModlist Fallout4 = new(GameRelease.Fallout4);

    [Fact]
    public void SettingAFieldReplacesTheRecordsManualValueAndSkipsARecordNoWriterCanExpressItOn()
    {
        var armor = FakeRecords.Armor("ManualReplace", "Cuirass");
        var replay = Replay(armor, new Edit(armor.FormKey, new SetField(RecordField.Weight, 10)));

        var weight = ManualEdits.SetField([armor], new(replay), RecordField.Weight, 12, [Writer]);

        weight.Actions.ShouldBe(
        [
            new RemoveRule(new Edit(armor.FormKey, new SetField(RecordField.Weight, 10))),
            new AddRule(new Edit(armor.FormKey, new SetField(RecordField.Weight, 12))),
        ]);
        weight.Skipped.ShouldBeEmpty();
        var damage = ManualEdits.SetField([armor], new(replay), RecordField.Damage, 3, [Writer]);
        damage.Actions.ShouldBeEmpty();
        damage.Skipped.ShouldBe([armor.FormKey]);
    }

    [Theory]
    [InlineData(RecordField.Value, 12.5, 13)]
    [InlineData(RecordField.Value, 12.4, 12)]
    [InlineData(RecordField.Value, -3, 0)]
    [InlineData(RecordField.Weight, 0.1, 0.1)]
    public void AFieldHoldingAWholeNumberIsSetToTheNearestAndOneHoldingDecimalsToTheNumberGiven(RecordField field, double given, double set)
    {
        var armor = FakeRecords.Armor("ManualWhole", "Cuirass");

        ManualEdits.SetField([armor], new(Replay(armor)), field, given, [Writer]).Actions.ShouldBe([new AddRule(new Edit(armor.FormKey, new SetField(field, set)))]);
    }

    [Fact]
    public void ClearingANameOrTagTakesBackOnlyThatManualEdit()
    {
        var armor = FakeRecords.Armor("ManualClear", "Cuirass");
        var replay = Replay(armor, new Edit(armor.FormKey, new SetName("Plate")), new Edit(armor.FormKey, new AddNameTag(NameTagPosition.Prefix, "[H]")));

        ManualEdits.SetName([armor], new(replay), null, [Writer]).Actions.ShouldBe([new RemoveRule(new Edit(armor.FormKey, new SetName("Plate")))]);
        ManualEdits.SetTag([armor], new(replay), NameTagPosition.Suffix, null, [Writer]).Actions.ShouldBeEmpty();
        ManualEdits.Clear(new(replay), new HashSet<Mutagen.Bethesda.Plugins.FormKey> { armor.FormKey }).Count.ShouldBe(2);
    }

    [Fact]
    public void TakingBackAnEditNarrowsItsOneRecordRuleAndLeavesARuleOverMoreRecords()
    {
        var armor = FakeRecords.Armor("ManualNarrow", "Cuirass");
        var other = FakeRecords.Armor("ManualNarrowOther", "Boots");
        var own = new Rule(new FormIs(armor.FormKey), [new SetName("Plate"), new SetField(RecordField.Weight, 5)]);
        var shared = new Rule(new AnyOf([new FormIs(armor.FormKey), new FormIs(other.FormKey)]), [new AddNameTag(NameTagPosition.Prefix, "[H]")]);
        var replay = ProjectReplay.Replay([new AddRule(own), new AddRule(shared)], PatcherSessions.Open([], null!), k => k == armor.FormKey ? armor : other);

        ManualEdits.SetName([armor], new(replay), null, [Writer]).Actions.ShouldBe([new RemoveRule(own), new AddRule(own with { Changes = [new SetField(RecordField.Weight, 5)] })]);
        ManualEdits.SetTag([armor], new(replay), NameTagPosition.Prefix, "[L]", [Writer]).Actions.ShouldBe([new AddRule(new Edit(armor.FormKey, new AddNameTag(NameTagPosition.Prefix, "[L]")))]);
        ManualEdits.Clear(new(replay), new HashSet<Mutagen.Bethesda.Plugins.FormKey> { armor.FormKey }).ShouldBe([new RemoveRule(own)]);
    }

    [Fact]
    public void ClearingTakesBackEachOfTwoEqualRulesOfTheRecord()
    {
        var armor = FakeRecords.Armor("ManualTwice", "Cuirass");
        var first = new Rule(new FormIs(armor.FormKey), [new SetName("Plate")]);
        var second = new Rule(new FormIs(armor.FormKey), [new SetName("Plate")]);
        var replay = ProjectReplay.Replay([new AddRule(first), new AddRule(second)], PatcherSessions.Open([], null!), _ => armor);

        var cleared = ManualEdits.Clear(new(replay), new HashSet<Mutagen.Bethesda.Plugins.FormKey> { armor.FormKey });

        cleared.Count.ShouldBe(2);
        cleared.ShouldAllBe(a => a is RemoveRule);
    }

    [Fact]
    public void SettingAFieldGoesByTheLayersThroughTheOneTheStepGoesInto()
    {
        var armor = FakeRecords.Armor("ManualThrough", "Cuirass");
        var replay = ProjectReplay.Replay(
            [new AddRule(new Edit(armor.FormKey, new SetName("High"))) { Layer = new RuleLayer("high", null) }], PatcherSessions.Open([], null!), _ => armor);
        var low = new HandEdits(replay, "low") { Above = new HashSet<string>(StringComparer.Ordinal) { "high" } };

        ManualEdits.SetName([armor], low, "High", [Writer]).Actions.ShouldBe([new AddRule(new Edit(armor.FormKey, new SetName("High")))]);
        ManualEdits.SetName([armor], new HandEdits(replay, "high"), "High", [Writer]).Actions.ShouldBe(
            [new RemoveRule(new Edit(armor.FormKey, new SetName("High"))), new AddRule(new Edit(armor.FormKey, new SetName("High")))]);
    }

    [Fact]
    public void ADisabledActiveLayerIsJudgedByTheEnabledLayersBelowItsPlace()
    {
        var project = new Project(
            "P", null, [new RulesLayer("low", "Low", EspWriter.Id), new RulesLayer("mid", "Mid", EspWriter.Id), new RulesLayer("high", "High", EspWriter.Id)],
            [new LayerItem("low"), new LayerItem("mid", Enabled: false), new LayerItem("high")]);

        var hand = HandEdits.Into(ReplayResult.None, project, "mid", new LayerOrder([]));

        hand.Layer.ShouldBe("mid");
        hand.Above.ShouldBe(["high"]);
    }

    [Fact]
    public void AFieldShowsWhatEveryEditLeavesItArithmeticIncluded()
    {
        var plate = FakeRecords.Armor("ManualArithmeticPlate", "Plate");
        var helmet = FakeRecords.Armor("ManualArithmeticHelmet", "Helmet");
        ((Armor)plate.Record).Value = 100;
        ((Armor)helmet.Record).Value = 100;
        var replay = ProjectReplay.Replay(
            [
                new AddRule(new Edit(plate.FormKey, new AddToField(RecordField.Value, 5))),
                new AddRule(new Edit(helmet.FormKey, new SetField(RecordField.Value, 40))),
                new AddRule(new Edit(helmet.FormKey, new MultiplyField(RecordField.Value, 2))),
            ],
            PatcherSessions.Open([], null!),
            r => r == plate.FormKey ? plate : helmet);

        ManualEdits.State([plate], new(replay), Skyrim, [Writer]).Fields[RecordField.Value].ShouldBe([105]);
        ManualEdits.State([helmet], new(replay), Skyrim, [Writer]).Fields[RecordField.Value].ShouldBe([80]);
    }

    [Fact]
    public void AWholeNumberFieldShowsTheWholeNumberItIsWrittenAs()
    {
        var plate = FakeRecords.Armor("ManualWholePlate", "Plate");
        ((Armor)plate.Record).Value = 25;
        ((Armor)plate.Record).Weight = 3;
        var replay = Replay(plate, new Edit(plate.FormKey, new MultiplyField(RecordField.Value, 0.5)), new Edit(plate.FormKey, new MultiplyField(RecordField.Weight, 0.5)));

        var state = ManualEdits.State([plate], new(replay), Skyrim, [Writer]);

        state.Fields[RecordField.Value].ShouldBe([13]);
        state.Fields[RecordField.Weight].ShouldBe([1.5]);
    }

    [Fact]
    public void KnowsWhatTheSelectionHoldsWithTheProjectsEditsApplied()
    {
        var plate = FakeRecords.Armor("ManualStatePlate", "Plate");
        var helmet = FakeRecords.Armor("ManualStateHelmet", "Helmet");
        ((Armor)plate.Record).Weight = 30;
        ((Armor)helmet.Record).Weight = 5;
        ((Armor)plate.Record).Value = 100;
        ((Armor)helmet.Record).Value = 100;
        var replay = ProjectReplay.Replay(
            [new AddRule(new Edit(helmet.FormKey, new SetField(RecordField.Weight, 30))), new AddRule(new Edit(plate.FormKey, new AddNameTag(NameTagPosition.Prefix, "[H]")))],
            PatcherSessions.Open([], null!),
            r => r == plate.FormKey ? plate : helmet);

        var state = ManualEdits.State([plate, helmet], new(replay), Skyrim, [Writer]);

        state.HasManualEdits.ShouldBeTrue();
        state.Nameable.ShouldBeTrue();
        state.Names.ShouldBe(["Plate", "Helmet"], ignoreOrder: true);
        state.Prefixes.ShouldBe(["[H]", null], ignoreOrder: true);
        state.Suffixes.ShouldBe([null]);
        state.Fields[RecordField.Weight].ShouldBe([30]);
        state.Fields[RecordField.Value].ShouldBe([100]);
        state.Fields.ContainsKey(RecordField.Damage).ShouldBeFalse();
    }

    [Fact]
    public void TheSelectionTakesANameOnlyWhereAWriterCanExpressOne()
    {
        var armor = FakeRecords.Armor("ManualNameableArmor", "Cuirass");
        var tent = new PatchStudio.Core.Records.RecordContext(FakeRecords.Add(m => m.Statics.AddNew("ManualNameableTent")), "Static", FakeRecords.Mod.ModKey, _ => null);
        var replay = ProjectReplay.Replay([], PatcherSessions.Open([], null!), r => r == armor.FormKey ? armor : tent);

        ManualEdits.State([tent], new(replay), Skyrim, [Writer]).Nameable.ShouldBeFalse();
        ManualEdits.State([tent], new(replay), Skyrim, [Writer]).HasManualEdits.ShouldBeFalse();
        ManualEdits.State([tent, armor], new(replay), Skyrim, [Writer]).Nameable.ShouldBeTrue();
        ManualEdits.State([armor], new(replay), Skyrim, []).Nameable.ShouldBeFalse();
    }

    [Fact]
    public void TakingOffASlotThePluginGaveAddsARemovalAndGivingItBackOnlyTakesThatRemovalAway()
    {
        var armor = Slotted("ManualSlot", 32);

        var off = ManualEdits.SetSlot([armor], new(Replay(armor)), 32, false, Skyrim, [Writer]);
        var on = ManualEdits.SetSlot([armor], new(Replay(armor, new Edit(armor.FormKey, new RemoveBipedSlot(32)))), 32, true, Skyrim, [Writer]);

        off.Actions.ShouldBe([new AddRule(new Edit(armor.FormKey, new RemoveBipedSlot(32)))]);
        on.Actions.ShouldBe([new RemoveRule(new Edit(armor.FormKey, new RemoveBipedSlot(32)))]);
    }

    [Fact]
    public void CountsTheArmorsHoldingEachSlotLeavingOutRecordsWithoutSlots()
    {
        var plate = Slotted("ManualSlotsPlate", 32, 33);
        var helmet = Slotted("ManualSlotsHelmet", 30);
        var sword = new PatchStudio.Core.Records.RecordContext(FakeRecords.Add(m => m.Weapons.AddNew("ManualSlotsSword")), "Weapon", FakeRecords.Mod.ModKey, _ => null);
        var replay = ProjectReplay.Replay([new AddRule(new Edit(helmet.FormKey, new AddBipedSlot(32)))], PatcherSessions.Open([], null!), r => r == plate.FormKey ? plate : helmet);

        var state = ManualEdits.State([plate, helmet, sword], new(replay), Skyrim, [Writer]);

        state.SlotRecords.ShouldBe(2);
        state.Slots.Where(s => s.Holding > 0).Select(s => (s.Slot, s.Game, s.Holding)).ShouldBe([(30, GameCategory.Skyrim, 1), (32, GameCategory.Skyrim, 2), (33, GameCategory.Skyrim, 1)]);
        state.Slots.Count.ShouldBe(32);
    }

    [Fact]
    public void KnowsTheSelectionsLinksAndSetsEmptiesOrTakesBackALink()
    {
        var town = FakeRecords.Add(m => m.Locations.AddNew("ManualLinkTown"));
        var hold = FakeRecords.Add(m => m.Locations.AddNew("ManualLinkHold"));
        var inn = FakeRecords.Add(m => new Cell(m) { EditorID = "ManualLinkInn" });
        inn.Location.SetTo(town);
        var shack = FakeRecords.Add(m => new Cell(m) { EditorID = "ManualLinkShack" });
        town.ParentLocation.SetTo(hold);
        var cells = new[] { inn, shack }.Select(c => new PatchStudio.Core.Records.RecordContext(c, "Cell", c.FormKey.ModKey, _ => null)).ToArray();
        var place = new PatchStudio.Core.Records.RecordContext(town, "Location", town.FormKey.ModKey, _ => null);
        var armor = FakeRecords.Armor("ManualLinkArmor", "Cuirass");
        var emptied = new Edit(inn.FormKey, new SetLink(RecordLink.Location, null));
        var replay = ProjectReplay.Replay([new AddRule(emptied)], PatcherSessions.Open([], null!), k => k == inn.FormKey ? cells[0] : k == shack.FormKey ? cells[1] : k == town.FormKey ? place : armor);

        var state = ManualEdits.State([.. cells, place, armor], new(replay), Skyrim, [Writer]);
        var set = ManualEdits.SetLink(cells, new(replay), RecordLink.Location, hold.FormKey, [Writer]);

        state.Links.Keys.ShouldBe(
        [
            RecordLink.Location, RecordLink.LightingTemplate, RecordLink.ImageSpace, RecordLink.Music, RecordLink.AcousticSpace, RecordLink.EncounterZone,
            RecordLink.SkyRegion, RecordLink.ParentLocation, RecordLink.Race,
        ], ignoreOrder: true);
        state.Links[RecordLink.Location].ShouldBe([null]);
        state.Links[RecordLink.ParentLocation].ShouldBe([hold.FormKey]);
        set.Actions.ShouldBe(
        [
            new RemoveRule(emptied),
            new AddRule(new Edit(inn.FormKey, new SetLink(RecordLink.Location, hold.FormKey))),
            new AddRule(new Edit(shack.FormKey, new SetLink(RecordLink.Location, hold.FormKey))),
        ]);
        ManualEdits.SetLink([armor], new(replay), RecordLink.Location, hold.FormKey, [Writer]).Skipped.ShouldBe([armor.FormKey]);
    }

    [Fact]
    public void KnowsWhichFlagsTheCellsHoldAndTurningOneTheWayThePluginHasItTakesBackOnlyTheManualChange()
    {
        var hall = FakeRecords.Add(m => new Cell(m) { EditorID = "ManualFlagHall", Flags = Cell.Flag.IsInteriorCell | Cell.Flag.PublicArea });
        var cellar = FakeRecords.Add(m => new Cell(m) { EditorID = "ManualFlagCellar", Flags = Cell.Flag.IsInteriorCell });
        var cells = new[] { hall, cellar }.Select(c => new PatchStudio.Core.Records.RecordContext(c, "Cell", c.FormKey.ModKey, _ => null)).ToArray();
        var armor = FakeRecords.Armor("ManualFlagArmor", "Cuirass");
        var closed = new Edit(hall.FormKey, new SetRecordFlag(RecordFlagKind.PublicArea, false));
        var replay = ProjectReplay.Replay([new AddRule(closed)], PatcherSessions.Open([], null!), k => k == hall.FormKey ? cells[0] : k == cellar.FormKey ? cells[1] : armor);

        var state = ManualEdits.State([.. cells, armor], new(replay), Skyrim, [Writer]);
        var open = ManualEdits.SetRecordFlag(cells, new(replay), RecordFlagKind.PublicArea, true, Skyrim, [Writer]);

        state.Flags[RecordFlagKind.PublicArea].ShouldBe([false]);
        state.Flags[RecordFlagKind.ShowSky].ShouldBe([false]);
        state.Flags.ContainsKey(RecordFlagKind.SunlightShadows).ShouldBeFalse();
        ManualEdits.State([cells[1], armor], new(ProjectReplay.Replay([], PatcherSessions.Open([], null!), _ => armor)), Skyrim, [Writer]).Flags.Count.ShouldBe(7);
        open.Actions.ShouldBe([new RemoveRule(closed), new AddRule(new Edit(cellar.FormKey, new SetRecordFlag(RecordFlagKind.PublicArea, true)))]);
        ManualEdits.SetRecordFlag([armor], new(replay), RecordFlagKind.PublicArea, true, Skyrim, [Writer]).Actions.ShouldBeEmpty();
    }

    [Fact]
    public void CountsTheAttachParentSlotsTheRecordsOfferAndAddsOneOnlyWhereItIsMissing()
    {
        var mod = new Mutagen.Bethesda.Fallout4.Fallout4Mod(Mutagen.Bethesda.Plugins.ModKey.FromFileName("Gear.esp"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        var lining = mod.Keywords.AddNew("ap_armor_Lining");
        var entry = mod.Keywords.AddNew("ap_any_ECO_EE");
        var lined = mod.Armors.AddNew("Lined");
        lined.AttachParentSlots = [lining.ToLink()];
        var plain = mod.Armors.AddNew("Plain");
        var records = new[] { lined, plain }.Select(a => new PatchStudio.Core.Records.RecordContext(a, "Armor", mod.ModKey, _ => null)).ToArray();
        var added = new Edit(plain.FormKey, new AddAttachParentSlot(entry.FormKey));
        var replay = ProjectReplay.Replay([new AddRule(added)], PatcherSessions.Open([], null!), k => k == lined.FormKey ? records[0] : records[1]);
        var writer = new EspWriter(GameRelease.Fallout4, null!, Mutagen.Bethesda.Strings.Language.English);

        var state = ManualEdits.State(records, new(replay), Fallout4, [writer]);
        var both = ManualEdits.SetAttachParentSlot(records, new(replay), lining.FormKey, true, Fallout4, [writer]);
        var off = ManualEdits.SetAttachParentSlot(records, new(replay), entry.FormKey, false, Fallout4, [writer]);

        (state.AttachSlotRecords, state.AttachParentSlots[lining.FormKey], state.AttachParentSlots[entry.FormKey]).ShouldBe((2, 1, 1));
        both.Actions.ShouldBe([new AddRule(new Edit(plain.FormKey, new AddAttachParentSlot(lining.FormKey)))]);
        off.Actions.ShouldBe([new RemoveRule(added)]);
    }

    [Fact]
    public void CountsTheObjectModPropertiesAndReplacesOneOnlyOnTheModsCarryingItTakingBackAManualAdd()
    {
        var mod = new Mutagen.Bethesda.Fallout4.Fallout4Mod(Mutagen.Bethesda.Plugins.ModKey.FromFileName("Gear.esp"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        var shells = mod.Ammunitions.AddNew("Shells");
        var heavy = new Mutagen.Bethesda.Fallout4.WeaponModification(mod) { EditorID = "Heavy" };
        heavy.Properties.Add(new Mutagen.Bethesda.Fallout4.ObjectModFloatProperty<Mutagen.Bethesda.Fallout4.Weapon.Property>
        {
            Property = Mutagen.Bethesda.Fallout4.Weapon.Property.Weight,
            Value = 2,
        });
        var light = new Mutagen.Bethesda.Fallout4.WeaponModification(mod) { EditorID = "Light" };
        var vest = new Mutagen.Bethesda.Fallout4.ArmorModification(mod) { EditorID = "Vest" };
        mod.ObjectModifications.Add(heavy);
        mod.ObjectModifications.Add(light);
        mod.ObjectModifications.Add(vest);
        var records = new Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter[] { heavy, light, vest }
            .Select(m => new PatchStudio.Core.Records.RecordContext(m, m.GetType().Name, mod.ModKey, _ => null)).ToArray();
        var weight = new ObjectModProperty("Weight", ObjectModValueType.Number, ObjectModFunction.Set, 2);
        var ammo = new ObjectModProperty("Ammo", ObjectModValueType.FormInt, ObjectModFunction.Set, Form: shells.FormKey);
        var added = new Edit(light.FormKey, new AddObjectModProperty(weight));
        var replay = ProjectReplay.Replay([new AddRule(added)], PatcherSessions.Open([], null!), k => records.Single(r => r.FormKey == k));
        var writer = new EspWriter(GameRelease.Fallout4, null!, Mutagen.Bethesda.Strings.Language.English);

        var state = ManualEdits.State(records, new(replay), Fallout4, [writer]);
        var lighter = ManualEdits.ChangeObjectModProperty(records, new(replay), weight, weight with { Value = 1 }, Fallout4, [writer]);
        var loaded = ManualEdits.ChangeObjectModProperty(records, new(replay), null, ammo, Fallout4, [writer]);

        (state.ObjectModRecords, state.ObjectModProperties[weight]).ShouldBe((3, 2));
        state.ObjectModPropertyNames.ShouldContain("Ammo");
        state.ObjectModPropertyNames.ShouldContain("Rating");
        lighter.Actions.ShouldBe(
        [
            new AddRule(new Edit(heavy.FormKey, new RemoveObjectModProperty(weight))),
            new AddRule(new Edit(heavy.FormKey, new AddObjectModProperty(weight with { Value = 1 }))),
            new RemoveRule(added),
            new AddRule(new Edit(light.FormKey, new AddObjectModProperty(weight with { Value = 1 }))),
        ]);
        loaded.Actions.Count.ShouldBe(2);
        loaded.Skipped.ShouldBeEmpty();
    }

    // made after its slots are set, as a record context reads them once
    private static PatchStudio.Core.Records.RecordContext Slotted(string editorId, params int[] slots)
    {
        var armor = (Armor)FakeRecords.Armor(editorId, editorId).Record;
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)Contract.BipedSlotFlags.Of(slots) };
        return new PatchStudio.Core.Records.RecordContext(armor, "Armor", armor.FormKey.ModKey, _ => null);
    }

    private static ReplayResult Replay(Contract.IRecordContext record, params Edit[] edits) =>
        ProjectReplay.Replay([.. edits.Select(e => new AddRule(e))], PatcherSessions.Open([], null!), _ => record);
}
