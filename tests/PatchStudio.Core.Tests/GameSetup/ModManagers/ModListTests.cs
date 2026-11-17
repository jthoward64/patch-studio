// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup.ModManagers;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup.ModManagers;

public sealed class ModListTests
{
    [Fact]
    public void ReversesToLowestPriorityFirst() =>
        ModList.Parse(["+High", "-Middle", "*Low"]).ShouldBe(
        [
            new ModListEntry("Low", true),
            new ModListEntry("Middle", false),
            new ModListEntry("High", true),
        ]);

    [Fact]
    public void BareNameIsEnabled() =>
        ModList.Parse(["Plain"]).ShouldHaveSingleItem().ShouldBe(new ModListEntry("Plain", true));

    [Fact]
    public void SkipsCommentsBlanksAndSeparators() =>
        ModList.Parse(["# header", "", "-CORE_separator", "+Mod"]).ShouldHaveSingleItem().Name.ShouldBe("Mod");

    [Fact]
    public void FirstOccurrenceWins() =>
        ModList.Parse(["-Mod", "+Mod"]).ShouldHaveSingleItem().Enabled.ShouldBeFalse();

    [Fact]
    public void SkipsOverwriteEntry() =>
        ModList.Parse(["+Overwrite", "+Mod"]).ShouldHaveSingleItem().Name.ShouldBe("Mod");

    [Fact]
    public void CaseVariantKeepsFirstPriorityAndLastState() =>
        ModList.Parse(["+Foo", "+Bar", "-foo"]).ShouldBe([new ModListEntry("Bar", true), new ModListEntry("Foo", false)]);
}
