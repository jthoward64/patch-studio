// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Import;
using Shouldly;

namespace PatchStudio.Core.Tests.Import;

public sealed class RuleFilePlacingTests
{
    private static readonly RuleFilePlaces SkyPatcher = new(["SKSE/Plugins/SkyPatcher"], ["SKSE/Plugins/SkyPatcher/armor"]);

    private static readonly RuleFilePlaces Kid = new([], [], name => name.Contains("_KID", StringComparison.Ordinal) ? name : null);

    [Theory]
    [InlineData("/home/me/Export/SKSE/Plugins/SkyPatcher/armor/AND Female/1FS.esp.ini", "SKSE/Plugins/SkyPatcher/armor/AND Female/1FS.esp.ini")]
    [InlineData("/home/me/skse/plugins/skypatcher/armor/x.ini", "skse/plugins/skypatcher/armor/x.ini")]
    [InlineData(@"C:\Mods\Old\SKSE\Plugins\SkyPatcher\Copy\SKSE\Plugins\SkyPatcher\armor\x.ini", "SKSE/Plugins/SkyPatcher/armor/x.ini")]
    [InlineData("/home/me/SKSE/Plugins/x.ini", null)]
    [InlineData("/home/me/x.ini", null)]
    public void AFileKeepsItsPathFromTheLastRootItHolds(string file, string? placed) => RuleFilePlacing.Place(file, SkyPatcher).ShouldBe(placed);

    [Fact]
    public void AFileUnderNoRootGoesWhereItsNameSaysOrNowhere()
    {
        RuleFilePlacing.Place("/home/me/Downloads/Armor_KID.ini", Kid).ShouldBe("Armor_KID.ini");
        RuleFilePlacing.Place("/home/me/Downloads/armor.ini", Kid).ShouldBeNull();
    }
}
