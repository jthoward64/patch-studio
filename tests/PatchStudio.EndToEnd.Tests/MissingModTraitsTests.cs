// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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

        var without = SkyrimMo2.Open(modlist, new Project(modlist.Id, []), SessionOptions.Default);
        var with = SkyrimMo2.Open(modlist, new Project(modlist.Id, []), SessionOptions.Default with { OffersMissing = true });

        without.Patchers.FindTrait("outfit:EroticArmor").ShouldBeNull();
        with.Patchers.FindTrait("outfit:EroticArmor").ShouldNotBeNull().Trait.Info.Missing.ShouldBe("SexLabAroused.esm");
        with.Patchers.FindTrait("outfit:AND_Bra").ShouldNotBeNull().Trait.Info.Missing.ShouldBeNull();
    }
}
