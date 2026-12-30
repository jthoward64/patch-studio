// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Windows.Input;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Presets;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Settings;
using PatchStudio.Settings;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Patchers;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Settings;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Import;
using Shouldly;

namespace PatchStudio.Tests;

public sealed class MainWindowViewModelTests
{
    // the Skyrim patchers that read installed rule files
    private static readonly string[] RuleReaders = ["Base Object Swapper (BOS)", "FormList Manipulator (FLM)", "Keyword Item Distributor (KID)", "SkyPatcher", "Spell Perk Item Distributor (SPID)"];

    [Fact]
    public Task TheSettingsListThePanelLayoutsAfterTheProjectWhileOneIsOpenAndTheyNeverHoldChanges() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        IReadOnlyList<ISettingsPage> pages = [];
        main.ShowSettings.RegisterHandler(context =>
        {
            pages = context.Input.Pages;
            context.SetOutput(Unit.Default);
        });
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));

        await main.OpenSettings.Execute().ToTask().ConfigureAwait(true);
        pages.OfType<LayoutsViewModel>().ShouldBeEmpty();
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.OpenSettings.Execute().ToTask().ConfigureAwait(true);

        var layouts = pages.OfType<LayoutsViewModel>().Single();
        pages.SkipWhile(p => p is not GeneralViewModel).Skip(1).Take(2).ShouldBe([pages.OfType<ProjectSettingsViewModel>().Single(), layouts]);
        layouts.Title.ShouldBe(Strings.LayoutsTitle);
        layouts.Selected = layouts.Layouts.First(l => !l.IsDefault);
        await layouts.MakeDefault.Execute().ToTask().ConfigureAwait(true);
        layouts.IsDirty.ShouldBeFalse();
        layouts.Apply().ShouldBeNull();
        main.Project!.Layouts.Default.ShouldBe(layouts.Selected!.Choice);
        main.Project.Dispose();
    });

    [Fact]
    public Task TheSettingsOpenFromTheMenuWithNoProjectOpen() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));

        main.Project.ShouldBeNull();
        ((ICommand)main.OpenSettings).CanExecute(null).ShouldBeTrue();
        return Task.CompletedTask;
    });

    [Fact]
    public Task ThePatchersPageSaysWhyAPatcherIsNotActiveForTheOpenProjectsModlist() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        PatchersViewModel? shown = null;
        main.ShowSettings.RegisterHandler(context =>
        {
            shown = context.Input.Pages.OfType<PatchersViewModel>().Single();
            context.SetOutput(Unit.Default);
        });
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        string? Inactive(string id) => shown!.Patchers.Single(p => p.Id == id).Inactive;

        await main.OpenSettings.Execute().ToTask().ConfigureAwait(true);
        shown!.Patchers.ShouldAllBe(p => p.Inactive == null);
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.OpenSettings.Execute().ToTask().ConfigureAwait(true);

        Inactive("skyui").ShouldBe(Formats.Format(Formats.PatcherInactive, "Needs SkyUI"));
        Inactive("robco").ShouldBe(Formats.Format(Formats.PatcherInactive, "Only for Fallout 4"));
        Inactive("vanilla").ShouldBeNull();
        main.Project!.Dispose();
    });

    [Fact]
    public Task TurningAPatcherOffSavesItAndNewProjectsOpenWithoutIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var data = Data(game.Write());
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ShowSettings.RegisterHandler(context =>
        {
            context.Input.Selected.ShouldBeOfType<GeneralViewModel>();
            context.Input.Pages.OfType<PatchersViewModel>().Single().Patchers.Single(p => p.Name == BuiltPatchers.Get("vanilla").Manifest.Name).Enabled = false;
            context.Input.Ok.Execute().Subscribe();
            context.SetOutput(Unit.Default);
        });
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));

        await main.OpenSettings.Execute().ToTask().ConfigureAwait(true);
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);

        CoreSettings.Load(data.Settings).DisabledPatchers.ShouldBe(["vanilla"]);
        main.Project!.Session!.Patchers.Sessions.Select(s => s.Patcher.Id).ShouldNotContain("vanilla");
        main.Project.Dispose();
    });

    [Fact]
    public Task ReviewingProblemsListsTheProjectsProblems() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(modlist));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        IProblemList? listed = null;
        main.ShowProblems.RegisterHandler(context =>
        {
            listed = context.Input;
            context.SetOutput(Unit.Default);
        });
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.Project!.CarryOut.Execute(new Contract.Health.RerunLayer("gone")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.ProblemSummary is not null, "the fix that cannot be carried out").ConfigureAwait(true);

        await main.ReviewProblems.Execute().ToTask().ConfigureAwait(true);

        listed.ShouldNotBeNull().ShouldBeSameAs(main.Project);
        listed.Problems.ShouldBe([Strings.HealthFixGone]);
        main.Project.Dispose();
    });

    [Fact]
    public Task TheTitleNamesTheProjectBeforeItsModlistAndMarksUnsavedChanges() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(modlist));
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(game.Tree.Path("Armory")));

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        main.Title.ShouldBe($"Armory ({ModlistNames.Of(modlist)}) - PatchStudio");
        await main.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.IsDirty, "the change").ConfigureAwait(true);
        main.Title.ShouldBe($"Armory ({ModlistNames.Of(modlist)}) * - PatchStudio");
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => main.Title == $"Armory ({ModlistNames.Of(modlist)}) - PatchStudio", "the saved title", () => main.Title).ConfigureAwait(true);
        main.Project.Dispose();
    });

    [Fact]
    public Task AProjectExportedAsAZipImportsIntoANewFolderAndOpensThereAsTheSameProject() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(modlist));
        var zip = game.Tree.Path("Shared" + ProjectArchive.Extension);
        string? suggested = null;
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickProjectZipToSave.RegisterHandler(context =>
        {
            suggested = context.Input;
            context.SetOutput(zip);
        });
        main.PickProjectZipToOpen.RegisterHandler(context => context.SetOutput(zip));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(game.Tree.Path(context.Input)));
        main.AskToSave.RegisterHandler(context => context.SetOutput(false));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        var exported = main.Project.Project;

        await main.ExportProjectZip.Execute().ToTask().ConfigureAwait(true);
        await main.ImportProjectZip.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null && main.Project.Path == game.Tree.Path("Shared"), "the imported project to open").ConfigureAwait(true);

        suggested.ShouldBe(exported.Name + ProjectArchive.Extension);
        main.Project.Project.SameAs(exported).ShouldBeTrue();
        main.Project.Session!.Replay.Traits[plate.FormKey].Keys.ShouldBe(["vanilla:ArmorHeavy"]);
        ProjectFolder.IsProject(game.Tree.Path("Shared")).ShouldBeTrue();
        main.Project.Dispose();
    });

    [Fact]
    public Task LayersPickedFromAZippedProjectComeIntoTheOpenOneInAFolderNamedAfterItAsOneUndoStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var zip = game.Tree.Path("Other" + ProjectArchive.Extension);
        var other = Project.Of([new AddRule(new Edit(plate.FormKey, new SetName("Plate")))], "Other") is var made
            ? LayerOperations.Add(made, new RulesLayer("2", "Left out", EspWriter.Id, [Rule.For(new Edit(plate.FormKey, new SetField(RecordField.Weight, 9)))], []), null)
            : null!;
        ProjectArchive.Export(other, zip);
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(modlist));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickProjectZipToOpen.RegisterHandler(context => context.SetOutput(zip));
        ImportLayersViewModel? asked = null;
        main.AskImportLayers.RegisterHandler(context =>
        {
            asked = context.Input;
            context.Input.Layers.Single(l => l.Name == "Left out").IsChosen = false;
            context.SetOutput(true);
        });
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        var session = main.Project!.Session!;

        await main.ImportLayersZip.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => session.Project.Layers.Count == 2, "the layer brought in").ConfigureAwait(true);
        (asked.ShouldNotBeNull().Layers.Count, asked.Annotations, asked.HasGaps).ShouldBe((2, false, false));
        session.Project.Stack.OfType<FolderItem>().ShouldHaveSingleItem().Name.ShouldBe("Other");
        session.Replay.AllOn[plate.FormKey].Select(e => e.Edit.Change).ShouldBe([new SetName("Plate")]);
        await main.Project.Undo.Execute().ToTask().ConfigureAwait(true);
        session.Project.Layers.ShouldHaveSingleItem();
        main.Project.Dispose();
    });

    [Fact]
    public Task ANewProjectIsWrittenToTheFolderPickedNamedForItAndOpensUnchanged() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(modlist));
        var folder = game.Tree.Path("projects/Plate Armor");
        string? suggested = null;
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context =>
        {
            suggested = context.Input;
            context.SetOutput(folder);
        });

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        using var project = main.Project!;

        suggested.ShouldBe(FileNames.Safe(ModlistNames.Of(modlist)));
        project.Path.ShouldBe(folder);
        project.DisplayName.ShouldBe("Plate Armor");
        project.IsDirty.ShouldBeFalse();
        main.RecentProjects.ShouldBe([folder]);
        var written = ProjectFolder.Load(folder).Unwrap().Project;
        written.Name.ShouldBe("Plate Armor");
        written.Modlist.ShouldNotBeNull().Names(modlist, Mutagen.Bethesda.GameRelease.SkyrimSE).ShouldBeTrue();
        written.Layers.ShouldHaveSingleItem().Id.ShouldBe(project.Project.Layers.Single().Id);
    });

    [Fact]
    public Task ANewProjectWhoseFolderIsNotPickedIsNotCreated() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(null));
        var before = Directory.GetFileSystemEntries(game.Tree.Root, "*", SearchOption.AllDirectories).Order().ToList();

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);

        main.Project.ShouldBeNull();
        main.RecentProjects.ShouldBeEmpty();
        Directory.GetFileSystemEntries(game.Tree.Root, "*", SearchOption.AllDirectories).Order().ShouldBe(before);
    });

    [Fact]
    public Task ANewProjectInAFolderHoldingOtherFilesIsRefusedSaysWhyAndOpensNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        game.Tree.File("Busy/notes.txt", "mine");
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(game.Tree.Path("Busy")));

        ((ICommand)main.NewProject).Execute(null);
        await Ui.Until(() => main.Status is not null, "the refusal to show").ConfigureAwait(true);

        main.Status!.Tone.ShouldBe(StatusTone.Error);
        main.Status.Text.ShouldBe(Formats.Format(Formats.ProblemNotEmpty, game.Tree.Path("Busy")));
        Directory.GetFileSystemEntries(game.Tree.Path("Busy")).ShouldBe([game.Tree.Path("Busy/notes.txt")]);
        main.Project.ShouldBeNull();
        main.RecentProjects.ShouldBeEmpty();
    });

    [Fact]
    public Task SavingAProjectWhoseFolderWasMovedSaysSoKeepsItsChangesAndWritesNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        var (folder, moved) = (game.Tree.Path("Armory"), game.Tree.Path("Moved"));
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(folder));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.IsDirty, "the change").ConfigureAwait(true);
        Directory.Move(folder, moved);
        var before = Directory.GetFileSystemEntries(moved, "*", SearchOption.AllDirectories).Order().ToList();

        ((ICommand)main.SaveProject).Execute(null);
        await Ui.Until(() => main.Status is not null, "the refusal to show").ConfigureAwait(true);

        main.Status!.Tone.ShouldBe(StatusTone.Error);
        main.Status.Text.ShouldBe(Formats.Format(Formats.ProblemProjectFolderGone, folder));
        Directory.Exists(folder).ShouldBeFalse();
        Directory.GetFileSystemEntries(moved, "*", SearchOption.AllDirectories).Order().ShouldBe(before);
        main.Project.IsDirty.ShouldBeTrue();
        main.Project.Dispose();
    });

    [Fact]
    public Task SavingOverWhatAnotherWindowSavedAsksAndKeepsBothUntilToldToOverwrite() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        var folder = game.Tree.Path("Armory");
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(folder));
        main.AskToSave.RegisterHandler(context => context.SetOutput(true));
        List<string> asked = [];
        var overwrite = false;
        main.AskOverwrite.RegisterHandler(context =>
        {
            asked.Add(context.Input.Text);
            context.SetOutput(overwrite);
        });
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        var other = ProjectFolder.Load(folder).Unwrap().Project;
        ProjectFolder.Save(folder, other with { Layers = [.. other.Layers, new RulesLayer("theirs", "Theirs", EspWriter.Id)], Stack = [.. other.Stack, new LayerItem("theirs")] });
        await main.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.IsDirty, "the change").ConfigureAwait(true);

        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        (await main.ResolveUnsavedAsync().ConfigureAwait(true)).ShouldBeFalse();

        asked.ShouldBe(Enumerable.Repeat(Formats.Format(Formats.OverwriteMessage, main.Project.DisplayName), 2));
        main.Project.IsDirty.ShouldBeTrue();
        ProjectFolder.Load(folder).Unwrap().Project.Layers.Select(l => l.Id).ShouldContain("theirs");
        overwrite = true;
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);

        main.Project.IsDirty.ShouldBeFalse();
        ProjectFolder.Load(folder).Unwrap().Project.SameAs(main.Project.Project).ShouldBeTrue();
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        asked.Count.ShouldBe(3);
        main.Project.Dispose();
    });

    [Fact]
    public Task ANewProjectSavedAndOpenedAgainKeepsItsChanges() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(modlist));
        var file = game.Tree.Path("Armory");
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        var picked = 0;
        main.PickNewProjectFolder.RegisterHandler(context =>
        {
            picked++;
            context.SetOutput(file);
        });
        main.PickProjectToOpen.RegisterHandler(context => context.SetOutput(file));

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.IsDirty, "the change").ConfigureAwait(true);
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);

        main.Project.IsDirty.ShouldBeFalse();
        main.Project.Path.ShouldBe(file);
        picked.ShouldBe(1);
        var saved = main.Project;
        await main.OpenProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !ReferenceEquals(main.Project, saved) && main.Project?.Session is not null, "the saved project to open").ConfigureAwait(true);
        main.Project!.Path.ShouldBe(file);
        main.Project.ModlistName.ShouldBe(ModlistNames.Of(modlist));
        main.Project.Project.Actions(TestOrder.Plain).ShouldBe([Projects.Actions.Applied("vanilla:ArmorHeavy", plate.FormKey)], Projects.Actions.Comparer);
        main.Project.Dispose();
    });

    [Fact]
    public Task AProjectFromANewerVersionOpensReadOnlyCannotBeChangedOrSavedAndIsNotRepaired() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(modlist));
        var identity = ModlistIdentity.Of(modlist, Mutagen.Bethesda.GameRelease.SkyrimSE, "Skyrim");
        game.Tree.File("Newer/project.xml", $"""
            <project xmlns="urn:patchstudio:project" id="7d1e8a52-0c55-4f0e-9a51-5b2d3c4e6f70" version="9" name="Newer" activeLayer="1">
              <modlist release="{identity.Release}" manager="{identity.Manager}" profile="{identity.Profile}" instance="{identity.Instance}" name="Skyrim"/>
              <stack><layer id="1"/></stack>
            </project>
            """);
        game.Tree.File("Newer/layers/1.xml", """<layer xmlns="urn:patchstudio:project" version="9" id="1" name="L" target="esp"><rules/></layer>""");
        var left = game.Tree.File("Newer/runs/.staging-left/records/a.yaml", "half");
        var file = game.Tree.Path("Newer");
        main.PickProjectToOpen.RegisterHandler(context => context.SetOutput(file));
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        bool? canSave = null;
        using var watch = main.SaveProject.CanExecute.Subscribe(c => canSave = c);

        await main.OpenProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the project to open").ConfigureAwait(true);
        bool? canAct = null;
        using var acting = main.Project!.Act.CanExecute.Subscribe(c => canAct = c);

        main.Project.ReadOnly.ShouldBeTrue();
        canSave.ShouldBe(false);
        canAct.ShouldBe(false);
        await main.Project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        main.Project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        main.Project.Problems.ShouldContain(Resources.Strings.ProjectReadOnly);
        File.Exists(left).ShouldBeTrue();
        main.Project.Dispose();
    });

    [Fact]
    public Task AFileThatIsNotAProjectSaysWhyAndOpensNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        game.Tree.File("Broken/project.xml", "<not a project");
        var file = game.Tree.Path("Broken");
        main.PickProjectToOpen.RegisterHandler(context => context.SetOutput(file));

        // as the menu runs it, so a failure goes where the window shows it
        ((System.Windows.Input.ICommand)main.OpenProject).Execute(null);
        await Ui.Until(() => main.Status is not null, "the failure to show").ConfigureAwait(true);

        main.Project.ShouldBeNull();
        main.Status!.Text.ShouldContain(file);
        main.Status.Tone.ShouldBe(StatusTone.Error);
    });

    [Fact]
    public Task ARecentProjectWhoseFolderIsGoneSaysWhyAndOpensNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        var gone = game.Tree.Path("Moved");

        ((ICommand)main.OpenRecent).Execute(gone);
        await Ui.Until(() => main.Status is not null, "the failure to show").ConfigureAwait(true);

        main.Project.ShouldBeNull();
        main.Status!.Text.ShouldContain(gone);
        main.Status.Tone.ShouldBe(StatusTone.Error);
    });

    [Fact]
    public Task AFailedSaveIsNoLongerSaidOnceTheNextSaveGoesThrough() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        var (folder, moved) = (game.Tree.Path("Armory"), game.Tree.Path("Moved"));
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(folder));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.IsDirty, "the change").ConfigureAwait(true);
        Directory.Move(folder, moved);
        ((ICommand)main.SaveProject).Execute(null);
        await Ui.Until(() => main.Status is { Tone: StatusTone.Error }, "the refusal to show").ConfigureAwait(true);
        Directory.Move(moved, folder);

        ((ICommand)main.SaveProject).Execute(null);
        await Ui.Until(() => !main.Project.IsDirty, "the save").ConfigureAwait(true);

        main.Status.ShouldBeNull();
        main.Project.Dispose();
    });

    [Fact]
    public Task AFailureIsNoLongerSaidOnceAFrameworksImportOpens() => Headless.Run(async () =>
    {
        using var game = Import.RuleImportViewModelTests.Game();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.ShowRuleImport.RegisterHandler(context => context.SetOutput(Unit.Default));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.ImportSources.Count > 2, "the frameworks to be listed").ConfigureAwait(true);
        main.ShowFailure("refused");

        await main.ImportSources.Single(s => s.Label.StartsWith("SkyPatcher", StringComparison.Ordinal)).Open.Execute().ToTask().ConfigureAwait(true);

        main.Status.ShouldBeNull();
        main.Project!.Dispose();
    });

    [Fact]
    public Task ASettingsFileThatCouldNotBeReadIsStillToldOnceTheLastProjectReopens() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var data = Data(game.Write());
        await File.WriteAllTextAsync(data.Presets, "<presets", TestContext.Current.CancellationToken).ConfigureAwait(true);
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        var told = main.Status.ShouldNotBeNull();

        await main.ReopenLast.Execute().ToTask().ConfigureAwait(true);

        main.Status.ShouldBe(told);
    });

    [Fact]
    public Task TheProjectLastSavedReopensAtStartupUnlessTheUserTurnedThatOff() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var data = Data(game.Write());
        var patchers = PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers"));
        var first = new MainWindowViewModel(patchers, data);
        var file = game.Tree.Path("Armory");
        first.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        first.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(file));
        await first.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => first.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await first.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await first.SaveProject.Execute().ToTask().ConfigureAwait(true);
        first.Project.Dispose();

        var reopened = new MainWindowViewModel(patchers, data);
        await reopened.ReopenLast.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => reopened.Project?.Session is not null, "the last project to reopen").ConfigureAwait(true);
        reopened.Project!.Path.ShouldBe(file);
        reopened.Project.Project.Actions(TestOrder.Plain).ShouldBe([Projects.Actions.Applied("vanilla:ArmorHeavy", plate.FormKey)], Projects.Actions.Comparer);
        reopened.Project.Dispose();

        var off = GuiSettings.Load(data.Gui);
        off.ReopenLastProject = false;
        off.Save();
        var notReopened = new MainWindowViewModel(patchers, data);
        await notReopened.ReopenLast.Execute().ToTask().ConfigureAwait(true);
        notReopened.Project.ShouldBeNull();
        GuiSettings.Load(data.Gui).LastProject.ShouldBe(file);
    });

    [Fact]
    public Task ClosingAChangedProjectAsksFirstAndOnceDiscardedLeavesNoneOpenNorAnyToReopen() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var data = Data(game.Write());
        var patchers = PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers"));
        var main = new MainWindowViewModel(patchers, data);
        var file = game.Tree.Path("Armory");
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(file));
        bool? answer = null;
        var asked = 0;
        main.AskToSave.RegisterHandler(context =>
        {
            asked++;
            context.SetOutput(answer);
        });
        bool? canClose = null;
        using var watch = main.CloseProject.CanExecute.Subscribe(c => canClose = c);
        canClose.ShouldBe(false);

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        await main.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.IsDirty, "the change").ConfigureAwait(true);
        canClose.ShouldBe(true);
        var open = main.Project;

        await main.CloseProject.Execute().ToTask().ConfigureAwait(true);
        asked.ShouldBe(1);
        main.Project.ShouldBeSameAs(open);
        GuiSettings.Load(data.Gui).LastProject.ShouldBe(file);

        answer = false;
        await main.CloseProject.Execute().ToTask().ConfigureAwait(true);
        asked.ShouldBe(2);
        main.Project.ShouldBeNull();
        main.Title.ShouldBe("PatchStudio");
        canClose.ShouldBe(false);
        GuiSettings.Load(data.Gui).LastProject.ShouldBeNull();
        var next = new MainWindowViewModel(patchers, data);
        await next.ReopenLast.Execute().ToTask().ConfigureAwait(true);
        next.Project.ShouldBeNull();
    });

    [Fact]
    public Task ClosingWhileASaveRunsWaitsForItAndClosesWithoutSavingAgain() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        var file = game.Tree.Path("Armory");
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(file));
        main.PickProjectToOpen.RegisterHandler(context => context.SetOutput(file));
        var asked = 0;
        main.AskToSave.RegisterHandler(context =>
        {
            asked++;
            context.SetOutput(true);
        });
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.IsDirty, "the change").ConfigureAwait(true);

        var saving = main.SaveProject.Execute().ToTask();
        await main.CloseProject.Execute().ToTask().ConfigureAwait(true);
        await saving.ConfigureAwait(true);

        asked.ShouldBe(0);
        main.Project.ShouldBeNull();
        await main.OpenProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the saved project to open").ConfigureAwait(true);
        main.Project!.Project.Actions(TestOrder.Plain).ShouldBe([Projects.Actions.Applied("vanilla:ArmorHeavy", plate.FormKey)], Projects.Actions.Comparer);
        main.Project.Dispose();
    });

    [Fact]
    public Task SavingAProjectDeletesTheBuildDataOfLayersItNoLongerHas() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(game.Tree.Path("Armory")));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        var project = main.Project!;
        await project.EditAsync(p => p with { Layers = [.. p.Layers, new RulesLayer("extra", "Extra", EspWriter.Id)], Stack = [.. p.Stack, new LayerItem("extra")] }).ConfigureAwait(true);
        var data = project.Session!.BuildData!;
        try
        {
            var first = project.Project.Layers[0].Id;
            foreach (var layer in new[] { first, "extra" })
            {
                Directory.CreateDirectory(data.Of(layer));
                await File.WriteAllTextAsync(Path.Combine(data.Of(layer), "state.bin"), "x").ConfigureAwait(true);
            }

            await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
            Directory.Exists(data.Of("extra")).ShouldBeTrue();
            await project.EditAsync(p => p with { Layers = [.. p.Layers.Where(l => l.Id != "extra")], Stack = [.. p.Stack.Where(i => i != new LayerItem("extra"))] }).ConfigureAwait(true);
            Directory.Exists(data.Of("extra")).ShouldBeTrue();
            await main.SaveProject.Execute().ToTask().ConfigureAwait(true);

            Directory.Exists(data.Of("extra")).ShouldBeFalse();
            File.Exists(Path.Combine(data.Of(first), "state.bin")).ShouldBeTrue();
            project.IsDirty.ShouldBeFalse();
        }
        finally
        {
            project.Dispose();
            if (Directory.Exists(data.Root))
            {
                Directory.Delete(data.Root, recursive: true);
            }
        }
    });

    [Fact]
    public Task TakingOffATraitTheLoadOrderGaveAndSavingCanBeUndone() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorHeavy"))];
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(game.Tree.Path("Armory")));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        var project = main.Project!;
        bool? canUndo = null;
        using var watch = project.Undo.CanExecute.Subscribe(c => canUndo = c);
        await project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        await project.Act.Execute([new RemoveTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => canUndo == true, "Undo to be enabled", () => $"can undo {project.CanUndo}, working {project.Busy!.Working}, dirty {project.IsDirty}").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);

        project.Session!.Project.Actions(TestOrder.Plain).ShouldBe([Projects.Actions.Applied("vanilla:ArmorHeavy", plate.FormKey)], Projects.Actions.Comparer);
        project.IsDirty.ShouldBeTrue();
        project.Dispose();
    });

    [Fact]
    public Task ClosingAnUnchangedProjectAsksNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        var asked = false;
        main.AskToSave.RegisterHandler(context =>
        {
            asked = true;
            context.SetOutput(null);
        });
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);

        await main.CloseProject.Execute().ToTask().ConfigureAwait(true);

        asked.ShouldBeFalse();
        main.Project.ShouldBeNull();
    });

    [Fact]
    public Task APresetsFileThatCouldNotBeReadIsToldAndKeptOnceAPresetIsSaved() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var data = Data(game.Write());
        await File.WriteAllTextAsync(data.Presets, "<presets", TestContext.Current.CancellationToken).ConfigureAwait(true);

        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        UserPresets.Load(data.Presets).Save(new Preset("Mine", new Dictionary<string, string> { ["group"] = "on" }));

        main.Status!.Tone.ShouldBe(StatusTone.Error);
        main.Status.Text.ShouldBe(Formats.Format(Formats.SettingsUnread, data.Presets, data.Presets + ".bad"));
        (await File.ReadAllTextAsync(data.Presets + ".bad", TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe("<presets");
        UserPresets.Load(data.Presets).All.ShouldHaveSingleItem().Id.ShouldBe("Mine");
    });

    [Fact]
    public Task ALastProjectSinceDeletedOpensNothingAndSaysNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var data = Data(game.Write());
        var gui = GuiSettings.Load(data.Gui);
        gui.LastProject = game.Tree.Path("Gone");
        gui.Save();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);

        await main.ReopenLast.Execute().ToTask().ConfigureAwait(true);

        main.Project.ShouldBeNull();
        main.Status.ShouldBeNull();
    });

    [Fact]
    public Task ALastProjectThatNoLongerOpensSaysWhy() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var data = Data(game.Write());
        var gui = GuiSettings.Load(data.Gui);
        game.Tree.File("Broken/project.xml", "<not a project");
        gui.LastProject = game.Tree.Path("Broken");
        gui.Save();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);

        // as the app runs it at startup
        ((System.Windows.Input.ICommand)main.ReopenLast).Execute(null);
        await Ui.Until(() => main.Status is not null, "the failure to show").ConfigureAwait(true);

        main.Project.ShouldBeNull();
        main.Status!.Text.ShouldContain(gui.LastProject);
        main.Status.Tone.ShouldBe(StatusTone.Error);
    });

    [Fact]
    public Task TheFemaleMeshIsPreviewedFirstWhenTheUserChoseIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var mod = game.Mod("Armory");
        var addon = mod.ArmorAddons.AddNew("PlateAA");
        addon.WorldModel = new GenderedItem<Model?>(new Model { File = "armory/plate_m.nif" }, new Model { File = "armory/plate_f.nif" });
        var plate = mod.Armors.AddNew("PlateCuirass");
        plate.Armature.Add(addon.ToLink());
        var data = Data(game.Write());
        var gui = GuiSettings.Load(data.Gui);
        gui.PreviewSex = MaleFemaleGender.Female;
        gui.Save();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        var project = main.Project!;
        ProjectSetup.PickKind(project);
        await Ui.Until(() => project.Records?.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        project.Mesh3D!.IsShown = true;
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => project.Mesh3D.Selected is not null, "a mesh to be chosen").ConfigureAwait(true);

        project.Mesh3D.Files.Select(f => f.Sex).ShouldBe([MaleFemaleGender.Male, MaleFemaleGender.Female]);
        project.Mesh3D.Selected!.Files.Select(f => f.Path).ShouldBe(["Meshes/armory/plate_f.nif"]);
        project.Dispose();
    });

    // the user's files in the test's own folder, with the modlist stored and nothing discovered
    [Fact]
    public Task ImportListsAPluginAndEachPatcherReadingRuleFilesWithoutReadingThemAndOneOpensItsFiles() => Headless.Run(async () =>
    {
        using var game = Import.RuleImportViewModelTests.Game();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        ViewModels.Import.RuleImportViewModel? shown = null;
        main.ShowRuleImport.RegisterHandler(context =>
        {
            shown = context.Input;
            context.SetOutput(Unit.Default);
        });
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.ImportSources.Count > 2, "the frameworks to be listed").ConfigureAwait(true);

        main.ImportSources.Select(s => s.Label).ShouldBe(
            [
                Strings.ImportPlugin, .. RuleReaders.Select(n => Formats.Format(Formats.ImportRules, n)), Strings.ImportRuleFolder,
                "Outfit Keyword Tagger…", Strings.ImportNpcChoices,
            ],
            ignoreOrder: true);
        main.ImportSources[0].Label.ShouldBe(Strings.ImportPlugin);
        await main.ImportSources.Single(s => s.Label.StartsWith("SkyPatcher", StringComparison.Ordinal)).Open.Execute().ToTask().ConfigureAwait(true);

        shown.ShouldNotBeNull().Files.ShouldHaveSingleItem().Mod.ShouldBe("Tweaks");
    });

    [Fact]
    public Task APatcherFailingToListItsImportersSaysWhyAndTheNextProjectStillListsItsSources() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var patcher = new FailingOncePatcher();
        var main = new MainWindowViewModel(new PatcherLoadResult([new LoadedPatcher(patcher, "failing-once")], []), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Status == new StatusMessage(FailingOncePatcher.Failure, StatusTone.Error), "the failure to be said", () => $"{main.Status}; asked {patcher.Asked}").ConfigureAwait(true);
        main.ImportSources.Select(s => s.Label).ShouldBe([Strings.ImportPlugin, Strings.ImportNpcChoices]);
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => main.ImportSources.Count == 3, "the next project's sources", () => $"asked {patcher.Asked}").ConfigureAwait(true);
        main.ImportSources.Select(s => s.Label).ShouldBe([Strings.ImportPlugin, "Late Importer…", Strings.ImportNpcChoices]);
        main.Project!.Dispose();
    });

    [Fact]
    public Task ANewProjectTakingTheInstalledRulesInHasThemAsOneUndoStepAndSaysWhichModsToDisable() => Headless.Run(async () =>
    {
        using var game = Import.RuleImportViewModelTests.Game();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context =>
        {
            context.Input.ImportFromGame = true;
            context.SetOutput(context.Input.Choices.Single().Modlist);
        });
        IReadOnlyList<string> offered = [];
        main.ChooseRuleGroups.RegisterHandler(context =>
        {
            offered = [.. context.Input.Groups.Select(g => g.Label)];
            context.SetOutput(context.Input.Choose.Execute().Wait());
        });

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);

        offered.ShouldBe([main.Project!.Session!.Patchers.FindTrait("vanilla:VendorItemArmor")!.Group]);
        var actions = main.Project.Project.Actions(TestOrder.Plain);
        actions.OfType<AddRule>().ShouldHaveSingleItem().Rule.Changes.ShouldBe([new HasTrait("vanilla:VendorItemArmor")]);
        actions.ShouldHaveSingleItem();
        main.Status.ShouldBe(new StatusMessage(Formats.Format(Formats.NewProjectTookIn, 1, 1, "Tweaks", 1), StatusTone.Done));
        main.Project.Session!.RuleFiles().Select(f => Path.GetFileName(f.Path)).ShouldBe(["vendor.ini", "Chance_KID.ini"], ignoreOrder: true);
        await main.Project.Undo.Execute().ToTask().ConfigureAwait(true);
        main.Project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
    });

    [Fact]
    public Task ANewProjectTakingInTwoFrameworksRulesMakesALayerEachAsOneUndoStep() => Headless.Run(async () =>
    {
        using var game = TwoGroupGame();
        game.Files("Tags", "Tags_KID.ini", $"Keyword = VendorItemArmor|Armor|0x{game.Keyword("ArmorLight").ID:X}~Skyrim.esm\n");
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context =>
        {
            context.Input.ImportFromGame = true;
            context.SetOutput(context.Input.Choices.Single().Modlist);
        });
        main.ChooseRuleGroups.RegisterHandler(context => context.SetOutput(context.Input.Choose.Execute().Wait()));

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);

        main.Project!.Project.Layers.Where(l => l.Run is not null).Select(l => l.Target).ShouldBe(["kid", "skypatcher"], ignoreOrder: true);
        await main.Project.Undo.Execute().ToTask().ConfigureAwait(true);
        main.Project.Project.Layers.ShouldAllBe(l => l.Run == null);
    });

    [Fact]
    public Task ANewProjectLeavingAGroupUntickedTakesTheRestInAndKeepsTheFileRunning() => Headless.Run(async () =>
    {
        using var game = TwoGroupGame();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context =>
        {
            context.Input.ImportFromGame = true;
            context.SetOutput(context.Input.Choices.Single().Modlist);
        });
        main.ChooseRuleGroups.RegisterHandler(context =>
        {
            context.Input.Groups.Select(g => g.Label).ShouldBe([context.Input.Groups[0].Label, Strings.ImportGroupKeywords]);
            context.Input.Groups[1].Picked = false;
            context.SetOutput(context.Input.Choose.Execute().Wait());
        });

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);

        main.Project!.Project.Actions(TestOrder.Plain).ShouldHaveSingleItem().ShouldBeOfType<AddRule>().Rule.Changes.ShouldBe([new HasTrait("vanilla:VendorItemArmor")]);
        main.Status.ShouldBe(new StatusMessage(Formats.Format(Formats.NewProjectTookIn, 1, 1, "", 1), StatusTone.Done));
        main.Project.Session!.RuleFiles().ShouldHaveSingleItem().Path.ShouldEndWith("vendor.ini");
    });

    [Fact]
    public Task ANewProjectCancellingTheGroupsTakesNothingIn() => Headless.Run(async () =>
    {
        using var game = TwoGroupGame();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context =>
        {
            context.Input.ImportFromGame = true;
            context.SetOutput(context.Input.Choices.Single().Modlist);
        });
        main.ChooseRuleGroups.RegisterHandler(context => context.SetOutput(context.Input.Cancel.Execute().Wait()));

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);

        main.Project!.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        main.Project.IsDirty.ShouldBeFalse();
    });

    [Fact]
    public Task AnEasyNpcProfilesFacesAreShownWithWhatCannotBeTakenAndAddedAsANewNpcAppearanceLayerInOneUndoStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var (lydia, faendal) = NpcAppearance.FacedNpcs.Npcs(game);
        var profile = game.Tree.File("profile.txt", $"Skyrim.esm#{lydia.ID:X6}=Skyrim.esm|FaceA.esp|\nSkyrim.esm#{faendal.ID:X6}=Skyrim.esm|Missing.esp|\n");
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.ChooseRuleGroups.RegisterHandler(context => context.SetOutput(context.Input.Cancel.Execute().Wait()));
        var picked = profile;
        main.PickNpcChoicesFile.RegisterHandler(context => context.SetOutput(picked));
        List<NpcChoicesImportViewModel> shown = [];
        var import = true;
        main.ShowNpcChoicesImport.RegisterHandler(async context =>
        {
            shown.Add(context.Input);
            await context.Input.Reading.ConfigureAwait(true);
            if (import)
            {
                await context.Input.Import.Execute().ToTask().ConfigureAwait(true);
            }
            context.SetOutput(Unit.Default);
        });
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null && main.ImportSources.Any(s => s.Label == Strings.ImportNpcChoices), "the NPC choices import to be offered").ConfigureAwait(true);
        var layer = Formats.Format(Formats.NpcChoicesLayer, Strings.NpcChoiceToolEasyNpc);

        await main.ImportSources.Single(s => s.Label == Strings.ImportNpcChoices).Open.Execute().ToTask().ConfigureAwait(true);

        var dialog = shown.ShouldHaveSingleItem();
        dialog.Summary.ShouldBe(Formats.Format(Formats.NpcChoicesFound, Strings.NpcChoiceToolEasyNpc, 2, 1));
        dialog.Problems.ShouldBe([Formats.Format(Formats.NpcChoicesNoFace, Punctuation.Qualified("Faendal", faendal), "Missing.esp")]);
        dialog.Defaults.ShouldBe(Formats.Format(Formats.NpcChoicesOtherDefaults, Strings.NpcChoiceToolEasyNpc, 1));
        dialog.Result.ShouldBe(Formats.Format(Formats.NpcChoicesImported, layer, 1));
        dialog.Import.CanExecute.FirstAsync().Wait().ShouldBeFalse();
        var added = main.Project!.Session!.Project.Layers.Single(l => l.Settings is NpcFaceChoices);
        (added.Name, main.Project.Session.ActiveLayer).ShouldBe((layer, added.Id));
        ((NpcFaceChoices)added.Settings!).Chosen.ShouldBe(new Dictionary<FormKey, NpcFaceChoice> { [lydia] = new(ModKey.FromFileName("FaceA.esp")) });
        await main.Project.Undo.Execute().ToTask().ConfigureAwait(true);
        main.Project.Session.Project.Layers.Any(l => l.Settings is NpcFaceChoices).ShouldBeFalse();

        (picked, import) = (game.Tree.File("notes.txt", "nothing here\n"), false);
        await main.ImportSources.Single(s => s.Label == Strings.ImportNpcChoices).Open.Execute().ToTask().ConfigureAwait(true);
        (shown[^1].Summary, shown[^1].Problems.Count, shown[^1].Import.CanExecute.FirstAsync().Wait()).ShouldBe((Strings.NpcChoicesUnknown, 0, false));
    });

    [Fact]
    public Task RulesFromAPickedFolderAreTakenInAsOneUndoStepAndSaidAsThatFolders() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor");
        var light = game.Keyword("ArmorLight");
        game.Mod("Armory").Armors.AddNew("Leather").Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Tree.File("Armor Patch/SKSE/Plugins/SkyPatcher/armor/Patch/vendor.ini",
            $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{game.Keyword("VendorItemArmor").ID:X}\nfilterByArmors=Missing.esp|800:keywordsToAdd=Skyrim.esm|{light.ID:X}\n");
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.ExplainRuleFolder.RegisterHandler(context => context.SetOutput(true));
        main.PickRuleFolder.RegisterHandler(context => context.SetOutput(game.Tree.Path("Armor Patch")));
        main.ChooseRuleGroups.RegisterHandler(context => context.SetOutput(context.Input.Choose.Execute().Wait()));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.ImportSources.Any(s => s.Label == Strings.ImportRuleFolder), "the folder import to be offered").ConfigureAwait(true);

        await main.ImportSources.Single(s => s.Label == Strings.ImportRuleFolder).Open.Execute().ToTask().ConfigureAwait(true);

        main.Project!.Project.Actions(TestOrder.Plain).ShouldHaveSingleItem().ShouldBeOfType<AddRule>().Rule.Changes.ShouldBe([new HasTrait("vanilla:VendorItemArmor")]);
        var done = new StatusMessage(Formats.Format(Formats.ImportUnmatched, Formats.Format(Formats.FolderTookIn, 1, 1, "Armor Patch", 0), 1), StatusTone.Done);
        main.Status.ShouldBe(done);
        await main.Project.Undo.Execute().ToTask().ConfigureAwait(true);
        main.Project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        await Ui.Until(() => main.Status == done with { Tone = StatusTone.Plain }, "the finished import to read as plain", limit: MainWindowViewModel.DoneShown * 3).ConfigureAwait(true);
    });

    [Fact]
    public Task WhatFolderToPickIsSaidUntilTheUserGoesOnToPickOneAndNeverAfter() => Headless.Run(async () =>
    {
        using var game = Import.RuleImportViewModelTests.Game();
        var data = Data(game.Write());
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        var answers = new Queue<bool>([false, true]);
        var (explained, picked) = (0, 0);
        main.ExplainRuleFolder.RegisterHandler(context =>
        {
            explained++;
            context.SetOutput(answers.Dequeue());
        });
        main.PickRuleFolder.RegisterHandler(context =>
        {
            picked++;
            context.SetOutput(null);
        });
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.ImportSources.Any(s => s.Label == Strings.ImportRuleFolder), "the folder import to be offered").ConfigureAwait(true);
        var import = main.ImportSources.Single(s => s.Label == Strings.ImportRuleFolder).Open;

        await import.Execute().ToTask().ConfigureAwait(true);
        (explained, picked).ShouldBe((1, 0));
        GuiSettings.Load(data.Gui).RuleFolderHelpSeen.ShouldBeFalse();

        await import.Execute().ToTask().ConfigureAwait(true);
        (explained, picked).ShouldBe((2, 1));
        GuiSettings.Load(data.Gui).RuleFolderHelpSeen.ShouldBeTrue();

        await import.Execute().ToTask().ConfigureAwait(true);
        (explained, picked).ShouldBe((2, 2));
    });

    [Fact]
    public Task WhileWorkShadesTheProjectOnlyStartingOpeningOrClosingAProjectIsOffered() => Headless.Run(async () =>
    {
        using var game = Import.RuleImportViewModelTests.Game();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        var project = main.Project!;
        await Ui.Until(() => project.Session is not null && main.ImportSources.Count > 1, "the project to open").ConfigureAwait(true);
        ICommand[] gated = [main.SaveProject, main.Export, main.Import, main.OpenSettings, project.CreateRecord, .. main.ImportSources.Select(s => s.Open)];
        ICommand[] escapes = [main.NewProject, main.OpenProject, main.CloseProject];
        var release = new TaskCompletionSource();

        var working = project.WorkAsync("Working", _ => release.Task);
        await Ui.Until(() => project.Busy!.Shown is not null, "the project to be shaded").ConfigureAwait(true);

        gated.ShouldAllBe(c => !c.CanExecute(null));
        escapes.ShouldAllBe(c => c.CanExecute(null));
        release.SetResult();
        await working.ConfigureAwait(true);
        await Ui.Until(() => gated.All(c => c.CanExecute(null)), "the menu to come back").ConfigureAwait(true);
        project.Dispose();
    });

    [Fact]
    public Task ClosingTheProjectWhileChoosingWhatToTakeInTakesNothingIn() => Headless.Run(async () =>
    {
        using var game = TwoGroupGame();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context =>
        {
            context.Input.ImportFromGame = true;
            context.SetOutput(context.Input.Choices.Single().Modlist);
        });
        ProjectViewModel? closed = null;
        main.ChooseRuleGroups.RegisterHandler(async context =>
        {
            closed = main.Project;
            await main.CloseProject.Execute().ToTask().ConfigureAwait(true);
            context.SetOutput(await context.Input.Choose.Execute().ToTask().ConfigureAwait(true));
        });

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);

        main.Project.ShouldBeNull();
        closed.ShouldNotBeNull().Project.Actions(TestOrder.Plain).ShouldBeEmpty();
    });

    // a SkyPatcher file adding a keyword a Trait stands for and one none does
    private static SkyrimMo2 TwoGroupGame()
    {
        var game = new SkyrimMo2("ArmorLight", "VendorItemArmor", "TweaksOwnKeyword");
        var light = game.Keyword("ArmorLight");
        game.Mod("Armory").Armors.AddNew("Leather").Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini",
            $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{game.Keyword("VendorItemArmor").ID:X},Skyrim.esm|{game.Keyword("TweaksOwnKeyword").ID:X}\n");
        return game;
    }

    [Fact]
    public Task ANewProjectTakingRulesInWhoseModlistFailsToOpenSaysWhyAndLeavesNewProjectReady() => Headless.Run(async () =>
    {
        using var game = Import.RuleImportViewModelTests.Game();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        Directory.Delete(game.Tree.Path("MO2/profiles/P"), recursive: true);
        main.ChooseModlist.RegisterHandler(context =>
        {
            context.Input.ImportFromGame = true;
            context.SetOutput(context.Input.Choices.Single().Modlist);
        });
        var ready = false;
        using var _ = main.NewProject.CanExecute.Subscribe(can => ready = can);

        main.NewProject.Execute().Subscribe();
        await Ui.Until(() => main.Project is { ProblemSummary: not null }, "the project to fail to open").ConfigureAwait(true);

        await Ui.Until(() => ready, "New Project to be ready again", limit: TimeSpan.FromSeconds(5)).ConfigureAwait(true);
        main.Project!.Session.ShouldBeNull();
        main.Project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        main.Project.Dispose();
    });

    [Fact]
    public Task ANewProjectIsNamedForItsModlistAsAFileNameAndBoundToItWithOneActivePluginLayerAndTheInstalledFrameworksRead() => Headless.Run(async () =>
    {
        using var game = Import.RuleImportViewModelTests.Game();
        var modlist = game.Write();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(modlist));
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        using var project = main.Project!;

        var saved = project.Project;
        saved.Name.ShouldBe(FileNames.Safe(project.ModlistName!));
        saved.Modlist.ShouldNotBeNull().Names(modlist, Mutagen.Bethesda.GameRelease.SkyrimSE).ShouldBeTrue();
        var layer = saved.Layers.ShouldHaveSingleItem();
        (layer.Target, project.Session!.ActiveLayer, saved.Stack.ShouldHaveSingleItem()).ShouldBe((Core.Export.EspWriter.Id, layer.Id, new LayerItem(layer.Id)));
        project.Session!.InstalledRules().ShouldNotBeEmpty();
    });

    [Fact]
    public Task ASourceTrustedInAProjectIsKeptBesideTheModlistsAndNotInTheProject() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var data = Data(modlist);
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        NewProjects.CreateUnder(main, game.Tree.Root);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        using var project = main.Project!;

        project.Trusted.Keep("/patchers/mine");

        TrustedSources.Load(data.Sources).Has("/patchers/mine").ShouldBeTrue();
        Directory.EnumerateFiles(project.Path, "*", SearchOption.AllDirectories).ShouldAllBe(f => !File.ReadAllText(f).Contains("/patchers/mine", StringComparison.Ordinal));
    });

    internal static UserData Data(Modlist modlist, string? config = null)
    {
        config ??= TestTemp.Path("config");
        var modlists = Path.Combine(config, "modlists.xml");
        Directory.CreateDirectory(Path.GetDirectoryName(modlists)!);
        ModlistStore.Save(modlists, new StoredModlists([modlist], [], ReadOnly: false));
        return new UserData(modlists, Path.Combine(config, "settings.xml"), Path.Combine(config, "gui.xml"), () => []);
    }
}
