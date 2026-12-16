// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Resources;
using PatchStudio.Views.Controls;

namespace PatchStudio.Manual.Shots;

/// <summary>One image of the manual.</summary>
/// <param name="Name">Its file name, without the extension.</param>
/// <param name="Arrange">Brings the window to what the image shows.</param>
internal sealed record Shot(string Name, Func<Stage, Task> Arrange)
{
    public static IReadOnlyList<Shot> All { get; } =
    [
        new("project-window", stage => stage.Select(SampleModlist.Tunic)),
        new("model-3d", async stage =>
        {
            stage.ShowPanel("Mesh3D");
            await stage.Select(SampleModlist.Tunic).ConfigureAwait(true);
            await Stage.Until(() => stage.Project.Mesh3D is { Working: false, Parts.Count: > 0 }, "the mesh").ConfigureAwait(true);
        }),
        new("panels-menu", async stage =>
        {
            await stage.Select(SampleModlist.Tunic).ConfigureAwait(true);
            await stage.OpenMenu(Strings.MenuView, Strings.MenuPanels).ConfigureAwait(true);
        }),
        new("record-filters", async stage =>
        {
            await stage.Select(SampleModlist.Tunic).ConfigureAwait(true);
            stage.OpenRecordsFlyout("FiltersButton");
            stage.Marks.Outline(stage.Records.FindControl<Button>("FiltersButton")!);
        }),
        new("record-list", async stage =>
        {
            await stage.Select(SampleModlist.Tunic).ConfigureAwait(true);
            var records = stage.Records;
            Visual[] parts =
            [
                records.GetVisualDescendants().OfType<SearchComboBox>().First(),
                records.FindControl<Button>("FiltersButton")!,
                records.FindControl<Button>("SavedFiltersButton")!,
                records.FindControl<TextBox>("Search")!,
                records.FindControl<DropDownButton>("ViewOptions")!,
            ];
            stage.Marks.Number(parts);
            stage.Marks.Crop([.. parts, .. records.GetVisualDescendants().OfType<DataGridRow>().Where(r => r.IsVisible)]);
        }),
        new("record-menu", async stage =>
        {
            await stage.Select(SampleModlist.Tunic).ConfigureAwait(true);
            stage.OpenRowMenu();
        }),
    ];
}
