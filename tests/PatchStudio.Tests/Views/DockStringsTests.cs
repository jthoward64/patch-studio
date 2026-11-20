// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class DockStringsTests
{
    [Fact]
    public Task EveryTextDocksMenusAndDragPreviewShowComesFromTheAppsStrings() => Headless.Run(() =>
    {
        var docks = (ResourceDictionary)AvaloniaXamlLoader.Load(new Uri("avares://Dock.Avalonia.Themes.Fluent/Controls/ControlStrings.axaml"));
        var shown = docks.Keys.OfType<string>().Where(k => !k.StartsWith("RootDockDebug", StringComparison.Ordinal)).ToList();

        shown.ShouldBe(DockStrings.Keys.Keys, ignoreOrder: true);
        foreach (var (dock, ours) in DockStrings.Keys)
        {
            Application.Current!.TryFindResource(dock, out var text).ShouldBeTrue(dock);
            text.ShouldBe(Strings.ResourceManager.GetString(ours, Strings.Culture), dock);
        }
        return Task.CompletedTask;
    });
}
