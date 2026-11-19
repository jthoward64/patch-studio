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
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class RecordListViewModelTests
{
    [Fact]
    public Task SearchPluginAndChangedOnlyEachNarrowTheList() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);

        records.Search = "helmet";
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Iron Helmet"]), "the search to match", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        records.Search = "";
        records.Plugin = records.Plugins.Single(p => p.Plugin?.FileName == "Wardrobe.esp");
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Fur Boots"]), "the plugin filter", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        records.Plugin = records.Plugins[0];
        await project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate])]).ToTask().ConfigureAwait(true);
        records.ChangedOnly = true;

        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Plate Cuirass"]), "only the changed armor", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        records.Rows.Single().Edited.ShouldBeTrue();
        records.Rows.Single().Shade.ShouldBe(RowShade.Edited);
    });

    [Fact]
    public Task TheListNarrowsToTheRecordsAFrameworkChangesAndOffersNoFrameworkWithPluginsOnly() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        game.Files("Rules", "Plate_KID.ini", $"Keyword = ArmorHeavy|Armor|0x{plate.ID:X}~Armory.esp\n");
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        const string Kid = "Keyword Item Distributor (KID)";

        records.HasFrameworks.ShouldBeTrue();
        records.Framework.ShouldBe(records.Frameworks[0]);
        records.Framework = records.Frameworks.Single(f => f.Framework == Kid);
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Plate Cuirass"]), "only what KID changes", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        records.ActiveFilters.ShouldBe(1);
        records.Framework = records.Frameworks[0];
        await Ui.Until(() => ProjectSetup.Listed(project).Count == 3, "every armor again").ConfigureAwait(true);

        await project.SetPluginsOnly.Execute(true).ToTask().ConfigureAwait(true);
        (records.HasFrameworks, records.Framework).ShouldBe((false, null));
    });

    [Fact]
    public Task FlaggingRowsIsOneUndoStepAndTheFlagFilterShowsThem() => Headless.Run(async () =>
    {
        using var game = Armory(out _);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        RecordRowViewModel[] done = [.. records.Rows.Where(r => r.Name != "Fur Boots")];
        ProjectSetup.Select(project, done);

        records.Flag(FlagKind.Done, records.ActedOn(null));
        await Ui.Until(() => done.All(r => r.Flag == FlagKind.Done), "the rows to show their flag").ConfigureAwait(true);

        project.Project.Actions.ShouldHaveSingleItem().ShouldBeOfType<SetFlag>().Records.ShouldBe([.. done.Select(r => r.Record.FormKey)], ignoreOrder: true);
        records.FlagChoices.Single(c => c.Flag == FlagKind.Done).IsChecked = true;
        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Iron Helmet", "Plate Cuirass"]), "the flag filter", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        records.FlagSummary.ShouldNotBe(Resources.Strings.RecordsAnyFlag);

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => records.Rows.Count == 0, "undone flags to fall out of the flag filter").ConfigureAwait(true);
        project.Project.Actions.ShouldBeEmpty();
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
    public Task TheOutfitFilterFollowsItemsTheProjectGivesTheOutfitAndKeepsItsPick() => Headless.Run(async () =>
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
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 2 && records.Outfits.Count == 2, "the armors and the outfit").ConfigureAwait(true);
        records.Outfit = records.Outfits[1];
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Plate Cuirass"]), "the outfit filter", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);

        await project.Act.Execute([new AddRule(new Contract.Edits.Edit(outfit.FormKey, new Contract.Edits.DistributeItem(helmet.FormKey)))]).ToTask().ConfigureAwait(true);

        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Iron Helmet", "Plate Cuirass"]), "the given helmet in the outfit", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        records.Outfit!.Outfit!.Outfit.ShouldBe(outfit.FormKey);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Plate Cuirass"]), "the helmet gone again", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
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
    public Task SlotsIncludedShowRecordsWithAnyOfThemAndSlotsExcludedHideThem() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3 && records.Rows.Count(r => r.BipedSlots is not null) == 3, "the armors and their slots").ConfigureAwait(true);
        SlotChoice Slot(int slot) => records.SlotChoices.Single(c => c.Slot == slot);
        Task Shows(string what, params string[] names) =>
            Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(names.Order()), what, () => string.Join(", ", ProjectSetup.Listed(project)));

        Slot(32).Cycle();
        await Shows("slot 32 included", "Plate Cuirass").ConfigureAwait(true);
        Slot(37).Cycle();
        await Shows("slot 32 or 37", "Plate Cuirass", "Fur Boots").ConfigureAwait(true);
        records.SlotSummary.ShouldBe("+32 +37");
        records.ClearSlots();
        Slot(37).Use = SlotUse.Exclude;
        await Shows("slot 37 excluded", "Plate Cuirass", "Iron Helmet").ConfigureAwait(true);
        records.SlotSummary.ShouldBe("-37");

        await project.Act.Execute([new AddRule(new Contract.Edits.Edit(plate, new Contract.Edits.AddBipedSlot(37)))]).ToTask().ConfigureAwait(true);
        await Shows("the cuirass, now in slot 37, excluded", "Iron Helmet").ConfigureAwait(true);
        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        await Shows("weapons, which slots never narrow", "Iron Sword").ConfigureAwait(true);
        records.Kind = records.Kinds.Single(k => k.Name == "Armor");
        records.ClearSlots();
        await Shows("every armor once cleared", "Plate Cuirass", "Iron Helmet", "Fur Boots").ConfigureAwait(true);
        records.SlotSummary.ShouldBe(Resources.Strings.RecordsAnySlot);
    });

    [Fact]
    public Task AGroupIncludesItsSlotsTogetherAndShowsWhenTheyAgree() => Headless.Run(async () =>
    {
        using var game = Armory(out _);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count(r => r.BipedSlots is not null) == 3, "the armors and their slots").ConfigureAwait(true);
        var limbs = records.SlotGroups.Single(g => g.Label == "Limbs");

        limbs.Cycle();
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Fur Boots"]), "the limbs included", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        limbs.Mark.ShouldBe("+");
        records.SlotChoices.Single(c => c.Slot == 33).Use.ShouldBe(SlotUse.Include);
        records.SlotChoices.Single(c => c.Slot == 37).Use = SlotUse.Exclude;
        limbs.Mark.ShouldBe("");
        limbs.Cycle();
        limbs.Mark.ShouldBe("+");
        limbs.Cycle();
        limbs.Mark.ShouldBe("-");
        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Iron Helmet", "Plate Cuirass"]), "the limbs excluded", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
    });

    [Fact]
    public Task TheRaceFilterShowsArmorsBuiltForTheRaceOrLackingIt() => Headless.Run(async () =>
    {
        using var game = Armory(out _);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3 && records.Races.Count == 3, "the armors and their races").ConfigureAwait(true);
        Task Shows(string what, params string[] names) =>
            Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(names.Order()), what, () => string.Join(", ", ProjectSetup.Listed(project)));

        records.ShowsRaces.ShouldBeTrue();
        records.Races.Select(r => r.Label).ShouldBe([Resources.Strings.RecordsAnyRace, "Nord (NordRace) (2)", "Khajiit (KhajiitRace) (1)"]);
        records.Race = records.Races.Single(r => r.Label.StartsWith("Khajiit", StringComparison.Ordinal));
        await Shows("armors for Khajiit", "Plate Cuirass").ConfigureAwait(true);
        records.LackingRace = true;
        await Shows("armors lacking Khajiit", "Iron Helmet", "Fur Boots").ConfigureAwait(true);
        records.Race = records.Races[0];
        await Shows("every armor with any race", "Plate Cuirass", "Iron Helmet", "Fur Boots").ConfigureAwait(true);

        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        await Ui.Until(() => records.Rows.Count == 1, "the sword").ConfigureAwait(true);
        records.ShowsRaces.ShouldBeFalse();
        records.Races.ShouldHaveSingleItem();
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
        await Ui.Until(() => project.Project.Actions.Count == 1, "the flag recorded").ConfigureAwait(true);
        project.Project.Actions.Single().ShouldBeOfType<SetFlag>().Records.ShouldBe([lead.Record.FormKey, tough.Record.FormKey], ignoreOrder: true);

        records.StackSameMeshes = false;
        await Ui.Until(() => records.Rows.Count == 3, "the cuirasses unstacked").ConfigureAwait(true);
        records.SelectedRows.ShouldBe([lead]);
    });

    // a cuirass and a helmet, and a later plugin's cuirass built from the same addon
    [Fact]
    public Task MarkingChangesWithNoFrameworkChosenFiltersEachRowOnce() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass").FormKey;
        var data = GameData.Load(game.Write().Open().Source);
        var armor = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Armor");
        var lookups = new CountingKeys();
        IReadOnlySet<FormKey> same = new HashSet<FormKey>(lookups) { plate };
        using var records = new RecordListViewModel(
            kind => Task.FromResult(RecordCatalog.Read(data, kind)),
            (_, _, _) => Task.FromResult(same),
            () => Task.FromResult<IReadOnlyList<OutfitGroup>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<IRecordContext>>([]),
            new Dictionary<int, string>(), [],
            (_, _) => Task.FromResult(new RaceSupport(new Dictionary<FormKey, IReadOnlySet<FormKey>>(), new Dictionary<FormKey, RecordSummary>())),
            (_, _, _) => Task.FromResult<IReadOnlyList<IReadOnlyList<FormKey>>>([]),
            _ => { },
            (_, _, _) => Task.FromResult<IReadOnlySet<FormKey>>(new HashSet<FormKey>()));
        records.Offer([armor]);
        records.Kind = armor;
        await Ui.Until(() => records.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        records.SelectedRows = [.. records.Rows];
        records.SameMeshesOnly = true;
        await Settled(() => lookups.Hashed > 1).ConfigureAwait(true);
        records.Framework.ShouldBeNull();
        var before = lookups.Hashed;

        records.Mark(_ => true, _ => FlagKind.None);
        await Settled(() => lookups.Hashed > before).ConfigureAwait(true);

        (lookups.Hashed - before).ShouldBe(1);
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
        var session = await Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), [])).ConfigureAwait(true);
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
        }, queries.ChangedByAsync);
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
        var session = await Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), [])).ConfigureAwait(true);
        var queries = new ProjectQueries(Task.FromResult(session));
        var weapon = session.Records.Kind("Weapon");
        var weapons = new TaskCompletionSource();
        using var records = HeldList(session, weapon, weapons.Task, queries.ListedAsync,
            (_, _, _) => Task.FromResult<IReadOnlySet<Mutagen.Bethesda.Plugins.FormKey>>(new HashSet<Mutagen.Bethesda.Plugins.FormKey> { plate }));
        records.OfferFrameworks(["Gated"]);
        records.Kind = session.Records.Kind("Armor");
        await Ui.Until(() => records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);

        records.Kind = weapon;
        records.Framework = records.Frameworks.Single(f => f.Framework == "Gated");
        await Ui.Until(() => records.Rows.Count == 1, "the framework's changes to narrow the list").ConfigureAwait(true);

        records.Status.ShouldBe(Formats.Format(Formats.Reading, "Weapon"));
        weapons.SetResult();
        await Ui.Until(() => records.Rows.Count == 1 && records.Rows[0].Kind == weapon, "the sword to be listed").ConfigureAwait(true);
        records.Status.ShouldBeNull();
    });

    // a list over the session's records whose read of one type waits for the gate
    private static RecordListViewModel HeldList(
        ProjectSession session, RecordKind held, Task gate, Func<RecordKind, IReadOnlyList<RecordSummary>, Task<IReadOnlyList<IRecordContext>>> listed,
        Func<RecordKind, IReadOnlyList<RecordSummary>, string, Task<IReadOnlySet<Mutagen.Bethesda.Plugins.FormKey>>> changedBy)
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
            queries.SameMeshesAsync, queries.OutfitsAsync, listed, new Dictionary<int, string>(), [], queries.RacesAsync, queries.StacksAsync, _ => { }, changedBy);
    }

    private static SkyrimMo2 Armory(out Mutagen.Bethesda.Plugins.FormKey plate)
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
