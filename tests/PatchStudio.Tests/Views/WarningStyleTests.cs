// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class WarningStyleTests
{
    [Fact]
    public Task AWarningAnywhereIsInTheWarningColourAtTheNormalSize() => Headless.Run(() =>
    {
        var warning = new TextBlock { Text = "2 edits were skipped", Classes = { "warning" } };
        var plain = new TextBlock { Text = "Plain" };
        var window = new Window { Content = new StackPanel { Children = { warning, plain } } };
        window.Show();

        window.TryFindResource("SemiColorWarning", window.ActualThemeVariant, out var caution).ShouldBeTrue();
        warning.Foreground.ShouldBeSameAs(caution);
        warning.FontSize.ShouldBe(plain.FontSize);
        warning.TextWrapping.ShouldBe(Avalonia.Media.TextWrapping.Wrap);
        window.Close();
        return Task.CompletedTask;
    });
}
