// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.Tests.Projects;

/// <summary>Adds record list filter chips as the user does, from the values on offer.</summary>
internal static class Chips
{
    /// <summary>Adds a chip of its own for the value once it is offered, turning it around when asked.</summary>
    public static async Task<FilterChip> Add(RecordListViewModel records, FilterKind kind, string name, bool negated = false)
    {
        var offer = await Offered(records, kind, name).ConfigureAwait(true);
        var chip = records.Filters.Add(offer);
        if (negated)
        {
            await chip.Flip.Execute().ToTask().ConfigureAwait(true);
        }
        return chip;
    }

    /// <summary>Has the chip take another value of its kind once it is offered.</summary>
    public static async Task Or(RecordListViewModel records, FilterChip chip, string name) => chip.Include(await Offered(records, chip.Kind, name).ConfigureAwait(true));

    /// <returns>The value, once it is offered.</returns>
    public static async Task<FilterOffer> Offered(RecordListViewModel records, FilterKind kind, string name)
    {
        records.FiltersOpen = true;
        await Ui.Until(() => Offer(records, kind, name) is not null, $"{kind.Name} {name} to be offered", () => string.Join(", ", records.Filters.Offers.Select(o => o.Text))).ConfigureAwait(true);
        return Offer(records, kind, name)!;
    }

    /// <returns>The value on offer, the Filters flyout opened at its kind while that waits to be read.</returns>
    public static FilterOffer? Offer(RecordListViewModel records, FilterKind kind, string name)
    {
        records.FiltersOpen = true;
        var shownIn = kind == FilterKinds.Trait ? FilterKinds.Traits : kind;
        if (records.Filters.Flyout.Sections.Any(s => s.Kind == shownIn && s.Pending))
        {
            Choose(records.Filters, shownIn);
        }
        return records.Filters.Offers.FirstOrDefault(o => o.Kind == kind && o.Name == name);
    }

    /// <summary>Shows the kind's values in the Filters flyout, as clicking it at the left does.</summary>
    /// <returns>Its first section.</returns>
    public static FacetSection Choose(ChipFilters filters, FilterKind kind)
    {
        var entry = filters.Flyout.Entries.Single(e => e.Kinds.Contains(kind));
        filters.Flyout.Selected = entry;
        if (entry.OneAtATime)
        {
            entry.ShowsSecond = entry.Kinds[1] == kind;
        }
        return Section(filters, kind);
    }

    /// <returns>The kind's first section.</returns>
    public static FacetSection Section(ChipFilters filters, FilterKind kind) => filters.Flyout.Sections.First(s => s.Kind == kind);

    /// <summary>Waits for the list to show just these names, in any order.</summary>
    public static Task Shows(ProjectViewModel project, string what, params string[] names) =>
        Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(names.Order()), what, () => string.Join(", ", ProjectSetup.Listed(project)));
}
