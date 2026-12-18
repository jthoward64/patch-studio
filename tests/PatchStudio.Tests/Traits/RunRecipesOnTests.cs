// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>A run of one Recipe type on given records, as a health finding's fix starts it.</summary>
public sealed class RunRecipesOnTests
{
    [Fact]
    public Task RunsTheTypeOnTheRecordsAloneAndItsRerunAsksThemAgain() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = RecipeRunFixture.Add(game);
        using var project = await fixture.Opened(game).ConfigureAwait(true);
        var session = project.Session!;
        RunRecipesViewModel? shown = null;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            shown = context.Input;
            context.SetOutput(true);
        });

        await project.RunRecipesOn.Execute(("a:armor", [fixture.Plain])).ToTask().ConfigureAwait(true);

        shown.ShouldNotBeNull().Types.Select(t => t.Id).ShouldBe(["a:armor"]);
        await Ui.Until(() => session.Project.Layers.Count == 2, "the run's layer", () => string.Join("; ", project.Problems.Select(p => p.Text))).ConfigureAwait(true);
        fixture.TakeAsked().ShouldBe([fixture.Plain]);
        var layer = session.Active!.Id;
        session.Active.Run.ShouldNotBeNull().AllRecords.ShouldBeFalse();
        session.Active.Run.Inputs.Asked.ShouldBe([fixture.Plain]);
        session.Replay.Traits[fixture.Plain].Keys.ShouldBe(["a:marked"]);
        session.Replay.Traits.ContainsKey(fixture.Other).ShouldBeFalse();

        LayerRow? Shown() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == layer);
        LayerRow Row() => Shown()!;
        await Ui.Until(() => Shown() is { CanBuild: true }, "the run's row").ConfigureAwait(true);
        var plugin = game.Tree.Path("MO2/mods/Armory/Armory.esp");
        File.SetLastWriteTimeUtc(plugin, File.GetLastWriteTimeUtc(plugin).AddMinutes(1));
        project.Layers.Refresh();
        await Ui.Until(() => Row().IsStale, "the run's layer stale").ConfigureAwait(true);

        await project.Layers.Build.Execute(Row()).ToTask().ConfigureAwait(true);

        project.Session.ShouldNotBeSameAs(session);
        await Ui.Until(() => !Row().IsStale, "the run's layer fresh", () => string.Join("; ", project.Problems.Select(p => p.Text))).ConfigureAwait(true);
        fixture.TakeAsked().ShouldBe([fixture.Plain]);
        project.Session!.Project.Layers.Single(l => l.Id == layer).Run!.Inputs.Asked.ShouldBe([fixture.Plain]);
        project.Session.Replay.Traits.ContainsKey(fixture.Other).ShouldBeFalse();
    });

    [Fact]
    public Task SaysWhyWhenTheTypeIsNotInstalledOrNoRecordIsInTheModlist() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = RecipeRunFixture.Add(game);
        using var project = await fixture.Opened(game).ConfigureAwait(true);
        var askedAtAll = false;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            askedAtAll = true;
            context.SetOutput(false);
        });

        await project.RunRecipesOn.Execute(("z:gone", [fixture.Plain])).ToTask().ConfigureAwait(true);
        project.Problems.Select(p => p.Text).ShouldBe([Formats.Format(Formats.RecipeTypeGone, "z:gone")]);
        await project.RunRecipesOn.Execute(("a:armor", [new FormKey(ModKey.FromFileName("Missing.esp"), 0x800)])).ToTask().ConfigureAwait(true);
        project.Problems.Select(p => p.Text).ShouldBe([Strings.RunRecipesNoRecords]);

        askedAtAll.ShouldBeFalse();
        project.Session!.Project.Layers.Count.ShouldBe(1);
    });
}
