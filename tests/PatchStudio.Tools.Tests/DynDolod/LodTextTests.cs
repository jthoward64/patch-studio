// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.DynDolod;

public sealed class LodTextTests
{
    [Fact]
    public void EveryKindOfMessageHasItsOwnHelp()
    {
        var helps = Enum.GetValues<LodMessageKind>().Select(k => LodText.Help(k)).ToList();

        helps.ShouldAllBe(h => !string.IsNullOrWhiteSpace(h) && h != Strings.LodMessageOtherHelp);
        helps.Distinct().Count().ShouldBe(helps.Count);
    }

    [Fact]
    public void AKindWithoutAnOwnNameGoesByItsPageTitle()
    {
        var group = LodMessageGroups.Of(["<Warning: Root block is NiNode in meshes\\rock.nif>"]).Single();

        LodText.Of(group).ShouldBe(Punctuation.Labeled(Punctuation.Qualified("Root Block", Strings.LodMessageWarning), 1));
    }
}
