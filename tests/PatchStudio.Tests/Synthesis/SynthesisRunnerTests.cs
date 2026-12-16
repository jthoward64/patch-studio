// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Resources;
using PatchStudio.Synthesis;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Synthesis;
using Shouldly;

namespace PatchStudio.Tests.Synthesis;

/// <summary>Running a Synthesis patcher from the Layers panel: picked, its settings asked, its output a new layer, and run again from its layer.</summary>
public sealed class SynthesisRunnerTests
{
    [Fact]
    public Task APatcherFromAFolderRunsOnTheSettingsGivenIntoANewLayerAndRunsAgainFromItsLayerOnThoseItRanWith() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        (cuirass.Name, cuirass.Weight) = ("Cuirass", 10);
        game.Files("Armory", "textures/cuirass.dds", "dds");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor listed").ConfigureAwait(true);
        project.SynthesisCache = game.Tree.Path("synthesis");
        project.SynthesisRegistryAsync = _ => Task.FromResult<IReadOnlyList<RegistryPatcher>>(
            [new RegistryPatcher("https://example.invalid/r.git", "R/R.csproj", "Remote", "", ["Fallout4"], "abc")]);
        var (seen, factor) = ("\"Factor\": 2.0", "3.0");
        SynthesisPickerViewModel? picked = null;
        SynthesisSettingsViewModel? asked = null;
        using var picking = project.AskSynthesisPatcher.RegisterHandler(context =>
        {
            picked = context.Input;
            context.Input.FromFolder = true;
            context.Input.Folder = Fixture();
            context.SetOutput(true);
        });
        using var settling = project.AskSynthesisSettings.RegisterHandler(context =>
        {
            asked = context.Input;
            context.Input.Text.ShouldContain(seen);
            context.Input.Text = System.Text.RegularExpressions.Regex.Replace(context.Input.Text, "\"Factor\": [0-9.]+", $"\"Factor\": {factor}")
                .Replace("\"Touch\": \"\"", "\"Touch\": \"textures/cuirass.dds\"", StringComparison.Ordinal);
            context.Input.Check().ShouldBeTrue();
            context.SetOutput(true);
        });
        List<NoticeList> notices = [];
        using var noticing = project.ShowNotice.RegisterHandler(context =>
        {
            notices.Add(context.Input);
            context.SetOutput(System.Reactive.Unit.Default);
        });
        var trusted = false;
        List<string> warned = [];
        using var warning = project.AskSynthesisWrites.RegisterHandler(context =>
        {
            warned.Add(context.Input.Text);
            context.SetOutput(trusted);
        });
        project.Layers.OffersSynthesis.ShouldBeTrue();

