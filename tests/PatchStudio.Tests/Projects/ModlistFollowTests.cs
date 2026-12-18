// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reactive;
using System.Reactive.Threading.Tasks;
using System.Runtime.CompilerServices;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Fakes;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>An open project moving to the modlist as it is now when a tool is run, with its views and what the user did.</summary>
public sealed class ModlistFollowTests
{
    private static readonly string[] Panels = ["Model", "Mesh3D", "Texture", "Model:2"];
    private const string Plugins = "MO2/profiles/P/plugins.txt";

    [Fact]
    public Task ARunUsesTheChangedModlistAndEditsUndoTabsAndTheSelectionCarryOn() => Headless.Run(async () =>
    {
        using var game = new Armory();
        using var project = await game.OpenAsync().ConfigureAwait(true);
        var notices = Noticing(project);
        var before = project.Session!;
        await NameAsync(project, game.Boots, "First").ConfigureAwait(true);
        await NameAsync(project, game.Gloves, "Second").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        var records = project.Records!;
        records.Filters.Apply(new("", [new("plugin", false, [new("Armory.esp", "Armory.esp")])], false, true));
        ProjectSetup.Select(project, [.. records.Find([game.Boots, game.Gloves])]);
        (project.Inspector!.IsShown, project.Inspector.ChangedOnly) = (true, false);
        var kept = project.Keep(new TraitsTarget(records.Find([game.Hat])));
        var chips = records.Filters.Snapshot("", false, true);

        game.Plugin.Armors.Single(a => a.FormKey == game.Boots).Weight = 42;
        game.Plugin.Armors.Single(a => a.FormKey == game.Hat).Name = "Crown";
        game.Game.Mod("Extra").Armors.AddNew("Scarf").Name = "Scarf";
        game.Game.Files("Armory", "meshes/new.nif", "new");
        game.Game.Write();
        var tool = new MadeFileTool(s => (((IArmorGetter)s.Resolved([game.Boots]).Single().Record).Weight, s.Modlist.Data.LoosePath("meshes/new.nif") is not null));
        await RunAsync(project, tool, game).ConfigureAwait(true);

        tool.Answers.ShouldBe([(42f, true)]);
        project.Session.ShouldNotBeSameAs(before);
        var notice = notices.ShouldHaveSingleItem();
        (notice.Title, notice.Intro).ShouldBe((Strings.ModlistChangedTitle, Strings.ModlistChangedIntro));
        notice.Rows.Select(r => r.Text).ShouldContain(Formats.Format(Formats.ModlistChangedPlugin, "Extra.esp"));
        project.Problems.ShouldBeEmpty();
        records.Find([.. records.SelectedRows.Select(r => r.Record.FormKey)]).ShouldBe(records.SelectedRows, ignoreOrder: true);
        records.SelectedRows.Select(r => r.Record.FormKey).ShouldBe([game.Boots, game.Gloves], ignoreOrder: true);
        records.Selected!.Record.FormKey.ShouldBe(game.Boots);
        Same(records.Filters.Snapshot("", false, true), chips).ShouldBeTrue();
        kept.Asked.Rows.ShouldHaveSingleItem().Record.Name.ShouldBe("Crown");
        await Ui.Until(() => !kept.Traits.Working, "the kept tab").ConfigureAwait(true);
        await Ui.Until(() => project.Inspector.Status is null && project.Inspector.Rows.Any(r => r.Value is { } value && value.Contains("42", StringComparison.Ordinal)), "the new weight shown",
            () => string.Join("; ", project.Inspector.Rows.Select(r => r.Value))).ConfigureAwait(true);

        Names(project).ShouldBe([(game.Boots, "First")]);
        (project.IsDirty, project.CanUndo, project.CanRedo).ShouldBe((true, true, false));
        // the run's own layer is the last step
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        Names(project).ShouldBeEmpty();
        await project.Redo.Execute().ToTask().ConfigureAwait(true);
        Names(project).ShouldBe([(game.Boots, "First")]);

        var now = project.Session;
        await RunAsync(project, tool, game).ConfigureAwait(true);
        (project.Session, notices.Count, tool.Answers.Count).ShouldBe((now, 1, 2));
    });

