// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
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
        var fixture = RecipeRunFixture.Add(game);
        using var project = await fixture.Opened(game).ConfigureAwait(true);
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
        session.Active!.Run.ShouldNotBeNull().AllRecords.ShouldBeTrue();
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
        var fixture = RecipeRunFixture.Add(game);
        using var project = await fixture.Opened(game).ConfigureAwait(true);
        var session = project.Session!;
        var hand = session.ActiveLayer!;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "a:armor");
            context.SetOutput(true);
        });
        await project.RunRecipes.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => session.Project.Layers.Count == 2, "the run's layer").ConfigureAwait(true);
        var layer = session.Active!.Id;
        fixture.TakeAsked().Count.ShouldBe(2);
        LayerRow? Shown() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == layer);
        LayerRow Row() => Shown()!;
        await Ui.Until(() => Shown() is { CanBuild: true }, "the run's row").ConfigureAwait(true);
        Row().IsStale.ShouldBeFalse();
        var plugin = game.Tree.Path("MO2/mods/Armory/Armory.esp");
        File.SetLastWriteTimeUtc(plugin, File.GetLastWriteTimeUtc(plugin).AddMinutes(1));
        project.Layers.Refresh();
        await Ui.Until(() => Row().IsStale, "the run's layer stale").ConfigureAwait(true);
        Row().Stale.ShouldBe(Strings.StaleLoadOrder);
        session.Activate(hand);
        var made = new FormKey(ProjectRecords.Plugin, 0x800);
        await project.Act.Execute([new CreateRecord("Armor", made, "PS_Made")]).ToTask().ConfigureAwait(true);

        await project.Layers.Build.Execute(Row()).ToTask().ConfigureAwait(true);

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
}
