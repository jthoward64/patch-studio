// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Import;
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

        var skyPatcher = new RuleImportViewModel(project.Session!, "SkyPatcher", project.Session!.RuleFiles("skypatcher"), step => project.Act.Execute(step).ToTask());
        var kid = new RuleImportViewModel(project.Session!, "Keyword Item Distributor (KID)", project.Session!.RuleFiles("kid"), step => project.Act.Execute(step).ToTask());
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

        using var import = new RuleImportViewModel(project.Session, "SkyPatcher", [vendor, broken], step => project.Act.Execute(step).ToTask());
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

        var import = new RuleImportViewModel(project.Session, "SkyPatcher", [first, second], step => project.Act.Execute(step).ToTask());
        await counting.Task.ConfigureAwait(true);
        import.Dispose();
        closed.Set();
        await import.Counted.ConfigureAwait(true);

        later.ShouldBe(0);
        import.Files.Select(f => f.Edits).ShouldBe(["", ""]);
    });
}
