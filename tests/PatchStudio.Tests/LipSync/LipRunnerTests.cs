// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Projects;
using PatchStudio.LipSync;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.Tools;
using PatchStudio.ViewModels.LipSync;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.LipSync;
using Shouldly;

namespace PatchStudio.Tests.LipSync;

/// <summary>LipGenerator layers from the Layers panel, with a script in the place of the program.</summary>
public sealed class LipRunnerTests
{
    [Fact]
    public Task ALayerIsAddedForEveryModBuiltAndBuiltAgainForAnother() => Headless.Run(async () =>
    {
        using var modlist = new SpokenModlist();
        modlist.Voice("Talk", "nick", 1, 3, ".fuz");
        modlist.Voice("Talk", "nick", 2, null, ".xwm");
        modlist.Voice("Voices", "piper", 1, 5, ".xwm");
        modlist.Voice(null, "cait", 1, 7, ".xwm");
        using var project = ProjectSetup.Open(modlist.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        string? kept = null;
        project.Lips = new() { Chosen = () => kept, Keep = p => kept = p, Cache = modlist.Tree.Path("cache"), Host = f => new ShellHost(f) };
        var picked = modlist.Tree.File("alone/LipGenerator.exe");
        using var picking = project.AskProgram.RegisterHandler(context => context.SetOutput(picked));
        HashSet<string> ticked = ["Talk", "Voices"];
        List<(string Name, bool On)> shown = [];
        using var setting = project.AskLips.RegisterHandler(context =>
        {
            shown = [.. context.Input.Rows.Select(r => (r.Name, r.IsOn))];
            foreach (var row in context.Input.Rows)
            {
                row.IsOn = ticked.Contains(row.Name);
            }
            context.SetOutput(true);
        });
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        List<NoticeList> notices = [];
        using var telling = project.ShowNotice.RegisterHandler(context =>
        {
            notices.Add(context.Input);
            context.SetOutput(System.Reactive.Unit.Default);
        });
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsLips);
        Task Tagged(string? tag, string detail) =>
            Ui.Until(() => Found()?.Build is { } build && build.Tag == tag && build.Detail == detail, $"the tag {tag}", () => $"{Found()?.Build}; {string.Join("; ", project.Problems)}");
        string Mod(string file) => modlist.Tree.Path($"MO2/mods/Test/{SpokenModlist.Folder}/{file}");
        project.Layers.OffersLips.ShouldBeTrue();

        await project.Layers.AddTool(ToolKind.LipGenerator).Execute().ToTask().ConfigureAwait(true);
        (kept, Found()).ShouldBe((null, null));
        project.Problems.ShouldBe([Formats.Format(Formats.LipsNotWhole, picked)]);

        picked = modlist.Program;
        await project.Layers.AddLips.Execute().ToTask().ConfigureAwait(true);
        await Tagged(Strings.LayerNotBuilt, Formats.Format(Formats.LipsDetail, 0, 3)).ConfigureAwait(true);
        kept.ShouldBe(modlist.Program);
        shown.ShouldBe([("Talk", true), ("Voices", true), ("Fallout 4", false)]);
        (Found()!.CanBuild, Found()!.Retypes).ShouldBe((true, false));

        await project.Layers.Build.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null, Formats.Format(Formats.LipsDetailNothing, 2, 3, 1)).ConfigureAwait(true);
        notices.Count(n => n.Title == Strings.LipsFailedTitle).ShouldBe(1);
        (File.Exists(Mod("nick/00000900_1.fuz")), File.Exists(Mod("piper/00000900_1.lip")), File.Exists(Mod("cait/00000900_1.lip"))).ShouldBe((true, true, false));

        ticked = ["Fallout 4", "Talk"];
        (await project.Layers.OpenSettingsAsync(Found()!.Id, null).ConfigureAwait(true)).ShouldBeTrue();
        await Tagged(Strings.BodySlideOutOfDate, Formats.Format(Formats.LipsDetailNothing, 1, 3, 1)).ConfigureAwait(true);
        await project.Layers.Build.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null, Formats.Format(Formats.LipsDetailNothing, 2, 3, 1)).ConfigureAwait(true);
        (File.Exists(Mod("nick/00000900_1.fuz")), File.Exists(Mod("piper/00000900_1.lip")), File.Exists(Mod("cait/00000900_1.lip"))).ShouldBe((true, false, true));
        project.Problems.Count.ShouldBe(1);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ALineLipGeneratorFailsOnIsTriedAgainWithoutKeepingTheLayersAboveFromBeingBuilt(bool rebuildFirst) => Headless.Run(async () =>
    {
        using var modlist = new SpokenModlist();
        modlist.Voice("Talk", "nick", 1, 3, ".xwm");
        modlist.Voice("Talk", "nick", 2, 5, ".xwm");
        modlist.Voice("Voices", "piper", 1, 5, ".xwm");
        var broken = modlist.Tree.File("seen/broken", "Line 2");
        using var project = ProjectSetup.Open(modlist.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.Lips = new() { Chosen = () => modlist.Program, Keep = _ => { }, Cache = modlist.Tree.Path("cache"), Host = f => new ShellHost(f) };
        var ticked = "Talk";
        using var setting = project.AskLips.RegisterHandler(context =>
        {
            foreach (var row in context.Input.Rows)
            {
                row.IsOn = row.Name == ticked;
            }
            context.SetOutput(true);
        });
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        var told = 0;
        using var telling = project.ShowNotice.RegisterHandler(context =>
        {
            told++;
            context.SetOutput(System.Reactive.Unit.Default);
        });
        var asked = 0;
        using var below = project.AskBuildBelow.RegisterHandler(context =>
        {
            asked++;
            context.SetOutput(true);
        });
        await project.Layers.AddLips.Execute().ToTask().ConfigureAwait(true);
        ticked = "Voices";
        await project.Layers.AddLips.Execute().ToTask().ConfigureAwait(true);
        async Task Builds(params string?[] tags)
        {
            var upper = project.Session!.Project.Layers.Single(l => l.Settings is LipChoices c && c.Mods.Contains("Voices")).Id;
            LayerRow? Upper() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == upper);
            await Ui.Until(() => Upper() is not null, "the upper layer's row").ConfigureAwait(true);
            await (rebuildFirst
                ? project.Layers.Build.Execute(Upper()!)
                : project.BuildAll.Execute()).ToTask().ConfigureAwait(true);
            var states = await Task.Run(() => LipRunner.States(project.Session!)).ConfigureAwait(true);
            project.Session!.Project.Enabled(project.Session.LayerOrder).Where(l => l.Settings is LipChoices).Select(l => states[l.Id].Tag).ShouldBe(tags);
        }

        await Builds(Strings.BodySlideOutOfDate, null).ConfigureAwait(true);
        told.ShouldBe(1);
        await Builds(Strings.BodySlideOutOfDate, null).ConfigureAwait(true);
        told.ShouldBe(2);
        File.Delete(broken);
        await Builds(null, null).ConfigureAwait(true);
        asked.ShouldBe(rebuildFirst ? 3 : 0);
        project.Problems.ShouldBeEmpty();
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ABuildThatCannotRunStopsBuildAll(bool running) => Headless.Run(async () =>
    {
        using var modlist = new SpokenModlist();
        modlist.Voice("Talk", "nick", 1, 3, ".xwm");
        modlist.Voice("Voices", "piper", 1, 5, ".xwm");
        using var project = ProjectSetup.Open(modlist.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        var program = modlist.Program;
        var cache = modlist.Tree.Path("cache");
        project.Lips = new() { Chosen = () => program, Keep = _ => { }, Cache = cache, Host = f => new ShellHost(f) };
        var ticked = "Talk";
        using var setting = project.AskLips.RegisterHandler(context =>
        {
            foreach (var row in context.Input.Rows)
            {
                row.IsOn = row.Name == ticked;
            }
            context.SetOutput(true);
        });
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        var asked = 0;
        using var picking = project.AskProgram.RegisterHandler(context =>
        {
            asked++;
            context.SetOutput(null);
        });
        await project.Layers.AddLips.Execute().ToTask().ConfigureAwait(true);
        ticked = "Voices";
        await project.Layers.AddLips.Execute().ToTask().ConfigureAwait(true);
        using var held = running ? ToolCache.Hold(cache, f => new ShellHost(f)) : null;
        program = running ? program : null;

        await project.BuildAll.Execute().ToTask().ConfigureAwait(true);

        // each once, so for the lower layer alone
        (asked, project.Problems.Count).ShouldBe(running ? (0, 1) : (1, 0));
    });

    [Fact]
    public void ItIsFoundInTheGamesFolderOrACreationKitsAndTheUsersOwnComesFirst()
    {
        using var modlist = new SpokenModlist();
        var source = modlist.Write().Open().Source;
        new LipSetup().Find(source).ShouldBeNull();

        var kit = FakeLipGenerator.Write(modlist.Tree, "kit/Tools/LipGen/LipGenerator");
        new LipSetup().Find(source with { Executables = [modlist.Tree.Path("other/xEdit.exe"), modlist.Tree.Path("kit/CreationKit.exe")] }).ShouldBe(new LipProgram(kit));
        var game = FakeLipGenerator.Write(modlist.Tree, "game/Tools/LipGen/LipGenerator");
        new LipSetup().Find(source).ShouldBe(new LipProgram(game));
        new LipSetup { Chosen = () => modlist.Program }.Find(source).ShouldBe(new LipProgram(modlist.Program));
        new LipSetup { Chosen = () => modlist.Tree.Path("gone.exe") }.Find(source).ShouldBe(new LipProgram(game));
        File.Delete(modlist.Tree.Path("game/Tools/LipGen/LipGenerator/FonixData.cdf"));
        new LipSetup().Find(source).ShouldBeNull();
    }

    [Fact]
    public Task TheWindowTicksOnlyModsWithFilesItCanDoAndKeepsThoseItDoesNotShow() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        LipMod[] mods = [new("Cats", false, 0, 4), new("Talk", false, 12, 0), new("Voices", false, 30, 2), new("Data", true, 200, 6)];
        new LipViewModel(mods, "Fallout 4", null, null).Choices.ShouldBe(new LipChoices { Mods = new HashSet<string> { "Talk", "Voices" } });
        LipChoices before = new() { Mods = new HashSet<string> { "talk", "Gone", "Cats" } };
        var settings = new LipViewModel(mods, "Fallout 4", null, before);
        settings.Choices.ShouldBe(before);
        var window = new LipWindow(settings);
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<CheckBox>().Count() == 4, "the mods").ConfigureAwait(true);
        window.GetVisualDescendants().OfType<CheckBox>().Select(c => (c.IsChecked, c.IsEffectivelyEnabled)).ShouldBe([(false, false), (true, true), (false, true), (false, true)]);
        settings.Total.ShouldBe(Formats.Format(Formats.LipsTotal, 12));

        settings.All.Execute().Subscribe();
        settings.Total.ShouldBe(Formats.Format(Formats.LipsTotal, 242));
        settings.Choices.Mods.Order().ShouldBe(["Cats", "Data", "Gone", "Talk", "Voices"]);
        settings.None.Execute().Subscribe();
        (settings.HasAny, settings.Choices.Mods.Order().ToList()).ShouldSatisfyAllConditions(s => s.HasAny.ShouldBeFalse(), s => s.Item2.ShouldBe(["Cats", "Gone"]));
        errors.Logged.ShouldBeEmpty();
        window.Close();

        new LipViewModel([], "Fallout 4", null, new() { Own = true }).Choices.Own.ShouldBeTrue();
        settings = new LipViewModel([], "Fallout 4", 7, null);
        window = new LipWindow(settings);
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<CheckBox>().SingleOrDefault() is { IsChecked: true }, "the project's own").ConfigureAwait(true);
        (settings.IsEmpty, settings.HasAny, settings.Total, settings.Choices.Own).ShouldBe((false, true, Formats.Format(Formats.LipsTotal, 7), true));
        settings.None.Execute().Subscribe();
        (settings.HasAny, settings.Choices.Own).ShouldBe((false, false));
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });
}
