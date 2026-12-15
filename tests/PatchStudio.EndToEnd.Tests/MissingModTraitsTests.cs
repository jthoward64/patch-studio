// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>Traits for mods the load order lacks, offered as the settings ask.</summary>
public sealed class MissingModTraitsTests
{
    [Fact]
    public void ASessionOffersAMissingModsKeywordsOnlyWhenItsOptionsAsk()
    {
        using var game = new SkyrimMo2();
        OutfitFrameworks.Load(game, "ANDD Female");
        var modlist = game.Write();

        var without = SkyrimMo2.Open(modlist, Project.Of([]), SessionOptions.Default);
        var with = SkyrimMo2.Open(modlist, Project.Of([]), SessionOptions.Default with { OffersMissing = true });

        without.Patchers.FindTrait("outfit:EroticArmor").ShouldBeNull();
        with.Patchers.FindTrait("outfit:EroticArmor").ShouldNotBeNull().Trait.Info.Missing.ShouldBe("SexLabAroused.esm");
        with.Patchers.FindTrait("outfit:AND_Bra").ShouldNotBeNull().Trait.Info.Missing.ShouldBeNull();
    }

    [Fact]
    public void APluginExportNamesTheMissingModsItWouldNeedAsMastersAndConfigFilesDoNot()
    {
        using var game = new SkyrimMo2();
        OutfitFrameworks.Load(game, "ANDD Female");
        var top = game.Mod("Armory").Armors.AddNew("Top");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]), SessionOptions.Default with { OffersMissing = true });

        session.Do([new ApplyTrait("outfit:AND_Bra", [top.FormKey])]);
        session.Plan(ExportFormat.Plugin).MissingMasters(session.Modlist).ShouldBeEmpty();
        session.IntoNewLayer("kid");
        session.Do([new ApplyTrait("outfit:EroticArmor", [top.FormKey])]);

        session.Plan(ExportFormat.Plugin).MissingMasters(session.Modlist).ShouldBeEmpty();
        session.Retype([session.Project.ActiveLayer!], EspWriter.Id);
        session.Plan(ExportFormat.Plugin).MissingMasters(session.Modlist).ShouldBe([ModKey.FromFileName("SexLabAroused.esm")]);
    }
}
