// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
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
        var (seen, factor) = ("\"Factor\": 2", "3.0");
        SynthesisPickerViewModel? picked = null;
        SynthesisSettingsViewModel? asked = null;
        using var picking = project.AskSynthesisPatcher.RegisterHandler(context =>
        {
            picked = context.Input;
            context.Input.FromFolder = true;
            context.Input.Folder = FixturePatchers.Folder("SynthesisFixture");
            context.SetOutput(true);
        });
        using var settling = project.AskSynthesisSettings.RegisterHandler(context =>
        {
            asked = context.Input;
            context.Input.IsJson = true;
            context.Input.Text.ShouldContain(seen);
            context.Input.Text = System.Text.RegularExpressions.Regex.Replace(context.Input.Text, "\"Factor\": [0-9.]+", $"\"Factor\": {factor}")
                .Replace("\"Touch\": \"\"", $"\"Touch\": \"{game.Tree.Path("MO2/mods/Armory/textures/cuirass.dds").Replace('\\', '/')}\"", StringComparison.Ordinal);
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
        await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);

        warned.ShouldBe([Formats.Format(Formats.SynthesisWritesIntro, "SynthesisFixture")]);
        project.Session!.Project.Layers.Count.ShouldBe(1);
        trusted = true;
        await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);

        picked.ShouldNotBeNull().HasRegistry.ShouldBeFalse();
        await Ui.Until(() => project.Session!.Project.Layers.Count == 2, "the patcher's layer", () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        var session = project.Session!;
        var layer = session.Active.ShouldNotBeNull();
        (layer.Name, layer.Target, layer.Run!.Generator.StartsWith("synthesis:", StringComparison.Ordinal)).ShouldBe(("SynthesisFixture", EspWriter.Id, true));
        session.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).ShouldContain(new SetField(RecordField.Weight, 30));
        LayerRow? Row() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == layer.Id);
        await Ui.Until(() => Row() is { CanBuild: true }, "the layer's row").ConfigureAwait(true);
        Row()!.Made.ShouldBe(Formats.Format(Formats.LayersRunFromWrites, layer.Run.Generator, layer.Run.Version));
        var touched = Path.GetFullPath(game.Tree.Path("MO2/mods/Armory/textures/cuirass.dds"));
        var notice = notices.ShouldHaveSingleItem();
        (notice.Title, notice.Intro).ShouldBe((Strings.ToolChangedTitle, Formats.Format(Formats.ToolChangedFiles, "SynthesisFixture", 1)));
        notice.Rows.Select(r => r.Text).ShouldBe([touched]);

        (seen, factor) = ("\"Factor\": 3", "5.0");
        asked = null;
        game.Files("Armory", "meshes/added.nif", "added");
        notices.Clear();
        await project.Layers.Build.Execute(Row()!).ToTask().ConfigureAwait(true);

        asked.ShouldNotBeNull().Text.ShouldContain("\"Factor\": 5.0");
        project.Session.ShouldNotBeSameAs(session);
        session = project.Session!;
        await Ui.Until(() => session.Replay.AllOn[cuirass.FormKey].Any(e => e.Edit.Change == new SetField(RecordField.Weight, 50)), "the layer run again").ConfigureAwait(true);
        session.Project.Layers.Count.ShouldBe(2);
        var run = notices.ShouldHaveSingleItem();
        run.Title.ShouldBe(Strings.BuildNoticesTitle);
        var part = run.Sections.ShouldNotBeNull().ShouldHaveSingleItem();
        (part.Heading, string.Join('|', part.Notices.Select(n => n.Title))).ShouldBe((layer.Name, $"{Strings.ModlistChangedTitle}|{Strings.ToolChangedTitle}"));
        (part.Notices[0].Intro, part.Notices[0].Rows.Select(r => r.Text).ShouldHaveSingleItem()).ShouldBe((Strings.ModlistChangedIntro, Formats.Format(Formats.ModlistChangedFiles, 1)));

        // nothing changed since the run before
        notices.Clear();
        seen = "\"Factor\": 5";
        await project.Layers.Build.Execute(Row()!).ToTask().ConfigureAwait(true);
        notices.Select(n => n.Title).ShouldBe([Strings.ToolChangedTitle]);
        project.Session.ShouldBeSameAs(session);
    });

    [Fact]
    public Task ALayerWhosePatchersSourceWasNeverTrustedHereAsksOnceAndBuildsNothingUntilItIsAlsoWhenEveryLayerIsBuilt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Weight = 10;
        var folder = game.Tree.Dir("patcher");
        foreach (var file in Directory.EnumerateFiles(FixturePatchers.Folder("SynthesisFixture")))
        {
            File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
        }
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor listed").ConfigureAwait(true);
        project.SynthesisCache = game.Tree.Path("synthesis");
        using var picking = project.AskSynthesisPatcher.RegisterHandler(context =>
        {
            (context.Input.FromFolder, context.Input.Folder, context.Input.Project) = (true, folder, "SynthesisFixture.csproj");
            context.SetOutput(true);
        });
        using var settling = project.AskSynthesisSettings.RegisterHandler(context => context.SetOutput(true));
        using var warning = project.AskSynthesisWrites.RegisterHandler(context => context.SetOutput(true));
        List<string> asked = [];
        var trusted = false;
        using var trusting = project.AskSynthesisSource.RegisterHandler(context =>
        {
            asked.Add(context.Input.Text);
            context.SetOutput(trusted);
        });
        await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Project.Layers.Count == 2, "the patcher's layer", () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        asked.ShouldBeEmpty();
        var layer = project.Session!.Active.ShouldNotBeNull().Id;
        LayerRow? Row() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == layer);
        await Ui.Until(() => Row() is { CanBuild: true }, "the layer's row").ConfigureAwait(true);

        // as on another computer
        project.SynthesisSources = new();
        project.SynthesisCache = game.Tree.Path("elsewhere");
        await File.WriteAllTextAsync(Path.Combine(folder, "Added.cs"), "", TestContext.Current.CancellationToken).ConfigureAwait(true);
        project.Session!.StalenessOf(layer).Stale.ShouldBeTrue();
        await project.Layers.Build.Execute(Row()!).ToTask().ConfigureAwait(true);
        await project.BuildAll.Execute().ToTask().ConfigureAwait(true);

        asked.Count.ShouldBe(2);
        asked.ShouldAllBe(t => t.Contains(folder, StringComparison.Ordinal) && t.Contains("SynthesisFixture.csproj", StringComparison.Ordinal));
        Directory.Exists(project.SynthesisCache).ShouldBeFalse();
        project.Session!.StalenessOf(layer).Stale.ShouldBeTrue();

        trusted = true;
        await project.BuildAll.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !project.Session!.StalenessOf(layer).Stale, "the layer built", () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        asked.Count.ShouldBe(3);
        await File.WriteAllTextAsync(Path.Combine(folder, "More.cs"), "", TestContext.Current.CancellationToken).ConfigureAwait(true);
        await project.BuildAll.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !project.Session!.StalenessOf(layer).Stale, "the layer built again", () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        asked.Count.ShouldBe(3);
    });

    [Fact]
    public Task WhatTheFormSetsReachesThePatcherAndRunAgainOpensTheFormOnIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("Cuirass");
        cuirass.Weight = 10;
        var tag = armory.Keywords.AddNew("Tag");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor listed").ConfigureAwait(true);
        project.SynthesisCache = game.Tree.Path("synthesis");
        using var picking = project.AskSynthesisPatcher.RegisterHandler(context =>
        {
            context.Input.FromFolder = true;
            context.Input.Folder = FixturePatchers.Folder("SynthesisFixture");
            context.SetOutput(true);
        });
        using var warning = project.AskSynthesisWrites.RegisterHandler(context => context.SetOutput(true));
        SynthesisSettingsViewModel? asked = null;
        var run = true;
        using var settling = project.AskSynthesisSettings.RegisterHandler(async context =>
        {
            asked = context.Input;
            if (run)
            {
                Fill(asked);
                asked.IsJson = true;
                asked.Text = asked.Text.Replace("\"Skipped\": []", "\"Skipped\": [\"Gone.esp\"]", StringComparison.Ordinal);
                asked.IsJson = false;
                asked.Row<SynthesisRecordViewModel>("Form").Text = "012E46:Gone.esp";
                using var choosing = asked.Modlist.AskRecord.RegisterHandler(choice =>
                {
                    choice.Input.Picked = choice.Input.Choices.Single(c => c.Form == tag.FormKey || c.Form == cuirass.FormKey);
                    choice.SetOutput(true);
                });
                await asked.Row<SynthesisRecordViewModel>("Tag").Pick.Execute().ToTask().ConfigureAwait(true);
                await asked.Row<SynthesisListViewModel>("Banned").Order.Added<SynthesisRecordViewModel>().Pick.Execute().ToTask().ConfigureAwait(true);
                asked.Check().ShouldBeTrue(asked.Error);
            }
            context.SetOutput(run);
        });

        await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Project.Layers.Count == 2, "the patcher's layer", () => string.Join("; ", project.Problems)).ConfigureAwait(true);

        var layer = project.Session!.Active.ShouldNotBeNull();
        layer.Files.Texts()["PatchStudioFixture/settings.txt"].ReplaceLineEndings("\n").TrimEnd().ShouldBe($"""
            {Reported}
            Tag {tag.FormKey}
            Banned {cuirass.FormKey}
            Form 012E46:Gone.esp
            Master Armory.esp
            Skipped Gone.esp
            """);
        LayerRow? Row() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == layer.Id);
        await Ui.Until(() => Row() is { CanBuild: true }, "the layer's row").ConfigureAwait(true);
        var ran = asked!.Json;
        (run, asked) = (false, null);
        await project.Layers.Build.Execute(Row()!).ToTask().ConfigureAwait(true);
        asked.ShouldNotBeNull().IsJson.ShouldBeFalse();
        asked.Row<SynthesisNumberViewModel>("Rounds").Number.ShouldBe(3);
        asked.Row<SynthesisListViewModel>("Skipped").Order.Rows.Single().Row.ShouldBeOfType<SynthesisPluginViewModel>().Selected.Plugin.ShouldBe(ModKey.FromFileName("Gone.esp"));
        System.Text.Json.Nodes.JsonNode.DeepEquals(System.Text.Json.Nodes.JsonNode.Parse(asked.Json), System.Text.Json.Nodes.JsonNode.Parse(ran)).ShouldBeTrue(asked.Json);
    });

    // what the fixture writes of the settings Fill gives it
    private const string Reported = """
        Rounds 3
        Seed 18446744073709551615
        Reach 0.3
        Style Ornate
        Extra deep 9
        Revision 7
        Since 2026-01-02
        Names second, first
        Counts 4
        Rules Iron(7: a b)
        Weights Ornate=1.5
        Places Whiterun=5
        """;

    private static void Fill(SynthesisSettingsViewModel form)
    {
        form.Row<ToggleSettingViewModel>("Report").IsOn = true;
        form.Row<SynthesisNumberViewModel>("Rounds").Number = 3;
        form.Row<SynthesisNumberViewModel>("Seed").Number = ulong.MaxValue;
        form.Row<SynthesisNumberViewModel>("Reach").Number = 0.3m;
        var look = form.Row<ChoiceSettingViewModel>("Look");
        look.Selected = look.Choices.Single(c => c.Label == "Ornate");
        var extra = form.Row<SynthesisGroupViewModel>("Extra");
        extra.Rows.Row<TextSettingViewModel>("Prefix").Text = "deep";
        extra.Rows.Row<SynthesisGroupViewModel>("Inner").Rows.Row<SynthesisNumberViewModel>("Depth").Number = 9;
        var names = form.Row<SynthesisListViewModel>("Names").Order;
        names.Added<TextSettingViewModel>().Text = "second";
        names.MoveUp.Execute().Subscribe();
        form.Row<SynthesisListViewModel>("Counts").Order.Added<SynthesisNumberViewModel>().Number = 4;
        var rule = form.Row<SynthesisListViewModel>("Rules").Order.Added<SynthesisGroupViewModel>().Rows;
        rule.Row<TextSettingViewModel>("Called").Text = "Iron";
        rule.Row<SynthesisNumberViewModel>("Rate").Number = 7;
        var words = rule.Row<SynthesisListViewModel>("Words").Order;
        words.Added<TextSettingViewModel>().Text = "a";
        words.Added<TextSettingViewModel>().Text = "b";
        form.Row<SynthesisGroupViewModel>("Weights").Rows.Row<SynthesisNumberViewModel>("Ornate").Number = 1.5m;
        var places = form.Row<SynthesisListViewModel>("Places").Order;
        places.Added<SynthesisGroupViewModel>().Rows.Row<SynthesisNumberViewModel>("Depth").Number = 5;
        places.Selected!.Key = "Whiterun";
        Plugin(form.Row<SynthesisPluginViewModel>("Master"), "Armory.esp");
    }

    private static void Plugin(SynthesisPluginViewModel row, string plugin) => row.Selected = row.Choices.Single(c => c.Label == plugin);

    [Fact]
    public Task RunningAgainAPatcherThatChangesAModFileAndDeletesAnotherSaysSoBeforeAskingToKeepAndTheQuestionSaysTheFilesStayChanged() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        (cuirass.Name, cuirass.Weight) = ("Cuirass", 10);
        game.Files("Armory", "textures/cuirass.dds", "dds");
        game.Files("Armory", "textures/gone.dds", "dds");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor listed").ConfigureAwait(true);
        project.SynthesisCache = game.Tree.Path("synthesis");
        var factor = "3.0";
        using var picking = project.AskSynthesisPatcher.RegisterHandler(context =>
        {
            context.Input.FromFolder = true;
            context.Input.Folder = FixturePatchers.Folder("SynthesisFixture");
            context.SetOutput(true);
        });
        using var settling = project.AskSynthesisSettings.RegisterHandler(context =>
        {
            context.Input.IsJson = true;
            context.Input.Text = System.Text.RegularExpressions.Regex.Replace(context.Input.Text, "\"Factor\": [0-9.]+", $"\"Factor\": {factor}")
                .Replace("\"Touch\": \"\"", $"\"Touch\": \"{game.Tree.Path("MO2/mods/Armory/textures/cuirass.dds").Replace('\\', '/')}\"", StringComparison.Ordinal)
                .Replace("\"Delete\": \"\"", "\"Delete\": \"textures/gone.dds\"", StringComparison.Ordinal);
            context.SetOutput(true);
        });
        using var warning = project.AskSynthesisWrites.RegisterHandler(context => context.SetOutput(true));
        List<string> asked = [];
        using var noticing = project.ShowNotice.RegisterHandler(context =>
        {
            asked.Add(string.Join('|', [context.Input.Title, .. context.Input.Sections?.SelectMany(p => p.Notices.Select(n => n.Title)) ?? []]));
            context.SetOutput(System.Reactive.Unit.Default);
        });
        using var keeping = project.AskRerunKeep.RegisterHandler(context =>
        {
            asked.Add(context.Input.Text);
            context.SetOutput(false);
        });
        await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Project.Layers.Count == 2, "the patcher's layer", () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        var session = project.Session!;
        var layer = session.Active.ShouldNotBeNull();
        LayerRow? Row() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == layer.Id);
        await Ui.Until(() => Row() is { CanBuild: true }, "the layer's row").ConfigureAwait(true);
        asked.Clear();
        factor = "5.0";

        await project.Layers.Build.Execute(Row()!).ToTask().ConfigureAwait(true);

        asked.ShouldBe([$"{Strings.BuildNoticesTitle}|{Strings.ToolChangedTitle}|{Strings.ToolDeletedTitle}", Formats.Format(Formats.RerunKeepIntroFilesStay, layer.Name, 0, 0, 1)]);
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
            context.Input.Folder = FixturePatchers.Folder("SynthesisFixture");
            context.SetOutput(true);
        });
        using var settling = project.AskSynthesisSettings.RegisterHandler(context =>
        {
            context.Input.IsJson = true;
            context.Input.Text = context.Input.Text.Replace("\"Touch\": \"\"", $"\"Touch\": \"{game.Tree.Path("MO2/mods/Armory/textures/cuirass.dds").Replace('\\', '/')}\"", StringComparison.Ordinal)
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
        (notice.Title, notice.Intro).ShouldBe((Strings.ToolChangedTitle, Formats.Format(Formats.ToolChangedFiles, "SynthesisFixture", 1)));
        notice.Rows.Select(r => r.Text).ShouldBe([Path.GetFullPath(game.Tree.Path("MO2/mods/Armory/textures/cuirass.dds"))]);
        project.Session!.Project.Layers.Count.ShouldBe(1);
    });

    [Fact]
    public Task WithNoSynthesisFoundThePickerAsksForItsConfigKeepsItAndTheLayerNamesTheGroupPluginsRunningItsPatcherBehindABadgeOnItsRow() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        game.Mod("Synthesis Fixes");
        var folder = FixturePatchers.Folder("SynthesisFixture");
        var solution = Path.Combine(folder, "Fixture.sln");
        var solutionJson = (OperatingSystem.IsWindows() ? solution : "Z:" + solution.Replace('/', '\\')).Replace("\\", "\\\\", StringComparison.Ordinal);
        game.Tree.File("picked/PipelineSettings.json", $$"""
            {"Profiles": [{"ID": "a", "TargetRelease": "SkyrimSE", "Groups": [{"Name": "Synthesis Fixes", "Patchers": [
              {"$type": "Synthesis.Bethesda.Execution.Settings.SolutionPatcherSettings, Synthesis.Bethesda.Execution", "On": true, "Nickname": "", "SolutionPath": "{{solutionJson}}", "ProjectSubpath": "SynthesisFixture.csproj"},
              {"$type": "Synthesis.Bethesda.Execution.Settings.GithubPatcherSettings, Synthesis.Bethesda.Execution", "On": true, "Nickname": "Other", "RemoteRepoPath": "https://example.invalid/other", "SelectedProjectSubpath": "Other/Other.csproj"}]}]}]}
            """);
        var picked = game.Tree.Path("picked/PipelineSettings.json");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor listed").ConfigureAwait(true);
        project.SynthesisCache = game.Tree.Path("synthesis");
        project.SynthesisRegistryAsync = _ => Task.FromResult<IReadOnlyList<RegistryPatcher>>([]);
        string? kept = null;
        project.SynthesisConfigs = project.SynthesisConfigs with { Chosen = () => kept, Keep = config => kept = config };
        List<(bool Asks, string Config)> asked = [];
        var adding = true;
        using var picking = project.AskSynthesisPatcher.RegisterHandler(context =>
        {
            asked.Add((context.Input.AsksConfig, context.Input.Config));
            (context.Input.FromFolder, context.Input.Folder, context.Input.Project, context.Input.Config) = (true, folder, "SynthesisFixture.csproj", picked);
            context.SetOutput(adding);
        });
        using var settling = project.AskSynthesisSettings.RegisterHandler(context => context.SetOutput(true));
        using var warning = project.AskSynthesisWrites.RegisterHandler(context => context.SetOutput(true));
        using var noticing = project.ShowNotice.RegisterHandler(context => context.SetOutput(System.Reactive.Unit.Default));

        await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => project.Session!.Project.Layers.Count == 2, "the patcher's layer", () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        kept.ShouldBe(picked);
        var layer = project.Session!.Active.ShouldNotBeNull();
        var item = Formats.Format(Formats.ProblemSupersededLacking, Formats.Format(Formats.ProblemSupersededIn, "Synthesis Fixes.esp", "Synthesis Fixes"), "Other");
        IReadOnlyList<ViewModels.Health.FindingRowViewModel> Found() => project.Health.Checks.FirstOrDefault(c => c.Name == "health:layers")?.Findings ?? [];
        await Ui.Until(() => Found().Count > 0, "the layer's finding", () => project.Health.Message ?? "").ConfigureAwait(true);
        Found().Select(f => f.Text).ShouldBe([Formats.Format(Formats.ProblemEarlierOutputActive, layer.Name, item)]);
        Found()[0].Finding.Subjects.ShouldContain(new Contract.Health.LayerSubject(layer.Id));
        project.Problems.ShouldBeEmpty();

        LayerRow? Row() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == layer.Id);
        await Ui.Until(() => Row() is { HasHealth: true }, "the layer's badge").ConfigureAwait(true);
        (Row()!.HealthGlyph, Row()!.HealthFails, Row()!.HealthWarns, Row()!.HealthTip).ShouldBe(("✕", true, false, Formats.Format(Formats.LayersHealthTip, 1)));
        project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Where(r => r.Id != layer.Id).ShouldAllBe(r => !r.HasHealth);
        await project.Layers.ShowHealthOf.Execute(Row()!).ToTask().ConfigureAwait(true);
        project.Health.List.Layer.ShouldBe(layer.Id);
        project.Health.List.Items.OfType<ViewModels.Health.FindingItem>().ShouldAllBe(f => f.Row.Finding.Subjects.Contains(new Contract.Health.LayerSubject(layer.Id)));
        using (project.AskLayer.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Options[0];
            context.SetOutput(true);
        }))
        {
            await project.Health.Acknowledge.Execute(Found()[0]).ToTask().ConfigureAwait(true);
        }
        await Ui.Until(() => Row() is { HasHealth: false }, "the badge gone once acknowledged").ConfigureAwait(true);

        adding = false;
        await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);
        game.Tree.File("apps/Synthesis/Synthesis.exe", "");
        game.Tree.File("apps/Synthesis/PipelineSettings.json", """{"Profiles": []}""");
        project.SynthesisConfigs = project.SynthesisConfigs with { Applications = [game.Tree.Path("apps")] };
        await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);

        asked.ShouldBe([(true, ""), (true, picked), (false, picked)]);
    });
}
