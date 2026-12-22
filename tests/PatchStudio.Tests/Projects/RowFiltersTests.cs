// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class RowFiltersTests
{
    private static readonly FilterKind Colour = new("colour", ["colour"], () => "Colour", () => "Not Colour", _ => true);
    private static readonly FilterKind Size = new("size", ["size"], () => "Size", () => "Not Size", _ => true);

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
        (filters.CountOf(red), filters.CountOf(blue), filters.CountOf(small), filters.CountOf(large)).ShouldBe((1, 0, 1, 2));
        shirts.Where(passing).ShouldBe([shirts[1]]);

        filters.Add(blue);

        (filters.CountOf(red), filters.CountOf(blue), filters.CountOf(small), filters.CountOf(large)).ShouldBe((1, 0, 0, 2));
        shirts.Where(passing).ShouldBeEmpty();
    }

    private sealed record Shirt(string Name, string Colour, string Size);

    private sealed class ShirtFilters : RowFilters<Shirt>
    {
        protected override IReadOnlyList<FilterKind> Kinds => [Colour, Size];

        protected override object Alike(Shirt row) => (row.Colour, row.Size);

        protected override IEnumerable<object> KeysOf(FilterKind kind, Shirt row) => [kind == Colour ? row.Colour : row.Size];

        protected override bool Holds(Shirt row, string search) => row.Name.Contains(search, StringComparison.OrdinalIgnoreCase);
    }
}
