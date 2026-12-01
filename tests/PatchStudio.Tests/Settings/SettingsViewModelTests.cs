// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Settings;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Modlists;
using PatchStudio.ViewModels.Patchers;
using PatchStudio.ViewModels.Settings;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Settings;

public sealed class SettingsViewModelTests
{
    [Theory]
    [InlineData(null, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    public Task ClosingWithChangesNotAppliedAsksWhetherToApplyThem(bool? answer, bool closes, bool reopensAfter) => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var path = tree.Path("gui.xml");
        var general = new GeneralViewModel(GuiSettings.Load(path), new CachesViewModel(tree.Path("cache"), () => { }));
        using var settings = new SettingsViewModel([general]);
        string? asked = null;
        settings.AskToApply.RegisterHandler(context =>
        {
            asked = context.Input;
            context.SetOutput(answer);
        });

        (await settings.ResolveUnappliedAsync().ConfigureAwait(true)).ShouldBeTrue();
        asked.ShouldBeNull();
        general.ReopenLastProject = false;
        settings.IsDirty.ShouldBeTrue();

        (await settings.ResolveUnappliedAsync().ConfigureAwait(true)).ShouldBe(closes);
        asked.ShouldBe(Strings.SettingsUnapplied);
        GuiSettings.Load(path).ReopenLastProject.ShouldBe(reopensAfter);
    });

    [Fact]
    public Task APageThatCannotApplyIsShownWithWhyAndKeepsTheDialogOpen() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var general = new GeneralViewModel(GuiSettings.Load(tree.Path("gui.xml")), new CachesViewModel(tree.Path("cache"), () => { }));
        var failing = new FailingPage();
        using var settings = new SettingsViewModel([general, failing]);
        general.ReopenLastProject = false;
        failing.IsDirty = true;

        (await settings.Ok.Execute().ToTask().ConfigureAwait(true)).ShouldBeFalse();

        settings.Selected.ShouldBe(failing);
        settings.Error.ShouldBe(FailingPage.Why);
        general.IsDirty.ShouldBeFalse();
        settings.IsDirty.ShouldBeTrue();
    });

    [Fact]
    public Task DefaultsGoBackOnThePageShownAndAreKeptOnlyOnceApplied() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var (guiPath, corePath) = (tree.Path("gui.xml"), tree.Path("settings.xml"));
        var gui = GuiSettings.Load(guiPath);
        (gui.ReopenLastProject, gui.PreviewSex, gui.AutoSync) = (false, MaleFemaleGender.Female, false);
        gui.Save();
        var core = CoreSettings.Load(corePath);
        core.DisabledPatchers.Add("kid");
        core.Save();
        var general = new GeneralViewModel(GuiSettings.Load(guiPath), new CachesViewModel(tree.Path("cache"), () => { }));
        using var modlists = new ModlistsViewModel(tree.Path("modlists.xml"), new StoredModlists([], [], ReadOnly: false), []);
        var patchers = new PatchersViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), CoreSettings.Load(corePath));
        using var settings = new SettingsViewModel([general, modlists, patchers]);
        bool? canRestore = null;
        using var watch = settings.RestoreDefaults.CanExecute.Subscribe(c => canRestore = c);

        settings.HasDefaults.ShouldBeTrue();
        canRestore.ShouldBe(true);
        await settings.RestoreDefaults.Execute().ToTask().ConfigureAwait(true);
        (general.ReopenLastProject, general.PreviewSex.Sex, general.AutoSync).ShouldBe((true, MaleFemaleGender.Male, true));
        canRestore.ShouldBe(false);
        settings.IsDirty.ShouldBeTrue();
        GuiSettings.Load(guiPath).ReopenLastProject.ShouldBeFalse();

        settings.Selected = modlists;
        settings.HasDefaults.ShouldBeFalse();
        canRestore.ShouldBe(false);
        settings.Selected = patchers;
        canRestore.ShouldBe(true);
        await settings.RestoreDefaults.Execute().ToTask().ConfigureAwait(true);
        patchers.Patchers.ShouldAllBe(p => p.Enabled);
        canRestore.ShouldBe(false);

        (await settings.Apply.Execute().ToTask().ConfigureAwait(true)).ShouldBeTrue();
        var applied = GuiSettings.Load(guiPath);
        (applied.ReopenLastProject, applied.PreviewSex, applied.AutoSync).ShouldBe((true, MaleFemaleGender.Male, true));
        CoreSettings.Load(corePath).DisabledPatchers.ShouldBeEmpty();
    });

    [Fact]
    public Task ALanguageIsKeptOnApplyAndGoesBackToTheSystemsByDefault() => Headless.Run(() =>
    {
        using var tree = new TempTree();
        var guiPath = tree.Path("gui.xml");
        var general = new GeneralViewModel(GuiSettings.Load(guiPath), new CachesViewModel(tree.Path("cache"), () => { }));

        general.Language.Culture.ShouldBeNull();
        general.IsDirty.ShouldBeFalse();
        general.Language = general.Languages.Single(l => l.Culture == "ja");
        general.IsDirty.ShouldBeTrue();
        general.IsDefault.ShouldBeFalse();
        general.Apply().ShouldBeNull();
        GuiSettings.Load(guiPath).Language.ShouldBe("ja");

        general.RestoreDefaults();
        general.Language.Culture.ShouldBeNull();
        general.IsDefault.ShouldBeTrue();
        return Task.CompletedTask;
    });

    private sealed class FailingPage : ReactiveObject, ISettingsPage
    {
        public const string Why = "incomplete";

        public string Title => "Failing";

        public bool IsDirty
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        }

        public string? Apply() => Why;
    }

    [Fact]
    public Task ClosingRightAfterApplyingTheProjectsSettingsDoesNotAskWhileItsFilesAreReadAgain() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        using var gated = new Projects.GatedLayersPatcher();
        using var project = Projects.ProjectSetup.Open(game.Write(), patchers: [gated], pluginsOnly: true);
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);
        var page = new ProjectSettingsViewModel(project);
        using var settings = new SettingsViewModel([page]);
        string? asked = null;
        using var asking = settings.AskToApply.RegisterHandler(context =>
        {
            asked = context.Input;
            context.SetOutput(null);
        });
        page.Load.LoadConfigs = true;
        settings.IsDirty.ShouldBeTrue();

        (await settings.Apply.Execute().ToTask().ConfigureAwait(true)).ShouldBeTrue();
        (await settings.ResolveUnappliedAsync().ConfigureAwait(true)).ShouldBeTrue();

        asked.ShouldBeNull();
        project.PluginsOnly.ShouldBeTrue();
        gated.Release();
        await Ui.Until(() => !project.PluginsOnly, "the project to read the frameworks' files").ConfigureAwait(true);
        page.IsDirty.ShouldBeFalse();
    });
}
