// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Tests.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>The records toolbar puts the search and what follows it on a line of their own when the list is narrow.</summary>
public sealed class RecordToolbarTests
{
    [Theory]
    [InlineData(1200, false)]
    [InlineData(560, true)]
    public Task TheSearchGoesBelowTheTypeAndFiltersWhenTheListIsNarrow(double width, bool below) => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plate");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor listed").ConfigureAwait(true);
        var view = new RecordListView { DataContext = project.Records };
        var window = new Window { Width = width, Height = 600, Content = view };
        window.Show();
        window.UpdateLayout();
        Avalonia.Rect At(string name) => view.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name) is var c
            ? new Avalonia.Rect(Avalonia.VisualExtensions.TranslatePoint(c, default, view)!.Value, c.Bounds.Size)
            : default;

        var (plus, search) = (At("NewRecord"), At("Search"));
        (search.Top >= plus.Bottom).ShouldBe(below);
        // on a line of its own it starts where the type does, left of the +
        (search.Left < plus.Left).ShouldBe(below);
        window.Close();
    });
}
