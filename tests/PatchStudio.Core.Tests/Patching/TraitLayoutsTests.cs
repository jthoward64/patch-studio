// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Layout;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class TraitLayoutsTests
{
    [Fact]
    public void ByCategoryGroupsTraitsIntoCheckboxesInTheOrderCategoriesAppear()
    {
        var layout = TraitLayouts.ByCategory([Trait("a", "One"), Trait("b", "Two"), Trait("c", "One"), Trait("d", null)]);

        layout.ShouldBeOfType<TraitSection>().Children.Cast<TraitCheckboxes>().Select(c => (c.Name, string.Join(",", c.Traits)))
            .ShouldBe([("One", "a,c"), ("Two", "b"), (null, "d")]);
    }

    [Fact]
    public void TraitsListsEveryTraitUnderANodeBothSlotsAndTogglesIncluded()
    {
        var layout = new TraitChoice("Tag",
        [
            new TraitBranch("A", new TraitSection(null, [new TraitCheckboxes(null, ["c"]), new TraitRadios(null, ["r"])])),
            new TraitBranch("B", new TraitSelect(null, ["g"], Refinement: new TraitPair(new TraitSelect(null, ["p", "q"]), new TraitSelect(null, ["p#2"]), [new SlotOption("p", "p#2")]), Toggles: ["t"])),
        ]);

        TraitLayouts.Traits(layout).ShouldBe(["c", "r", "g", "t", "p", "q", "p#2"]);
    }

    [Fact]
    public void ASelectListsATraitInSeveralOfItsSectionsOnce()
    {
        var select = new TraitSelect("Tag", [new TraitOptions("One", ["a", "b"]), new TraitOptions("Two", ["b", "c"])]);

        select.Traits.ShouldBe(["a", "b", "c"]);
        new TraitSelect("Tag", ["a"]).Sections.ShouldHaveSingleItem().Name.ShouldBeNull();
    }

    [Fact]
    public void ASidecarPicksOnlyWhatItPicksForEveryRecord()
    {
        var iron = FakeRecords.Armor("SidecarIron", "Iron");
        var steel = FakeRecords.Armor("SidecarSteel", "Steel");
        var byName = new TraitSidecar("Guess", null, r => r.Name == "Iron" ? "metal" : r.Name == "Steel" ? "metal" : "cloth");
        var throws = new TraitSidecar("Guess", null, _ => throw new InvalidOperationException());

        TraitSidecars.Pick(byName, [iron, steel]).ShouldBe("metal");
        TraitSidecars.Pick(byName, [iron, FakeRecords.Armor("SidecarRobe", "Robe")]).ShouldBeNull();
        TraitSidecars.Pick(throws, [iron]).ShouldBeNull();
    }

    private static FakeTrait Trait(string name, string? category) => new(name, _ => [], category: category);
}
