// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class RecordListViewModelTests
{
    [Fact]
    public Task SearchPluginAndChangedChipsEachNarrowTheListAndAPluginChipTurnedAroundShowsTheRest() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);

        records.Search = "helmet";
        await Chips.Shows(project, "the search to match", "Iron Helmet").ConfigureAwait(true);
        records.Search = "";
        var wardrobe = await Chips.Add(records, FilterKinds.Plugin, "Wardrobe.esp").ConfigureAwait(true);
        records.Filters.CountOf(wardrobe.Values.Single()).ShouldBe(1);
        await Chips.Shows(project, "the plugin chip", "Fur Boots").ConfigureAwait(true);
        await wardrobe.Flip.Execute().ToTask().ConfigureAwait(true);
        wardrobe.Text.ShouldBe("Not Defined in: Wardrobe.esp");
        await Chips.Shows(project, "the plugin chip turned around", "Plate Cuirass", "Iron Helmet").ConfigureAwait(true);
        await wardrobe.Remove.Execute().ToTask().ConfigureAwait(true);
        records.Filters.Chips.ShouldBeEmpty();
        await project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate])]).ToTask().ConfigureAwait(true);
        var changed = await Chips.Add(records, FilterKinds.Changed, "").ConfigureAwait(true);

        await Chips.Shows(project, "only the changed armor", "Plate Cuirass").ConfigureAwait(true);
        changed.Text.ShouldBe("Edited in Project");
        changed.FlipName.ShouldBeNull();
        records.Rows.Single().Edited.ShouldBeTrue();
        records.Rows.Single().Shade.ShouldBe(RowShade.Edited);
    });

    [Fact]
    public Task AFrameworkChipNarrowsToTheRecordsItChangesOrTurnedAroundTheRest() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        game.Files("Rules", "Plate_KID.ini", $"Keyword = ArmorHeavy|Armor|0x{plate.ID:X}~Armory.esp\n");
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        const string Kid = "Keyword Item Distributor (KID)";

        var kid = await Chips.Add(records, FilterKinds.Framework, Kid).ConfigureAwait(true);
        await Chips.Shows(project, "only what KID changes", "Plate Cuirass").ConfigureAwait(true);
        await kid.Flip.Execute().ToTask().ConfigureAwait(true);
        await Chips.Shows(project, "what KID leaves alone", "Iron Helmet", "Fur Boots").ConfigureAwait(true);
    });

    [Fact]
    public Task FlaggingRowsIsOneUndoStepAndAFlagChipShowsThem() => Headless.Run(async () =>
    {
        using var game = Armory(out _);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        RecordRowViewModel[] done = [.. records.Rows.Where(r => r.Name != "Fur Boots")];
        ProjectSetup.Select(project, done);

        records.Flag(FlagKind.Done, records.ActedOn(null));
        await Ui.Until(() => done.All(r => r.Flag == FlagKind.Done), "the rows to show their flag").ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldHaveSingleItem().ShouldBeOfType<SetFlag>().Records.ShouldBe([.. done.Select(r => r.Record.FormKey)], ignoreOrder: true);
        var flag = await Chips.Add(records, FilterKinds.Flag, FlagNames.Of(FlagKind.Done)).ConfigureAwait(true);
        await Chips.Shows(project, "the flag chip", "Iron Helmet", "Plate Cuirass").ConfigureAwait(true);
        await Chips.Or(records, flag, Resources.Strings.FlagUnflagged).ConfigureAwait(true);
        await Chips.Shows(project, "done or unflagged", "Iron Helmet", "Plate Cuirass", "Fur Boots").ConfigureAwait(true);
        flag.Drop(flag.Values[1]);

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => records.Rows.Count == 0, "undone flags to fall out of the flag chip").ConfigureAwait(true);
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
    });

    [Fact]
    public Task RowsShowTheNameAfterEditsWithThePluginsNameInTheirTipAndFoundByEither() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        var row = records.Rows.Single(r => r.Record.FormKey == plate);
        row.NameBefore.ShouldBeNull();

        await project.Act.Execute([new AddRule(new Contract.Edits.Edit(plate, new Contract.Edits.SetName("Gilded Cuirass")))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => row.Name == "Gilded Cuirass", "the edited name", () => row.Name).ConfigureAwait(true);
        row.NameBefore.ShouldBe(Resources.Formats.Format(Resources.Formats.RecordsNameBefore, "Plate Cuirass"));
        records.Search = "plate cuirass";
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Gilded Cuirass"]), "the plugin's name to find it", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        records.Search = "";

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => row.Name == "Plate Cuirass", "the plugin's name back", () => row.Name).ConfigureAwait(true);
        row.NameBefore.ShouldBeNull();
    });

    [Fact]
    public Task AnOutfitChipFollowsItemsTheProjectGivesTheOutfit() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("PlateCuirass");
        cuirass.Name = "Plate Cuirass";
        var helmet = armory.Armors.AddNew("IronHelmet");
        helmet.Name = "Iron Helmet";
        var outfit = armory.Outfits.AddNew("GuardOutfit");
        outfit.Items = [cuirass.ToLink<Mutagen.Bethesda.Skyrim.IOutfitTargetGetter>()];
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 2, "the armors").ConfigureAwait(true);
        var chip = await Chips.Add(records, FilterKinds.Outfit, "GuardOutfit").ConfigureAwait(true);
        await Chips.Shows(project, "the outfit chip", "Plate Cuirass").ConfigureAwait(true);

        await project.Act.Execute([new AddRule(new Contract.Edits.Edit(outfit.FormKey, new Contract.Edits.DistributeItem(helmet.FormKey)))]).ToTask().ConfigureAwait(true);

        await Chips.Shows(project, "the given helmet in the outfit", "Iron Helmet", "Plate Cuirass").ConfigureAwait(true);
        chip.Values.Single().Key.ShouldBe(outfit.FormKey);
        await Ui.Until(() => Chips.Offer(records, FilterKinds.Outfit, "GuardOutfit") is { } guard && records.Filters.CountOf(guard) == 2, "the outfit offered with both").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Chips.Shows(project, "the helmet gone again", "Plate Cuirass").ConfigureAwait(true);
        await chip.Flip.Execute().ToTask().ConfigureAwait(true);
        await Chips.Shows(project, "what the outfit lacks", "Iron Helmet").ConfigureAwait(true);
    });

    [Fact]
    public Task RowsShowSlotsAsTheProjectLeavesThemAndFollowItsChanges() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        var row = records.Rows.Single(r => r.Record.FormKey == plate);
        await Ui.Until(() => row.BipedSlots?.SetEquals([32]) ?? false, "the plugin's slots").ConfigureAwait(true);

        await project.Act.Execute([new AddRule(new Contract.Edits.Edit(plate, new Contract.Edits.AddBipedSlot(52)))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => row.BipedSlots?.SetEquals([32, 52]) ?? false, "the added slot", () => string.Join(", ", row.BipedSlots ?? new HashSet<int>())).ConfigureAwait(true);
        row.Slots.ShouldBe("32, 52");
        row.SlotNames!.Split(Environment.NewLine).ShouldBe(["32 Body", "52 Pelvis, under (panties, genitals)"]);
        records.Rows.Single(r => r.Name == "Iron Helmet").Slots.ShouldBeNull();
        records.ShowsSlots.ShouldBeTrue();

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => row.BipedSlots?.SetEquals([32]) ?? false, "the slot undone", () => string.Join(", ", row.BipedSlots ?? new HashSet<int>())).ConfigureAwait(true);
        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        records.ShowsSlots.ShouldBeFalse();
    });

    [Fact]
    public Task AUsesChipShowsRecordsWithAnyOfItsSlotsAndTurnedAroundHidesThemAndGoesForATypeWithoutSlots() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3 && records.Rows.Count(r => r.BipedSlots is not null) == 3, "the armors and their slots").ConfigureAwait(true);

        var uses = await Chips.Add(records, FilterKinds.Uses, "32 Body").ConfigureAwait(true);
        await Chips.Shows(project, "slot 32", "Plate Cuirass").ConfigureAwait(true);
        await Chips.Or(records, uses, "37 Feet").ConfigureAwait(true);
        await Chips.Shows(project, "slot 32 or 37", "Plate Cuirass", "Fur Boots").ConfigureAwait(true);
        uses.Text.ShouldBe("Uses Slot: 32 Body or 37 Feet");
        uses.Drop(uses.Values[0]);
        await uses.Flip.Execute().ToTask().ConfigureAwait(true);
        uses.Text.ShouldBe("Doesn't Use Slot: 37 Feet");
        await Chips.Shows(project, "slot 37 unused", "Plate Cuirass", "Iron Helmet").ConfigureAwait(true);

        await project.Act.Execute([new AddRule(new Contract.Edits.Edit(plate, new Contract.Edits.AddBipedSlot(37)))]).ToTask().ConfigureAwait(true);
        await Chips.Shows(project, "the cuirass, now in slot 37, hidden", "Iron Helmet").ConfigureAwait(true);
        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        await Ui.Until(() => records.Filters.Chips.Count == 0, "the slot chip gone with the weapons").ConfigureAwait(true);
        await Chips.Shows(project, "the sword", "Iron Sword").ConfigureAwait(true);
        records.Filters.OffersOf(FilterKinds.Uses).ShouldBeEmpty();
        records.Kind = records.Kinds.Single(k => k.Name == "Armor");
        await Chips.Shows(project, "every armor again", "Plate Cuirass", "Iron Helmet", "Fur Boots").ConfigureAwait(true);
    });

    [Fact]
    public Task SlotGroupChipsPickRecordsUsingAnyOfTheirSlotsOrOnlyThem() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count(r => r.BipedSlots is not null) == 3, "the armors and their slots").ConfigureAwait(true);
        await project.Act.Execute([new AddRule(new Contract.Edits.Edit(plate, new Contract.Edits.AddBipedSlot(37)))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => records.Rows.Single(r => r.Record.FormKey == plate).BipedSlots!.Contains(37), "the cuirass in slot 37 too").ConfigureAwait(true);

        var limbs = await Chips.Add(records, FilterKinds.Uses, "Limbs").ConfigureAwait(true);
        await Chips.Shows(project, "the limbs used", "Plate Cuirass", "Fur Boots").ConfigureAwait(true);
        await limbs.Remove.Execute().ToTask().ConfigureAwait(true);
        var only = await Chips.Add(records, FilterKinds.UsesOnly, "Limbs").ConfigureAwait(true);
        await Chips.Shows(project, "only the limbs used", "Fur Boots").ConfigureAwait(true);
        await only.Flip.Execute().ToTask().ConfigureAwait(true);
        only.Text.ShouldBe("Also Uses Other Slots: Limbs");
        await Chips.Shows(project, "more than the limbs, or nothing", "Plate Cuirass", "Iron Helmet").ConfigureAwait(true);
    });

    [Fact]
    public Task ARaceChipShowsArmorsBuiltForAnyOfItsRacesOrTurnedAroundThoseBuiltForNone() => Headless.Run(async () =>
    {
        using var game = Armory(out _);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3 && records.Filters.OffersOf(FilterKinds.Race).Count == 2, "the armors and their races").ConfigureAwait(true);

        records.Filters.OffersOf(FilterKinds.Race).Select(r => (r.Text, records.Filters.CountOf(r))).ShouldBe([("Fits Race: Khajiit (KhajiitRace)", 1), ("Fits Race: Nord (NordRace)", 2)]);
        var race = await Chips.Add(records, FilterKinds.Race, "Khajiit (KhajiitRace)").ConfigureAwait(true);
        await Chips.Shows(project, "armors for Khajiit", "Plate Cuirass").ConfigureAwait(true);
        await race.Flip.Execute().ToTask().ConfigureAwait(true);
        race.Text.ShouldBe("Doesn't Fit Race: Khajiit (KhajiitRace)");
        await Chips.Shows(project, "armors not for Khajiit", "Iron Helmet", "Fur Boots").ConfigureAwait(true);
        await Chips.Or(records, race, "Nord (NordRace)").ConfigureAwait(true);
        await Chips.Shows(project, "armors for neither", "Iron Helmet").ConfigureAwait(true);

        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        await Chips.Shows(project, "the sword, the race chip gone", "Iron Sword").ConfigureAwait(true);
        records.Filters.Chips.ShouldBeEmpty();
        records.Filters.OffersOf(FilterKinds.Race).ShouldBeEmpty();
    });

    [Fact]
    public Task AKeywordChipShowsRecordsWithTheKeywordAsTheProjectLeavesThemOrTurnedAroundThoseMissingIt() => Headless.Run(async () =>
    {
        using var game = Armory(out _, heavy: true);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors").ConfigureAwait(true);
        var helmet = records.Rows.Single(r => r.Name == "Iron Helmet").Record.FormKey;

        var heavy = await Chips.Add(records, FilterKinds.Keyword, "ArmorHeavy").ConfigureAwait(true);
        await Chips.Shows(project, "the heavy armor", "Plate Cuirass").ConfigureAwait(true);
        await project.Act.Execute([new AddRule(new Contract.Edits.Edit(helmet, new Contract.Edits.AddKeyword(new Contract.Edits.KeywordForm(game.Keyword("ArmorHeavy")))))]).ToTask().ConfigureAwait(true);
        await Chips.Shows(project, "the helmet given the keyword", "Plate Cuirass", "Iron Helmet").ConfigureAwait(true);
        await heavy.Flip.Execute().ToTask().ConfigureAwait(true);
        heavy.Text.ShouldBe("Lacks Keyword: ArmorHeavy");
        await Chips.Shows(project, "the armor missing it", "Fur Boots").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Chips.Shows(project, "the helmet missing it again", "Iron Helmet", "Fur Boots").ConfigureAwait(true);
    });

    [Fact]
    public Task ATypedRaceNamesEveryRaceOfThatNameOrTheOneOfThatEditorIdAndATypedFilterNamingNoneSaysSoAndKeepsTheSearch() => Headless.Run(async () =>
    {
        using var game = Armory(out _);
        var vampire = game.Master.Races.AddNew("NordRaceVampire");
        vampire.Name = "Nord";
        var vampires = game.Mod("Vampires");
        var addon = vampires.ArmorAddons.AddNew("CapeAA");
        addon.Race.SetTo(vampire);
        var cape = vampires.Armors.AddNew("Cape");
        cape.Name = "Vampire Cape";
        cape.Armature.Add(addon);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 4 && records.Filters.OffersOf(FilterKinds.Race).Count == 3, "the armors and their races").ConfigureAwait(true);

        records.Search = "race:nord";
        await records.SubmitSearch().ConfigureAwait(true);
        records.Search.ShouldBeEmpty();
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Fits Race: Nord (NordRace) or Nord (NordRaceVampire)");
        await Chips.Shows(project, "the armors for either Nord", "Plate Cuirass", "Fur Boots", "Vampire Cape").ConfigureAwait(true);
        records.Filters.Remove(records.Filters.Chips.Single());
        records.Search = "race:NordRaceVampire";
        await records.SubmitSearch().ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Fits Race: Nord (NordRaceVampire)");
        await Chips.Shows(project, "the vampire's armor", "Vampire Cape").ConfigureAwait(true);

        foreach (var (typed, problem) in new[]
        {
            ("race:argonian", Formats.Format(Formats.ChipTypedNone, "race:argonian")),
            ("race:nordr", Formats.Format(Formats.ChipTypedMany, "race:nordr", 2)),
            ("-edited:", Formats.Format(Formats.ChipTypedNotNegatable, "-edited:")),
        })
        {
            records.Search = typed;
            await records.SubmitSearch().ConfigureAwait(true);
            (records.Search, records.TypedProblem).ShouldBe((typed, problem));
        }
        records.Filters.Chips.Count.ShouldBe(1);
        records.Search = "race:nordr";
        records.TypedProblem.ShouldBeNull();
    });

    [Fact]
    public Task KeywordsAreOfferedAsFrameworksAndTheProjectLeaveTheRecordsAndAgainAfterEachChange() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        game.Files("Rules", "Plate_KID.ini", $"Keyword = ArmorHeavy|Armor|0x{plate.ID:X}~Armory.esp\n");
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors").ConfigureAwait(true);
        await Ui.Until(() => Chips.Offer(records, FilterKinds.Keyword, "ArmorHeavy") is not null, "the keyword KID gives offered").ConfigureAwait(true);

        var helmet = records.Rows.Single(r => r.Name == "Iron Helmet").Record.FormKey;
        await project.Act.Execute([new AddRule(new Contract.Edits.Edit(helmet, new Contract.Edits.AddKeyword(new Contract.Edits.RuntimeKeyword("PS_Tagged"))))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Chips.Offer(records, FilterKinds.Keyword, "PS_Tagged") is not null, "the keyword the project gives offered").ConfigureAwait(true);
        records.Search = "kw:ps_tagged";
        await records.SubmitSearch().ConfigureAwait(true);
        await Chips.Shows(project, "the helmet the project tagged", "Iron Helmet").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Chips.Offer(records, FilterKinds.Keyword, "PS_Tagged") is null, "the undone keyword no longer offered").ConfigureAwait(true);
    });

    [Fact]
    public Task TheNameFilterKeepsRecordsWithOrWithoutANameAsTheProjectLeavesItAndANameTheProjectGivesCounts() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Named").Name = "Named";
        var plain = armory.Armors.AddNew("Plain").FormKey;
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 2, "the armors").ConfigureAwait(true);
        var named = await Chips.Offered(records, FilterKinds.Named, "").ConfigureAwait(true);
        Task Shows(string what, params string[] editorIds) =>
            Ui.Until(() => records.Rows.Select(r => r.EditorId).Order().SequenceEqual(editorIds), what, () => string.Join(", ", records.Rows.Select(r => r.EditorId)));

        records.Search = "-named:";
        await records.SubmitSearch().ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Has No Name");
        await Shows("the armor without a name", "Plain").ConfigureAwait(true);
        await Ui.Until(() => records.Filters.CountOf(named) == 1, "one armor counted with a name").ConfigureAwait(true);

        await project.Act.Execute([new AddRule(new Contract.Edits.Edit(plain, new Contract.Edits.SetName("Given")))]).ToTask().ConfigureAwait(true);
        await Shows("no armor without a name once the project names it").ConfigureAwait(true);
        await Ui.Until(() => records.Filters.CountOf(named) == 2, "both armors counted with a name").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Shows("the armor without a name again", "Plain").ConfigureAwait(true);
        records.Filters.Cycle(named);
        records.Filters.Chips.ShouldBeEmpty();
        records.Filters.Cycle(named);
        await Shows("the armor with a name", "Named").ConfigureAwait(true);
    });

    [Fact]
    public Task ThePlayableFilterKeepsRecordsFlaggedNonPlayableOrTheRest() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Plain");
        armory.Armors.AddNew("Hidden").MajorFlags |= Mutagen.Bethesda.Skyrim.Armor.MajorFlag.NonPlayable;
        armory.Armors.AddNew("Skin").MajorFlags |= Mutagen.Bethesda.Skyrim.Armor.MajorFlag.NonPlayable;
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors").ConfigureAwait(true);
        var playable = await Chips.Offered(records, FilterKinds.Playable, "").ConfigureAwait(true);
        Task Shows(string what, params string[] editorIds) =>
            Ui.Until(() => records.Rows.Select(r => r.EditorId).Order().SequenceEqual(editorIds), what, () => string.Join(", ", records.Rows.Select(r => r.EditorId)));

        records.Search = "-playable:";
        await records.SubmitSearch().ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Not Playable");
        await Shows("the armors flagged non-playable", "Hidden", "Skin").ConfigureAwait(true);
        await Ui.Until(() => records.Filters.CountOf(playable) == 1, "one armor counted playable").ConfigureAwait(true);

        records.Filters.Cycle(playable);
        records.Filters.Chips.ShouldBeEmpty();
        records.Filters.Cycle(playable);
        await Shows("the playable armor", "Plain").ConfigureAwait(true);
    });

    [Fact]
    public Task RowsWithoutAValueSortLastEitherWay() => Headless.Run(async () =>
    {
        using var game = Armory(out _);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        var view = new global::PatchStudio.Views.Projects.RecordListView { DataContext = records };
        var window = new Avalonia.Controls.Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        await Ui.Until(() => project.Session is not null && records.Rows.Count(r => r.BipedSlots is not null) == 3, "the armors and their slots").ConfigureAwait(true);
        var grid = view.FindControl<Avalonia.Controls.DataGrid>("Records")!;
        string[] Order() => [.. grid.CollectionView.Cast<RecordRowViewModel>().Select(r => r.Name)];
        Avalonia.Controls.DataGridColumn Column(string id) => grid.Columns.Single(c => (string)c.Tag! == id);

        Task Sorted(string id, System.ComponentModel.ListSortDirection direction, Func<string[], bool> done)
        {
            Column(id).Sort(direction);
            return Ui.Until(() => done(Order()), $"{id} sorted {direction}", () => string.Join(", ", Order()));
        }

        await Sorted("Slots", System.ComponentModel.ListSortDirection.Ascending, o => o.SequenceEqual(["Plate Cuirass", "Fur Boots", "Iron Helmet"])).ConfigureAwait(true);
        await Sorted("Slots", System.ComponentModel.ListSortDirection.Descending, o => o.SequenceEqual(["Fur Boots", "Plate Cuirass", "Iron Helmet"])).ConfigureAwait(true);

        records.Flag(FlagKind.Done, [.. records.Rows.Where(r => r.Name == "Iron Helmet")]);
        await Ui.Until(() => records.Rows.Single(r => r.Name == "Iron Helmet").Flag == FlagKind.Done, "the helmet flagged").ConfigureAwait(true);
        await Sorted("Flag", System.ComponentModel.ListSortDirection.Descending, o => o[0] == "Iron Helmet").ConfigureAwait(true);
        await Sorted("Flag", System.ComponentModel.ListSortDirection.Ascending, o => o[0] == "Iron Helmet").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task StackingFoldsRecordsBuiltFromTheSameMeshesUnderTheOneLoadedFirst() => Headless.Run(async () =>
    {
        using var game = Stacks();
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors").ConfigureAwait(true);
        Task Shows(string what, params string[] names) =>
            Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(names.Order()), what, () => string.Join(", ", ProjectSetup.Listed(project)));

        records.StackSameMeshes = true;
        await Shows("the cuirasses stacked", "Plate Cuirass", "Iron Helmet").ConfigureAwait(true);
        var lead = records.Rows.Single(r => r.Name == "Plate Cuirass");
        lead.StackCount.ShouldBe("(+1)");
        lead.StackNames.ShouldBe("A Tough Cuirass");
        records.Search = "tough";
        await Shows("the stack found by its other record", "Plate Cuirass").ConfigureAwait(true);
        records.Search = "";
        records.StackSameMeshes = false;
        await Shows("every armor unstacked", "Plate Cuirass", "A Tough Cuirass", "Iron Helmet").ConfigureAwait(true);
        lead.StackCount.ShouldBeNull();
    });

    [Fact]
    public Task SelectingAStackSelectsEveryRecordInIt() => Headless.Run(async () =>
    {
        using var game = Stacks();
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors").ConfigureAwait(true);
        records.StackSameMeshes = true;
        await Ui.Until(() => records.Rows.Count == 2, "the cuirasses stacked").ConfigureAwait(true);
        var lead = records.Rows.Single(r => r.Name == "Plate Cuirass");
        var tough = lead.Stacked.ShouldHaveSingleItem();

        records.ActedOn(lead).ShouldBe([lead, tough]);
        ProjectSetup.Select(project, lead);
        records.SelectedRows.ShouldBe([lead, tough]);
        records.Lines(records.SelectedRows, r => r.Name).Split(Environment.NewLine).ShouldBe(["Plate Cuirass", "A Tough Cuirass"]);
        records.Flag(FlagKind.Done, records.ActedOn(null));
        await Ui.Until(() => project.Project.Actions(TestOrder.Plain).Count == 1, "the flag recorded").ConfigureAwait(true);
        project.Project.Actions(TestOrder.Plain).Single().ShouldBeOfType<SetFlag>().Records.ShouldBe([lead.Record.FormKey, tough.Record.FormKey], ignoreOrder: true);

        records.StackSameMeshes = false;
        await Ui.Until(() => records.Rows.Count == 3, "the cuirasses unstacked").ConfigureAwait(true);
        records.SelectedRows.ShouldBe([lead]);
    });

    [Fact]
    public Task AFilterTypedBeforeItsKindsValuesAreReadWaitsForThemUnlessTheSearchChangesFirst() => Headless.Run(async () =>
    {
        var read = new TaskCompletionSource();
        using var game = Gated(out var data);
        using var records = GatedList(data, StubLookups.With(facts: async (_, listed, _) =>
        {
            await read.Task.ConfigureAwait(false);
            return Tagged(listed);
        }));
        await Listed(records, "Armor").ConfigureAwait(true);
        var problems = Problems(records);

        records.Search = "kw:gated";
        var stopped = records.SubmitSearch();
        await Ui.Until(() => records.Resolving, "the typed filter waiting for the keywords").ConfigureAwait(true);
        records.Search = "kw:gate";
        await stopped.ConfigureAwait(true);
        (records.Search, records.Resolving, records.Filters.Chips.Count).ShouldBe(("kw:gate", false, 0));

        var submitting = records.SubmitSearch();
        await Task.Delay(200, TestContext.Current.CancellationToken).ConfigureAwait(true);
        Dispatcher.UIThread.RunJobs();
        (submitting.IsCompleted, records.Resolving, records.Filters.Chips.Count).ShouldBe((false, true, 0));
        read.SetResult();
        await submitting.ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Kind.ShouldBe(FilterKinds.Keyword);
        (records.Search, records.Resolving).ShouldBe(("", false));
        await Ui.Until(() => records.Rows.Count == 1, "the gated armor kept").ConfigureAwait(true);
        problems.ShouldBeEmpty();
    });

    [Fact]
    public Task AFilterTypedWhileItsValuesAreReadIsWorkedOutAgainstTheTypeListedInstead() => Headless.Run(async () =>
    {
        var outfits = new TaskCompletionSource();
        var keywords = new TaskCompletionSource();
        using var game = Gated(out var data);
        using var records = GatedList(data, StubLookups.With(
            outfits: async () =>
            {
                await outfits.Task.ConfigureAwait(false);
                return [];
            },
            facts: async (_, listed, _) =>
            {
                await keywords.Task.ConfigureAwait(false);
                return Tagged(listed);
            }));
        await Listed(records, "Armor").ConfigureAwait(true);

        records.Search = "outfit:guard";
        var outfit = records.SubmitSearch();
        await Ui.Until(() => records.Resolving, "the typed outfit waiting for the outfits").ConfigureAwait(true);
        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        await outfit.ConfigureAwait(true);
        (records.Resolving, records.TypedProblem).ShouldBe((false, Formats.Format(Formats.ChipTypedNone, "outfit:guard")));

        await Listed(records, "Armor").ConfigureAwait(true);
        records.Search = "kw:gated";
        var keyword = records.SubmitSearch();
        await Ui.Until(() => records.Resolving, "the typed keyword waiting for the armors' keywords").ConfigureAwait(true);
        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        await Ui.Until(() => records.Rows.Count == 1 && records.Filters.Reads.Listed?.Kind.Name == "Weapon", "the weapon listed").ConfigureAwait(true);
        (keyword.IsCompleted, records.Resolving).ShouldBe((false, true));
        keywords.SetResult();
        await keyword.ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Kind.ShouldBe(FilterKinds.Keyword);
        (records.Search, records.Resolving, records.TypedProblem).ShouldBe(("", false, null));
        await Ui.Until(() => records.Rows.SingleOrDefault()?.EditorId == "Sword", "the gated weapon kept").ConfigureAwait(true);
    });

    [Fact]
    public Task AFilterTypedWhileItsValuesAreReadSaysWhyWhenTheyCannotBeReadAndStopsWhenTheRecordsCannotBe() => Headless.Run(async () =>
    {
        var read = new TaskCompletionSource();
        using var game = Gated(out var data);
        using var records = GatedList(
            data,
            StubLookups.With(facts: async (_, _, _) =>
            {
                await read.Task.ConfigureAwait(false);
                throw new InvalidOperationException("no keywords here");
            }),
            kind => kind.Name == "Weapon" ? Task.FromException<RecordCatalog>(new InvalidOperationException("no weapons here")) : Task.FromResult(RecordCatalog.Read(data, kind)));
        await Listed(records, "Armor").ConfigureAwait(true);

        records.Search = "kw:gated";
        var unread = records.SubmitSearch();
        await Ui.Until(() => records.Resolving, "the typed keyword waiting for the keywords").ConfigureAwait(true);
        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        await unread.ConfigureAwait(true);
        (records.Search, records.Resolving, records.TypedProblem, records.Filters.Chips.Count).ShouldBe(("kw:gated", false, null, 0));
        records.Error.ShouldNotBeNull().ShouldContain("no weapons here");

        await Listed(records, "Armor").ConfigureAwait(true);
        var failed = records.SubmitSearch();
        await Ui.Until(() => records.Resolving, "the typed keyword waiting for the keywords again").ConfigureAwait(true);
        read.SetResult();
        await failed.ConfigureAwait(true);
        records.Resolving.ShouldBeFalse();
        records.TypedProblem.ShouldNotBeNull().ShouldStartWith(Formats.Format(Formats.ChipOffersFailed, FilterKinds.Keyword.Name, ""));
        records.TypedProblem.ShouldContain("no keywords here");
        records.Filters.Chips.ShouldBeEmpty();
    });

    // an armor and a weapon
    private static SkyrimMo2 Gated(out GameData data)
    {
        var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("PlateCuirass");
        armory.Weapons.AddNew("Sword");
        data = GameData.Load(game.Write().Open().Source);
        return game;
    }

    private static RecordListViewModel GatedList(GameData data, FilterLookups lookups, Func<RecordKind, Task<RecordCatalog>>? read = null)
    {
        var records = new RecordListViewModel(
            read ?? (kind => Task.FromResult(RecordCatalog.Read(data, kind))),
            (_, _) => Task.FromResult<IReadOnlyList<IRecordContext>>([]),
            new Dictionary<int, string>(), [],
            (_, _, _) => Task.FromResult<IReadOnlyList<IReadOnlyList<FormKey>>>([]),
            _ => { },
            lookups, System.Reactive.Linq.Observable.Return(true), Projects.TestFilters.New());
        records.Offer([.. RecordKinds.For(GameRelease.SkyrimSE).Where(k => k.Name is "Armor" or "Weapon")]);
        return records;
    }

    private static async Task Listed(RecordListViewModel records, string kind)
    {
        records.Kind = records.Kinds.Single(k => k.Name == kind);
        await Ui.Until(() => records.Rows.Count == 1 && records.Filters.Reads.Listed?.Kind.Name == kind, $"the {kind} listed").ConfigureAwait(true);
    }

    // every record keyworded Gated
    private static RecordFacts Tagged(IReadOnlyList<RecordSummary> listed)
    {
        IReadOnlySet<string> gated = new HashSet<string> { "Gated" };
        IReadOnlyDictionary<FormKey, IReadOnlySet<string>> none = listed.ToDictionary(r => r.FormKey, _ => (IReadOnlySet<string>)new HashSet<string>());
        return new RecordFacts(listed.ToDictionary(r => r.FormKey, _ => gated), none, none, []);
    }

    // every problem the search shows from here on
    private static List<string> Problems(RecordListViewModel records)
    {
        var problems = new List<string>();
        records.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(RecordListViewModel.TypedProblem) && records.TypedProblem is { } problem)
            {
                problems.Add(problem);
            }
        };
        return problems;
    }

    // a cuirass and a helmet, and a later plugin's cuirass built from the same addon
    [Fact]
    public Task MarkingChangesFiltersAndCountsEachRowOnce() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass").FormKey;
        var data = GameData.Load(game.Write().Open().Source);
        var armor = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Armor");
        var lookups = new CountingKeys();
        IReadOnlySet<FormKey> same = new HashSet<FormKey>(lookups) { plate };
        using var records = new RecordListViewModel(
            kind => Task.FromResult(RecordCatalog.Read(data, kind)),
            (_, _) => Task.FromResult<IReadOnlyList<IRecordContext>>([]),
            new Dictionary<int, string>(), [],
            (_, _, _) => Task.FromResult<IReadOnlyList<IReadOnlyList<FormKey>>>([]),
            _ => { },
            StubLookups.With(sameMeshes: (_, _, _) => Task.FromResult(same)), System.Reactive.Linq.Observable.Return(true), Projects.TestFilters.New());
        records.Offer([armor]);
        records.Kind = armor;
        await Ui.Until(() => records.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        records.SelectedRows = [.. records.Rows];
        records.NarrowToSameMeshes();
        await Settled(() => lookups.Hashed > 1).ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Kind.ShouldBe(FilterKinds.SameMeshes);
        var before = lookups.Hashed;

        records.Mark(_ => true, _ => FlagKind.None);
        await Settled(() => lookups.Hashed > before).ConfigureAwait(true);

        // once to filter the rows, once to count the filters' values
        (lookups.Hashed - before).ShouldBe(2);
        records.Rows.ShouldHaveSingleItem().Edited.ShouldBeTrue();

        // every filter that was coming has come once none comes for a while
        async Task Settled(Func<bool> begun)
        {
            await Ui.Until(begun, "the rows to be filtered").ConfigureAwait(true);
            for (var (seen, quiet) = (lookups.Hashed, 0); quiet < 30; quiet = lookups.Hashed == seen ? quiet + 1 : 0, seen = lookups.Hashed)
            {
                Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                await Task.Delay(10, TestContext.Current.CancellationToken).ConfigureAwait(true);
            }
        }
    });

    private static SkyrimMo2 Stacks()
    {
        var game = new SkyrimMo2("ArmorHeavy");
        var armory = game.Mod("Armory");
        var addon = armory.ArmorAddons.AddNew("PlateAA");
        addon.WorldModel = new Mutagen.Bethesda.Plugins.Records.GenderedItem<Mutagen.Bethesda.Skyrim.Model?>(new Mutagen.Bethesda.Skyrim.Model { File = "armor/plate.nif" }, null);
        var cuirass = armory.Armors.AddNew("PlateCuirass");
        cuirass.Name = "Plate Cuirass";
        cuirass.Armature.Add(addon);
        armory.Armors.AddNew("IronHelmet").Name = "Iron Helmet";
        var tough = game.Mod("Stats").Armors.AddNew("ToughCuirass");
        tough.Name = "A Tough Cuirass";
        tough.Armature.Add(addon);
        return game;
    }

    // two armors in one plugin and one in another, and a sword; the cuirass takes slot 32, the boots 37
    [Fact]
    public Task ASelectionKeepsTheTypeItsRowsWereListedAsWhileAnotherTypeIsStillBeingRead() => Headless.Run(async () =>
    {
        using var game = Armory(out _);
        var modlist = game.Write();
        var session = await Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), [])).ConfigureAwait(true);
        var queries = new ProjectQueries(Task.FromResult(session));
        var armor = session.Records.Kind("Armor");
        var weapon = session.Records.Kind("Weapon");
        var weapons = new TaskCompletionSource();
        // every selection and every lookup of the listed rows, with the type each was paired with
        List<(RecordKind? Kind, IReadOnlyList<RecordSummary> Records)> targets = [];
        using var records = HeldList(session, weapon, weapons.Task, (kind, listed) =>
        {
            targets.Add((kind, listed));
            return queries.ListedAsync(kind, listed);
        }, queries.FactsAsync);
        using var watching = records.WhenAnyValue(r => r.SelectedRows).Subscribe(rows =>
        {
            var target = new TraitsTarget(rows);
            targets.Add((target.Kind, [.. target.Rows.Select(r => r.Record)]));
        });
        records.Kind = armor;
        await Ui.Until(() => records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        records.SelectedRows = [records.Rows[0]];
        records.Selected = records.Rows[0];

        records.Kind = weapon;
        records.Mark(_ => true, _ => FlagKind.None);
        records.RefreshListed();
        Dispatcher.UIThread.RunJobs();

        new TraitsTarget(records.SelectedRows).Kind.ShouldBe(armor);
        records.Selected!.Kind.ShouldBe(armor);
        await Ui.Until(() => targets.Count(t => t.Kind == armor && t.Records.Count == 3) == 2, "the armors' names to be read again").ConfigureAwait(true);
        weapons.SetResult();
        await Ui.Until(() => records.Rows.Count == 1, "the sword to be listed").ConfigureAwait(true);
        records.Rows.Single().Kind.ShouldBe(weapon);
        targets.ShouldAllBe(t => t.Records.All(r => session.Catalog(t.Kind!).Find(r.FormKey) == r));
        new TraitsTarget(records.SelectedRows).Rows.ShouldBeEmpty();
    });

    [Fact]
    public Task FindingAFrameworksChangesLeavesTheReadOfAnotherTypeShownAsRunning() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        var modlist = game.Write();
        var session = await Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), [])).ConfigureAwait(true);
        var queries = new ProjectQueries(Task.FromResult(session));
        var weapon = session.Records.Kind("Weapon");
        var weapons = new TaskCompletionSource();
        var sword = session.Catalog(weapon).Records.Single().FormKey;
        static IReadOnlyDictionary<Mutagen.Bethesda.Plugins.FormKey, IReadOnlySet<string>> None(IReadOnlyList<RecordSummary> listed) =>
            listed.ToDictionary(r => r.FormKey, _ => (IReadOnlySet<string>)new HashSet<string>());
        using var records = HeldList(session, weapon, weapons.Task, queries.ListedAsync, (_, listed, _) => Task.FromResult(new RecordFacts(
            None(listed), None(listed), listed.ToDictionary(r => r.FormKey, r => (IReadOnlySet<string>)(r.FormKey == plate || r.FormKey == sword ? new HashSet<string> { "Gated" } : [])), [])));
        records.Kind = session.Records.Kind("Armor");
        await Ui.Until(() => records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        var gated = await Chips.Offered(records, FilterKinds.Framework, "Gated").ConfigureAwait(true);

        records.Kind = weapon;
        records.Filters.Add(gated);
        await Ui.Until(() => records.Rows.Count == 1, "the framework's changes to narrow the list").ConfigureAwait(true);

        records.Status.ShouldBe(Formats.Format(Formats.Reading, "Weapon"));
        weapons.SetResult();
        await Ui.Until(() => records.Rows.Count == 1 && records.Rows[0].Kind == weapon, "the sword to be listed").ConfigureAwait(true);
        records.Status.ShouldBeNull();
    });

    // a list over the session's records whose read of one type waits for the gate
    private static RecordListViewModel HeldList(
        ProjectSession session, RecordKind held, Task gate, Func<RecordKind, IReadOnlyList<RecordSummary>, Task<IReadOnlyList<IRecordContext>>> listed,
        Func<RecordKind, IReadOnlyList<RecordSummary>, CancellationToken, Task<RecordFacts>> facts)
    {
        var queries = new ProjectQueries(Task.FromResult(session));
        return new RecordListViewModel(
            async kind =>
            {
                if (kind == held)
                {
                    await gate.ConfigureAwait(false);
                }
                return session.Catalog(kind);
            },
            listed, new Dictionary<int, string>(), [], queries.StacksAsync, _ => { }, queries.Filters with { Facts = facts }, System.Reactive.Linq.Observable.Return(true), Projects.TestFilters.New());
    }

    private static SkyrimMo2 Armory(out Mutagen.Bethesda.Plugins.FormKey plate, bool heavy = false)
    {
        var game = new SkyrimMo2("ArmorHeavy");
        var nord = game.Master.Races.AddNew("NordRace");
        nord.Name = "Nord";
        var khajiit = game.Master.Races.AddNew("KhajiitRace");
        khajiit.Name = "Khajiit";
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("PlateCuirass");
        var plateAddon = armory.ArmorAddons.AddNew("PlateAA");
        plateAddon.Race.SetTo(nord);
        plateAddon.AdditionalRaces.Add(khajiit);
        cuirass.Armature.Add(plateAddon);
        cuirass.Name = "Plate Cuirass";
        if (heavy)
        {
            cuirass.Keywords = [game.Master.Keywords.Single().ToLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>()];
        }
        cuirass.BodyTemplate = new Mutagen.Bethesda.Skyrim.BodyTemplate { FirstPersonFlags = (Mutagen.Bethesda.Skyrim.BipedObjectFlag)Contract.BipedSlotFlags.Of([32]) };
        armory.Armors.AddNew("IronHelmet").Name = "Iron Helmet";
        armory.Weapons.AddNew("IronSword").Name = "Iron Sword";
        var wardrobe = game.Mod("Wardrobe");
        var boots = wardrobe.Armors.AddNew("FurBoots");
        boots.Name = "Fur Boots";
        var bootsAddon = wardrobe.ArmorAddons.AddNew("FurBootsAA");
        bootsAddon.Race.SetTo(nord);
        boots.Armature.Add(bootsAddon);
        boots.BodyTemplate = new Mutagen.Bethesda.Skyrim.BodyTemplate { FirstPersonFlags = (Mutagen.Bethesda.Skyrim.BipedObjectFlag)Contract.BipedSlotFlags.Of([37]) };
        plate = cuirass.FormKey;
        return game;
    }
}
