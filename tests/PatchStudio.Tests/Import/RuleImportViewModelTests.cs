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
}
