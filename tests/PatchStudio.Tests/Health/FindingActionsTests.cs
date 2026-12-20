// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Pandora;
using PatchStudio.Tests.Projects;
using PatchStudio.Tests.Traits;
using PatchStudio.ViewModels.Pandora;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Tools;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Pandora;
using Shouldly;

namespace PatchStudio.Tests.Health;

/// <summary>The fixes health findings offer, carried out in the open project.</summary>
public sealed class FindingActionsTests
{
    [Fact]
    public Task RunsRecipesOpensARecordSelectsRecordsMovesALayerAndRerunsItAndSaysWhenWhatAFixNamesIsGone() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = RecipeRunFixture.Add(game);
        using var project = await fixture.Opened(game).ConfigureAwait(true);
        var session = project.Session!;
        var hand = session.ActiveLayer!;
        using var asked = project.AskRunRecipes.RegisterHandler(context => context.SetOutput(true));
        Task CarryOut(FindingAction action) => project.CarryOut.Execute(action).ToTask();
        List<string> Order() => [.. project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Select(r => r.Id)];

        await CarryOut(new RunRecipes("a:armor", [fixture.Plain])).ConfigureAwait(true);
        await Ui.Until(() => session.Project.Layers.Count == 2, "the run's layer", () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        fixture.TakeAsked().ShouldBe([fixture.Plain]);
        var run = session.Active!.Id;

        await CarryOut(new OpenRecord(fixture.Other, "Armor")).ConfigureAwait(true);
        await Ui.Until(() => project.Records!.Selected?.Record.FormKey == fixture.Other, "the other armor selected").ConfigureAwait(true);

        await CarryOut(new SelectRecords([fixture.Plain, fixture.Other])).ConfigureAwait(true);
        await Ui.Until(() => project.Records!.SelectedRows.Select(r => r.Record.FormKey).Order().SequenceEqual(new[] { fixture.Plain, fixture.Other }.Order()),
            "both armors selected").ConfigureAwait(true);

        await Ui.Until(() => Order().Count == 2, "both layers listed").ConfigureAwait(true);
        var below = Order().IndexOf(hand) > Order().IndexOf(run);
        await CarryOut(new MoveLayer(hand, run, Above: below)).ConfigureAwait(true);
        await Ui.Until(() => (Order().IndexOf(hand) < Order().IndexOf(run)) == below, "the hand layer moved").ConfigureAwait(true);

        var plugin = game.Tree.Path("MO2/mods/Armory/Armory.esp");
        File.SetLastWriteTimeUtc(plugin, File.GetLastWriteTimeUtc(plugin).AddMinutes(1));
        project.Layers.Refresh();
        await Ui.Until(() => project.Layers.Row(run) is { IsStale: true }, "the run's layer stale").ConfigureAwait(true);
        await CarryOut(new RerunLayer(run)).ConfigureAwait(true);
        await Ui.Until(() => project.Layers.Row(run) is { IsStale: false }, "the run's layer fresh", () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        fixture.TakeAsked().ShouldBe([fixture.Plain]);
        project.Problems.ShouldBeEmpty();

        await CarryOut(new RerunLayer("gone")).ConfigureAwait(true);
        project.Problems.ShouldBe([Strings.HealthFixGone]);
        await CarryOut(new OpenRecord(fixture.Other, "NoSuchType")).ConfigureAwait(true);
        project.Problems.ShouldBe([Strings.HealthFixGone]);
    });

    [Fact]
    public Task AddsAToolLayerAndOpensItsSettingsWithTheSettingToHighlight() => Headless.Run(async () =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "nothing mounts the data folder yet");
        using var game = new SkyrimMo2();
        PandoraRunnerTests.Patch(game, "one", "One", "bFromOne");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.PandoraCache = game.Tree.Path("cache");
        List<SaveChoice> opened = [];
        using var setting = project.AskBehaviors.RegisterHandler(context =>
        {
            opened.Add(context.Input.Saving);
            context.SetOutput(context.Input.Saving.Adding);
        });

        await project.CarryOut.Execute(new AddToolLayer(ToolKind.Pandora)).ToTask().ConfigureAwait(true);
        var layer = project.Session!.Project.Layers.Single(l => l.Behaviors is not null).Id;
        await project.CarryOut.Execute(new OpenLayerSettings(layer, "patches")).ToTask().ConfigureAwait(true);

        opened.Select(s => (s.Adding, s.Highlight)).ShouldBe([(true, null), (false, "patches")]);
        project.Problems.ShouldBeEmpty();
    });

    [Fact]
    public Task ASettingsWindowFocusesTheSettingItIsAskedToHighlightAndNothingForAKeyNoSettingCarries() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var pandora = new PandoraWindow(new PandoraViewModel([], new(), null, []) { Saving = new SaveChoice(adding: false, highlight: "patches") });
        pandora.Show();
        SettingAnchor.GetHighlight(pandora).ShouldBe("patches");
        errors.Logged.ShouldBeEmpty();
        pandora.Close();

        static (Window Window, TextBox First, TextBox Anchored) Open(string key)
        {
            var (first, anchored) = (new TextBox(), new TextBox());
            SettingAnchor.SetKey(anchored, "wanted");
            var window = new Window { Content = new StackPanel { Children = { first, anchored } } };
            SettingAnchor.SetHighlight(window, key);
            window.Show();
            return (window, first, anchored);
        }

        var found = Open("wanted");
        await Ui.Until(() => found.Anchored.IsFocused, "the anchored setting focused").ConfigureAwait(true);
        found.Window.Close();

        var missing = Open("other");
        Dispatcher.UIThread.RunJobs();
        (missing.First.IsFocused, missing.Anchored.IsFocused).ShouldBe((false, false));
        missing.Window.Close();
    });
}
