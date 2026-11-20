// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Inspection;
using PatchStudio.Views.Inspection;
using Shouldly;

namespace PatchStudio.Tests.Inspection;

public sealed class InspectorViewTests
{
    [Fact]
    public Task EachRowShowsTheFieldItsEffectiveValueAndWhatSetItWithAChangedValueBold() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var cuirass = new RecordSummary(new FormKey(ModKey.FromFileName("Armory.esp"), 0x800), "Cuirass", "Cuirass", [ModKey.FromFileName("Armory.esp")]);
        using var inspector = new InspectorViewModel((_, record) => Task.FromResult(new InspectedRecord(
            record.FormKey, ["Armory.esp", "Patch.esp"], [new InspectedField("Weight", ["30", "45"], [null, null], 1, [])])));
        inspector.IsShown = true;
        var view = new InspectorView { DataContext = inspector };
        var window = new Window { Width = 1000, Height = 400, Content = view };
        window.Show();

        inspector.Show(new RecordKind(typeof(IArmorGetter), "Armor", "ARMO"), cuirass);
        await Ui.Until(() => Cells(view).Any(c => c.Text == "45"), "the effective weight", () => string.Join(" / ", errors.Logged)).ConfigureAwait(true);

        Cells(view).Select(c => c.Text).ShouldBe(["▸", Strings.EditWeight, "45", "Patch.esp"]);
        Cells(view).Skip(1).Select(c => c.FontWeight).ShouldBe([FontWeight.Normal, FontWeight.Bold, FontWeight.Normal]);
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    private static List<TextBlock> Cells(InspectorView view) =>
        [.. view.FindControl<DataGrid>("Fields")!.GetVisualDescendants().OfType<DataGridCell>().SelectMany(c => c.GetVisualDescendants().OfType<TextBlock>()).Where(t => t.IsEffectivelyVisible)];
}
