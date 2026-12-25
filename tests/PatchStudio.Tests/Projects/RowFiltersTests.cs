// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class RowFiltersTests
{
    private static readonly FilterKind Colour = new("colour", ["colour"], () => "Colour", () => "Not Colour", _ => true);
    private static readonly FilterKind Size = new("size", ["size"], () => "Size", () => "Not Size", _ => true);
    private static readonly FilterKind Trim = new("trim", ["trim"], () => "Trim", () => "Not Trim", _ => true, several: true);

    [Fact]
    public void EachValueCountsTheRowsTheSearchAndEveryOtherKindsChipsLeaveWhereAlikeRowsDifferOnlyInTheirSearchedText()
    {
        using var filters = new ShirtFilters();
        var red = new FilterOffer(Colour, "Red", "red");
        var blue = new FilterOffer(Colour, "Blue", "blue");
        var small = new FilterOffer(Size, "Small", "small");
        var large = new FilterOffer(Size, "Large", "large");
        Shirt[] shirts =
        [
            new("plain red", "red", "small"), new("striped red", "red", "small"), new("plain red", "red", "large"),
            new("plain blue", "blue", "small"), new("striped blue", "blue", "large"), new("striped blue", "blue", "large"),
        ];
        filters.Show(shirts, [red, blue, small, large]);
        Func<Shirt, bool> passing = _ => false;
        using var following = filters.Passing.Subscribe(p => passing = p);

        filters.Search = "striped";
        filters.Add(small);

        // colours count the striped small shirts; sizes, their own chip aside, every striped one
        (filters.CountOf(red).Left, filters.CountOf(blue).Left, filters.CountOf(small).Left, filters.CountOf(large).Left).ShouldBe((1, 0, 1, 2));
        shirts.Where(passing).ShouldBe([shirts[1]]);

        filters.Add(blue);

        (filters.CountOf(red).Left, filters.CountOf(blue).Left, filters.CountOf(small).Left, filters.CountOf(large).Left).ShouldBe((1, 0, 0, 2));
        shirts.Where(passing).ShouldBeEmpty();
    }

    [Fact]
    public void AChipNeedingAllItsValuesLeavesTheRowsWithEveryOneAndTheValuesKeepTheirPlaces()
    {
        using var filters = new ShirtFilters();
        var lace = new FilterOffer(Trim, "Lace", "lace");
        var fur = new FilterOffer(Trim, "Fur", "fur");
        var gold = new FilterOffer(Trim, "Gold", "gold");
        Shirt[] shirts = [new("a", "red", "small", "lace", "fur"), new("b", "red", "small", "lace"), new("c", "red", "small", "lace", "gold"), new("d", "red", "small", "fur")];
        filters.Show(shirts, [gold, fur, lace]);
        Func<Shirt, bool> passing = _ => false;
        using var following = filters.Passing.Subscribe(p => passing = p);
        var section = filters.Sections.Single(s => s.Kind == Trim);
        section.IsExpanded = true;
        (section.CanNeedAll, section.NeedsAll).ShouldBe((false, false));

        filters.Set(gold, FacetState.Include);
        filters.Set(lace, FacetState.Include);
        section.NeedsAll = true;

        shirts.Where(passing).ShouldBe([shirts[2]]);
        section.Values.Select(v => (v.Label, v.CountText)).ShouldBe([("Lace", "1"), ("Fur", "0"), ("Gold", "1")]);
        section.NeedsAll = false;
        shirts.Where(passing).ShouldBe([shirts[0], shirts[1], shirts[2]]);
        section.Values.Select(v => (v.Label, v.CountText)).ShouldBe([("Lace", "3"), ("Fur", "2"), ("Gold", "1")]);
    }

    private sealed record Shirt(string Name, string Colour, string Size, params string[] Trims);

    private sealed class ShirtFilters : RowFilters<Shirt>
    {
        protected override IReadOnlyList<FilterKind> Kinds => [Colour, Size, Trim];

        protected override object Alike(Shirt row) => (row.Colour, row.Size, string.Join(' ', row.Trims));

        protected override IEnumerable<object> KeysOf(FilterKind kind, Shirt row) => kind == Trim ? row.Trims : [kind == Colour ? row.Colour : row.Size];

        protected override bool Holds(Shirt row, string search) => row.Name.Contains(search, StringComparison.OrdinalIgnoreCase);
    }
}
