// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Styling;
using Dock.Avalonia.Themes.Fluent;
using Semi.Avalonia;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class WindowDecorationsTests
{
    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public Task WindowsDrawTheirOwnTitleBarsWithSemisThemeNotDocks(string variant) => Headless.Run(() =>
    {
        var theme = variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var app = Application.Current!;
        app.Styles.OfType<SemiTheme>().Single().TryGetResource(typeof(WindowDrawnDecorations), theme, out var semi).ShouldBeTrue();
        app.Styles.OfType<DockFluentTheme>().Single().TryGetResource(typeof(WindowDrawnDecorations), theme, out var dock).ShouldBeTrue();
        var window = new Window { RequestedThemeVariant = theme };
        window.Show();

        var used = window.FindResource(typeof(WindowDrawnDecorations)).ShouldBeOfType<ControlTheme>();
        used.ShouldNotBeSameAs(dock);
        Setters(used).ShouldBe(Setters((ControlTheme)semi!));
        window.Close();
        return Task.CompletedTask;
    });

    private static List<(AvaloniaProperty?, object?)> Setters(ControlTheme theme) =>
        [.. theme.Setters.OfType<Setter>().Where(s => s.Property?.Name != "Template")
            .Select(s => (s.Property, s.Value is DynamicResourceExtension resource ? resource.ResourceKey : s.Value))];
}
