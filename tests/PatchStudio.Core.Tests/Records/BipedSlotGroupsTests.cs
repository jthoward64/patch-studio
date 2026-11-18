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
    public void GroupsHoldOnlyNamedSlotsAndTheLimbsAreTheArmsAndLegs(GameRelease release)
    {
        var groups = BipedSlotGroups.For(release).ToDictionary(g => g.Name);
        var named = BipedSlotNames.For(release);

        groups.Values.ShouldAllBe(g => g.Slots.Count > 0 && g.Slots.All(named.ContainsKey));
        groups["Limbs"].Slots.ShouldBe(groups["Arms"].Slots.Union(groups["Legs"].Slots), ignoreOrder: true);
        groups["Arms"].Slots.ShouldNotContain(s => groups["Legs"].Slots.Contains(s));
    }
}
