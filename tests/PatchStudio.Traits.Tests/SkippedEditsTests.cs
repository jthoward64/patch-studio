// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>What was set by hand is flagged with the records its change was left out on.</summary>
public sealed class SkippedEditsTests
{
    private static readonly ModKey Plugin = ModKey.FromFileName("Armory.esp");

    [Fact]
    public Task TheChangedFieldNamesTheRecordsItWasLeftOutOnUntilTheSelectionMoves() => Headless.Run(async () =>
    {
        using var record = Fields(2);
        var weight = record.Numbers.Single(n => n.Label == Strings.EditWeight);

        weight.Text = "3";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);

        weight.Skipped.ShouldBe(Formats.Format(Formats.EditSkippedOn, "Armor 0, Armor 1"));
        record.Message.ShouldBe(Formats.Format(Formats.EditSkipped, 2));
        Flagged(record).ShouldBe([weight]);
        await record.Slots.Change.Execute(new ChipChange<int>(32, true)).ToTask().ConfigureAwait(true);
        Flagged(record).ShouldBe<ISkippable>([weight, record.Slots], ignoreOrder: true);
        record.ClearMessage();
        Flagged(record).ShouldBeEmpty();
    });

    [Fact]
    public Task ManySkippedRecordsAreNamedUpToTenAndCountedAfter() => Headless.Run(async () =>
    {
        using var record = Fields(12);

        await record.Flags[0].Set.Execute(true).ToTask().ConfigureAwait(true);

        record.Flags[0].Skipped.ShouldBe(Formats.Format(Formats.EditSkippedOn,
            Formats.Format(Formats.EditSkippedMore, string.Join(", ", Enumerable.Range(0, 10).Select(i => $"Armor {i}")), 2)));
    });

    // every change is left out on that many records, named Armor 0, Armor 1 and so on
    private static RecordFieldsViewModel Fields(int skipped)
    {
        var records = Enumerable.Range(0, skipped).Select(i => new FormKey(Plugin, 0x800 + (uint)i)).ToList();
        return new RecordFieldsViewModel(
            _ => Task.FromResult(new ManualEditStep([], records)), () => Task.CompletedTask, _ => Task.FromResult(ObjectModPropertyUse.None),
            _ => Task.FromResult<IReadOnlyList<RecordSummary>>([]), r => $"Armor {records.IndexOf(r)}");
    }

    private static List<ISkippable> Flagged(RecordFieldsViewModel record) =>
        [.. ((ISkippable[])[record.Name, record.Prefix, record.Suffix, .. record.Numbers, .. record.Links, .. record.Flags, record.Slots, record.AttachSlots, record.Properties])
            .Where(i => i.Skipped is not null)];
}
