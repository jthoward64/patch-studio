// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>Clear Edits takes everything the project's layers made by hand do to a record off it, leaving rules over many records and layers made
/// by a run be, and says so.</summary>
public sealed class ClearEditsTests
{
    [Fact]
    public Task EveryLayerMadeByHandIsClearedInOneUndoStepOnceTheUserAgreesThatALayerMadeByARunKeepsItsEditsEvenWithThatLayerActive() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var (project, boots) = await LayeredAsync(game).ConfigureAwait(true);
        using var owned = project;
        var asked = new List<Confirmation>();
        var agree = false;
        using var handler = project.AskClearEdits.RegisterHandler(c =>
        {
            asked.Add(c.Input);
            c.SetOutput(agree);
        });
        IReadOnlyList<RulesLayer> Layers() => project.Session!.Project.Layers;
        IReadOnlyList<Rule> In(string layer) => Layers().Single(l => l.Id == layer).Rules;
        var before = Layers();
        project.Session!.Project.ActiveLayer.ShouldBe("g");
        var robe = project.Records!.ActedOn(project.Records.Rows.Single(r => r.Name == "Robe"));

        await project.ClearEditsIn.Execute(robe).ToTask().ConfigureAwait(true);
        asked.ShouldHaveSingleItem().Text.ShouldBe(Formats.Format(Formats.RecordsClearEditsKept, "Imported"));
        Layers().ShouldBe(before);

