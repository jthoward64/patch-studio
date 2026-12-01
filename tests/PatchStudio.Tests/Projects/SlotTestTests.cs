// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>A Uses Only chip's slots taken together, a saved value not on offer among them.</summary>
public sealed class SlotTestTests
{
    [Fact]
    public void ASavedSlotNotOnOfferAddsNoSlotToTheOnesTakenTogether()
    {
        var placeholder = FilterOffer.Placeholder(FilterKinds.UsesOnly, new SavedValue("99", "Nowhere"), missing: false).Test;

        FilterKinds.UsesOnly.Together([new SlotTest(new HashSet<int> { 32 }, only: true), placeholder]).ShouldBeOfType<SlotTest>().Slots.ShouldBe([32]);
        FilterKinds.UsesOnly.Together([placeholder]).ShouldBeOfType<SlotTest>().Slots.ShouldBeEmpty();
    }
}