    [Fact]
    public Task AModlistThatCannotBeUsedIsToldAndNothingRunsAndTheProjectWorksOn() => Headless.Run(async () =>
    {
        using var game = new Armory();
        using var project = await game.OpenAsync().ConfigureAwait(true);
        var notices = Noticing(project);
        var before = project.Session!;
        await NameAsync(project, game.Boots, "Mine").ConfigureAwait(true);
        game.Game.Files("Armory", "Armory.esp", "half a plugin");
        var tool = new MadeFileTool(_ => 0);

        await RunAsync(project, tool, game).ConfigureAwait(true);

        tool.Answers.ShouldBeEmpty();
        project.Session.ShouldBeSameAs(before);
        project.Session!.Project.Layers.Count.ShouldBe(1);
        var notice = notices.ShouldHaveSingleItem();
        (notice.Title, notice.Intro).ShouldBe((Strings.ModlistRefusedTitle, Strings.ModlistRefusedIntro));
        notice.Rows.Select(r => r.Text).ShouldBe([Formats.Format(Formats.ProblemNeededPluginNotLoading, Formats.Format(Formats.PluginUnreadable, "Armory.esp"))]);
        await NameAsync(project, game.Hat, "Still works").ConfigureAwait(true);
        Names(project).ShouldBe([(game.Boots, "Mine"), (game.Hat, "Still works")], ignoreOrder: true);
        await Ui.Until(() => !project.Busy!.Working, "the project free").ConfigureAwait(true);
    });

    [Fact]
    public Task RecordsGoneLeaveTheViewsAndComeBackWithTheirPlugin() => Headless.Run(async () =>
    {
        using var game = new Armory();
        using var project = await game.OpenAsync().ConfigureAwait(true);
        var notices = Noticing(project);
        await NameAsync(project, game.Boots, "Mine").ConfigureAwait(true);
        var records = project.Records!;
        ProjectSetup.Select(project, [.. records.Find([game.Boots])]);
        var model = (ModelViewModel)project.Panels!.For("Model")!;
        var pinned = (ModelViewModel)project.Panels.For("Model:2")!;
        (model.IsShown, pinned.IsShown, pinned.IsPinned, project.Inspector!.IsShown) = (true, true, true, true);
        var kept = project.Keep(new TraitsTarget(records.Find([game.Boots, game.Hat])));
        await Ui.Until(() => project.Inspector.Rows.Count > 0 && model.Message == Strings.ModelNone && pinned.Message == Strings.ModelNone, "the boots shown").ConfigureAwait(true);

        const string On = "*Armory.esp\n";
        game.Game.Tree.File(Plugins, "Armory.esp\n");
        await RunAsync(project, new MadeFileTool(_ => 0), game).ConfigureAwait(true);

        notices.ShouldHaveSingleItem().Rows.Select(r => r.Text).ShouldContain(Formats.Format(Formats.ModlistChangedGone, 1));
        records.Rows.ShouldBeEmpty();
        (records.Selected, records.SelectedRows.Count, kept.Asked.Rows.Count, project.Inspector.Title).ShouldBe((null, 0, 0, null));
        await Ui.Until(() => project.Inspector.Rows.Count == 0 && model.Message == Strings.InspectorEmpty && pinned.Message == Strings.InspectorEmpty, "nothing shown").ConfigureAwait(true);
        project.Problems.ShouldBeEmpty();
        Core.Health.ProjectProblems.Of(project.Session!).Select(p => (p.Finding.Problem as RecordGone)?.Record).ShouldBe([game.Boots]);

        game.Game.Tree.File(Plugins, On);
        using var anyway = project.AskBuildBelow.RegisterHandler(context => context.SetOutput(false));
        await RunAsync(project, new MadeFileTool(_ => 0), game).ConfigureAwait(true);

        project.Problems.ShouldBeEmpty();
        Names(project).ShouldBe([(game.Boots, "Mine")]);
        kept.Asked.Rows.Select(r => r.Record.FormKey).ShouldBe([game.Boots, game.Hat]);
        ProjectSetup.Select(project, [.. records.Find([game.Boots])]);
        await Ui.Until(() => project.Inspector.Rows.Count > 0 && model.Message == Strings.ModelNone, "the boots shown again").ConfigureAwait(true);
    });

