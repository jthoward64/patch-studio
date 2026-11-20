// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Inspection;
using PatchStudio.Views.Inspection;
using Shouldly;

namespace PatchStudio.Tests.Inspection;

public sealed class InspectorViewTests
{
    [Fact]
    public Task EachPluginsColumnShowsThatPluginsValueAndMarksTheOneThatChangedIt() => Headless.Run(async () =>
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
        await Ui.Until(() => Cells(view).Any(c => c.Text == "45"), "the Patch.esp column's value", () => string.Join(" / ", errors.Logged)).ConfigureAwait(true);

        Cells(view).Select(c => (c.Text, c.FontWeight)).ShouldBe([("Weight", FontWeight.Normal), ("Patch.esp", FontWeight.Normal), ("30", FontWeight.Normal), ("45", FontWeight.Bold)]);
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    private static List<TextBlock> Cells(InspectorView view) =>
        [.. view.FindControl<DataGrid>("Fields")!.GetVisualDescendants().OfType<DataGridCell>().SelectMany(c => c.GetVisualDescendants().OfType<TextBlock>()).Where(t => t.IsVisible)];
}
