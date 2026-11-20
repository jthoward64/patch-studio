// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class DistributeTests
{
    [Fact]
    public Task AnArmorIsGivenToAFactionPickedAmongTheGroupsAndTakenBackAsOneRule() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var (helmet, _, bandits) = Goods(game);
        using var project = await Opened(game, "Armor", 1).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var distribute = project.Traits!.Distribute;
        await Ui.Until(() => distribute.Given.Choices.Count > 0, "the NPC groups to pick from").ConfigureAwait(true);

        distribute.Places.Select(p => p.Place).ShouldBe([DistributionPlace.Npcs, DistributionPlace.Worn, DistributionPlace.LeveledList, DistributionPlace.Container, DistributionPlace.FormList]);
        (distribute.TakesLevel, distribute.TakesCount).ShouldBe((false, true));
        distribute.Count = "2";
        distribute.Given.Adding = distribute.Given.Choices.First(c => c.Label == Formats.Format(Formats.DistributeKindLabel, "BanditFaction", Strings.DistributeFaction));
        await Ui.Until(() => distribute.Given.Chips.Count == 1, "the faction given the helmet").ConfigureAwait(true);

        var rule = ProjectReplay.Rules(project.Session!.Project.Actions).ShouldHaveSingleItem();
        rule.ShouldBe(new Rule(new AllOf([new RecordTypeIs("Npc"), new InList(RecordList.Factions, bandits.FormKey)]), [new DistributeItem(helmet.FormKey, Count: 2)]));
        var chip = distribute.Given.Chips.Single();
        chip.Label.ShouldBe(Formats.Format(Formats.DistributeTimes, Formats.Format(Formats.DistributeKindLabel, "BanditFaction", Strings.DistributeFaction), 2));
        chip.IsPartial.ShouldBeFalse();
        await distribute.Given.Change.Execute(chip.Remove).ToTask().ConfigureAwait(true);
        await Ui.Until(() => distribute.Given.Chips.Count == 0, "the faction's rule taken back").ConfigureAwait(true);
        ProjectReplay.Rules(project.Session.Project.Actions).ShouldBeEmpty();
    });

    [Fact]
    public Task TheGameMastersNamedGroupsAndThoseInstalledRulesTestMostComeFirstThenEveryFactionRaceClassAndKeyword() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ActorTypeNPC");
        var named = new Faction(new FormKey(game.Master.ModKey, 0x01BCC0), SkyrimRelease.SkyrimSE) { EditorID = "BanditFaction" };
        game.Master.Factions.Add(named);
        var town = game.Master.Factions.AddNew("TownFaction");
        game.Master.Races.AddNew("NordRace");
        game.Master.Classes.AddNew("Warrior");
        game.Mod("Goods").Armors.AddNew("Helmet");
        game.Files("Spid", "A_DISTR.ini", $"Keyword = Marked|NONE|0x{town.FormKey.ID:X}~Skyrim.esm\n");
        using var project = await Opened(game, "Armor", 1).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var distribute = project.Traits!.Distribute;
        await Ui.Until(() => distribute.Given.Choices.Count > 0, "the NPC groups to pick from").ConfigureAwait(true);

        var labels = distribute.Given.Choices.Select(c => c.Label).ToList();
        labels[..2].ShouldBe([Strings.DistributeBandits, Formats.Format(Formats.DistributeCommon, "TownFaction", Strings.DistributeFaction, 1)]);
        labels.ShouldContain(Formats.Format(Formats.DistributeKindLabel, "TownFaction", Strings.DistributeFaction));
        labels.ShouldContain(Formats.Format(Formats.DistributeKindLabel, "NordRace", Strings.DistributeRace));
        labels.ShouldContain(Formats.Format(Formats.DistributeKindLabel, "Warrior", Strings.DistributeClass));
        labels.ShouldContain(Formats.Format(Formats.DistributeKindLabel, "ActorTypeNPC", Strings.DistributeKeyword));
    });

    [Fact]
    public Task AnArmorGoesIntoALeveledListAtTheLevelAndCountTypedAndAWrongNumberIsRefused() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var (helmet, list, _) = Goods(game);
        using var project = await Opened(game, "Armor", 1).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var distribute = project.Traits!.Distribute;
        await Ui.Until(() => distribute.Places.Count > 0, "the places to give the helmet").ConfigureAwait(true);
        distribute.Place = distribute.Places.Single(p => p.Place == DistributionPlace.LeveledList);
        await Ui.Until(() => distribute.Given.Choices.Count > 0, "the leveled lists").ConfigureAwait(true);
        (distribute.TakesLevel, distribute.TakesCount).ShouldBe((true, true));

        distribute.Level = "none";
        distribute.Given.Adding = distribute.Given.Choices.Single();
        await Ui.Until(() => distribute.Message is not null, "the level refused").ConfigureAwait(true);
        distribute.Message.ShouldBe(Formats.Format(Formats.DistributeBadNumber, Strings.DistributeLevel, short.MaxValue));
        (distribute.Level, distribute.Count) = ("5", "2");
        distribute.Given.Adding = distribute.Given.Choices.Single();
        await Ui.Until(() => distribute.Given.Chips.Count == 1, "the list given the helmet").ConfigureAwait(true);

        ProjectReplay.Rules(project.Session!.Project.Actions).ShouldBe([Rule.For(new Edit(list.FormKey, new DistributeItem(helmet.FormKey, 5, 2)))]);
        distribute.Message.ShouldBeNull();
        distribute.Given.Chips.Single().Label.ShouldBe(Formats.Format(Formats.DistributeTimes,
            Formats.Format(Formats.DistributeAtLevel, Formats.Format(Formats.DistributeKindLabel, "LItemHelmets", Strings.DistributeLeveledList), 5), 2));
    });

    [Fact]
    public Task WornOffersOutfitsAndTheListsOutfitsDrawFromNamedWithTheOutfits() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var (_, list, _) = Goods(game);
        game.Mod("Wardrobe").LeveledItems.AddNew("LItemUnworn");
        var outfit = game.Mod("Outfits").Outfits.AddNew("GuardOutfit");
        outfit.Items = [new FormLink<IOutfitTargetGetter>(list)];
        using var project = await Opened(game, "Armor", 1).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var distribute = project.Traits!.Distribute;
        await Ui.Until(() => distribute.Places.Count > 0, "the places to give the helmet").ConfigureAwait(true);

        distribute.Place = distribute.Places.Single(p => p.Place == DistributionPlace.Worn);
        await Ui.Until(() => distribute.Given.Choices.Count == 2, "the outfit and its list").ConfigureAwait(true);

        distribute.Given.Choices.Select(c => c.Label).ShouldBe([Formats.Format(Formats.DistributeWornList, "LItemHelmets", "GuardOutfit"), "GuardOutfit"], ignoreOrder: true);
        (distribute.TakesLevel, distribute.TakesCount).ShouldBe((true, true));
    });

    [Fact]
    public Task APerkJoinsAGroupWithoutACountAndAChipGivenToSomeOfTheSelectionGivesTheRest() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var (_, _, bandits) = Goods(game);
        var goods = game.Mod("Perks");
        var (armsman, agile) = (goods.Perks.AddNew("Armsman"), goods.Perks.AddNew("AgileDefender"));
        using var project = await Opened(game, "Perk", 2).ConfigureAwait(true);
        var rows = project.Records!.Rows.ToArray();
        ProjectSetup.Select(project, rows.Single(r => r.Record.FormKey == armsman.FormKey));
        var distribute = project.Traits!.Distribute;
        await Ui.Until(() => distribute.Given.Choices.Count > 0, "the NPC groups to pick from").ConfigureAwait(true);
        distribute.Places.Select(p => p.Place).ShouldBe([DistributionPlace.Npcs, DistributionPlace.FormList]);
        (distribute.TakesLevel, distribute.TakesCount).ShouldBe((false, false));
        distribute.Count = "nonsense";
        distribute.Given.Adding = distribute.Given.Choices.First(c => c.Label == Formats.Format(Formats.DistributeKindLabel, "BanditFaction", Strings.DistributeFaction));
        await Ui.Until(() => distribute.Given.Chips.Count == 1, "the faction given the perk").ConfigureAwait(true);

        ProjectSetup.Select(project, rows);
        await Ui.Until(() => distribute.Given.Chips.SingleOrDefault() is { IsPartial: true }, "the faction given only one of the perks").ConfigureAwait(true);
        await distribute.Given.Change.Execute(distribute.Given.Chips.Single().Fill).ToTask().ConfigureAwait(true);
        await Ui.Until(() => distribute.Given.Chips.SingleOrDefault() is { IsPartial: false }, "the faction given both perks").ConfigureAwait(true);

        ProjectReplay.Rules(project.Session!.Project.Actions).ShouldBe(
            [.. new[] { armsman, agile }.Select(p => new Rule(new AllOf([new RecordTypeIs("Npc"), new InList(RecordList.Factions, bandits.FormKey)]), [new AddEntry(RecordList.Perks, p.FormKey, 1)]))],
            ignoreOrder: true);
    });

    [Fact]
    public Task ATypeWhoseLeveledListsAreOthersOffersItsOwnThoughThePlaceStaysTheSame() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var goods = game.Mod("Goods");
        goods.Spells.AddNew("Flames");
        goods.LeveledSpells.AddNew("LSpellFire");
        var bandit = goods.Npcs.AddNew("Bandit");
        goods.LeveledNpcs.AddNew("LCharBandit");
        using var project = await Opened(game, "Spell", 1).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var distribute = project.Traits!.Distribute;
        await Ui.Until(() => distribute.Places.Count == 3, "the places to give the spell").ConfigureAwait(true);
        distribute.Place = distribute.Places.Single(p => p.Place == DistributionPlace.LeveledList);
        await Ui.Until(() => distribute.Given.Choices.Select(c => c.Label).SequenceEqual(["LSpellFire"]), "the leveled spell lists").ConfigureAwait(true);

        project.Records.Kind = project.Records.Kinds.Single(k => k.Name == "Npc");
        await Ui.Until(() => project.Records.Rows is [{ Record.FormKey: var listed }] && listed == bandit.FormKey, "the NPC to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records.Rows[0]);

        await Ui.Until(() => distribute.Given.Choices.Select(c => c.Label).SequenceEqual(["LCharBandit"]), "the leveled NPC lists", () => string.Join(", ", distribute.Given.Choices.Select(c => c.Label))).ConfigureAwait(true);
        distribute.Place.ShouldNotBeNull().Place.ShouldBe(DistributionPlace.LeveledList);
    });

    [Fact]
    public Task AKeywordGoesOnlyIntoAFormList() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ActorTypeNPC");
        game.Mod("Goods").Armors.AddNew("Helmet");
        using var project = await Opened(game, "Keyword", 1).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        await Ui.Until(() => project.Traits!.Record.HasSelection, "the keyword selected").ConfigureAwait(true);

        await Ui.Until(() => project.Traits!.Distribute.Applies, "the keyword's place").ConfigureAwait(true);
        project.Traits!.Distribute.Places.Select(p => p.Place).ShouldBe([DistributionPlace.FormList]);
    });

    [Fact]
    public Task AFormListTheProjectCreatesIsFilledFromTheFormListsPlaceAndComesOutInThePluginHoldingTheArmor() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var (helmet, _, _) = Goods(game);
        using var project = await Opened(game, "Armor", 1).ConfigureAwait(true);
        var records = project.Records!;
        using var handler = project.AskNewRecord.RegisterHandler(context =>
        {
            context.Input.EditorId = "PS_Helmets";
            context.SetOutput(true);
        });
        records.Kind = records.Kinds.Single(k => k.Name == "FormList");
        await Ui.Until(() => records.Kind?.Name == "FormList" && records.Status is null, "the form lists listed").ConfigureAwait(true);
        await records.NewRecord.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => records.Selected?.Record.EditorId == "PS_Helmets", "the new form list selected").ConfigureAwait(true);
        records.Kind = records.Kinds.Single(k => k.Name == "Armor");
        await Ui.Until(() => records.Rows.Count == 1 && records.Rows[0].Record.FormKey == helmet.FormKey, "the helmet listed again").ConfigureAwait(true);
        ProjectSetup.Select(project, records.Rows[0]);
        var distribute = project.Traits!.Distribute;
        await Ui.Until(() => distribute.Places.Any(p => p.Place == DistributionPlace.FormList), "the places to give the helmet").ConfigureAwait(true);

        distribute.Place = distribute.Places.Single(p => p.Place == DistributionPlace.FormList);
        distribute.Place.Label.ShouldBe(Strings.DistributeFormLists);
        await Ui.Until(() => distribute.Given.Choices.Any(c => c.Label == "PS_Helmets"), "the new form list to pick", () => string.Join(", ", distribute.Given.Choices.Select(c => c.Label))).ConfigureAwait(true);
        (distribute.TakesLevel, distribute.TakesCount).ShouldBe((false, false));
        distribute.Given.Adding = distribute.Given.Choices.Single(c => c.Label == "PS_Helmets");
        await Ui.Until(() => distribute.Given.Chips.Count == 1, "the form list given the helmet").ConfigureAwait(true);

        var list = ProjectRecords.Next([]);
        ProjectReplay.Rules(project.Session!.Project.Actions).ShouldBe([new Rule(new FormIs(list), [new AddToFormList(helmet.FormKey)])]);
        distribute.Given.Chips.Single().Label.ShouldBe(Formats.Format(Formats.DistributeKindLabel, "PS_Helmets", Strings.DistributeFormList));
        var output = Path.Combine(game.Tree.Root, "out");
        Core.Export.ExportRun.Write(project.Session, Core.Export.ExportFormat.Plugin, output, "Out", zip: false).Problems.ShouldBeEmpty();
        using var esp = SkyrimMod.CreateFromBinaryOverlay(Path.Combine(output, "Out.esp"), SkyrimRelease.SkyrimSE);
        var written = esp.FormLists.ShouldHaveSingleItem();
        (written.EditorID, written.Items.Single().FormKey).ShouldBe(("PS_Helmets", helmet.FormKey));
    });

    private static (Armor Helmet, LeveledItem List, Faction Bandits) Goods(SkyrimMo2 game)
    {
        var goods = game.Mod("Goods");
        var helmet = goods.Armors.AddNew("Helmet");
        helmet.Name = "Helmet";
        var list = goods.LeveledItems.AddNew("LItemHelmets");
        var bandits = goods.Factions.AddNew("BanditFaction");
        return (helmet, list, bandits);
    }

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game, string kind, int rows)
    {
        var project = ProjectSetup.Open(game.Write(), kind: kind);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == rows, $"the {kind} records to be listed").ConfigureAwait(true);
        return project;
    }
}
