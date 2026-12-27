// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Tests.Projects;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Projects;
using PatchStudio.Views.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>The Outfit view offers the presets too, and Ctrl+K opens the list of the view in sight.</summary>
public sealed class OutfitPresetsTests
{
    [Fact]
    public Task TheOutfitViewHasThePresetsAndOpeningThemOpensOnlyTheListInSight() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Robe");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => project.Document is { OffersOutfit: true }, "the Outfit view offered").ConfigureAwait(true);
        var window = new Window { Width = 1000, Height = 800, Content = new TraitsDocumentView { DataContext = project.Document } };
        window.Show();
        project.Document!.ShowsOutfit = true;
        window.UpdateLayout();
        var bars = window.GetVisualDescendants().OfType<PresetsBar>().ToList();

        bars.Count.ShouldBe(2);
        bars.Count(b => b.IsEffectivelyVisible).ShouldBe(1);
        await project.OpenPresets.Execute().ToTask().ConfigureAwait(true);
        window.UpdateLayout();

        var open = bars.Select(b => (Visible: b.IsEffectivelyVisible, Open: b.GetVisualDescendants().OfType<SearchComboBox>().Single().IsDropDownOpen
            && b.GetVisualDescendants().OfType<Popup>().Any(p => p.IsOpen))).ToList();
        open.ShouldBe([(false, false), (true, true)], ignoreOrder: true, customMessage: "only the visible list opens");
        window.Close();
    });
}
