// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Settings;
using PatchStudio.DynDolod;
using PatchStudio.LipSync;
using PatchStudio.Pandora;
using PatchStudio.Settings;
using PatchStudio.Synthesis;
using PatchStudio.VoiceSynth;
using PatchStudio.Tests;
using PatchStudio.Tests.BodySlide;
using PatchStudio.Tests.Projects;
using PatchStudio.Tests.Views;
using PatchStudio.Tools;
using PatchStudio.ViewModels.CustomPrograms;
using PatchStudio.Views.CustomPrograms;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.Export;
using PatchStudio.ViewModels.Import;
using PatchStudio.ViewModels.Modlists;
using PatchStudio.ViewModels.DynDolod;
using PatchStudio.ViewModels.LipSync;
using PatchStudio.ViewModels.Pandora;
using PatchStudio.ViewModels.VoiceSynth;
using PatchStudio.ViewModels.Patchers;
using PatchStudio.ViewModels.PgPatcher;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Settings;
using PatchStudio.ViewModels.Synthesis;
using PatchStudio.Views;
using PatchStudio.Views.BodySlide;
using PatchStudio.Views.Export;
using PatchStudio.Views.Import;
using PatchStudio.Views.DynDolod;
using PatchStudio.Views.LipSync;
using PatchStudio.Views.Pandora;
using PatchStudio.Views.VoiceSynth;
using PatchStudio.Views.PgPatcher;
using PatchStudio.Views.Projects;
using PatchStudio.Views.Settings;
using PatchStudio.Views.Synthesis;

namespace PatchStudio.Screenshot.Tests;

/// <summary>The app's dialogs over the armory, written as PNGs for looking at spacing and colour.</summary>
/// <remarks>Runs when <c>PATCHSTUDIO_SCREENSHOTS</c> names a folder to write them to.</remarks>
public sealed class DialogScreenshots
{
    public static TheoryData<string> Themes => ["light", "dark"];