        agree = true;
        await project.ClearEditsIn.Execute(robe).ToTask().ConfigureAwait(true);
        In("1").ShouldBeEmpty();
        RuleScope.Forms(In("h2").ShouldHaveSingleItem().Filter).ShouldBe([boots]);
        In("g").ShouldBe(before.Single(l => l.Id == "g").Rules);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        Layers().ShouldBe(before);
    });

    [Fact]
    public Task TheRowMenuOffersClearEditsOnlyWhereALayerMadeByHandNamesTheRecordsAndSaysWhyNotElsewhere() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var (project, _) = await LayeredAsync(game).ConfigureAwait(true);
        using var owned = project;
        var records = project.Records!;
        var window = new Window { Width = 1400, Height = 600, Content = new RecordListView { DataContext = records } };
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<DataGridRow>().Count() == 4, "the rows").ConfigureAwait(true);
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        var menu = grid.ContextFlyout.ShouldBeOfType<MenuFlyout>();
        var clear = menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, Strings.RecordsClearEdits));
        async Task<(bool, object?)> Offered(string name)
        {
            grid.SelectedItem = records.Rows.Single(r => r.Name == name);
            await Ui.Until(() => records.SelectedRows is [var only] && only.Name == name, $"{name} selected").ConfigureAwait(true);
            menu.ShowAt(grid);
            await Ui.Until(() => menu.IsOpen, "the row menu").ConfigureAwait(true);
            var offered = (clear.IsEnabled, ToolTip.GetTip(clear));
            menu.Hide();
            Dispatcher.UIThread.RunJobs();
            return offered;
        }

        (await Offered("Robe").ConfigureAwait(true)).ShouldBe((true, Strings.RecordsClearEditsTip));
        (await Offered("Boots").ConfigureAwait(true)).ShouldBe((true, Strings.RecordsClearEditsTip));
        (await Offered("Hood").ConfigureAwait(true)).ShouldBe((false, Formats.Format(Formats.RecordsClearEditsRunOnly, "Imported")));
        (await Offered("Gloves").ConfigureAwait(true)).ShouldBe((false, Strings.RecordsClearEditsNone));
        window.Close();
    });

    // the robe named in the first layer, made by hand; the robe and boots in a second made by hand; the robe and hood in one made by a run, active
    private static async Task<(ProjectViewModel Project, FormKey Boots)> LayeredAsync(SkyrimMo2 game)
    {
        var armory = game.Mod("Armory");
        var (robe, boots, hood, gloves) = (armory.Armors.AddNew("Robe"), armory.Armors.AddNew("Boots"), armory.Armors.AddNew("Hood"), armory.Armors.AddNew("Gloves"));
        (robe.Name, boots.Name, hood.Name, gloves.Name) = ("Robe", "Boots", "Hood", "Gloves");
        var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 4, "the armors listed").ConfigureAwait(true);
        var session = project.Session!;
        session.Do([new AddRule(new Edit(robe.FormKey, new SetName("Fine Robe")))]);
        var pair = new Rule(new AnyOf([new FormIs(robe.FormKey), new FormIs(boots.FormKey)]), [new SetName("Pair")]);
        session.Edit(p => p with { Layers = [.. p.Layers, new RulesLayer("h2", "Second", EspWriter.Id, [pair], [])], Stack = [.. p.Stack, new LayerItem("h2")] });
        var run = LayerRun.Imported("import:plugin", new Dictionary<string, object>());
        var tagged = new Rule(new AnyOf([new FormIs(robe.FormKey), new FormIs(hood.FormKey)]), [new AddNameTag(NameTagPosition.Suffix, "[G]")]);
        session.Generate("g", new GeneratedStep("Imported", EspWriter.Id, run, [new AddRule(tagged)]));
        return (project, boots.FormKey);
    }

    [Fact]
    public Task TheRecordLeavesEveryRuleNamingItAndRulesOverManyRecordsStay() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var armory = game.Mod("Armory");
        var robe = armory.Armors.AddNew("Robe");
        robe.Name = "Robe";
        var boots = armory.Armors.AddNew("Boots");
        boots.Name = "Boots";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors listed").ConfigureAwait(true);
        var broad = new Rule(new RecordTypeIs("Armor"), [new AddNameTag(NameTagPosition.Suffix, "[A]")]);
        await project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [robe.FormKey, boots.FormKey])]).ToTask().ConfigureAwait(true);
        await project.Act.Execute([new AddRule(new Edit(robe.FormKey, new SetName("Fine Robe"))), new AddRule(broad)]).ToTask().ConfigureAwait(true);
        IReadOnlyList<Rule> Rules() => project.Session!.Replay.Rules;
        IReadOnlyCollection<FormKey>? Named(Rule rule) => RuleScope.Forms(rule.Filter);
        Rules().Count(r => Named(r)?.Contains(robe.FormKey) ?? false).ShouldBe(2);

        await project.Records!.ClearEdits.Execute(project.Records.Rows.Single(r => r.Name == "Robe")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Rules().Any(r => Named(r)?.Contains(robe.FormKey) ?? false), "the robe out of every rule naming it").ConfigureAwait(true);

        Rules().ShouldContain(broad);
        Named(Rules().Single(r => r.Changes.Any(c => c is HasTrait))).ShouldBe([boots.FormKey]);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Rules().Count(r => Named(r)?.Contains(robe.FormKey) ?? false) == 2, "undone").ConfigureAwait(true);
    });

    [Fact]
    public Task AnImportedRuleTestingMoreThanTheRecordIsNarrowedKeepingItsOtherTests() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("VendorItemArmor");
        var vendor = game.Keyword("VendorItemArmor");
        var armory = game.Mod("Armory");
        var robe = armory.Armors.AddNew("Robe");
        robe.Name = "Robe";
        var boots = armory.Armors.AddNew("Boots");
        boots.Name = "Boots";
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini",
            $"filterByArmors=Armory.esp|{robe.FormKey.ID:X},Armory.esp|{boots.FormKey.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\n");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors listed").ConfigureAwait(true);
        project.Session!.Do(project.Session.ImportSteps(project.Session.RuleFiles("skypatcher")).Single().Actions);
        Rule Imported() => project.Session!.Replay.Rules.Single();
        bool Has(FormKey record) => project.Session!.Replay.Edits.Any(e => e.Edit.Target == record && e.Edit.Change is AddKeyword { Keyword: KeywordForm k } && k.FormKey == vendor);
        Imported().Filter.ShouldBeOfType<AllOf>();
        (Has(robe.FormKey), Has(boots.FormKey)).ShouldBe((true, true));

        await project.Records!.ClearEdits.Execute(project.Records.Rows.Single(r => r.Name == "Robe")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Has(robe.FormKey), "the robe's keyword gone").ConfigureAwait(true);

        Has(boots.FormKey).ShouldBeTrue();
        Imported().Filter.ShouldBeOfType<AllOf>().Filters.ShouldContain(f => f is RecordTypeIs || f is AnyOf);
        RuleScope.Forms(Imported().Filter).ShouldBe([boots.FormKey]);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Has(robe.FormKey), "undone").ConfigureAwait(true);
    });
}
