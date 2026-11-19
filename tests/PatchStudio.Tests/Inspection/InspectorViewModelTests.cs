// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Inspection;
using Shouldly;

namespace PatchStudio.Tests.Inspection;

public sealed class InspectorViewModelTests
{
    private static readonly RecordKind Armor = new(typeof(IArmorGetter), "Armor", "ARMO");

    [Fact]
    public Task ARecordReadAgainWithTheSameChainKeepsItsPluginsAndAnotherChainReplacesThem() => Headless.Run(async () =>
    {
        var cuirass = new RecordSummary(new FormKey(ModKey.FromFileName("Armory.esp"), 0x800), "Cuirass", "Cuirass", [ModKey.FromFileName("Armory.esp")]);
        IReadOnlyList<string> chain = ["Armory.esp", "Patch.esp"];
        var weight = "30";
        using var inspector = new InspectorViewModel((_, record) => Task.FromResult(new InspectedRecord(
            record.FormKey, [.. chain], [new InspectedField("Weight", [.. chain.Select(_ => weight)], [.. chain.Select(_ => (Contract.Problem?)null)], 0, [])])))
        {
            ChangedOnly = false,
        };
        var changes = 0;
        inspector.PropertyChanged += (_, e) => changes += e.PropertyName == nameof(InspectorViewModel.Plugins) ? 1 : 0;

        inspector.Show(Armor, cuirass);
        await Ui.Until(() => inspector.Rows is [{ Cells: [{ Text: "30" }, _] }], "the cuirass's fields").ConfigureAwait(true);
        var first = inspector.Plugins;
        weight = "40";
        inspector.Show(Armor, cuirass);
        await Ui.Until(() => inspector.Rows is [{ Cells: [{ Text: "40" }, _] }], "the cuirass's fields read again").ConfigureAwait(true);

        inspector.Plugins.ShouldBeSameAs(first);
        changes.ShouldBe(1);

        chain = ["Armory.esp"];
        inspector.Show(Armor, cuirass);
        await Ui.Until(() => inspector.Rows is [{ Cells: [_] }], "the shorter chain's fields").ConfigureAwait(true);

        inspector.Plugins.ShouldBe(["Armory.esp"]);
        changes.ShouldBe(2);
    });
}
