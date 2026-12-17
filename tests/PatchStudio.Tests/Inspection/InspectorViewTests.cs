// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Inspection;
using PatchStudio.Resources;
using PatchStudio.Tests.Fakes;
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
        var cuirass = new FakeSubject("Cuirass")
        {
            Inspected = () => Task.FromResult(new InspectedRecord(
                new FormKey(ModKey.FromFileName("Armory.esp"), 0x800), ["Armory.esp", "Patch.esp"], [new InspectedField("Weight", ["30", "45"], [null, null], 1, [])])),
        };
        using var inspector = new InspectorViewModel();
        inspector.IsShown = true;
        var view = new InspectorView { DataContext = inspector };
        var window = new Window { Width = 1000, Height = 400, Content = view };
        window.Show();

        inspector.Show(cuirass);
        await Ui.Until(() => Cells(view).Any(c => c.Text == "45"), "the effective weight", () => string.Join(" / ", errors.Logged)).ConfigureAwait(true);

        Cells(view).Select(c => c.Text).ShouldBe(["▸", Strings.EditWeight, "45", "Patch.esp"]);
        Cells(view).Skip(1).Select(c => c.FontWeight).ShouldBe([FontWeight.Normal, FontWeight.Bold, FontWeight.Normal]);
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    private static List<TextBlock> Cells(InspectorView view) =>
        [.. view.FindControl<DataGrid>("Fields")!.GetVisualDescendants().OfType<DataGridCell>().SelectMany(c => c.GetVisualDescendants().OfType<TextBlock>()).Where(t => t.IsEffectivelyVisible)];
}