        await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);

        warned.ShouldBe([Formats.Format(Formats.SynthesisWritesIntro, "SynthesisFixture")]);
        project.Session!.Project.Layers.Count.ShouldBe(1);
        trusted = true;
        await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);

        picked.ShouldNotBeNull().HasRegistry.ShouldBeFalse();
        await Ui.Until(() => project.Session!.Project.Layers.Count == 2, "the patcher's layer", () => string.Join("; ", project.Problems.Select(p => p.Text))).ConfigureAwait(true);
        var session = project.Session!;
        var layer = session.Project.Active.ShouldNotBeNull();
        (layer.Name, layer.Target, layer.Run!.Generator.StartsWith("synthesis:", StringComparison.Ordinal)).ShouldBe(("SynthesisFixture", EspWriter.Id, true));
        session.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).ShouldContain(new SetField(RecordField.Weight, 30));
        LayerRow? Row() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == layer.Id);
        await Ui.Until(() => Row() is { Reruns: true }, "the layer's row").ConfigureAwait(true);
        Row()!.Made.ShouldBe(Formats.Format(Formats.LayersRunFromWrites, layer.Run.Generator, layer.Run.Version));
        var touched = Path.GetFullPath(game.Tree.Path("MO2/mods/Armory/textures/cuirass.dds"));
        var notice = notices.ShouldHaveSingleItem();
        (notice.Title, notice.Intro).ShouldBe((Strings.SynthesisChangedTitle, Formats.Format(Formats.SynthesisChangedFiles, "SynthesisFixture", 1)));
        notice.Lines.ShouldBe([touched]);

        (seen, factor) = ("\"Factor\": 3.0", "5.0");
        asked = null;
        await project.Layers.Rerun.Execute(Row()!).ToTask().ConfigureAwait(true);

        asked.ShouldNotBeNull().Text.ShouldContain("\"Factor\": 5.0");
        await Ui.Until(() => session.Replay.AllOn[cuirass.FormKey].Any(e => e.Edit.Change == new SetField(RecordField.Weight, 50)), "the layer run again").ConfigureAwait(true);
        session.Project.Layers.Count.ShouldBe(2);
    });

    [Fact]
    public Task RunningAgainAPatcherThatChangesAModFileSaysSoBeforeAskingToKeepAndTheQuestionSaysTheFilesStayChanged() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        (cuirass.Name, cuirass.Weight) = ("Cuirass", 10);
        game.Files("Armory", "textures/cuirass.dds", "dds");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor listed").ConfigureAwait(true);
        project.SynthesisCache = game.Tree.Path("synthesis");
        var factor = "3.0";
        using var picking = project.AskSynthesisPatcher.RegisterHandler(context =>
        {
            context.Input.FromFolder = true;
            context.Input.Folder = Fixture();
            context.SetOutput(true);
        });
        using var settling = project.AskSynthesisSettings.RegisterHandler(context =>
        {
            context.Input.Text = System.Text.RegularExpressions.Regex.Replace(context.Input.Text, "\"Factor\": [0-9.]+", $"\"Factor\": {factor}")
                .Replace("\"Touch\": \"\"", "\"Touch\": \"textures/cuirass.dds\"", StringComparison.Ordinal);
            context.SetOutput(true);
        });
        using var warning = project.AskSynthesisWrites.RegisterHandler(context => context.SetOutput(true));
        List<string> asked = [];
        using var noticing = project.ShowNotice.RegisterHandler(context =>
        {
            asked.Add(context.Input.Title);
            context.SetOutput(System.Reactive.Unit.Default);
        });
        using var keeping = project.AskRerunKeep.RegisterHandler(context =>
        {
            asked.Add(context.Input.Text);
            context.SetOutput(false);
        });
        await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Project.Layers.Count == 2, "the patcher's layer", () => string.Join("; ", project.Problems.Select(p => p.Text))).ConfigureAwait(true);
        var session = project.Session!;
        var layer = session.Project.Active.ShouldNotBeNull();
        LayerRow? Row() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == layer.Id);
        await Ui.Until(() => Row() is { Reruns: true }, "the layer's row").ConfigureAwait(true);
        asked.Clear();
        factor = "5.0";

        await project.Layers.Rerun.Execute(Row()!).ToTask().ConfigureAwait(true);

        asked.ShouldBe([Strings.SynthesisChangedTitle, Formats.Format(Formats.RerunKeepIntroFilesStay, layer.Name, 0, 0, 1)]);
        session.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).ShouldContain(new SetField(RecordField.Weight, 30));
    });

    [Fact]
    public Task APatcherThatChangesAModFileAndThenFailsLeavesNoLayerAndStillSaysWhichFilesItChanged() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        game.Files("Armory", "textures/cuirass.dds", "dds");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor listed").ConfigureAwait(true);
        project.SynthesisCache = game.Tree.Path("synthesis");
        using var picking = project.AskSynthesisPatcher.RegisterHandler(context =>
        {
            context.Input.FromFolder = true;
            context.Input.Folder = Fixture();
            context.SetOutput(true);
        });
        using var settling = project.AskSynthesisSettings.RegisterHandler(context =>
        {
            context.Input.Text = context.Input.Text.Replace("\"Touch\": \"\"", "\"Touch\": \"textures/cuirass.dds\"", StringComparison.Ordinal)
                .Replace("\"Fail\": false", "\"Fail\": true", StringComparison.Ordinal);
            context.SetOutput(true);
        });
        using var warning = project.AskSynthesisWrites.RegisterHandler(context => context.SetOutput(true));
        List<NoticeList> notices = [];
        using var noticing = project.ShowNotice.RegisterHandler(context =>
        {
            notices.Add(context.Input);
            context.SetOutput(System.Reactive.Unit.Default);
        });

        await Should.ThrowAsync<InvalidOperationException>(() => project.Layers.AddSynthesis.Execute().ToTask()).ConfigureAwait(true);

        var notice = notices.ShouldHaveSingleItem();
        (notice.Title, notice.Intro).ShouldBe((Strings.SynthesisChangedTitle, Formats.Format(Formats.SynthesisChangedFiles, "SynthesisFixture", 1)));
        notice.Lines.ShouldBe([Path.GetFullPath(game.Tree.Path("MO2/mods/Armory/textures/cuirass.dds"))]);
        project.Session!.Project.Layers.Count.ShouldBe(1);
    });

    private static string Fixture()
    {
        var at = new DirectoryInfo(AppContext.BaseDirectory);
        while (at is not null && !Directory.Exists(Path.Combine(at.FullName, "tests", "fixtures", "SynthesisFixture")))
        {
            at = at.Parent;
        }
        return Path.Combine(at.ShouldNotBeNull().FullName, "tests", "fixtures", "SynthesisFixture");
    }
}
