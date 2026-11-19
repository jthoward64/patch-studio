// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class SlotNamesTests
{
    [Theory]
    [InlineData(GameRelease.SkyrimSE, 32, "Body")]
    [InlineData(GameRelease.Fallout4, 32, "Head")]
    public void NamesEverySlotOfEachGameInWords(GameRelease release, int slot, string name)
    {
        var names = SlotNames.For(release);

        names.Keys.ShouldBe(BipedSlots.All);
        names.Values.ShouldAllBe(n => n.Any(char.IsLetter));
        names[slot].ShouldBe(name);
    }

    [Fact]
    public void NamesEveryGroup() =>
        Enum.GetValues<SlotGroupKind>().Select(SlotNames.Group).ShouldBe(["Head", "Torso", "Arms", "Legs", "Limbs", "Pelvis", "Accessories"]);
}
