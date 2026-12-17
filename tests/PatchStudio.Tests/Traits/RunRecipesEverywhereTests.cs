// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>Edit > Run Recipes: a run type on every record of the types it suggests for, wherever the record list is.</summary>
public sealed class RunRecipesEverywhereTests
{
    [Fact]
    public Task RunsThePickedTypeOnEveryRecordOfItsTypesTheProjectsOwnTooAndOnNoOther() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var session = project.Session!;
        var made = new FormKey(ProjectRecords.Plugin, 0x800);
        await project.Act.Execute([new CreateRecord("Armor", made, "PS_Made")]).ToTask().ConfigureAwait(true);
        RunRecipesViewModel? shown = null;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            shown = context.Input;
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "a:armor");
            context.SetOutput(true);
        });

        await project.RunRecipes.Execute().ToTask().ConfigureAwait(true);

        shown.ShouldNotBeNull();
        (shown.Types.Single(t => t.Id == "a:armor").Records, shown.Types.Single(t => t.Id == "a:weapons").Records).ShouldBe((3, 1));
        await Ui.Until(() => session.Project.Layers.Count == 2, "the run's layer", () => string.Join("; ", project.Problems.Select(p => p.Text))).ConfigureAwait(true);
        fixture.TakeAsked().ShouldBe([fixture.Plain, fixture.Other, made], ignoreOrder: true);
        session.Project.Active!.Run.ShouldNotBeNull().AllRecords.ShouldBeTrue();
        foreach (var armor in new[] { fixture.Plain, fixture.Other, made })
        {
            session.Replay.Traits[armor].Keys.ShouldBe(["a:marked"]);
        }
        session.Replay.Traits.ContainsKey(fixture.Blade).ShouldBeFalse();
    });

    [Fact]
    public Task ALayerRunOnEveryRecordGoesStaleWithTheLoadOrderAndRunningItAgainAsksEveryRecordWithThoseMadeSince() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var session = project.Session!;
        var hand = session.Project.ActiveLayer!;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "a:armor");
            context.SetOutput(true);
        });
        await project.RunRecipes.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => session.Project.Layers.Count == 2, "the run's layer").ConfigureAwait(true);
        var layer = session.Project.Active!.Id;
        fixture.TakeAsked().Count.ShouldBe(2);
        LayerRow? Shown() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == layer);
        LayerRow Row() => Shown()!;
        await Ui.Until(() => Shown() is { Reruns: true }, "the run's row").ConfigureAwait(true);
        Row().IsStale.ShouldBeFalse();
        var plugin = game.Tree.Path("MO2/mods/Armory/Armory.esp");
        File.SetLastWriteTimeUtc(plugin, File.GetLastWriteTimeUtc(plugin).AddMinutes(1));
        project.Layers.Refresh();
        await Ui.Until(() => Row().IsStale, "the run's layer stale").ConfigureAwait(true);
        Row().Stale.ShouldBe(Strings.StaleLoadOrder);
        session.Edit(p => LayerOperations.Activate(p, hand));
        var made = new FormKey(ProjectRecords.Plugin, 0x800);
        await project.Act.Execute([new CreateRecord("Armor", made, "PS_Made")]).ToTask().ConfigureAwait(true);

        await project.Layers.Rerun.Execute(Row()).ToTask().ConfigureAwait(true);

        project.Session.ShouldNotBeSameAs(session);
        session = project.Session!;
        await Ui.Until(() => session.Replay.Traits.ContainsKey(made), "the new armor marked", () => string.Join("; ", project.Problems.Select(p => p.Text))).ConfigureAwait(true);
        fixture.TakeAsked().ShouldBe([fixture.Plain, fixture.Other, made], ignoreOrder: true);
        session.Replay.Traits[fixture.Plain].Keys.ShouldBe(["a:marked"]);
        var rerun = session.Project.Layers.Single(l => l.Id == layer);
        rerun.Run!.AllRecords.ShouldBeTrue();
        rerun.Run.Inputs.Asked.ShouldBe([fixture.Plain, fixture.Other, made], ignoreOrder: true);
        await Ui.Until(() => !Row().IsStale, "the run's layer fresh").ConfigureAwait(true);
    });

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game, Fixture fixture)
    {
        var project = ProjectSetup.Open(game.Write(), patchers: [fixture.Patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        return project;
    }

    // two armors and a weapon; a's Armor marks type marks any armor it is run on, and its Weapon marks type is for weapons only
    private sealed class Fixture
    {
        private ConcurrentQueue<FormKey> _asked = new();

        private Fixture(FormKey plain, FormKey other, FormKey blade, FormKey marked)
        {
            (Plain, Other, Blade) = (plain, other, blade);
            Patcher = new FakePatcher("a", [new FakeKeywordTrait("marked", marked, group: "M")],
            [
                new FakeRecipe("armor", r =>
                {
                    _asked.Enqueue(r.FormKey);
                    return ["a:marked"];
                }, new HashSet<string> { "a:marked" }, runOnly: true, type: new RecipeType("a:armor", "Armor marks"), recordTypes: new HashSet<string> { "Armor" }),
                new FakeRecipe("weapons", _ => ["a:marked"], new HashSet<string> { "a:marked" }, runOnly: true, type: new RecipeType("a:weapons", "Weapon marks"),
                    recordTypes: new HashSet<string> { "Weapon" }),
            ]);
        }

        public FormKey Plain { get; }

        public FormKey Other { get; }

        public FormKey Blade { get; }

        public FakePatcher Patcher { get; }

        /// <summary>The records the armor Recipe was asked about while run since this was last called, each once.</summary>
        public IReadOnlyList<FormKey> TakeAsked() => [.. Interlocked.Exchange(ref _asked, new ConcurrentQueue<FormKey>()).Distinct()];

        public static Fixture Add(SkyrimMo2 game)
        {
            var armory = game.Mod("Armory");
            var marked = armory.Keywords.AddNew("Marked");
            var plain = armory.Armors.AddNew("Plain");
            plain.Name = "Plain";
            var other = armory.Armors.AddNew("Other");
            other.Name = "Other";
            var blade = armory.Weapons.AddNew("Blade");
            blade.Name = "Blade";
            return new Fixture(plain.FormKey, other.FormKey, blade.FormKey, marked.FormKey);
        }
    }
}
