// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using System.Runtime.Versioning;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Export;
using Shouldly;

namespace PatchStudio.Tests.Export;

public sealed class ExportViewModelTests
{
    [Fact]
    public Task WithNothingChangedThePlanSaysSoAndExportStaysOff() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        Plate(game);
        var session = Open(game);
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Out");
        var canExport = true;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        await Ui.Until(() => export.Plan.Lines.Count > 0, "the plan").ConfigureAwait(true);

        export.Plan.Lines.ShouldBe([Strings.ExportNothing]);
        export.Plan.CanWrite.ShouldBeFalse();
        canExport.ShouldBeFalse();
    });

    [Fact]
    public Task AProjectWhoseLayersOnlyHoldFilesSaysHowManyAndExportsThem() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        Plate(game);
        var session = Open(game);
        session.Generate("files", RunFiles.Step(RunFiles.Made(game.Tree.Path("layers"), ("meshes/a.nif", "a"), ("meshes/b.nif", "b"))));
        session.Activate(Project.FirstLayer);
        session.Generate("same", RunFiles.Step(RunFiles.Made(game.Tree.Path("layers"), ("Meshes/A.nif", "other"))));
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Out");
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        await Ui.Until(() => canExport, "export to be ready").ConfigureAwait(true);
        export.Plan.Lines.ShouldBe([Formats.Format(Formats.ExportPlanFiles, 2)]);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        export.Problems.ShouldBeEmpty();
        (await File.ReadAllTextAsync(game.Tree.Path("out/meshes/b.nif"), TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe("b");
        File.Exists(game.Tree.Path("out/Out.esp")).ShouldBeFalse();
    });

    [Fact]
    public Task AFolderHoldingFilesNoExportWroteWarnsAndKeepsExportOffUntilAZipIsChosen() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        game.Tree.File("theirs/Theirs.esp", "their plugin");
        var export = new ExportViewModel(session, game.Tree.Path("theirs"), "Out");
        var canExport = true;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);
        await Ui.Until(() => export.Plan.CanWrite && export.Checked is not null, "the plan and the folder's check").ConfigureAwait(true);

        export.Warning.ShouldBe(Strings.ExportFolderForeign);
        canExport.ShouldBeFalse();
        export.Zip = true;
        await Ui.Until(() => canExport, "export to come on for a zip").ConfigureAwait(true);
        export.Warning.ShouldBeNull();
    });

    // a folder nobody may read fails its check on Linux, where the tests run
    [Fact]
    [SupportedOSPlatform("linux")]
    public Task AFolderThatCannotBeReadSaysSoAndKeepsExportOffUntilAnotherIsChosen() => Headless.Run(async () =>
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "unreadable folders are a Linux test here");
        Assert.SkipWhen(Environment.IsPrivilegedProcess, "root reads every folder");
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var locked = game.Tree.Dir("mine/locked");
        File.SetUnixFileMode(locked, UnixFileMode.None);
        try
        {
            var export = new ExportViewModel(session, game.Tree.Path("mine"), "Out");
            var canExport = true;
            using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);
            await Ui.Until(() => export.Plan.CanWrite && export.Checked is not null, "the plan and the folder's check").ConfigureAwait(true);

            export.Warning.ShouldNotBeNull().ShouldContain(locked);
            canExport.ShouldBeFalse();
            export.Folder = game.Tree.Path("out");
            await Ui.Until(() => canExport, "export to come on for a folder that can be read").ConfigureAwait(true);
            export.Warning.ShouldBeNull();
        }
        finally
        {
            File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    });

    [Fact]
    public Task AnotherProjectsExportFolderIsToldOfMoreStronglyWithBuiltFilesAndCanBeTakenOver() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var (theirs, built) = (game.Tree.Path("theirs"), game.Tree.Path("built"));
        ExportedFolder.Read(theirs).Record(Guid.NewGuid(), [], complete: true);
        game.Tree.File("made/meshes/a.nif", "a");
        new BuiltMod(built).Place(Guid.NewGuid(), game.Tree.Path("made"), new Dictionary<string, BuiltPart?> { ["a"] = BuiltPart.Of("1", game.Tree.Path("made"), ["meshes/a.nif"]) }).ShouldBeEmpty();
        var export = new ExportViewModel(session, built, "Out");
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        await Ui.Until(() => canExport, "export to be ready").ConfigureAwait(true);
        export.Notice.ShouldBe(Strings.ExportFolderOtherBuilt);
        export.Folder = theirs;
        await Ui.Until(() => canExport && export.Checked?.Folder == theirs, "the other folder's check").ConfigureAwait(true);
        export.Notice.ShouldBe(Strings.ExportFolderOther);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        export.Incomplete.ShouldBeFalse();
        export.Notice.ShouldBeNull();
        ExportedMods.ProjectOf(theirs).ShouldBe(session.Project.Id);
    });

    [Fact]
    public Task AFolderExportThatLeavesAFileOutSaysItIsIncomplete() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var folder = game.Tree.Path("out");
        ExportedFolder.Read(folder).Record(session.Project.Id, [], complete: true);
        var theirs = game.Tree.File("out/Out.esp", "another tool's");
        var export = new ExportViewModel(session, folder, "Out");
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        await Ui.Until(() => canExport, "export to be ready").ConfigureAwait(true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        export.Incomplete.ShouldBeTrue();
        // the meta.ini
        export.Result.ShouldBe(Formats.Format(Formats.ExportIncomplete, 1, folder));
        export.Problems.ShouldHaveSingleItem().ShouldContain("Out.esp");
        (await File.ReadAllTextAsync(theirs, TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe("another tool's");
    });

    [Fact]
    public Task AZipExportThatLeavesAFileOutSaysItIsIncompleteAndWhetherTheOldZipStays() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        Plate(game);
        var session = Open(game);
        session.Generate("files", RunFiles.Step(RunFiles.Made(game.Tree.Path("layers"), ("a.ini", "a"), ("b.ini", "b"))));
        File.Delete(Directory.GetFiles(game.Tree.Path("layers"), "b.ini", SearchOption.AllDirectories).Single());
        var (fresh, old) = (game.Tree.Path("Fresh.zip"), game.Tree.File("Old.zip", "the last good one"));
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Out") { Zip = true };
        var picked = fresh;
        using var pick = export.PickArchive.RegisterHandler(c => c.SetOutput(picked));
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        await Ui.Until(() => canExport, "export to be ready").ConfigureAwait(true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        export.Incomplete.ShouldBeTrue();
        export.Result.ShouldBe(Formats.Format(Formats.ExportIncompleteArchive, fresh));
        export.Problems.ShouldHaveSingleItem().ShouldContain("b.ini");
        picked = old;
        await export.Export.Execute().ToTask().ConfigureAwait(true);
        export.Incomplete.ShouldBeTrue();
        export.Result.ShouldBe(Formats.Format(Formats.ExportArchiveKept, old));
        (await File.ReadAllTextAsync(old, TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe("the last good one");
    });

    [Fact]
    public Task TheDialogShowsItIsWorkingWhileThePlanAndAnExportRun() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Out");
        var working = new List<bool>();
        using var watch = export.WhenAnyValue(e => e.Working).Subscribe(working.Add);

        await Ui.Until(() => export.Plan.CanWrite && !export.Working, "the plan").ConfigureAwait(true);
        working.ShouldContain(true);
        working.Clear();
        await export.Export.Execute().ToTask().ConfigureAwait(true);
        // the command reports it is running on the UI thread's queue, which can lag the export itself
        await Ui.Until(() => working.Contains(true) && !export.Working, "the export to show it was working, then finish").ConfigureAwait(true);

        export.Result.ShouldNotBeNull();
    });

    [Fact]
    public Task APluginExportPreviewsAndWritesThePluginWithTheProjectsKeywords() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Out");
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        export.Format.ShouldBe(ExportFormat.Plugin);
        await Ui.Until(() => canExport, "export to be ready", () => $"plan [{string.Join(" | ", export.Plan.Lines)}], warning {export.Warning}").ConfigureAwait(true);
        export.ShowPreview = true;
        await Previewed(export, ["Out.esp"]).ConfigureAwait(true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        export.Problems.ShouldBeEmpty();
        export.Result.ShouldBe(Formats.Format(Formats.ExportDone, 2, game.Tree.Path("out")));
        using var written = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        written.Armors.ShouldHaveSingleItem().Keywords!.Select(k => k.FormKey).ShouldBe([game.Keyword("ArmorHeavy")]);
    });

    [Fact]
    public Task AProjectThatImportedRuleFilesExportsTheirRulesAndNotTheFiles() => Headless.Run(async () =>
    {
        const string Tweaks = "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini";
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Tweaks, $"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:keywordsToAdd=Skyrim.esm|{game.Keyword("ArmorHeavy").ID:X}\n");
        var session = Open(game);
        session.Do(session.ImportSteps([.. session.RuleFiles()]).Single().Actions);
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Out");
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        await Ui.Until(() => canExport, "export to be ready").ConfigureAwait(true);
        export.ShowPreview = true;
        await Previewed(export, ["Out.esp"]).ConfigureAwait(true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        File.Exists(game.Tree.Path("out/Out.esp")).ShouldBeTrue();
        File.Exists(game.Tree.Path($"out/{Tweaks}")).ShouldBeFalse();
    });

    [Fact]
    public Task AShownPreviewFollowsTheOptionsKeepingTheFileShownAndTogglingItOffHidesIt() => Headless.Run(async () =>
    {
        const string Tweaks = "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini";
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Tweaks, $"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:keywordsToAdd=Skyrim.esm|{game.Keyword("ArmorHeavy").ID:X}\n");
        var session = Open(game);
        session.Do(session.ImportSteps([.. session.RuleFiles()]).Single().Actions);
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Out") { ShowPreview = true };

        await Previewed(export, ["Out.esp"]).ConfigureAwait(true);
        var shown = export.Output;
        export.SelectedOutput = export.Output.Single(o => o.Path == "meta.ini");
        export.LightPlugins = !export.LightPlugins;
        await Ui.Until(() => !ReferenceEquals(export.Output, shown) && !export.Working, "the preview again").ConfigureAwait(true);
        export.SelectedOutput!.Path.ShouldBe("meta.ini");

        export.ShowPreview = false;
        await Ui.Until(() => !export.HasOutput, "the preview to close").ConfigureAwait(true);
        export.SelectedOutput.ShouldBeNull();
    });

    private static Task Previewed(ExportViewModel export, string[] paths) =>
        Ui.Until(() => export.Output.Select(o => o.Path).Order(StringComparer.Ordinal).SequenceEqual(paths.Append("meta.ini").Order(StringComparer.Ordinal)), "the preview",
            () => string.Join(" | ", export.Output.Select(o => o.Path)));

    [Fact]
    public Task UsingTheModFolderExportsUnzippedIntoAModOfTheExportsName() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        Plate(game);
        var session = Open(game);
        var export = new ExportViewModel(session, game.Tree.Path("out"), "My Patch") { Zip = true };

        await export.UseModFolder.Execute().ToTask().ConfigureAwait(true);

        export.Folder.ShouldBe(Path.Combine(game.Tree.Path("MO2/mods"), "My Patch"));
        export.Zip.ShouldBeFalse();
    });

    [Fact]
    public Task APluginExportOverTheMasterLimitSaysHowManyPluginsItNeedsAndWritesThemLightByDefault() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var armors = Enumerable.Range(1, 260).Select(i => game.Mod($"Mod{i:D3}").Armors.AddNew($"Armor{i:D3}").FormKey).ToList();
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", armors)]);
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Out");
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        await Ui.Until(() => canExport && export.SplitText is not null, "the plan to say a split is needed").ConfigureAwait(true);
        export.SplitText.ShouldBe(Formats.Format(Formats.ExportNeedsPlugins, 2, 261, PluginLayout.MasterLimit));
        (export.SplitPlugins, export.LightPlugins, export.AskSpread).ShouldBe((true, true, false));
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        export.Problems.ShouldBeEmpty();
        using var first = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        using var second = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out 2.esp"), SkyrimRelease.SkyrimSE);
        foreach (var part in new[] { first, second })
        {
            part.ModHeader.Flags.HasFlag(SkyrimModHeader.HeaderFlag.Small).ShouldBeTrue();
            part.ModHeader.MasterReferences.Count.ShouldBeLessThanOrEqualTo(PluginLayout.MasterLimit);
            part.Armors.ShouldAllBe(a => a.Keywords!.Single().FormKey == game.Keyword("ArmorHeavy"));
        }
        first.Armors.Concat(second.Armors).Select(a => a.FormKey).Order().ShouldBe(armors.Order());
    });

    [Fact]
    public Task AFolderExportIsKeptByTheProjectThroughUndoAndSavingAndTheNextExportStartsFromIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Out")
        {
            Folder = game.Tree.Path("mine"),
            Name = "Mine",
            AsSpriggit = true,
            LightPlugins = false,
        };
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);
        session.Project.LastExport.ShouldBeNull();

        await Ui.Until(() => canExport, "export to be ready").ConfigureAwait(true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);
        session.Undo();
        ProjectFolder.Create(game.Tree.Path("Saved"), session.Project);
        var reopened = SkyrimMo2.Open(game.Write(), ProjectFolder.Load(game.Tree.Path("Saved")).Unwrap().Project);
        var next = new ExportViewModel(reopened, game.Tree.Path("other"), "Other");

        export.Problems.ShouldBeEmpty();
        var kept = new ExportSettings(game.Tree.Path("mine"), "Mine", ExportFormat.Spriggit, Zip: false, Split: true, Light: false, SpreadNew: null);
        session.Project.LastExport.ShouldBe(kept);
        reopened.Project.LastExport.ShouldBe(kept);
        (next.Folder, next.Name, next.AsSpriggit, next.Zip, next.SplitPlugins, next.LightPlugins, next.SpreadNew)
            .ShouldBe((game.Tree.Path("mine"), "Mine", true, false, true, false, null));
    });

    [Fact]
    public Task AZipExportNeedsNoFolderAsksWhereToSaveBesideTheFolderAndKeepsTheLastFolder() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var export = new ExportViewModel(session, game.Tree.Path("exports/Out"), "My Patch") { Zip = true, Folder = "" };
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);
        var picked = game.Tree.Path("elsewhere/Chosen.zip");
        string? suggested = null;
        using var pick = export.PickArchive.RegisterHandler(c =>
        {
            suggested = c.Input;
            c.SetOutput(picked);
        });

        await Ui.Until(() => canExport, "export to be ready with no folder").ConfigureAwait(true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        suggested.ShouldBe("My Patch.zip");
        export.Problems.ShouldBeEmpty();
        export.Result.ShouldBe(Formats.Format(Formats.ExportDoneArchive, picked));
        File.Exists(picked).ShouldBeTrue();
        Directory.EnumerateFileSystemEntries(game.Tree.Path("elsewhere")).Select(Path.GetFileName).ShouldBe(["Chosen.zip"]);
        session.Project.LastExport.ShouldBe(new ExportSettings("", "My Patch", ExportFormat.Plugin, Zip: true, Split: true, Light: true, SpreadNew: null));
    });

    [Fact]
    public Task AZipIsSuggestedBesideTheFolderAndCancellingThePickerWritesAndKeepsNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var export = new ExportViewModel(session, game.Tree.Path("exports/Out"), "My Patch") { Zip = true };
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);
        string? suggested = null;
        using var pick = export.PickArchive.RegisterHandler(c =>
        {
            suggested = c.Input;
            c.SetOutput(null);
        });

        await Ui.Until(() => canExport, "export to be ready").ConfigureAwait(true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        suggested.ShouldBe(game.Tree.Path("exports/My Patch.zip"));
        export.Result.ShouldBeNull();
        Directory.Exists(game.Tree.Path("exports")).ShouldBeFalse();
        session.Project.LastExport.ShouldBeNull();
    });

    private static Armor Plate(SkyrimMo2 game)
    {
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        return plate;
    }

    // the project named Out, which names its plugin
    private static ProjectSession Open(SkyrimMo2 game) => SkyrimMo2.Open(game.Write(), Project.Of([], "Out"));
}
