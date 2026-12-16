// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class LayerOfferTests
{
    [Fact]
    public Task AChangeAKidLayerCannotHoldIsOfferedTheLayersThatCanAndGoesIntoThePickedOne() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var session = project.Session!;
        session.Edit(p => LayerOperations.Add(p, new RulesLayer(LayerOperations.NewId(p), "Keywords", "kid")));
        LayerOfferViewModel? offered = null;
        using var handler = project.AskLayer.RegisterHandler(context =>
        {
            offered = context.Input;
            context.Input.Selected = context.Input.Options.Single(o => o.Layer == Project.FirstLayer);
            context.SetOutput(true);
        });

        await project.Act.Execute([new AddRule(new Edit(cuirass.FormKey, new SetName("Plate")))]).ToTask().ConfigureAwait(true);

        offered.ShouldNotBeNull().Intro.ShouldBe(Formats.Format(Formats.LayerOfferIntro, "Keywords", "Keyword Item Distributor (KID)"));
        offered.Options.Select(o => o.Text).ShouldContain(Punctuation.Labeled("Test", Strings.WriterPlugin));
        offered.Options.Select(o => o.Target?.Id).ShouldContain(EspWriter.Id);
        session.Project.ActiveLayer.ShouldBe(Project.FirstLayer);
        session.Project.Active!.Rules.ShouldHaveSingleItem().Changes.ShouldBe([new SetName("Plate")]);
        session.Project.Layers.Single(l => l.Target == "kid").Rules.ShouldBeEmpty();
        session.Replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(cuirass.FormKey, new SetName("Plate"))]);
    });

    [Fact]
    public Task AnEditWhileAGeneratedLayerIsActiveIsOfferedANewLayerOfItsTargetDirectlyAboveItAndGoesThere() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var session = project.Session!;
        var run = new LayerRun("x:tag", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch);
        session.Edit(p => LayerOperations.Add(p, new RulesLayer("run", "Rated", EspWriter.Id) { Run = run }));
        LayerOfferViewModel? offered = null;
        using var handler = project.AskLayer.RegisterHandler(context =>
        {
            offered = context.Input;
            context.SetOutput(true);
        });

        await project.Act.Execute([new AddRule(new Edit(cuirass.FormKey, new SetName("Plate")))]).ToTask().ConfigureAwait(true);

        offered.ShouldNotBeNull().Intro.ShouldBe(Formats.Format(Formats.LayerOfferGenerated, "Rated", Strings.WriterPlugin));
        offered.Options.Select(o => o.Text).ShouldBe([Formats.Format(Formats.LayerOfferNew, Strings.WriterPlugin), Punctuation.Labeled("Test", Strings.WriterPlugin)]);
        offered.Options.ShouldAllBe(o => o.Layer != "run");
        offered.Selected.ShouldNotBeNull().Target.ShouldNotBeNull().Id.ShouldBe(EspWriter.Id);
        var stack = StackOrder.Layers(session.Project.Stack).Select(l => l.Layer).ToList();
        stack.IndexOf(session.Project.ActiveLayer!).ShouldBe(stack.IndexOf("run") + 1);
        session.Project.Active!.Run.ShouldBeNull();
        session.Project.Layers.Single(l => l.Id == "run").Rules.ShouldBeEmpty();
        session.Replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(cuirass.FormKey, new SetName("Plate"))]);

        await project.Undo.Execute().ToTask().ConfigureAwait(true);

        session.Project.Layers.Select(l => l.Id).ShouldBe([Project.FirstLayer, "run"], ignoreOrder: true);
        session.Project.ActiveLayer.ShouldBe("run");
        session.Replay.Edits.ShouldBeEmpty();
    });
}