    [Fact]
    public Task ARecipeRunOnRowsPickedReadsTheirRecordsFromAChangedPluginAndLeavesThoseGoneOut() => Headless.Run(async () =>
    {
        using var game = new Armory();
        ConcurrentQueue<(FormKey, string?)> asked = new();
        var patcher = new FakePatcher("a", [], [new FakeRecipe("names", r =>
        {
            asked.Enqueue((r.FormKey, r.Name));
            return [];
        }, runOnly: true, type: new RecipeType("a:names", "Names"), recordTypes: new HashSet<string> { "Armor" })]);
        using var project = await game.OpenAsync([patcher]).ConfigureAwait(true);
        using var running = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "a:names");
            context.SetOutput(true);
        });
        var rows = project.Records!.Find([game.Boots, game.Hat]);
        game.Game.Files("Armory", "meshes/new.nif", "new");
        await project.RunRecipesFor.Execute(rows).ToTask().ConfigureAwait(true);
        var before = project.Session;
        asked.Distinct().ShouldBe([(game.Boots, "Boots"), (game.Hat, "Hat")], ignoreOrder: true);

        asked.Clear();
        game.Plugin.Armors.Single(a => a.FormKey == game.Boots).Name = "Sabatons";
        game.Plugin.Armors.Remove(game.Hat);
        game.Game.Write();
        await project.RunRecipesFor.Execute(rows).ToTask().ConfigureAwait(true);

        project.Session.ShouldNotBeSameAs(before);
        asked.Distinct().ShouldBe([(game.Boots, "Sabatons")]);
    });

    [Fact]
    public Task NothingShownOrHiddenKeepsTheModlistBefore() => Headless.Run(async () =>
    {
        using var game = new Armory();
        using var project = await game.OpenAsync().ConfigureAwait(true);
        Noticing(project);
        var old = Old(project);
        await ShowEverythingAsync(project, game).ConfigureAwait(true);
        game.Plugin.Armors.Single(a => a.FormKey == game.Boots).Weight = 42;
        game.Game.Write();
        await RunAsync(project, new MadeFileTool(_ => 0), game).ConfigureAwait(true);

        await Ui.Until(() =>
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            return old.All(o => !o.IsAlive);
        }, "the modlist before let go", () => string.Join(", ", old.Select(o => o.IsAlive))).ConfigureAwait(true);
        project.Problems.ShouldBeEmpty();
    });

    // apart, so no local of the test holds them
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] Old(ProjectViewModel project) => [new(project.Session), new(project.Session!.Modlist.Data)];

    // each panel shows something, then is out of view
    private static async Task ShowEverythingAsync(ProjectViewModel project, Armory game)
    {
        await NameAsync(project, game.Boots, "Mine").ConfigureAwait(true);
        var records = project.Records!;
        records.Filters.Open = true;
        ProjectSetup.Select(project, [.. records.Find([game.Boots])]);
        List<ISubjectPanel> panels = [.. Panels.Select(id => project.Panels!.For(id)!)];
        panels[^1].IsPinned = true;
        var tab = project.Keep(new TraitsTarget(records.Find([game.Hat])));
        Show(true);
        foreach (var document in new[] { tab.Document, project.Document! })
        {
            foreach (var view in Enum.GetValues<TraitsDocumentView>())
            {
                document.View = view;
                await Task.Delay(150).ConfigureAwait(true);
            }
        }
        await Ui.Until(() => project.Inspector!.Rows.Count > 0 && !tab.Traits.Working && !project.Traits!.Working, "everything shown").ConfigureAwait(true);
        Show(false);

        void Show(bool shown)
        {
            (project.Inspector!.IsShown, project.Previews!.IsShown, project.References!.IsShown, tab.IsShown) = (shown, shown, shown, shown);
            panels.ForEach(p => p.IsShown = shown);
        }
    }

    private static bool Same(SavedFilter first, SavedFilter second) =>
        first.Chips.Select(c => (c.Kind, c.Negated, string.Join('|', c.Values.Select(v => v.Key)))).SequenceEqual(second.Chips.Select(c => (c.Kind, c.Negated, string.Join('|', c.Values.Select(v => v.Key)))));

    private static List<(FormKey, string)> Names(ProjectViewModel project) =>
        [.. project.Session!.Replay.All.Where(e => e.Edit.Change is SetName).Select(e => (e.Edit.Target, ((SetName)e.Edit.Change).Name))];

    private static Task<Unit> NameAsync(ProjectViewModel project, FormKey record, string name) =>
        project.Act.Execute([new AddRule(new Edit(record, new SetName(name)))]).ToTask();

    private static List<NoticeList> Noticing(ProjectViewModel project)
    {
        List<NoticeList> notices = [];
        project.ShowNotice.RegisterHandler(context =>
        {
            notices.Add(context.Input);
            context.SetOutput(Unit.Default);
        });
        return notices;
    }

    private static Task RunAsync(ProjectViewModel project, MadeFileTool tool, Armory game) =>
        project.ToolLayers.RunAsync(tool.Name, null, _ => Task.FromResult<ITool?>(tool), game.Game.Tree.Path("tools"));

    private sealed class Armory : IDisposable
    {
        public Armory()
        {
            Plugin = Game.Mod("Armory");
            (Boots, Gloves, Hat) = (Add("Boots"), Add("Gloves"), Add("Hat"));
        }

        public SkyrimMo2 Game { get; } = new();

        public SkyrimMod Plugin { get; }

        public FormKey Boots { get; }

        public FormKey Gloves { get; }

        public FormKey Hat { get; }

        public async Task<ProjectViewModel> OpenAsync(IReadOnlyList<IPatcher>? patchers = null)
        {
            var project = ProjectSetup.Open(Game.Write(), patchers: patchers);
            await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 3, "the armors listed").ConfigureAwait(true);
            return project;
        }

        public void Dispose() => Game.Dispose();

        private FormKey Add(string name)
        {
            var armor = Plugin.Armors.AddNew(name);
            (armor.Name, armor.Weight) = (name, 10);
            return armor.FormKey;
        }
    }
}
