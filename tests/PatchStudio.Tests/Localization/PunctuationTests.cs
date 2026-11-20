// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using System.Xml.Linq;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Localization;

public sealed partial class PunctuationTests
{
    private static readonly string[] Cultures = ["es", "fr", "de", "ru", "ja", "zh-Hans", "zh-Hant"];

    private static readonly string[] FullWidth = ["ja", "zh-Hans", "zh-Hant"];

    // text that is not shown: logs, and file formats that take their own punctuation
    private static readonly string[] NotShown = ["Logging", "AppVersion.cs", "FlmWriter.cs"];

    [Theory]
    [InlineData("src/PatchStudio.App/Resources", "ListSeparator", "Qualified", "Labeled")]
    [InlineData("src/Patchers/Kit", "ListSeparator", "Qualified")]
    public void EveryLanguageHasItsOwnListAndBracketsAndChineseAndJapaneseUseFullWidthOnes(string folder, params string[] keys)
    {
        foreach (var culture in Cultures)
        {
            var values = Read(Path.Combine(Repo.Root(), folder, $"Strings.{culture}.resx"));
            keys.Where(k => !values.ContainsKey(k)).ShouldBeEmpty(culture);
            if (FullWidth.Contains(culture))
            {
                values["ListSeparator"].ShouldBeOneOf("、", "，");
                values["Qualified"].ShouldBe("{0}（{1}）", culture);
                if (values.TryGetValue("Labeled", out var labeled))
                {
                    labeled.ShouldBe("{0}：{1}", culture);
                }
            }
        }
    }

    [Fact]
    public void TheNeutralPunctuationReadsAsBefore()
    {
        Punctuation.List("a", "b", "c").ShouldBe("a, b, c");
        Punctuation.Qualified("Iron Sword", "IronSword").ShouldBe("Iron Sword (IronSword)");
        Punctuation.Labeled("Armory.esp", "no model").ShouldBe("Armory.esp: no model");
    }

    [Fact]
    public void ShownTextJoinsListsAndBracketsQualifiersInTheLanguagesOwnPunctuation() =>
        Repo.Sources("src/PatchStudio.App", ".cs").Concat(Repo.Sources("src/Patchers", ".cs"))
            .Where(p => !NotShown.Any(n => p.Contains(n, StringComparison.Ordinal)))
            .SelectMany(p => File.ReadAllLines(p).Select((line, i) => (p, i, line)))
            .Where(l => HardCodedRegex().IsMatch(l.line))
            .Select(l => $"{Path.GetFileName(l.p)}:{l.i + 1}")
            .ShouldBeEmpty();

    private static Dictionary<string, string> Read(string path) =>
        XDocument.Load(path).Root!.Elements("data").ToDictionary(e => (string)e.Attribute("name")!, e => (string?)e.Element("value") ?? "");

    // a comma-joined list or a qualifier in ASCII brackets written into the code
    [GeneratedRegex("""string\.Join\(", "|\$"\{[^}]+\} \(\{""")]
    private static partial Regex HardCodedRegex();
}
