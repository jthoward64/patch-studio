// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using System.Xml.Linq;
using Shouldly;

namespace PatchStudio.Tests.Localization;

public sealed partial class TranslationTests
{
    private static readonly string[] Cultures = ["es", "fr", "de", "ru", "ja", "zh-Hans", "zh-Hant"];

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

    [GeneratedRegex(@"\{(\d+)(?:[:,][^}]*)?\}")]
    private static partial Regex PlaceholderRegex();
}
