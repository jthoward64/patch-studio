// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using System.Xml.Linq;
using Shouldly;

namespace PatchStudio.Tests.Localization;

public sealed partial class TranslationTests
{
    private static readonly string[] Cultures = ["es", "fr", "de", "ru", "ja", "zh-Hans", "zh-Hant"];

    private static readonly string[] LatinCultures = ["es", "fr", "de"];

    private static readonly string[] OtherScripts = ["ru", "ja", "zh-Hans", "zh-Hant"];

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PatchStudio.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    private static Dictionary<string, string> Read(string path) =>
        XDocument.Load(path).Root!.Elements("data")
            .ToDictionary(e => (string)e.Attribute("name")!, e => (string?)e.Element("value") ?? "");

    private static string[] Placeholders(string value) =>
        [.. PlaceholderRegex().Matches(value).Select(m => m.Groups[1].Value).Distinct().Order()];

    [Theory]
    [MemberData(nameof(Pairs))]
    public void TranslationIsNotACopyOfAnotherLanguage(string neutralRelative, string culture)
    {
        if (!OtherScripts.Contains(culture))
        {
            return;
        }

        var neutralPath = Path.Combine(Root(), neutralRelative);
        var neutral = Read(neutralPath);
        var translated = Read(Path.ChangeExtension(neutralPath, $"{culture}.resx"));
        foreach (var latin in LatinCultures)
        {
            var other = Read(Path.ChangeExtension(neutralPath, $"{latin}.resx"));
            translated.Where(t => other.TryGetValue(t.Key, out var o) && o == t.Value && t.Value != neutral[t.Key] && t.Value.Contains(' ', StringComparison.Ordinal))
                .Select(t => t.Key).ShouldBeEmpty($"{culture} copies {latin}");
        }
    }

    public static IEnumerable<object[]> Pairs() =>
        Directory.EnumerateFiles(Path.Combine(Root(), "src"), "Strings.resx", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(p => Cultures.Select(c => new object[] { Path.GetRelativePath(Root(), p), c }));

    [Theory]
    [MemberData(nameof(Pairs))]
    public void TranslationKeepsNeutralKeysAndPlaceholders(string neutralRelative, string culture)
    {
        var neutralPath = Path.Combine(Root(), neutralRelative);
        var path = Path.ChangeExtension(neutralPath, $"{culture}.resx");
        File.Exists(path).ShouldBeTrue($"{path} is missing");

        var neutral = Read(neutralPath);
        var translated = Read(path);

        translated.Keys.Except(neutral.Keys).ShouldBeEmpty("keys not in the neutral file");
        foreach (var (key, value) in translated)
        {
            value.ShouldNotBeNullOrWhiteSpace(key);
            Placeholders(value).ShouldBe(Placeholders(neutral[key]), $"{key} placeholders");
        }
    }

    [Fact]
    public void EveryStringOfTheAppIsUsedByIt()
    {
        var app = Path.Combine(Root(), "src", "PatchStudio.App");
        var used = Directory.EnumerateFiles(app, "*", SearchOption.AllDirectories)
            .Where(p => Path.GetExtension(p) is ".cs" or ".axaml"
                && !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(p => WordRegex().Matches(File.ReadAllText(p)).Select(m => m.Value))
            .ToHashSet(StringComparer.Ordinal);

        // slot names are read by a key made from the game and the slot
        Read(Path.Combine(app, "Resources", "Strings.resx")).Keys
            .Where(k => !used.Contains(k) && !SlotKeyRegex().IsMatch(k))
            .ShouldBeEmpty("strings nothing shows");
    }

    [GeneratedRegex(@"\w+")]
    private static partial Regex WordRegex();

    [GeneratedRegex(@"^Slot[A-Za-z0-9]+_\d+$")]
    private static partial Regex SlotKeyRegex();

    [GeneratedRegex(@"\{(\d+)(?:[:,][^}]*)?\}")]
    private static partial Regex PlaceholderRegex();
}
