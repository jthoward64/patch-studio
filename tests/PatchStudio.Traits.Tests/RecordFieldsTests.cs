// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits;
using Shouldly;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.Tests.Traits;

public sealed class RecordFieldsTests
{
    [Fact]
    public Task ShowsWhatTheSelectionHoldsAndSettingAFieldReplacesItsManualValueOnEachRecordAsOneStep() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = await Opened(game).ConfigureAwait(true);
        var rows = project.Records!.Rows.ToArray();
        ProjectSetup.Select(project, rows);
        var record = project.Traits!.Record;
        var weight = record.Numbers.Single(n => n.Label == Resources.Strings.EditWeight);
        var damage = record.Numbers.Single(n => n.Label == Resources.Strings.EditDamage);
        await Ui.Until(() => record.HasSelection && weight.Mixed, "the differing weights to show as mixed").ConfigureAwait(true);
        (record.Name.Mixed, record.Name.Text, weight.Placeholder, damage.Applies).ShouldBe((true, "", Resources.Strings.TraitsMixed, false));

        record.Prefix.Text = "[X]";
        await record.Prefix.Commit.Execute().ToTask().ConfigureAwait(true);
        weight.Text = "12";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => weight is { Mixed: false, Text: "12" }, "the weight both now share").ConfigureAwait(true);
        weight.Text = "14";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => weight.Text == "14" && ManualWeights(project).All(w => w == 14), "the new weight in place of the old").ConfigureAwait(true);

        ManualWeights(project).Count.ShouldBe(2);
        project.Session!.Replay.Edits.Select(e => e.Edit.Change).OfType<AddNameTag>().Select(t => t.Text).ShouldBe(["[X]", "[X]"]);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => weight.Text == "12", "undo to bring back the earlier weight").ConfigureAwait(true);
        await record.Clear.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Replay.Edits.Count == 0 && weight.Mixed, "the manual edits to be taken back").ConfigureAwait(true);
        rows.ShouldAllBe(r => !r.Edited);
    });

    [Fact]
    public Task AWeightThatIsNotANumberIsRefusedAndKeptForCorrecting() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = await Opened(game).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var record = project.Traits!.Record;
        var weight = record.Numbers.Single(n => n.Label == Resources.Strings.EditWeight);
        await Ui.Until(() => weight.Text == "30", "the plate's weight").ConfigureAwait(true);

        weight.Text = "heavy";
        await Should.ThrowAsync<FormatException>(weight.Commit.Execute().ToTask()).ConfigureAwait(true);

        // a command's error reaches the message on the UI thread's queue, after the command has thrown
        await Ui.Until(() => record.Message is not null, "the refusal's message").ConfigureAwait(true);
        record.Message.ShouldNotBeNull().ShouldContain(Resources.Strings.EditWeight);
        weight.Text.ShouldBe("heavy");
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        ProjectSetup.Select(project, project.Records.Rows[1]);
        await Ui.Until(() => record.Message is null, "the message to go with the selection").ConfigureAwait(true);
    });

    [Fact]
    public Task ADecimalTypedForAWholeNumberIsRoundedInTheFieldAndTheProjectEachTime() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = await Opened(game).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var numbers = project.Traits!.Record.Numbers;
        await Ui.Until(() => numbers.Any(n => n is { Applies: true, Text: "30" }), "the plate's numbers").ConfigureAwait(true);
        var value = numbers.Single(n => n.Applies && n.Label == Resources.Strings.EditValue);

        foreach (var typed in (string[])["12.5", "13.4"])
        {
            value.Text = typed;
            await value.Commit.Execute().ToTask().ConfigureAwait(true);

            await Ui.Until(() => value.Text == "13", $"{typed} to show rounded").ConfigureAwait(true);
            project.Session!.Replay.Edits.Select(e => e.Edit.Change).ShouldBe([new SetField(RecordField.Value, 13)]);
        }
    });

    [Fact]
    public Task AStaticNoWriterCanNameShowsNoNameFieldsAndSaysNoTraitsApply() => Headless.Run(async () =>
    {
        using var game = Armory();
        game.Mod("Armory").Statics.AddNew("KhajiitTentLarge");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Kinds.Count > 0, "the project to open").ConfigureAwait(true);
        var traits = project.Traits!;
        traits.EmptyText.ShouldBe(Resources.Strings.TraitsEmpty);
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Static");
        await Ui.Until(() => project.Records.Rows.Count == 1, "the tent to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records.Rows[0]);
        var record = traits.Record;
        await Ui.Until(() => record.HasSelection, "the tent selected").ConfigureAwait(true);

        (record.Name.Applies, record.Prefix.Applies, record.Suffix.Applies).ShouldBe((false, false, false));
        (traits.Empty, traits.EmptyText).ShouldBe((true, Resources.Strings.TraitsNoneApply));
        record.HasManualEdits.ShouldBeFalse();
        (await record.Clear.CanExecute.FirstAsync()).ShouldBeFalse();
    });

    [Fact]
    public Task RemovingManualEditsIsOfferedOnlyOnceTheSelectionHasOne() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = await Opened(game).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var record = project.Traits!.Record;
        await Ui.Until(() => record.Name is { Applies: true, Text: "Plate Cuirass" }, "the plate's name").ConfigureAwait(true);
        (await record.Clear.CanExecute.FirstAsync()).ShouldBeFalse();

        record.Suffix.Text = "!!!!";
        await record.Suffix.Commit.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => record.HasManualEdits, "the suffix to count as a manual edit").ConfigureAwait(true);
        (await record.Clear.CanExecute.FirstAsync()).ShouldBeTrue();
    });

    [Fact]
    public Task TextNoRecordTookGoesBackToWhatTheRecordsHold() => Headless.Run(async () =>
    {
        var field = new RecordFieldViewModel("Name", _ => Task.FromResult(false));
        field.Show(true, "Tent", false);
        field.Text = "Cat Tent";

        await field.Commit.Execute().ToTask().ConfigureAwait(true);

        field.Text.ShouldBe("Tent");
        field.Show(true, "Tent", false);
        field.Text.ShouldBe("Tent");
    });

    [Fact]
    public Task WhatTheRecordsAreShownToHoldWhileTextIsSetStandsOverTheText() => Headless.Run(async () =>
    {
        RecordFieldViewModel field = null!;
        field = new RecordFieldViewModel("Value", _ =>
        {
            field.Show(true, "13", false);
            return Task.FromResult(true);
        });
        field.Show(true, "0", false);
        field.Text = "12.5";

        await field.Commit.Execute().ToTask().ConfigureAwait(true);

        (field.Text, field.HasTyped).ShouldBe(("13", false));
    });

    [Fact]
    public Task EmptyingAFieldTakesBackItsManualValue() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = await Opened(game).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var name = project.Traits!.Record.Name;
        await Ui.Until(() => name.Text == "Plate Cuirass", "the plate's name").ConfigureAwait(true);
        name.Text = "Steel Plate";
        await name.Commit.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Replay.Edits.Count == 1, "the new name").ConfigureAwait(true);

        name.Text = "";
        await name.Commit.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => name.Text == "Plate Cuirass", "the plugin's name back").ConfigureAwait(true);
        project.Session!.Replay.Edits.ShouldBeEmpty();
    });

    [Fact]
    public Task SlotsShowAsChipsThatFillRemoveAndAddOnEverySelectedArmor() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("PlateCuirass");
        (plate.Name, plate.BodyTemplate) = ("Plate Cuirass", new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body });
        var helmet = armory.Armors.AddNew("IronHelmet");
        (helmet.Name, helmet.BodyTemplate) = ("Iron Helmet", new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Head | BipedObjectFlag.Hair });
        using var project = await Opened(game).ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows]);
        var slots = project.Traits!.Record.Slots;
        await Ui.Until(() => slots.Chips.Count == 3, "the three slots the armors hold").ConfigureAwait(true);
        slots.Chips.Select(c => (c.Slot, c.IsPartial)).ShouldBe([(30, true), (31, true), (32, true)]);
        slots.Chips[0].Label.ShouldBe("30 Head");

        await slots.Change.Execute(slots.Chips.Single(c => c.Slot == 32).Fill).ToTask().ConfigureAwait(true);
        await Ui.Until(() => slots.Chips.Any(c => c is { Slot: 32, IsPartial: false }), "body on both").ConfigureAwait(true);
        await slots.Change.Execute(new ChipChange<int>(31, false)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => slots.Chips.All(c => c.Slot != 31), "hair taken off").ConfigureAwait(true);
        slots.Adding = slots.Choices.Single(c => c.Slot == 52);
        await Ui.Until(() => slots.Chips.Any(c => c is { Slot: 52, IsPartial: false }), "slot 52 added to both").ConfigureAwait(true);

        project.Session!.Replay.Edits.Select(e => e.Edit.Change).Count(c => c is AddBipedSlot or RemoveBipedSlot).ShouldBe(4);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => slots.Chips.All(c => c.Slot != 52), "undo to take slot 52 back off").ConfigureAwait(true);
    });

    [Fact]
    public Task PicksACellsLocationFromTheLocationsTheProjectCreatedOnesIncludedAndALocationsParent() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var mod = game.Mod("Hamlet");
        var hold = mod.Locations.AddNew("HoldLocation");
        hold.Name = "The Hold";
        var town = mod.Locations.AddNew("TownLocation");
        town.Name = "Town";
        var inn = new Cell(mod) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        inn.Location.SetTo(town);
        var shack = new Cell(mod) { EditorID = "Shack", Flags = Cell.Flag.IsInteriorCell };
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [inn, shack] }] });
        mod.Armors.AddNew("Filler1");
        mod.Armors.AddNew("Filler2");
        using var project = await Opened(game).ConfigureAwait(true);
        var created = new FormKey(ProjectRecords.Plugin, 0x800);
        await project.Act.Execute([new CreateRecord("Location", created, "CampLocation"), new AddRule(new Edit(created, new SetName("Camp")))]).ToTask().ConfigureAwait(true);
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Cell");
        await Ui.Until(() => project.Records.Rows.Select(r => r.Record.EditorId).Order().SequenceEqual(["Inn", "Shack"]), "the cells to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records.Rows]);
        var record = project.Traits!.Record;
        var location = record.Links.Single(l => l.Link == RecordLink.Location);
        var parent = record.Links.Single(l => l.Link == RecordLink.ParentLocation);
        await Ui.Until(() => location is { Applies: true, Mixed: true }, "the cells' differing locations").ConfigureAwait(true);

        parent.Applies.ShouldBeFalse();
        location.Choices.Select(c => c.Label).ShouldBe([Resources.Strings.EditLinkNone, "Camp (CampLocation)", "The Hold (HoldLocation)", "Town (TownLocation)"]);
        location.Selected = location.Choices.Single(c => c.Form == created);
        await Ui.Until(() => LinkEdits(project).Count(e => e.Change == new SetLink(RecordLink.Location, created)) == 2, "both cells in the camp").ConfigureAwait(true);
        await Ui.Until(() => location is { Mixed: false, Selected.Form: { } form } && form == created, "the camp shown").ConfigureAwait(true);
        location.Selected = location.Choices[0];
        await Ui.Until(() => LinkEdits(project).Count(e => e.Change == new SetLink(RecordLink.Location, null)) == 2, "both cells in no location").ConfigureAwait(true);

        LinkEdits(project).ShouldBe([new Edit(inn.FormKey, new SetLink(RecordLink.Location, null)), new Edit(shack.FormKey, new SetLink(RecordLink.Location, null))], ignoreOrder: true);
        location.Selected.ShouldBe(location.Choices[0]);
        project.Records.Kind = project.Records.Kinds.Single(k => k.Name == "Location");
        await Ui.Until(() => project.Records.Rows.Count == 3 && project.Records.Rows.Any(r => r.Record.FormKey == created), "the locations, the created one included").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records.Rows.Single(r => r.Record.FormKey == town.FormKey));
        await Ui.Until(() => parent is { Applies: true, Selected.Form: null } && !location.Applies, "the town's empty parent").ConfigureAwait(true);
        parent.Selected = parent.Choices.Single(c => c.Form == hold.FormKey);
        await Ui.Until(() => LinkEdits(project).Contains(new Edit(town.FormKey, new SetLink(RecordLink.ParentLocation, hold.FormKey))), "the town under the hold").ConfigureAwait(true);
    });

    [Fact]
    public Task ShowsAFlagTheCellsDifferOnAsMixedAndClickingItTurnsItOnForBoth() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var mod = game.Mod("Hamlet");
        var hall = new Cell(mod) { EditorID = "Hall", Flags = Cell.Flag.IsInteriorCell | Cell.Flag.PublicArea };
        var cellar = new Cell(mod) { EditorID = "Cellar", Flags = Cell.Flag.IsInteriorCell };
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [hall, cellar] }] });
        mod.Armors.AddNew("Filler1");
        mod.Armors.AddNew("Filler2");
        using var project = await Opened(game).ConfigureAwait(true);
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Cell");
        await Ui.Until(() => project.Records.Rows.Select(r => r.Record.EditorId).Order().SequenceEqual(["Cellar", "Hall"]), "the cells to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records.Rows]);
        var record = project.Traits!.Record;
        var publicArea = record.Flags.Single(f => f.Flag == RecordFlagKind.PublicArea);
        await Ui.Until(() => record.HasFlags && publicArea is { Applies: true, IsChecked: null }, "public area mixed").ConfigureAwait(true);

        record.Flags.Single(f => f.Flag == RecordFlagKind.SunlightShadows).Applies.ShouldBeFalse();
        publicArea.IsChecked = true;
        await Ui.Until(() => project.Session!.Replay.Edits.Select(e => e.Edit).SequenceEqual([new Edit(cellar.FormKey, new SetRecordFlag(RecordFlagKind.PublicArea, true))]), "the cellar made public").ConfigureAwait(true);
        await Ui.Until(() => publicArea.IsChecked == true, "public area on for both").ConfigureAwait(true);
    });

    [Fact]
    public Task ShowsArmorsAttachParentSlotsAsChipsAndOffersOnlyAttachPointKeywordsToAdd() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        tree.Dir("game/Data");
        Mutagen.Bethesda.Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(
            new Mutagen.Bethesda.Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4), tree.Path("game/Data/Fallout4.esm"));
        var gear = new Mutagen.Bethesda.Fallout4.Fallout4Mod(ModKey.FromFileName("Gear.esp"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        var lining = gear.Keywords.AddNew("ap_armor_Lining");
        lining.Type = Mutagen.Bethesda.Fallout4.Keyword.TypeEnum.AttachPoint;
        var entry = gear.Keywords.AddNew("ap_any_ECO_EE");
        entry.Type = Mutagen.Bethesda.Fallout4.Keyword.TypeEnum.AttachPoint;
        gear.Keywords.AddNew("ECO_HasEntryPoint");
        var lined = gear.Armors.AddNew("LinedVest");
        lined.AttachParentSlots = [lining.ToLink()];
        var plain = gear.Armors.AddNew("PlainVest");
        Mutagen.Bethesda.Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(gear, tree.Path("game/Data/Gear.esp"));
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Gear.esp\n")));
        using var project = ProjectSetup.Open(modlist);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows]);
        var slots = project.Traits!.Record.AttachSlots;
        await Ui.Until(() => slots.Applies && slots.Chips.Count == 1, "the lining slot").ConfigureAwait(true);

        slots.Chips.Select(c => (c.Slot, c.Label, c.IsPartial)).ShouldBe([(lining.FormKey, "ap_armor_Lining", true)]);
        slots.Choices.Select(c => c.Label).ShouldBe(["ap_any_ECO_EE"]);
        slots.Adding = slots.Choices.Single();
        await Ui.Until(() => slots.Chips.Any(c => c is { Label: "ap_any_ECO_EE", IsPartial: false }), "the entry point slot on both").ConfigureAwait(true);
        await slots.Change.Execute(slots.Chips.Single(c => c.Slot == lining.FormKey).Fill).ToTask().ConfigureAwait(true);
        await Ui.Until(() => slots.Chips.All(c => !c.IsPartial), "the lining slot on both").ConfigureAwait(true);

        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldBe(
        [
            new Edit(lined.FormKey, new AddAttachParentSlot(entry.FormKey)),
            new Edit(plain.FormKey, new AddAttachParentSlot(entry.FormKey)),
            new Edit(plain.FormKey, new AddAttachParentSlot(lining.FormKey)),
        ], ignoreOrder: true);
    });

    [Fact]
    public Task FillsAnEmptyAmmoPropertyWithAFormOfTheTypeTheLoadOrderGivesItAndRemovesAnotherFromItsMod() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        tree.Dir("game/Data");
        Mutagen.Bethesda.Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(
            new Mutagen.Bethesda.Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4), tree.Path("game/Data/Fallout4.esm"));
        var gear = new Mutagen.Bethesda.Fallout4.Fallout4Mod(ModKey.FromFileName("Gear.esp"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        var shells = gear.Ammunitions.AddNew("AmmoShells");
        static Mutagen.Bethesda.Fallout4.ObjectModFormLinkIntProperty<Mutagen.Bethesda.Fallout4.Weapon.Property> Ammo(FormKey form) => new()
        {
            Property = Mutagen.Bethesda.Fallout4.Weapon.Property.Ammo,
            Record = new FormLink<Mutagen.Bethesda.Fallout4.IFallout4MajorRecordGetter>(form),
            FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FormLinkFunctionType.Set,
        };
        var heavy = new Mutagen.Bethesda.Fallout4.WeaponModification(gear) { EditorID = "mod_Heavy" };
        heavy.Properties.Add(new Mutagen.Bethesda.Fallout4.ObjectModFloatProperty<Mutagen.Bethesda.Fallout4.Weapon.Property>
        {
            Property = Mutagen.Bethesda.Fallout4.Weapon.Property.Weight,
            Value = 2,
        });
        var conversion = new Mutagen.Bethesda.Fallout4.WeaponModification(gear) { EditorID = "mod_ECO_W_AC_Shells" };
        conversion.Properties.Add(Ammo(FormKey.Null));
        var loaded = new Mutagen.Bethesda.Fallout4.WeaponModification(gear) { EditorID = "mod_Loaded" };
        loaded.Properties.Add(Ammo(shells.FormKey));
        foreach (var mod in new[] { heavy, conversion, loaded })
        {
            gear.ObjectModifications.Add(mod);
        }
        Mutagen.Bethesda.Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(gear, tree.Path("game/Data/Gear.esp"));
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Gear.esp\n")));
        using var project = ProjectSetup.Open(modlist);
        await Ui.Until(() => project.Session is not null && project.Records!.Kinds.Count > 0, "the project to open").ConfigureAwait(true);
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "WeaponModification");
        await Ui.Until(() => project.Records.Rows.Count == 3, "the weapon mods to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records.Rows]);
        var properties = project.Traits!.Record.Properties;
        await Ui.Until(() => properties.Applies && properties.Rows.Count == 3, "the mods' properties").ConfigureAwait(true);
        var empty = new ObjectModProperty("Ammo", ObjectModValueType.FormInt, ObjectModFunction.Set);
        var weight = new ObjectModProperty("Weight", ObjectModValueType.Number, ObjectModFunction.Set, 2);

        properties.Rows.Select(r => (r.Property, r.IsPartial)).ShouldBe(
            [(empty, true), (empty with { Form = shells.FormKey }, true), (weight, true)], ignoreOrder: true);
        properties.Names.ShouldContain("Ammo");
        properties.Name = "Ammo";
        await Ui.Until(() => properties is { Type.Type: ObjectModValueType.FormInt, FormKind.Kind.Name: "Ammunition" } && properties.FormChoices.Count == 2, "the ammo forms").ConfigureAwait(true);
        properties.TakesNumber.ShouldBeFalse();
        await properties.Edit.Execute(properties.Rows.Single(r => r.Property == empty)).ToTask().ConfigureAwait(true);
        properties.Form = properties.FormChoices.Single(c => c.Form == shells.FormKey);
        await properties.Replace.Execute().ToTask().ConfigureAwait(true);
        await properties.Change.Execute(properties.Rows.Single(r => r.Property == weight).Remove).ToTask().ConfigureAwait(true);
        await Ui.Until(() => properties.Rows.Count == 1, "only the filled ammo left").ConfigureAwait(true);

        (properties.Rows.Single().Property, properties.Rows.Single().IsPartial).ShouldBe((empty with { Form = shells.FormKey }, true));
        properties.Editing.ShouldBeNull();
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldBe(
        [
            new Edit(conversion.FormKey, new RemoveObjectModProperty(empty)),
            new Edit(conversion.FormKey, new AddObjectModProperty(empty with { Form = shells.FormKey })),
            new Edit(heavy.FormKey, new RemoveObjectModProperty(weight)),
        ], ignoreOrder: true);
    });

    private static List<Edit> LinkEdits(ProjectViewModel project) => [.. project.Session!.Replay.Edits.Select(e => e.Edit).Where(e => e.Change is SetLink)];

    private static List<double> ManualWeights(ProjectViewModel project) =>
        [.. project.Session!.Replay.Edits.Select(e => e.Edit.Change).OfType<SetField>().Where(f => f.Field == RecordField.Weight).Select(f => f.Value)];

    private static SkyrimMo2 Armory()
    {
        var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Weight) = ("Plate Cuirass", 30);
        var helmet = armory.Armors.AddNew("IronHelmet");
        (helmet.Name, helmet.Weight) = ("Iron Helmet", 5);
        return game;
    }

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game)
    {
        var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        return project;
    }
}
