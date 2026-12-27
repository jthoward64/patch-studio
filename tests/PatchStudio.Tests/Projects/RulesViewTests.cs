// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Avalonia.Threading;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>A Traits tab shown as the rules touching its records: the project's own, then the installed lines frameworks match.</summary>
public sealed class RulesViewTests
{
    private const string Kid = "Keyword Item Distributor (KID)";

    [Fact]
    public Task TheRulesViewListsTheProjectsRuleThenEachInstalledLineCountingTheRecordsItTouchesAndReadsNothingWhileHidden() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Weight) = ("Plate Cuirass", 30);
        var helmet = armory.Armors.AddNew("IronHelmet");
        (helmet.Name, helmet.Weight) = ("Iron Helmet", 5);
        game.Files("Rules", "A_KID.ini", $"Keyword = Shiny|Armor\nKeyword = Heavy|Armor|0x{plate.FormKey.ID:X}~Armory.esp\n");
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var (plateRow, helmetRow) = (project.Records!.Rows.Single(r => r.Name == "Plate Cuirass"), project.Records.Rows.Single(r => r.Name == "Iron Helmet"));
        ProjectSetup.Select(project, plateRow);
        var weight = project.Traits!.Record.Numbers.Single(n => n.Label == Strings.EditWeight);
        await Ui.Until(() => weight.Text == "30", "the plate's weight").ConfigureAwait(true);
        weight.Text = "40";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);
        var document = project.Document!;

        ProjectSetup.Select(project, plateRow, helmetRow);
        await Ui.Until(() => !project.Traits.Working, "the Traits of both armors").ConfigureAwait(true);
        document.Rules.Rows.ShouldBeEmpty();
        document.ShowsRules = true;

        await Ui.Until(() => document.Rules.Rows.Count == 3 && document.Rules.Rows.All(r => r.Records.EndsWith(" of 2", StringComparison.Ordinal)), "the rules of both armors", () => string.Join(" / ", document.Rules.Rows)).ConfigureAwait(true);
        document.View.ShouldBe(TraitsDocumentView.Rules);
        document.Rules.Status.ShouldBeNull();
        document.Rules.Rows.Select(r => r with { Own = null }).ShouldBe(
        [
            new RuleRowViewModel(Strings.RulesProject, "", $"{Strings.EditWeight}: 40", "Records: 1 of 2", Strings.RulesApplies, "", ""),
            new RuleRowViewModel(Kid, "Rules", "Add keyword Shiny", "Records: 2 of 2", Strings.RulesApplies, "Keyword = Shiny|Armor", "A_KID.ini:1"),
            new RuleRowViewModel(Kid, "Rules", "Add keyword Heavy", "Records: 1 of 2", Strings.RulesApplies, $"Keyword = Heavy|Armor|0x{plate.FormKey.ID:X}~Armory.esp", "A_KID.ini:2"),
        ]);

        // every installed line, with no records to count or judge, then filtered in either mode
        document.Rules.ShowsAll = true;
        await Ui.Until(() => document.Rules.Rows.Count == 2 && document.Rules.Rows.All(r => r.Records.Length == 0), "every installed rule",
            () => string.Join(" / ", document.Rules.Rows)).ConfigureAwait(true);
        document.Rules.Rows.Select(r => (r.Framework, r.Mod, r.Change, r.Result, r.File)).ShouldBe(
            [(Kid, "Rules", "Add keyword Shiny", "", "A_KID.ini:1"), (Kid, "Rules", "Add keyword Heavy", "", "A_KID.ini:2")]);
        document.Rules.Filter = "HEAVY";
        document.Rules.Rows.ShouldHaveSingleItem().File.ShouldBe("A_KID.ini:2");
        document.Rules.ShowsAll = false;
        await Ui.Until(() => document.Rules.Rows is [{ Records: "Records: 1 of 2" }], "the filtered rules of both armors",
            () => string.Join(" / ", document.Rules.Rows)).ConfigureAwait(true);
        document.Rules.Filter = "";
        document.Rules.Rows.Count.ShouldBe(3);
    });

    [Fact]
    public Task SwitchingToEveryRuleAndBackAtOnceLeavesNothingBeingRead() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("PlateCuirass").Name = "Plate Cuirass";
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var rules = project.Document!.Rules;
        project.Document.ShowsRules = true;
        await Ui.Until(() => rules.Status == Strings.RulesNoRecords, "no records' rules", () => $"{rules.Status}").ConfigureAwait(true);

        rules.ShowsAll = true;
        rules.ShowsAll = false;

        await Ui.Until(() => rules.Status == Strings.RulesNoRecords, "no records' rules again", () => $"{rules.Status}").ConfigureAwait(true);
        Dispatcher.UIThread.RunJobs();
        rules.Status.ShouldBe(Strings.RulesNoRecords);
    });

    [Fact]
    public Task EveryInstalledRuleIsReadAgainAfterAReadThatFailed() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("PlateCuirass").Name = "Plate Cuirass";
        const string Lines = "Keyword = Shiny|Armor\n";
        game.Files("Rules", "A_KID.ini", Lines);
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var rules = project.Document!.Rules;
        project.Document.ShowsRules = true;
        // a folder where the file was cannot be read as one
        var file = game.Tree.Path("MO2/mods/Rules/A_KID.ini");
        File.Delete(file);
        Directory.CreateDirectory(file);

        rules.ShowsAll = true;
        await Ui.Until(() => rules.Status is { } status && status != Strings.RulesWorking && status != Strings.RulesNoRecords, "the failed read to say why", () => $"{rules.Status}; {string.Join(" / ", rules.Rows)}").ConfigureAwait(true);
        rules.Rows.ShouldBeEmpty();
        Directory.Delete(file);
        await File.WriteAllTextAsync(file, Lines, TestContext.Current.CancellationToken).ConfigureAwait(true);
        rules.ShowsAll = false;
        await Ui.Until(() => rules.Status == Strings.RulesNoRecords, "no records' rules").ConfigureAwait(true);
        rules.ShowsAll = true;

        await Ui.Until(() => rules.Rows.Count == 1, "every installed rule", () => $"{rules.Status}").ConfigureAwait(true);
        rules.Rows.Single().Line.ShouldBe("Keyword = Shiny|Armor");
    });

    [Fact]
    public void RecordsARuleTouchesAlikeShareARowAndOverriddenOrUndecidedChangesSaySo()
    {
        var sword = FormKey.Factory("000800:Skyrim.esm");
        RuleSource Line(int line) => new("a.ini", line);
        RecordRule Rule(int line, bool decided, params MatchedChange[] changes) => new("F", "Mod", Line(line), changes, decided);
        var outfit = new SetLink(RecordLink.DefaultOutfit, sword);

        var rows = RuleRows.Of(
            [
                [Rule(1, true, new MatchedChange(outfit, Line(2)), new MatchedChange(new AddEntry(RecordList.Perks, sword, 1))), Rule(2, true, new MatchedChange(outfit))],
                [Rule(1, true, new MatchedChange(outfit, Line(2))), Rule(3, false, new MatchedChange(outfit))],
                [Rule(1, true, new MatchedChange(outfit, Line(2))), Rule(3, false, new MatchedChange(outfit))],
            ],
            _ => "Sword",
            source => $"line {source.Line}");

        rows.Select(r => (r.File, r.Records, r.Result)).ShouldBe(
        [
            ("a.ini:1", "Records: 1 of 3", Formats.Format(Formats.RulesPartlyOverridden, "a.ini:2")),
            ("a.ini:2", "Records: 1 of 3", Strings.RulesApplies),
            ("a.ini:1", "Records: 2 of 3", Formats.Format(Formats.RulesOverridden, "a.ini:2")),
            ("a.ini:3", "Records: 2 of 3", Strings.RulesUndecided),
        ]);
        rows[0].Change.ShouldBe($"{Strings.EditDefaultOutfit}: Sword (overridden by a.ini:2); Add to {Strings.ListPerks}: Sword");
        rows[3].Line.ShouldBe("line 3");
    }

    [Fact]
    public void ARuleTheGameRollsForIsPossibleAtItsOwnChanceAndNamesWhatItPicksFrom()
    {
        var (sword, axe) = (FormKey.Factory("000800:A.esp"), FormKey.Factory("000801:A.esp"));
        SetLink Outfit(FormKey form) => new(RecordLink.DefaultOutfit, form);
        RecordRule Rule(RuleRoll roll, params MatchedChange[] changes) => new("F", "Mod", new("a.ini", 1), changes, Decided: false, Roll: roll);

        var rows = RuleRows.Of(
            [[Rule(new RuleRoll(12.5, []), new MatchedChange(Outfit(sword))), Rule(new RuleRoll(100, [Outfit(sword), Outfit(axe)]))]],
            form => form == sword ? "Sword" : "Axe", _ => "");

        rows.Select(r => (r.Change, r.Result)).ShouldBe(
        [
            ("Outfit: Sword", $"Possible, {12.5.ToString(System.Globalization.CultureInfo.CurrentCulture)}% chance"),
            ("one of Outfit: Sword, Outfit: Axe", "Possible"),
        ]);
    }

    [Fact]
    public void AProjectRuleApplyingATraitNamesItAsTheTraitsPanelDoes()
    {
        var rows = RuleRows.Of(
            [[new RecordRule(null, null, null, [new MatchedChange(new HasTrait("vanilla:ArmorHeavy"))])]],
            form => form.ToString(),
            _ => "",
            trait => trait == "vanilla:ArmorHeavy" ? "Heavy" : trait);

        rows.ShouldHaveSingleItem().Change.ShouldBe($"{Strings.ChangeApplyTrait} Heavy");
        rows.Single().Framework.ShouldBe(Strings.RulesProject);
    }

    [Fact]
    public Task ARuleWrittenInTheRulesViewIsTheProjectsOwnToEditAndDeleteEachAsOneUndoStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor", "ArmorCuirass");
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        plate.Keywords = [new Mutagen.Bethesda.Plugins.FormLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>(game.Keyword("ArmorLight"))];
        var helmet = armory.Armors.AddNew("IronHelmet");
        helmet.Name = "Iron Helmet";
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows]);
        var document = project.Document!;
        document.ShowsRules = true;
        var rules = document.Rules;
        await Ui.Until(() => rules.Kind is not null, "the tab's record type").ConfigureAwait(true);
        Func<RuleEditorViewModel, Task> fill = _ => Task.CompletedTask;
        using var asking = rules.AskRule.RegisterHandler(async context =>
        {
            await fill(context.Input).ConfigureAwait(true);
            context.SetOutput(await context.Input.Save.Execute().ToTask().ConfigureAwait(true) is not null);
        });
        var (light, vendor, cuirass) = (new KeywordForm(game.Keyword("ArmorLight")), new KeywordForm(game.Keyword("VendorItemArmor")), new KeywordForm(game.Keyword("ArmorCuirass")));
        var written = new Contract.Rules.Rule(new Contract.Rules.AllOf([new Contract.Rules.RecordTypeIs("Armor"), new Contract.Rules.HasKeyword(light)]), [new AddKeyword(vendor)]);

        fill = editor =>
        {
            Pick(editor.All, "ArmorLight");
            Pick(editor.Add, "VendorItemArmor");
            return Task.CompletedTask;
        };
        await rules.NewRule.Execute().ToTask().ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBe([new Core.Projects.AddRule(written)]);
        await Ui.Until(() => rules.Rows.Any(r => r.Own == written), "the new rule's row", () => string.Join(" / ", rules.Rows)).ConfigureAwait(true);
        rules.Rows.Single(r => r.Own == written).Records.ShouldBe("Records: 1 of 2");

        rules.Selected = rules.Rows.Single(r => r.Own == written);
        fill = editor =>
        {
            editor.All.Chosen.ShouldBe(["ArmorLight"]);
            editor.Add.Chosen.ShouldBe(["VendorItemArmor"]);
            Pick(editor.Add, "ArmorCuirass");
            return Task.CompletedTask;
        };
        await rules.EditRule.Execute().ToTask().ConfigureAwait(true);
        var edited = written with { Changes = [new AddKeyword(vendor), new AddKeyword(cuirass)] };
        project.Project.Actions(TestOrder.Plain).ShouldBe([new Core.Projects.AddRule(edited)]);
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(plate.FormKey, new AddKeyword(vendor)), new Edit(plate.FormKey, new AddKeyword(cuirass))]);

        await Ui.Until(() => rules.Rows.Any(r => r.Own == edited), "the edited rule's row").ConfigureAwait(true);
        rules.Selected = rules.Rows.Single(r => r.Own == edited);
        await rules.DeleteRule.Execute().ToTask().ConfigureAwait(true);
        project.Session.Replay.Edits.ShouldBeEmpty();
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
    });

    [Fact]
    public Task ARuleCanTestSlotsPluginsAndNumbersAndGiveAKeywordNoPluginDefines() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Weight, plate.BodyTemplate) = ("Plate Cuirass", 30, new Mutagen.Bethesda.Skyrim.BodyTemplate { FirstPersonFlags = Mutagen.Bethesda.Skyrim.BipedObjectFlag.Body });
        var helmet = armory.Armors.AddNew("IronHelmet");
        (helmet.Name, helmet.Weight, helmet.BodyTemplate) = ("Iron Helmet", 5, new Mutagen.Bethesda.Skyrim.BodyTemplate { FirstPersonFlags = Mutagen.Bethesda.Skyrim.BipedObjectFlag.Head });
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows]);
        var document = project.Document!;
        document.ShowsRules = true;
        var rules = document.Rules;
        await Ui.Until(() => rules.Kind is not null, "the tab's record type").ConfigureAwait(true);
        Func<RuleEditorViewModel, Task> fill = _ => Task.CompletedTask;
        using var asking = rules.AskRule.RegisterHandler(async context =>
        {
            await fill(context.Input).ConfigureAwait(true);
            context.SetOutput(await context.Input.Save.Execute().ToTask().ConfigureAwait(true) is not null);
        });
        var written = new Contract.Rules.Rule(
            new Contract.Rules.AllOf(
            [
                new Contract.Rules.RecordTypeIs("Armor"),
                new Contract.Rules.AnyOf([new Contract.Rules.HasBipedSlot(32)]),
                new Contract.Rules.AnyOf([new Contract.Rules.DefinedIn("Armory.esp", Contract.Rules.TextCase.AsciiInsensitive)]),
                new Contract.Rules.InRange(RecordField.Weight, 10, null),
            ]),
            [new AddKeyword(new RuntimeKeyword("PS_Heavy"))]);

        fill = async editor =>
        {
            var slots = editor.Slots.ShouldNotBeNull();
            slots.Chips.Choices.Select(c => c.Label).ShouldContain($"32 {SlotNames.Of(GameCategory.Skyrim, 32)}");
            editor.Ranges.Select(r => r.Field).ShouldContain(RecordField.Weight);
            editor.Ranges.Select(r => r.Field).ShouldNotContain(RecordField.Damage);
            Pick(slots, $"32 {SlotNames.Of(GameCategory.Skyrim, 32)}");
            Pick(editor.Plugins, "Armory.esp");
            var weight = editor.Ranges.Single(r => r.Field == RecordField.Weight);
            weight.Min = "heavy";
            await Ui.Until(() => editor.Said == Formats.Format(Formats.EditInvalidNumber, Strings.EditWeight), "the bound refused").ConfigureAwait(true);
            (await editor.Save.CanExecute.FirstAsync()).ShouldBeFalse();
            weight.Min = "10";
            editor.NewKeyword = "PS_Heavy";
            await editor.AddNewKeyword.Execute().ToTask().ConfigureAwait(true);
            editor.NewKeyword.ShouldBeEmpty();
            await Ui.Until(() => editor.Said == Formats.Format(Formats.RuleEditorMatches, 1), "the plate alone to match").ConfigureAwait(true);
        };
        await rules.NewRule.Execute().ToTask().ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBe([new Core.Projects.AddRule(written)]);
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(plate.FormKey, new AddKeyword(new RuntimeKeyword("PS_Heavy")))]);
        await Ui.Until(() => rules.Rows.Any(r => r.Own == written), "the new rule's row").ConfigureAwait(true);
        rules.Selected = rules.Rows.Single(r => r.Own == written);
        fill = editor =>
        {
            editor.Slots.ShouldNotBeNull().Chosen.ShouldBe([32]);
            editor.Plugins.Chosen.ShouldBe(["Armory.esp"]);
            editor.Add.Chosen.ShouldBe(["PS_Heavy"]);
            editor.Ranges.Single(r => r.Field == RecordField.Weight).Min.ShouldBe(10.ToString(System.Globalization.CultureInfo.CurrentCulture));
            return Task.CompletedTask;
        };
        await rules.EditRule.Execute().ToTask().ConfigureAwait(true);
        project.Project.Actions(TestOrder.Plain).ShouldBe([new Core.Projects.AddRule(written)]);
    });

    // as the window does: picked from the search over what is left
    [Fact]
    public Task WritingARuleWithNoViewToAskIsQuietlyLeftAndChangesNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorLight");
        game.Mod("Armory").Armors.AddNew("PlateCuirass").Name = "Plate Cuirass";
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows]);
        var document = project.Document!;
        document.ShowsRules = true;
        var rules = document.Rules;
        await Ui.Until(() => rules.Kind is not null, "the tab's record type").ConfigureAwait(true);

        await rules.NewRule.Execute().ToTask().ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        project.Problems.ShouldBeEmpty();
    });

    private static void Pick<T>(RulePicks<T> picks, string label)
        where T : notnull =>
        picks.Chips.Adding = picks.Chips.Choices.Single(c => c.Label == label);
}
