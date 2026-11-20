// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class TraitSectionSearchTests
{
    [Fact]
    public Task SearchingASectionsNameListsItsTraitsUnderThePatcherCategoryAndSection() => Headless.Run(async () =>
    {
        var patcher = new FakePatcher(
            "Straps",
            [new FakeTrait("Opaque", _ => [], category: "Female", section: "Bra"), new FakeTrait("Full", _ => [], category: "Female", section: "Top")]);
        using var panel = await FakeTraitsPanel.Show(patcher).ConfigureAwait(true);
        await Ui.Until(() => !panel.Traits.Empty, "the Traits to show").ConfigureAwait(true);

        panel.Traits.Search = "bra";
        await Ui.Until(() => panel.Traits.Groups.Count > 0, "the search to list the section's Trait").ConfigureAwait(true);

        panel.Traits.Groups.Select(g => (g.Title, string.Join(",", g.Rows.Select(r => r.DisplayName)))).ShouldBe([("Straps: Female: Bra", "Opaque")]);
    });
}
