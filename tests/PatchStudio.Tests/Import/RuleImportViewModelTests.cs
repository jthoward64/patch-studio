// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Import;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Shouldly;

namespace PatchStudio.Tests.Import;

public sealed class RuleImportViewModelTests
{
    /// <summary>A modlist with a SkyPatcher file in one mod and a KID file with a chance roll in another.</summary>
    internal static SkyrimMo2 Game()
    {
        var game = new SkyrimMo2("ArmorLight", "VendorItemArmor");
        var light = game.Keyword("ArmorLight");
        var leather = game.Mod("Armory").Armors.AddNew("Leather");
        leather.Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini",
            $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{game.Keyword("VendorItemArmor").ID:X}\n");
        game.Files("Chances", "Chance_KID.ini", $"Keyword = VendorItemArmor|Armor|0x{light.ID:X}~Skyrim.esm|NONE|50\n");
        return game;
    }

    [Fact]
    public Task TickedFilesAreTakenInAsOneUndoStepAndAFileTheProjectCannotTakeSaysWhy() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);

        var skyPatcher = new RuleImportViewModel(project.Session!, Patcher(project.Session!, "skypatcher"), project.Session!.RuleFiles("skypatcher"), step => project.Act.Execute(step).ToTask());
        var kid = new RuleImportViewModel(project.Session!, Patcher(project.Session!, "kid"), project.Session!.RuleFiles("kid"), step => project.Act.Execute(step).ToTask());
        await skyPatcher.Counted.ConfigureAwait(true);
        await Ui.Until(() => skyPatcher.Files.All(f => f.Edits.Length > 0), "the Edits to be counted").ConfigureAwait(true);

        var vendor = skyPatcher.Files.ShouldHaveSingleItem();
        (vendor.Mod, vendor.Lines, vendor.Edits, vendor.CanPick).ShouldBe(("Tweaks", 1, "1", true));
        var chance = kid.Files.ShouldHaveSingleItem();
        chance.CanPick.ShouldBeFalse();
        chance.Note.ShouldContain("chance", Case.Sensitive);
        chance.Picked = true;
        chance.Picked.ShouldBeFalse();
        var canImport = true;
        using var watching = skyPatcher.Import.CanExecute.Subscribe(c => canImport = c);
        canImport.ShouldBeFalse();

        vendor.Picked = true;
        canImport.ShouldBeTrue();
        await skyPatcher.Import.Execute().ToTask().ConfigureAwait(true);

        skyPatcher.Result.ShouldBe(Formats.Format(Formats.RuleImportDone, 1, 1));
        project.Session!.Replay.Edits.ShouldHaveSingleItem().Origin.ShouldBeOfType<ProjectOrigin>().Rule.Source!.Path.ShouldEndWith("vendor.ini");
        project.Session.RuleFiles().ShouldNotContain(f => f.Path == vendor.Path);
        project.CanUndo.ShouldBeTrue();
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        project.Session.Replay.Edits.ShouldBeEmpty();
    });

    [Fact]
    public Task AFileWhoseEditsCannotBeCountedIsLeftBlankAndTheFilesAfterItAreStillCounted() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);
        var vendor = project.Session!.RuleFiles("skypatcher").ShouldHaveSingleItem();
        var broken = vendor with { Mod = "Broken", Rules = new WatchedRules(vendor.Rules, () => throw new InvalidOperationException("the rules cannot be read")) };

        using var import = new RuleImportViewModel(project.Session, Patcher(project.Session, "skypatcher"), [vendor, broken], step => project.Act.Execute(step).ToTask());
        await import.Counted.ConfigureAwait(true);
        await Ui.Until(() => import.Files[1].Edits.Length > 0, "the file after the broken one to be counted").ConfigureAwait(true);

        import.Files.Select(f => (f.Mod, f.Edits)).ShouldBe([("Broken", ""), ("Tweaks", "1")]);
    });

    [Fact]
    public Task ClosingTheDialogStopsCountingTheFilesNotYetCounted() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);
        var vendor = project.Session!.RuleFiles("skypatcher").ShouldHaveSingleItem();
        var counting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var closed = new ManualResetEventSlim();
        var later = 0;
        var first = vendor with
        {
            Mod = "First",
            Rules = new WatchedRules(vendor.Rules, () =>
            {
                counting.SetResult();
                closed.Wait(TimeSpan.FromSeconds(20)).ShouldBeTrue();
            }),
        };
        var second = vendor with { Mod = "Second", Rules = new WatchedRules(vendor.Rules, () => Interlocked.Increment(ref later)) };

        var import = new RuleImportViewModel(project.Session, Patcher(project.Session, "skypatcher"), [first, second], step => project.Act.Execute(step).ToTask());
        await counting.Task.ConfigureAwait(true);
        import.Dispose();
        closed.Set();
        await import.Counted.ConfigureAwait(true);

        later.ShouldBe(0);
        import.Files.Select(f => f.Edits).ShouldBe(["", ""]);
    });

    [Fact]
    public Task PickedFilesGoWhereTheirPathOrTheFolderChosenForThemSaysAndAreTakenInWithTheRulesTheyMakeInThisLoadOrder() => Headless.Run(async () =>
    {
        using var game = Game();
        var (light, vendor) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"));
        var placed = game.Tree.File("Downloads/Patch/SKSE/Plugins/SkyPatcher/armor/AND Female/Missing.esp.ini",
            $"filterByArmors=Missing.esp|800:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\nfilterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\n");
        var bare = game.Tree.File("Downloads/loose/extra.ini", $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\n");
        var notes = game.Tree.File("Downloads/loose/notes.txt", "not rules\n");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);
        using var import = new RuleImportViewModel(project.Session!, Patcher(project.Session!, "skypatcher"), project.Session!.RuleFiles("skypatcher"), step => project.Act.Execute(step).ToTask());
        RuleFoldersViewModel? asked = null;
        import.PickFiles.RegisterHandler(context => context.SetOutput([placed, bare, notes]));
        import.ChooseFolders.RegisterHandler(context =>
        {
            asked = context.Input;
            context.Input.All = context.Input.Folders.Single(f => f.Name == "armor");
            context.SetOutput(context.Input.Choose.Execute().Wait());
        });

        import.CanAddFiles.ShouldBeTrue();
        await import.AddFiles.Execute().ToTask().ConfigureAwait(true);

        asked.ShouldNotBeNull().Files.Select(f => f.Name).ShouldBe(["extra.ini", "notes.txt"]);
        asked.Files.ShouldAllBe(f => f.Folder!.Path == "SKSE/Plugins/SkyPatcher/armor");
        import.Files.Select(f => (f.Mod, f.Path, f.Lines, f.CanPick)).ShouldBe(
        [
            ("AND Female", "SKSE/Plugins/SkyPatcher/armor/AND Female/Missing.esp.ini", 1, true),
            ("loose", "SKSE/Plugins/SkyPatcher/armor/extra.ini", 1, true),
            ("loose", "SKSE/Plugins/SkyPatcher/armor/notes.txt", 0, false),
            ("Tweaks", "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini", 1, true),
        ]);
        import.Files[2].Note.ShouldBe(Formats.Format(Formats.RuleImportReadsNothing, "SkyPatcher"));
        await Ui.Until(() => import.Files.Take(2).All(f => f.Edits == "1"), "the picked files' Edits to be counted").ConfigureAwait(true);

        // added files come ticked, those that cannot be taken in and the installed ones not
        import.Files.Select(f => f.Picked).ShouldBe([true, true, false, false]);
        import.AllPicked.ShouldBeNull();
        await import.Import.Execute().ToTask().ConfigureAwait(true);

        import.Result.ShouldBe(Formats.Format(Formats.ImportUnmatched, Formats.Format(Formats.RuleImportDone, 2, 2), 1));
        project.Project.Actions.OfType<AddRule>().Select(a => a.Rule.Source!.Path)
            .ShouldBe(["SKSE/Plugins/SkyPatcher/armor/AND Female/Missing.esp.ini", "SKSE/Plugins/SkyPatcher/armor/extra.ini"], ignoreOrder: true);
    });

    [Fact]
    public Task APickedFileAFrameworkWithoutFoldersCannotPlaceByNameSaysSoWithoutAskingForAFolder() => Headless.Run(async () =>
    {
        using var game = Game();
        var named = game.Tree.File("Downloads/Bar_KID.ini", $"Keyword = VendorItemArmor|Armor|0x{game.Keyword("ArmorLight").ID:X}~Skyrim.esm\n");
        var unnamed = game.Tree.File("Downloads/foo.ini", "Keyword = VendorItemArmor|Armor\n");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);
        using var import = new RuleImportViewModel(project.Session!, Patcher(project.Session!, "kid"), [], step => project.Act.Execute(step).ToTask());
        import.PickFiles.RegisterHandler(context => context.SetOutput([named, unnamed]));
        import.ChooseFolders.RegisterHandler(_ => throw new InvalidOperationException("KID reads no folder to choose"));

        await import.AddFiles.Execute().ToTask().ConfigureAwait(true);

        import.Files.Select(f => (f.Path, f.Lines, f.CanPick, f.Note)).ShouldBe(
        [
            ("Bar_KID.ini", 1, true, ""),
            ("foo.ini", 0, false, Formats.Format(Formats.RuleImportUnplaced, "Keyword Item Distributor (KID)")),
        ]);
    });

    [Fact]
    public Task TheHeaderBoxTicksEveryFileAndTickingOneSelectedFileTicksTheRestOfTheSelection() => Headless.Run(async () =>
    {
        using var game = Game();
        var rule = $"filterByKeywords=Skyrim.esm|{game.Keyword("ArmorLight").ID:X}:keywordsToAdd=Skyrim.esm|{game.Keyword("VendorItemArmor").ID:X}\n";
        game.Files("MoreA", "SKSE/Plugins/SkyPatcher/armor/MoreA/a.ini", rule);
        game.Files("MoreB", "SKSE/Plugins/SkyPatcher/armor/MoreB/b.ini", rule);
        var notes = game.Tree.File("Downloads/loose/SKSE/Plugins/SkyPatcher/armor/notes.txt", "not rules\n");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);
        using var import = new RuleImportViewModel(project.Session!, Patcher(project.Session!, "skypatcher"), project.Session!.RuleFiles("skypatcher"), step => project.Act.Execute(step).ToTask());
        import.PickFiles.RegisterHandler(context => context.SetOutput([notes]));
        await import.AddFiles.Execute().ToTask().ConfigureAwait(true);
        var window = new PatchStudio.Views.Import.RuleImportWindow { ViewModel = import };
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var header = window.GetVisualDescendants().OfType<Avalonia.Controls.CheckBox>().Single(c => c.DataContext is not RuleFileRowViewModel);
        var grid = window.GetVisualDescendants().OfType<Avalonia.Controls.DataGrid>().Single();
        bool[] Ticks() => [.. import.Files.Select(f => f.Picked)];

        import.Files.Select(f => (f.Mod, f.CanPick)).ShouldBe([("armor", false), ("MoreA", true), ("MoreB", true), ("Tweaks", true)]);
        (import.AllPicked, header.IsChecked).ShouldBe((false, false));
        import.Files[1].Picked = true;
        (import.AllPicked, header.IsChecked).ShouldBe((null, null));

        header.IsChecked = true;
        Ticks().ShouldBe([false, true, true, true]);
        import.AllPicked.ShouldBe(true);
        header.IsChecked = false;
        Ticks().ShouldBe([false, false, false, false]);

        grid.SelectedItems.Add(import.Files[1]);
        grid.SelectedItems.Add(import.Files[3]);
        import.Selection.ShouldBe([import.Files[1], import.Files[3]], ignoreOrder: true);
        import.Files[3].Picked = true;
        Ticks().ShouldBe([false, true, false, true]);
        import.Files[1].Picked = false;
        Ticks().ShouldBe([false, false, false, false]);

        grid.Focus();
        window.KeyPress(Avalonia.Input.Key.Space, Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PhysicalKey.Space, " ");
        Ticks().ShouldBe([false, true, false, true]);
        window.Close();
    });

    private static Contract.PatcherManifest Patcher(ProjectSession session, string id) => session.Patchers.Sessions.Single(s => s.Patcher.Id == id).Patcher;
}
