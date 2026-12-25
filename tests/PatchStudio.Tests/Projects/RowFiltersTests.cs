// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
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
        var section = Chips.Choose(filters, Trim);
        (section.CanNeedAll, section.NeedsAll).ShouldBe((false, false));

        filters.Set(gold, FacetState.Include);
        filters.Set(lace, FacetState.Include);
        section.NeedsAll = true;

        shirts.Where(passing).ShouldBe([shirts[2]]);
        section.Values.Select(v => (v.Label, v.CountText)).ShouldBe([("Lace", "1"), ("Fur", "0"), ("Gold", "1")]);
        section.OffersAll.ShouldBeTrue();
        filters.Flyout.Search = "l";
        (section.OffersAll, section.Titled).ShouldBe((false, true));
        filters.Flyout.Search = "";
        section.NeedsAll = false;
        shirts.Where(passing).ShouldBe([shirts[0], shirts[1], shirts[2]]);
        section.Values.Select(v => (v.Label, v.CountText)).ShouldBe([("Lace", "3"), ("Fur", "2"), ("Gold", "1")]);
    }

    [Fact]
    public void ChoosingAValueOfOneKindLeavesEveryOtherKindsShownWhereTheyWereUntilTheyAreShownAnew()
    {
        using var filters = new ShirtFilters();
        var (red, blue) = (new FilterOffer(Colour, "Red", "red"), new FilterOffer(Colour, "Blue", "blue"));
        var (small, large) = (new FilterOffer(Size, "Small", "small"), new FilterOffer(Size, "Large", "large"));
        filters.Show(
            [new("a", "red", "small"), new("b", "red", "small"), new("c", "red", "small"), new("d", "blue", "large"), new("e", "blue", "large")],
            [blue, large, red, small]);
        var flyout = filters.Flyout;
        IEnumerable<(string, string?)> Shown() => flyout.Rows.OfType<FacetValue>().Select(v => (v.Label, v.CountText));
        flyout.Search = "e";
        Shown().ShouldBe([("Red", "3"), ("Blue", "2"), ("Large", "2")]);
        flyout.Rows.OfType<FacetSection>().Select(s => s.Title).ShouldBe(["Colour", "Size"]);
        var rows = flyout.Rows;

        filters.Set(large, FacetState.Include);

        Shown().ShouldBe([("Red", "0"), ("Blue", "2"), ("Large", "2")]);
        flyout.Rows.ShouldBeSameAs(rows);
        flyout.Rows.OfType<FacetValue>().Select(v => (v.IsEmpty, v.IsIncluded)).ShouldBe([(true, false), (false, false), (false, true)]);

        // choosing a kind ends the search and shows what the rows left hold, the most first
        flyout.Selected.ShouldBeNull();
        flyout.Selected = flyout.Entries[0];
        (flyout.Search, flyout.Selected).ShouldBe(("", flyout.Entries[0]));
        Shown().ShouldBe([("Blue", "2")]);
        flyout.Entries.Select(e => (e.Title, e.ActiveText, e.IsEmpty)).ShouldBe([("Colour", null, false), ("Size", "1", false), ("Trim", null, true)]);

        flyout.Selected = flyout.Entries[2];
        (flyout.NoneText, Shown().Any()).ShouldBe((Strings.FacetNone, false));
        flyout.Search = "zzz";
        flyout.NoneText.ShouldBe(Formats.Format(Formats.ChipTypedNone, "zzz"));
    }

    [Fact]
    public void AValueIsIncludedOrExcludedByItsOwnButtonsAndItsNameTakesEitherOff()
    {
        using var filters = new ShirtFilters();
        filters.Show([new("a", "red", "small"), new("b", "blue", "small")], [new FilterOffer(Colour, "Red", "red"), new FilterOffer(Colour, "Blue", "blue")]);
        var red = filters.Flyout.Rows.OfType<FacetValue>().Single(v => v.Label == "Red");
        static void Click(System.Windows.Input.ICommand button) => button.Execute(null);

        Click(red.Exclude);
        (red.State, filters.Chips.Single().IsNegated).ShouldBe((FacetState.Exclude, true));
        Click(red.Include);
        (red.State, filters.Chips.Single().IsNegated).ShouldBe((FacetState.Include, false));
        Click(red.Include);
        (red.State, filters.HasChips).ShouldBe((FacetState.Off, false));
        Click(red.Exclude);
        Click(red.Toggle);
        (red.State, filters.HasChips).ShouldBe((FacetState.Off, false));
        Click(red.Toggle);
        red.State.ShouldBe(FacetState.Include);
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
