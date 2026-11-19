// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class RulePicksTests
{
    [Fact]
    public void ChipsTakeTheFirstLabelOfTheirItemAndTheSearchListsWhatIsLeftInOrder()
    {
        var picks = new RulePicks<int>("Slots", [(32, "32 Body"), (30, "30 Head"), (32, "32 Again"), (37, "37 Feet")], [37, 99]);

        picks.Pick(32);
        picks.Pick(32);

        picks.Chosen.ShouldBe([37, 99, 32]);
        picks.Chips.Chips.Select(c => (c.Slot, c.Label)).ShouldBe([(37, "37 Feet"), (99, "99"), (32, "32 Body")]);
        picks.Chips.Choices.Select(c => (c.Slot, c.Label)).ShouldBe([(30, "30 Head")]);
    }
}
