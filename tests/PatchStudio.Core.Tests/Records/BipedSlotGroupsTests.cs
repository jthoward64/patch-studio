// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class BipedSlotGroupsTests
{
    [Theory]
    [InlineData(GameRelease.SkyrimSE)]
    [InlineData(GameRelease.Fallout4)]
    public void GroupsHoldOnlyRealSlotsAndTheLimbsAreTheArmsAndLegs(GameRelease release)
    {
        var groups = BipedSlotGroups.For(release).ToDictionary(g => g.Kind);

        groups.Values.ShouldAllBe(g => g.Slots.Count > 0 && g.Slots.All(BipedSlots.All.Contains));
        groups[SlotGroupKind.Limbs].Slots.ShouldBe(groups[SlotGroupKind.Arms].Slots.Union(groups[SlotGroupKind.Legs].Slots), ignoreOrder: true);
        groups[SlotGroupKind.Arms].Slots.ShouldNotContain(s => groups[SlotGroupKind.Legs].Slots.Contains(s));
    }
}