    [Theory]
    [MemberData(nameof(Themes))]
    public Task SettingsPages(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = Armory.Write();
        var modlist = game.Write();
        using var modlists = new ModlistsViewModel(game.Tree.Path("modlists.xml"), new StoredModlists([], [], ReadOnly: false), [modlist]);
        var patchers = new PatchersViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), CoreSettings.Load(game.Tree.Path("settings.xml")));
        using var settings = new SettingsViewModel([new GeneralViewModel(GuiSettings.Load(game.Tree.Path("gui.xml")), new CachesViewModel(game.Tree.Path("cache"), () => { })), modlists, patchers]);
        var window = new SettingsWindow { ViewModel = settings, RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();

        await Ui.Until(() => window.IsVisible, "the dialog").ConfigureAwait(true);
        Shots.Save(window, $"settings-general-{theme}");
        settings.Selected = modlists;
        modlists.SelectedNode = modlists.Groups.Single().Modlists.Single();
        await Ui.Until(() => modlists.Selected is { IsLoading: false, Mods.Count: > 0 }, "the modlist's mods").ConfigureAwait(true);
        Shots.Save(window, $"settings-modlists-{theme}");
        settings.Selected = patchers;
        await Ui.Until(() => window.IsVisible, "the patchers page").ConfigureAwait(true);
        Shots.Save(window, $"settings-patchers-{theme}");
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task Export(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = Armory.Write();
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [.. session.Records.Catalog(session.Records.Kind("Armor")).Records.Take(2).Select(r => r.FormKey)])]);
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Armory Patch");
        var window = new ExportWindow { ViewModel = export, RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();

        await Ui.Until(() => export.Plan.CanWrite, "the plan").ConfigureAwait(true);
        export.ShowPreview = true;
        await Ui.Until(() => export.HasOutput, "the previewed files").ConfigureAwait(true);
        Shots.Save(window, $"export-plugin-{theme}");
        export.Zip = true;
        await Ui.Until(() => !export.Working, "the preview again").ConfigureAwait(true);
        Shots.Save(window, $"export-zip-{theme}");
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task ImportLayoutsAndModlistPicker(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = Armory.Write();
        game.Mod("Armory Patch");
        var modlist = game.Write();
        using var project = ProjectSetup.Open(modlist, game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);

        await Show(new ImportWindow { ViewModel = new ImportViewModel(project.Session!, _ => Task.CompletedTask) }, $"import-{theme}", theme).ConfigureAwait(true);
        using var layouts = new SettingsViewModel([new LayoutsViewModel(project)]);
        await Show(new SettingsWindow { ViewModel = layouts }, $"layouts-{theme}", theme).ConfigureAwait(true);
        var library = new Core.Modlists.Discovery.ModlistLibrary(new StoredModlists([], [], ReadOnly: false), [modlist]);
        await Show(new ModlistPickerWindow { ViewModel = new ModlistPickerViewModel(library, game.Tree.Path("modlists.xml")) }, $"modlist-picker-{theme}", theme).ConfigureAwait(true);
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task MessageDialogs(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        await Show(new ProblemsWindow(new FakeProblems(
            "Armory.esp: Steel Plate Armor has no model for women",
            "Records Matched: the Recipe could not read meshes/armor/bikini.nif")), $"problems-{theme}", theme).ConfigureAwait(true);
        await Show(new RecipeRunResultWindow(new RecipeRunResult(
                "Apply Suggestions", [new RecipeRunCount("Armor", 9, 12), new RecipeRunCount("Outfit", 2, 4)], 0,
                ["Steel Plate Fur Bikini: Warm and Cold clash, so neither was applied", "Noble Rags: Rich and Poor clash, so neither was applied"],
                ["Steel Plate Fur Bikini: meshes/armor/bikini.nif could not be read"])),
            $"recipe-run-result-{theme}", theme).ConfigureAwait(true);
        var run = new RunRecipesViewModel(RecipeSessions(), new Dictionary<string, int> { ["Armor"] = 12 });
        await Show(new RunRecipesWindow(run), $"apply-suggestions-{theme}", theme).ConfigureAwait(true);
        run = new RunRecipesViewModel(RecipeSessions(), new Dictionary<string, int> { ["Armor"] = 12 });
        run.Selected = run.Types.Single(t => t.Id == RecipeType.MeshShape);
        await Show(new RunRecipesWindow(run), $"run-recipes-{theme}", theme).ConfigureAwait(true);
        await Show(new NoticeListWindow(new NoticeList("Traits Left in Place", "A runtime framework gives these in game, so the run left them on the records.",
            ["Steel Plate Fur Bikini: Bra (KID)", "Noble Rags: Covered nipples (SPID, KID)"])), $"recipes-kept-{theme}", theme).ConfigureAwait(true);
        await Show(new SaveChangesWindow("Save the changes to Armory Patch before closing it?"), $"save-changes-{theme}", theme).ConfigureAwait(true);
        await Show(new AboutWindow(), $"about-{theme}", theme).ConfigureAwait(true);
        var thanks = new AboutWindow();
        thanks.FindControl<TabControl>("Tabs")!.SelectedIndex = 1;
        await Show(thanks, $"about-thanks-{theme}", theme).ConfigureAwait(true);
        await Show(new SynthesisToolsWindow(new SynthesisToolsViewModel(new PatcherTools(null, false, false), () => new PatcherTools(null, false, false), false, inFlatpak: false, onWindows: false)), $"synthesis-tools-{theme}", theme).ConfigureAwait(true);
        await Show(new SynthesisToolsWindow(new SynthesisToolsViewModel(new PatcherTools(null, true, true), () => new PatcherTools(null, true, true), false, inFlatpak: true, onWindows: false)), $"synthesis-tools-flatpak-{theme}", theme).ConfigureAwait(true);
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task SynthesisSettings(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = Armory.Write();
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var armor = session.Catalog(session.Records.Kind("Armor")).Records[0].FormKey;
        using var patcher = new PreparedPatcher(
            new PatcherSource(null, "", "", null, "Fixture"),
            PatcherAssembly.Load(PatcherBuild.Build(FixturePatchers.Folder("SynthesisFixture"), "SynthesisFixture.csproj", game.Tree.Path("builds"), cancel: TestContext.Current.CancellationToken)), "1");
        var settings = new SynthesisSettingsViewModel(patcher, new SynthesisModlist(session), $$"""
            {
              "Names": ["first", "second"],
              "Rules": [{ "Called": "Iron", "Rate": 3, "Words": ["sword", "axe"] }, { "Called": "Steel" }],
              "Places": { "Whiterun": { "Depth": 2 }, "Riften": {} },
              "Tag": "012E46:Gone.esp", "Banned": ["{{armor}}"], "Form": "{{armor}}",
              "Master": "Gone.esp", "Skipped": ["Skyrim.esm"]
            }
            """);
        ((SynthesisGroupViewModel)settings.Rows.OfType<SynthesisListViewModel>().Single(r => r.Label == "Rules").Order.Rows[0].Row).IsOpen = true;
        ((SynthesisGroupViewModel)settings.Rows.OfType<SynthesisListViewModel>().Single(r => r.Label == "Places").Order.Rows[0].Row).IsOpen = true;
        foreach (var record in settings.Rows.OfType<SynthesisRecordViewModel>())
        {
            await record.Named.ConfigureAwait(true);
        }
        await Show(new SynthesisSettingsWindow(settings) { Height = 1900 }, $"synthesis-settings-{theme}", theme).ConfigureAwait(true);
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task BodySlideChoices(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = BodySlideGame.Make();
        string[] names = ["CBBE 3BA Hat", "CBBE Gloves", "HIMBO Shirt"];
        game.Files("Later", "CalienteTools/BodySlide/SliderSets/more.osp", $"""<SliderSetInfo version="1">{string.Concat(names.Select(n =>
            $"""<SliderSet name="{n}"><DataFolder>S</DataFolder><SourceFile>s.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>{n}</OutputFile><Shape target="S">S</Shape></SliderSet>"""))}</SliderSetInfo>""");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.Layers.AddBodySlide.Execute().ToTask().ConfigureAwait(true);
        var editor = (LayerOutfitsViewModel)project.Workspaces!.Current.Editor;
        await Ui.Until(() => editor.CanChange, "the outfits read").ConfigureAwait(true);
        var window = new Window { Width = 1600, Height = 900, RequestedThemeVariant = Shots.Theme(theme), Content = new ProjectView { DataContext = project } };
        window.Show();
        editor.Groups.Single(g => g.Name == "All").IsChosen = true;
        await Ui.Until(() => editor.HasConflicts, "the group chosen").ConfigureAwait(true);
        TabControl? Tabs() => window.GetVisualDescendants().OfType<LayerOutfitsView>().SingleOrDefault()?.FindControl<TabControl>("Tabs");
        await Ui.Until(() => Tabs() is not null, "the BodySlide view").ConfigureAwait(true);
        var list = (OutfitListViewModel)project.Workspaces.Current.List;
        (list.Selected, list.SelectedRows) = (list.Rows[0], [list.Rows[0], list.Rows[1]]);
        foreach (var (index, page) in new[] { (0, "groups"), (1, "conflicts") })
        {
            Tabs()!.SelectedIndex = index;
            for (var i = 0; i < 20; i++)
            {
                Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                await Task.Delay(20, TestContext.Current.CancellationToken).ConfigureAwait(true);
            }
            Shots.Save(window, $"bodyslide-{page}-{theme}");
        }
        window.Close();
        await Show(new Window { SizeToContent = SizeToContent.WidthAndHeight, Content = new Border { Padding = new(12), Child = new TieRuleView { DataContext = editor.Rule } } }, $"bodyslide-resolve-{theme}", theme).ConfigureAwait(true);
    });

    [Theory]
    [InlineData("light", true)]
    [InlineData("dark", true)]
    [InlineData("light", false)]
    [InlineData("dark", false)]
    public Task OutfitWithATogglesSliders(string theme, bool installed) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = BodySlideGame.WithBase(installed);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.Layers.AddCustomOutfits.Execute().ToTask().ConfigureAwait(true);
        var editor = (LayerOutfitsViewModel)project.Workspaces!.Current.Editor;
        await Ui.Until(() => editor.CanChange, "the outfits read").ConfigureAwait(true);
        var list = (OutfitListViewModel)project.Workspaces.Current.List;
        var boots = list.Rows.Single(r => r.Name == "Boots");
        await list.Add.Execute(boots).ToTask().ConfigureAwait(true);
        var window = new Window { Width = 1600, Height = 900, RequestedThemeVariant = Shots.Theme(theme), Content = new ProjectView { DataContext = project } };
        window.Show();
        (list.Selected, list.SelectedRows) = (boots, [boots]);
        await Ui.Until(() => editor.Settings.CanChange && editor.Settings.Sliders.Count == (installed ? 4 : 2), "the sliders").ConfigureAwait(true);
        if (installed)
        {
            editor.Settings.Sliders.OfType<ToggleRow>().Single().IsOn = true;
            await Ui.Until(() => editor.Settings.Zaps.Any(z => !z.IsFree), "the toggle on").ConfigureAwait(true);
        }
        TabControl? Tabs() => window.GetVisualDescendants().OfType<OutfitSettingsView>().SingleOrDefault()?.FindControl<TabControl>("SettingTabs");
        await Ui.Until(() => Tabs() is not null, "the settings").ConfigureAwait(true);
        foreach (var (index, page) in new[] { (0, "sliders"), (1, "zaps") })
        {
            Tabs()!.SelectedIndex = index;
            for (var i = 0; i < 20; i++)
            {
                Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                await Task.Delay(20, TestContext.Current.CancellationToken).ConfigureAwait(true);
            }
            Shots.Save(window, $"outfit-{page}-{(installed ? "base" : "no-base")}-{theme}");
        }
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task PgPatcherSettings(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        var settings = new PgPatcherViewModel(["Noble Skyrim", "Rugged Rocks", "Skyland"], MeshPatching.Default with
        {
            Mods = [new("Rugged Rocks", ModPlace.Above, "Skyland"), new("Noble Skyrim", ModPlace.Ignored)],
        });
        settings.AddMod.Execute().Subscribe();
        var window = new PgPatcherWindow(settings) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        var tabs = window.GetVisualDescendants().OfType<TabControl>().Single();
        foreach (var (index, page) in new[] { (0, "patches"), (1, "meshes"), (2, "order") })
        {
            tabs.SelectedIndex = index;
            await Ui.Until(() => window.IsVisible, "the page").ConfigureAwait(true);
            Shots.Save(window, $"pgpatcher-{page}-{theme}");
        }
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task DynDolodSettings(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        var settings = new LodViewModel(
            new LodPreset(new Dictionary<string, string> { ["Preset"] = "High", ["UltraTreeLOD"] = "1", ["DoTreeLOD"] = "0", ["SkuldafnWorld"] = "0" }, []), ["DLC2SolstheimWorld", "SkuldafnWorld", "Tamriel"], LodSettings.Default);
        var window = new LodWindow(settings) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        var tabs = window.GetVisualDescendants().OfType<TabControl>().Single();
        foreach (var (index, page) in new[] { (0, "options"), (1, "worlds") })
        {
            tabs.SelectedIndex = index;
            await Ui.Until(() => window.IsVisible, "the page").ConfigureAwait(true);
            Shots.Save(window, $"dyndolod-{page}-{theme}");
        }
        settings.Worlds.IsCustom = true;
        await Ui.Until(() => window.IsVisible, "the worlds").ConfigureAwait(true);
        Shots.Save(window, $"dyndolod-custom-{theme}");
        window.Close();
        var question = new LodQuestionWindow(new LodQuestion(
            "TexGen", "Found stitched object LOD textures from earlier TexGen generation installed in game folder.\n\nIt is recommended to uninstall them first.", ["Ignore", "Exit TexGen"]))
        {
            RequestedThemeVariant = Shots.Theme(theme),
        };
        question.Show();
        await Ui.Until(() => question.IsVisible, "the message").ConfigureAwait(true);
        Shots.Save(question, $"dyndolod-question-{theme}");
        question.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task EasyLodF4Settings(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        var window = new EasyLodF4Window(new EasyLodF4ViewModel(["Commonwealth", "DLC03FarHarbor", "NukaWorld"], Core.Projects.EasyLodF4Settings.Default)) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<ComboBox>().Count() == 5, "the options").ConfigureAwait(true);
        Shots.Save(window, $"easylodf4-{theme}");
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task LodliteSettings(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        var window = new LodliteWindow(new LodliteViewModel(["DLC2SolstheimWorld", "SkuldafnWorld", "Tamriel"], Core.Projects.LodliteSettings.Default, PatchStudio.Resources.Formats.Format(PatchStudio.Resources.Formats.LodlitePluginMissing, "0.10.0"))) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<ComboBox>().Count() == 1, "the options").ConfigureAwait(true);
        Shots.Save(window, $"lodlite-{theme}");
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task XLodGenSettings(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        var settings = new TerrainViewModel(["DLC2SolstheimWorld", "SkuldafnWorld", "Tamriel"], TerrainSettings.Default);
        var window = new TerrainWindow(settings) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        var tabs = window.GetVisualDescendants().OfType<TabControl>().Single();
        foreach (var (index, page) in new[] { (0, "options"), (1, "worlds") })
        {
            tabs.SelectedIndex = index;
            await Ui.Until(() => window.IsVisible, "the page").ConfigureAwait(true);
            Shots.Save(window, $"xlodgen-{page}-{theme}");
        }
        settings.Worlds.IsCustom = true;
        await Ui.Until(() => window.IsVisible, "the worlds").ConfigureAwait(true);
        Shots.Save(window, $"xlodgen-custom-{theme}");
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task GrassCacheSettings(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        var worlds = new GrassWorlds(["DLC2SolstheimWorld", "RiftenWorld", "Tamriel"], ["DLC2SolstheimWorld", "Tamriel"], []);
        foreach (var (custom, page) in new[] { (false, "told"), (true, "custom") })
        {
            var window = new GrassWindow(new GrassViewModel(worlds, new GrassSettings { Worlds = custom ? ["Tamriel"] : null })) { RequestedThemeVariant = Shots.Theme(theme) };
            window.Show();
            await Ui.Until(() => window.IsVisible, "the window").ConfigureAwait(true);
            Shots.Save(window, $"grass-{page}-{theme}");
            window.Close();
        }
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task PandoraPatches(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        static BehaviorPatch Patch(string name, string author, string mod) => new(name, name, author, mod, name, name);
        BehaviorPatch[] patches =
        [
            Patch("Animation Motion Revolution", "alexsylex", "Animation Motion Revolution"), Patch("Attack Behavior", "Distar", "Attack - MCO"),
            Patch("Jump Behavior Overhaul", "NickNak", "Jump Behavior Overhaul SE"), Patch("Precision", "Ersh", "Precision - Accurate Melee Collisions"),
            Patch("True Directional Movement", "Ersh", "True Directional Movement"),
        ];
        var theirs = new BehaviorPatching { Off = ["Precision"], Order = ["True Directional Movement", "Precision"] };
        var settings = new PandoraViewModel(patches, BehaviorPatching.Default, (theirs, "Pandora Output"), ["Pandora Output"]);
        settings.Selected = settings.Rows[1];
        var window = new PandoraWindow(settings) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        await Ui.Until(() => window.IsVisible, "the window").ConfigureAwait(true);
        Shots.Save(window, $"pandora-patches-{theme}");
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task LipData(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        LipMod[] mods = [new("Atomic Radio and Tales from the Commonwealth", false, 212, 0), new("Creature Sounds", false, 0, 14), new("DC Guard Overhaul", false, 2631, 9), new("Data", true, 206, 31)];
        var window = new LipWindow(new LipViewModel(mods, "Fallout 4", 86, null) { Saving = new(adding: true) }) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        await Ui.Until(() => window.IsVisible, "the window").ConfigureAwait(true);
        Shots.Save(window, $"lip-data-{theme}");
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task VoiceLines(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var modlist = new SilentModlist();
        var synth = new FakeVoiceSynth(modlist.Tree);
        synth.Voice("f4_piper", "Piper");
        synth.Voice("f4_femaleboston", "FemaleBoston");
        synth.Voice("f4_maleboston", "MaleBoston");
        _ = modlist.Says("Tales from the Commonwealth.esp", "Stay close.", "Piper");
        _ = modlist.Says("Tales from the Commonwealth.esp", "Hands up.", "Bob");
        _ = modlist.Says("Tales from the Commonwealth.esp", "Yes.", "Player");
        _ = modlist.Says("Settlers Talk.esp", "Another day.", "Hancock");
        _ = modlist.Says("Settlers Talk.esp", "Halt.", "Ann", "Bob", "Hancock");
        var session = new ProjectSession(GameData.Load(modlist.Write().Open().Source), new Project("P", null, [], []), modlist.Tree.Path("project"), []);
        var settings = new SynthViewModel(ModlistVoices.Of(session.Records), new SynthProgram(synth.Program).Voices(session.Records.Data.Source.Release), "voices", null) { Saving = new(adding: true) };
        var window = new SynthWindow(settings) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        await Ui.Until(() => window.IsVisible, "the window").ConfigureAwait(true);
        var tabs = window.GetVisualDescendants().OfType<TabControl>().Single();
        foreach (var (tab, name) in new[] { (0, "lines"), (1, "voices"), (2, "options") })
        {
            tabs.SelectedIndex = tab;
            await Ui.Until(() => window.IsVisible, "the page").ConfigureAwait(true);
            Shots.Save(window, $"voice-lines-{name}-{theme}");
        }
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task ToolDownloads(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var http = new HttpClient();
        using var asked = new ViewModels.Tools.ToolProgramViewModel(
            "FasterNGIO", "", null, new("https://github.com/panthuncia/FasterNGIO"), PatchStudio.Tools.ToolDownload.FasterNgio, new(http, Path.GetTempPath()));
        var window = new Views.Tools.ToolProgramWindow(asked) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        await Ui.Until(() => window.IsVisible, "the window").ConfigureAwait(true);
        Shots.Save(window, $"tool-download-{theme}");
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task CustomPrograms(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        var programs = new ProgramsViewModel([new("SSEEdit", "/home/user/Tools/SSEEdit/SSEEdit64.exe", "-D:\"{data}\" -P:\"{plugins}\""), new("My Script", "/home/user/Tools/script.sh", "{output}")]);
        await Show(new ProgramsWindow(programs), $"custom-programs-{theme}", theme).ConfigureAwait(true);
        var uses = new PluginUsesViewModel("SSEEdit", new Dictionary<string, PluginUse> { ["Conflict Patch.esp"] = PluginUse.Records, ["Another.esp"] = PluginUse.File });
        await Show(new PluginUsesWindow(uses), $"custom-program-plugins-{theme}", theme).ConfigureAwait(true);
    });

    // two patchers' mesh shape Recipes over three Trait groups, as the outfit and SAKR patchers give them, beside always-on and weapon-only ones
    private static PatcherSessions RecipeSessions()
    {
        static FakeTrait Trait(string name, string group) => new(name, _ => [], group: group, groupName: group);
        var meshShape = new RecipeType(RecipeType.MeshShape, "Mesh Shape", "Keywords and heel heights measured from armor meshes on the body");
        ToggleSetting[] strict = [new("strict", "Only what is clearly covered", false)];
        return PatcherSessions.Open(
        [
            new FakePatcher("outfit", [Trait("bra", "AND"), Trait("aroused", "SLA")],
            [
                new FakeRecipe("Outfit keywords from mesh shape", _ => [], new HashSet<string> { "outfit:bra", "outfit:aroused" }, type: meshShape, settings: strict),
                new FakeRecipe("Outfit keywords", _ => [], new HashSet<string> { "outfit:bra" }),
            ]),
            new FakePatcher("sakr", [Trait("pantsLong", "SAKR")],
                [new FakeRecipe("Skimpy Armor Keyword Resource (SAKR) tags from mesh shape", _ => [], new HashSet<string> { "sakr:pantsLong" }, type: meshShape, settings: strict)]),
            new FakePatcher("vanilla", [Trait("blade", "Vanilla")],
                [new FakeRecipe("Weapon material from name", _ => [], new HashSet<string> { "vanilla:blade" }, type: new RecipeType("vanilla:material", "Material From Name"), recordTypes: new HashSet<string> { "Weapon" })]),
        ], null!);
    }

    private static async Task Show(Window window, string name, string theme)
    {
        window.RequestedThemeVariant = Shots.Theme(theme);
        window.Show();
        await Ui.Until(() => window.IsVisible, name).ConfigureAwait(true);
        Shots.Save(window, name);
        window.Close();
    }
}
