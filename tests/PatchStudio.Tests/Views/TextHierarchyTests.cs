// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed partial class TextHierarchyTests
{
    private static readonly string[] Surfaces = ["SurfaceGround", "SurfaceRaised", "SurfaceHeader"];

    private static readonly string[] TextClasses = ["secondary", "hint", "label", "subheader", "warning", "caution"];

    private static readonly string[] ToneBrushes = ["TextDanger", "TextSuccess", "TextWarning"];

    // views not yet moved onto the text tiers
    private static readonly string[] Unstyled =
    [
        "Inspection/InspectorView.axaml",
        "Modlists/ModlistView.axaml",
        "Modlists/ModlistsView.axaml",
        "Projects/LayoutsWindow.axaml",
        "Projects/RecordListView.axaml",
        "Traits/TraitsView.axaml",
    ];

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
        var colours = blocks.Select(b => (b.Classes[0], (ISolidColorBrush)b.Foreground!))
            .Concat(ToneBrushes.Select(k => (k, Brush(window, k, theme))));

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
        var views = Path.Combine(Repo.Root(), "src", "PatchStudio.App", "Views");
        var found = Repo.Sources(Path.Combine("src", "PatchStudio.App", "Views"), ".axaml")
            .Where(p => !Unstyled.Contains(Path.GetRelativePath(views, p).Replace(Path.DirectorySeparatorChar, '/')))
            .SelectMany(p => DimmedTextRegex().Matches(File.ReadAllText(p)).Concat(HexColourRegex().Matches(File.ReadAllText(p)))
                .Select(m => $"{Path.GetFileName(p)}: {m.Value}"));

        found.ShouldBeEmpty();
    }

    [Fact]
    public void EveryViewLeftToRestyleStillHasSomethingToRestyle()
    {
        var views = Path.Combine(Repo.Root(), "src", "PatchStudio.App", "Views");
        Unstyled.Where(v => File.ReadAllText(Path.Combine(views, v)) is var text && !DimmedTextRegex().IsMatch(text) && !HexColourRegex().IsMatch(text))
            .ShouldBeEmpty("done; take it off the list");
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
