// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Localization;

public sealed partial class StringStyleTests
{
    // window titles, menu items and headers set from code rather than in a view
    private static readonly string[] TitledInCode =
    [
        "EditorTitle", "ModlistsTitle", "PatchersTitle", "SettingsGeneral",
        "ImportPlugin", "ImportRules", "ImportRuleFolder", "RuleEditorNew", "RuleEditorEdit", "RuleImportTitle", "PatcherImportTitle", "ReferencesSwapTitle",
        "RuleImportAddTitle", "RuleFoldersTitle", "StopWorkTitle", "StopWorkConfirm", "PresetReplaceTitle",
    ];

    // words of three letters or fewer that stay lower case inside a title: articles, conjunctions and short prepositions
    private static readonly string[] Minor =
    [
        "a", "an", "the", "and", "as", "but", "for", "if", "nor", "or", "so", "yet", "at", "by", "in", "of", "off", "on", "per", "to", "up", "via",
    ];

    [Theory]
    [InlineData("Save _As…", true)]
    [InlineData("Open in a New Editor Tab", true)]
    [InlineData("Copy _FormKey", true)]
    [InlineData("New Rule Over {0} Records", true)]
    [InlineData("Don't Save", true)]
    [InlineData("As One .zip Archive", true)]
    [InlineData("lodlite Settings", true)]
    [InlineData("Save as…", false)]
    [InlineData("Open In a Tab", false)]
    [InlineData("the Rules", false)]
    [InlineData("Rules From a folder", false)]
    public void TellsTitleCaseFromSentenceCase(string text, bool titled) => Untitled(text).Count.ShouldBe(titled ? 0 : 1);

    [Fact]
    public void EveryButtonMenuItemWindowTitleAndHeaderIsInTitleCase()
    {
        var neutral = ResxFile.Read(Path.Combine(Repo.Root(), "src", "PatchStudio.App", "Resources", "Strings.resx"));
        var titled = Repo.Sources(Path.Combine("src", "PatchStudio.App"), ".axaml")
            .SelectMany(p => TitledKeyRegex().Matches(File.ReadAllText(p)).Select(m => m.Groups["key"].Value))
            .Concat(TitledInCode)
            .Concat(DockStrings.Keys.Values)
            .ToHashSet();

        titled.Count.ShouldBeGreaterThan(100);
        titled.Where(k => Untitled(neutral[k]).Count > 0).Select(k => $"{k}: {neutral[k]}").ShouldBeEmpty();
    }

    [Fact]
    public void NoStringInAnyLanguageHasAnEmDash() =>
        Repo.Sources("src", ".resx")
            .SelectMany(p => ResxFile.Read(p).Where(e => e.Value.Contains('—', StringComparison.Ordinal)).Select(e => $"{Path.GetFileName(p)} {e.Key}"))
            .ShouldBeEmpty();

    // the words that break APA title case: the first and last capitalized, a minor word lower case, every other word capitalized
    private static List<string> Untitled(string text)
    {
        var words = PlaceholderRegex().Replace(text.Replace("_", "", StringComparison.Ordinal), " ")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Trim('…', ',', ':', ';', '(', ')', '"', '\'').TrimEnd('.'))
            .Where(w => w.Length > 0)
            .ToList();
        return [.. words.Where((word, i) => word.Split('-').Any(part => !Fits(part, minorAllowed: i > 0 && i < words.Count - 1)))];
    }

    private static bool Fits(string word, bool minorAllowed)
    {
        // a name like xEdit, FormKey or lodlite, a number or a file extension keeps its own case
        if (word.Length == 0 || word == "lodlite" || !char.IsLetter(word[0]) || word.Skip(1).Any(char.IsUpper))
        {
            return true;
        }
        return minorAllowed && Minor.Contains(word, StringComparer.OrdinalIgnoreCase) ? char.IsLower(word[0]) : char.IsUpper(word[0]);
    }


    // a button's content, a menu item's or tab's or column's header, or a window's title, taken from the strings
    [GeneratedRegex("""<(?:\w+:)?(?:(?:Button|ToggleButton|SplitButton|DropDownButton)\b[^>]*\sContent|(?:MenuItem|TabItem|\w*Column)\b[^>]*\sHeader|(?:\w*Window)\b[^>]*\sTitle)="\{x:Static res:Strings\.(?<key>\w+)\}""")]
    private static partial Regex TitledKeyRegex();

    [GeneratedRegex(@"\{\d+(?:[:,][^}]*)?\}")]
    private static partial Regex PlaceholderRegex();
}
