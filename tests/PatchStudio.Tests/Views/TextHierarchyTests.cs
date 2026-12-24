// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using PatchStudio.Core.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed partial class TextHierarchyTests
{
    private static readonly string[] States = ["", ":pointerover", ":pressed"];

    private static readonly string[] Surfaces = ["SurfaceGround", "SurfaceRaised", "SurfaceHeader"];

    private static readonly string[] TextClasses = ["secondary", "hint", "label", "title", "subheader", "warning", "caution", "danger", "success"];

    public static TheoryData<string> Variants() => ["Light", "Dark"];

    [Theory]
    [MemberData(nameof(Variants))]
    public Task EveryTierOfTextReadsAtAaContrastOnEverySurface(string variant) => Headless.Run(() =>
    {
        var theme = variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var blocks = TextClasses.Select(c => new TextBlock { Text = c, Classes = { c } }).ToList();
        var panel = new StackPanel();
        panel.Children.AddRange(blocks);
        var window = new Window { RequestedThemeVariant = theme, Content = panel };
        window.Show();
        var colours = blocks.Select(b => (b.Classes[0], (ISolidColorBrush)b.Foreground!));

        var failing = from surface in Surfaces
                      let ground = Brush(window, surface, theme).Color
                      from text in colours
                      let ratio = Contrast(Over(text.Item2, ground), ground)
                      where ratio < 4.5
                      select $"{text.Item1} on {surface}: {ratio:0.00}";
        failing.ShouldBeEmpty();
        window.Close();
        return Task.CompletedTask;
    });

    [Theory]
    [MemberData(nameof(Variants))]
    public Task ThePrimaryButtonAndACheckedToggleReadAtAaContrastAtRestUnderThePointerAndPressed(string variant) => Headless.Run(() =>
    {
        var theme = variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var panel = new StackPanel();
        var window = new Window { RequestedThemeVariant = theme, Content = panel };
        window.TryFindResource("SolidButton", theme, out var solid).ShouldBeTrue();
        Button[] buttons = [new Button { Name = "Save", Content = "Save", Theme = (ControlTheme)solid! }, new ToggleButton { Name = "Traits", Content = "Traits", IsChecked = true }];
        panel.Children.AddRange(buttons);
        window.Show();
        var ground = Brush(window, "SurfaceRaised", theme).Color;

        List<string> failing = [];
        foreach (var button in buttons)
        {
            var shown = button.GetVisualDescendants().OfType<ContentPresenter>().First();
            foreach (var state in States)
            {
                ((IPseudoClasses)button.Classes).Set(":pointerover", state.Length > 0);
                ((IPseudoClasses)button.Classes).Set(":pressed", state == ":pressed");
                var back = Over((ISolidColorBrush)shown.Background!, ground);
                if (Contrast(Over((ISolidColorBrush)shown.Foreground!, back), back) is var ratio && ratio < 4.5)
                {
                    failing.Add($"{button.Name}{state}: {ratio:0.00}");
                }
            }
        }
        failing.ShouldBeEmpty();
        window.Close();
        return Task.CompletedTask;
    });

    [Theory]
    [MemberData(nameof(Variants))]
    public Task APlaceholderReadsAtAaContrastInItsFieldOnEverySurface(string variant) => Headless.Run(() =>
    {
        var theme = variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var (box, combo) = (new TextBox { PlaceholderText = "Filter" }, new ComboBox { PlaceholderText = "Type" });
        var window = new Window { RequestedThemeVariant = theme, Content = new StackPanel { Children = { box, combo } } };
        window.Show();
        (string Name, IBrush? Text, IBrush? Fill)[] fields = [("text box", box.PlaceholderForeground, box.Background), ("dropdown", combo.PlaceholderForeground, combo.Background)];

        var failing = from surface in Surfaces
                      from field in fields
                      let ground = Over((ISolidColorBrush)field.Fill!, Brush(window, surface, theme).Color)
                      let ratio = Contrast(Over((ISolidColorBrush)field.Text!, ground), ground)
                      where ratio < 4.5
                      select $"{field.Name} on {surface}: {ratio:0.00}";
        failing.ShouldBeEmpty();
        window.Close();
        return Task.CompletedTask;
    });

    [Theory]
    [MemberData(nameof(Variants))]
    public Task EveryFlagGlyphStandsOutAtTheContrastAGraphicNeedsOnEverySurface(string variant) => Headless.Run(() =>
    {
        var theme = variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var window = new Window { RequestedThemeVariant = theme };
        window.Show();
        var flags = Enum.GetValues<FlagKind>().Select(FlagIcons.BrushKey).OfType<string>().ToList();

        flags.Count.ShouldBe(Enum.GetValues<FlagKind>().Length - 1);
        var failing = from surface in Surfaces
                      let ground = Brush(window, surface, theme).Color
                      from flag in flags
                      let ratio = Contrast(Over(Brush(window, flag, theme), ground), ground)
                      where ratio < 3
                      select $"{flag} on {surface}: {ratio:0.00}";
        failing.ShouldBeEmpty();
        window.Close();
        return Task.CompletedTask;
    });

    [Theory]
    [MemberData(nameof(Variants))]
    public Task SecondaryTextStepsDownFromTheBodyAndAHintFurther(string variant) => Headless.Run(() =>
    {
        var theme = variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var (body, secondary, hint) = (new TextBlock(), new TextBlock { Classes = { "secondary" } }, new TextBlock { Classes = { "hint" } });
        var window = new Window { RequestedThemeVariant = theme, Content = new StackPanel { Children = { body, secondary, hint } } };
        window.Show();
        var ground = Brush(window, "SurfaceRaised", theme).Color;
        double Ratio(TextBlock text) => Contrast(Over((ISolidColorBrush)text.Foreground!, ground), ground);

        Ratio(body).ShouldBeGreaterThan(Ratio(secondary));
        Ratio(secondary).ShouldBeGreaterThan(Ratio(hint));
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public void ViewsDimTextByItsTierNotByOpacityAndTakeColoursFromTheTheme()
    {
        var found = Repo.Sources(Path.Combine("src", "PatchStudio.App", "Views"), ".axaml")
            .SelectMany(p => DimmedTextRegex().Matches(File.ReadAllText(p)).Concat(HexColourRegex().Matches(File.ReadAllText(p)))
                .Select(m => $"{Path.GetFileName(p)}: {m.Value}"));

        found.ShouldBeEmpty();
    }

    private static ISolidColorBrush Brush(Window window, string key, ThemeVariant theme)
    {
        window.TryFindResource(key, theme, out var found).ShouldBeTrue(key);
        return found.ShouldBeAssignableTo<ISolidColorBrush>()!;
    }

    private static Color Over(ISolidColorBrush brush, Color ground)
    {
        var alpha = brush.Color.A / 255.0 * brush.Opacity;
        byte Mix(byte f, byte g) => (byte)Math.Round((f * alpha) + (g * (1 - alpha)));
        return Color.FromRgb(Mix(brush.Color.R, ground.R), Mix(brush.Color.G, ground.G), Mix(brush.Color.B, ground.B));
    }

    // WCAG 2 contrast ratio
    private static double Contrast(Color a, Color b)
    {
        static double Channel(byte c) => c / 255.0 is var s && s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        static double Luminance(Color c) => (0.2126 * Channel(c.R)) + (0.7152 * Channel(c.G)) + (0.0722 * Channel(c.B));
        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    [GeneratedRegex(@"<(?:Selectable)?TextBlock\b[^>]*\sOpacity=""")]
    private static partial Regex DimmedTextRegex();

    [GeneratedRegex(@"""#[0-9A-Fa-f]{6,8}""")]
    private static partial Regex HexColourRegex();
}
