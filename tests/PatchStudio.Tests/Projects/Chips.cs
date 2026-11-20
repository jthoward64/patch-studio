// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.Tests.Projects;

/// <summary>Adds record list filter chips as the user does, from the values on offer.</summary>
internal static class Chips
{
    /// <summary>Picks the value from Add Filter once it is offered, turning the new chip around when asked.</summary>
    public static async Task<FilterChip> Add(RecordListViewModel records, FilterKind kind, string name, bool negated = false)
    {
        await Ui.Until(() => Offer(records, kind, name) is not null, $"{kind.Name} {name} to be offered", () => string.Join(", ", records.Filters.Offers.Select(o => o.Text))).ConfigureAwait(true);
        records.Filters.Adding = Offer(records, kind, name);
        var chip = records.Filters.Chips[^1];
        if (negated)
        {
            await chip.Flip.Execute().ToTask().ConfigureAwait(true);
        }
        return chip;
    }

    /// <summary>Picks another value from the chip's own list once it is offered.</summary>
    public static async Task Or(FilterChip chip, string name)
    {
        await Ui.Until(() => chip.Choices.Any(o => o.Name == name), $"{name} to be offered on {chip.Text}", () => string.Join(", ", chip.Choices.Select(o => o.Name))).ConfigureAwait(true);
        chip.Adding = chip.Choices.First(o => o.Name == name);
    }

    public static FilterOffer? Offer(RecordListViewModel records, FilterKind kind, string name) => records.Filters.Offers.FirstOrDefault(o => o.Kind == kind && o.Name == name);

    /// <summary>Waits for the list to show just these names, in any order.</summary>
    public static Task Shows(ProjectViewModel project, string what, params string[] names) =>
        Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(names.Order()), what, () => string.Join(", ", ProjectSetup.Listed(project)));
}
