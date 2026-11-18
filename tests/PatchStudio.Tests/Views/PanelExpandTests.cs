// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Dock.Avalonia.Controls;
using Dock.Model.Core;
using Mutagen.Bethesda;
using PatchStudio.Tests.Projects;
using PatchStudio.Views.Inspection;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class PanelExpandTests
{
    [Fact]
    public Task APanelsExpandButtonShowsItOverTheLayoutUntilRestored() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var view = new ProjectView { DataContext = project };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        ToolChromeControl? Inspector() => window.GetVisualDescendants().OfType<ToolChromeControl>().FirstOrDefault(c => c.DataContext is IDock { ActiveDockable.Id: "Inspector" });
        await Ui.Until(() => Inspector() is not null, "the inspector's header").ConfigureAwait(true);
        var expand = Inspector()!.GetVisualDescendants().OfType<Button>().Single(b => b.Name == PanelExpand.ButtonName);
        expand.GetVisualParent()!.GetVisualChildren().OfType<Button>().Select(b => b.Name).ShouldContain("PART_CloseButton");
        var layout = view.FindControl<Control>("Panels")!;
        var expanded = view.FindControl<Control>("Expanded")!;

        expand.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        expanded.IsVisible.ShouldBeTrue();
        layout.IsVisible.ShouldBeFalse();
        view.FindControl<ContentControl>("ExpandedPanel")!.Content.ShouldBeOfType<InspectorView>();
        view.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
        expanded.IsVisible.ShouldBeFalse();
        layout.IsVisible.ShouldBeTrue();

        expand.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        expanded.GetVisualDescendants().OfType<Button>().First().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        layout.IsVisible.ShouldBeTrue();
        window.Close();
    });
}
