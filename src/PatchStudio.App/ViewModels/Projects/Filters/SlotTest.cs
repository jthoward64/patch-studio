// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Biped slots a row uses: any of them, or none outside them.</summary>
/// <param name="slots">The slots.</param>
/// <param name="only">Whether the row may use no slot outside them, and uses one.</param>
internal sealed class SlotTest(IReadOnlySet<int> slots, bool only) : IRowTest
{
    public IReadOnlySet<int> Slots => slots;

    public bool Ready(FilterScope scope) => true;

    public Task<Func<RecordRowViewModel, bool?>> Prepare(FilterScope scope, CancellationToken cancel) =>
        Task.FromResult<Func<RecordRowViewModel, bool?>>(only
            ? row => row.BipedSlots is { Count: > 0 } used && used.IsSubsetOf(slots)
            : row => row.BipedSlots is { } used && used.Overlaps(slots));

    /// <returns>The rows using no slot outside every one of the tests' slots; a saved value not on offer adds none.</returns>
    public static IRowTest Within(IReadOnlyList<IRowTest> tests) => new SlotTest(tests.OfType<SlotTest>().SelectMany(t => t.Slots).ToHashSet(), only: true);
}
