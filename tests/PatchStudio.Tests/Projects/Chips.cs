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

    /// <returns>The value on offer, the Filters flyout opened with the section its kind shows in open, so a kind costly to read is read.</returns>
    public static FilterOffer? Offer(RecordListViewModel records, FilterKind kind, string name)
    {
        records.FiltersOpen = true;
        var shownIn = kind == FilterKinds.Trait ? FilterKinds.Traits : kind;
        foreach (var section in records.Filters.Sections.Where(s => s.Kind == shownIn && s.Pending))
        {
            section.IsExpanded = true;
        }
        return records.Filters.Offers.FirstOrDefault(o => o.Kind == kind && o.Name == name);
    }

    /// <summary>Waits for the list to show just these names, in any order.</summary>
    public static Task Shows(ProjectViewModel project, string what, params string[] names) =>
        Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(names.Order()), what, () => string.Join(", ", ProjectSetup.Listed(project)));
}
