// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class RecordRowViewModelTests
{
    private static readonly RecordKind Armor = new(typeof(Mutagen.Bethesda.Skyrim.IArmorGetter), "Armor", "ARMO");
    private static readonly ModKey Armory = ModKey.FromFileName("Armory.esp");

    [Fact]
    public void ARowRaisesOnlyWhatChangesAndNothingForTheSameNameSlotsOrMark()
    {
        var row = new RecordRowViewModel(Armor, new RecordSummary(new FormKey(Armory, 0x800), "Cuirass", "Cuirass", [Armory]), new Dictionary<int, string> { [32] = "Body" })
        {
            BipedSlots = new HashSet<int> { 32, 30 },
            Edited = true,
        };
        List<string?> raised = [];
        row.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        (row.Name, row.BipedSlots, row.Edited) = ("Cuirass", new HashSet<int> { 30, 32 }, true);
        raised.ShouldBeEmpty();
        row.Slots.ShouldBe(Punctuation.List("30", "32"));

        (row.Name, row.BipedSlots, row.Edited) = ("Plate", new HashSet<int> { 32 }, false);

        raised.ShouldBe(
            [nameof(row.Name), nameof(row.NameBefore), nameof(row.NameTip), nameof(row.BipedSlots), nameof(row.Slots), nameof(row.SlotNames), nameof(row.Edited), nameof(row.Shade)],
            ignoreOrder: true);
        (row.Slots, row.SlotNames, row.NameBefore is not null).ShouldBe(("32", "32 Body", true));
        row.NameTip.ShouldBe($"Plate\n{row.NameBefore}");
    }
}
