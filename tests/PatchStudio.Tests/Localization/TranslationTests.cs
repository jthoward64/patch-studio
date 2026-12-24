// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Localization;

public sealed partial class TranslationTests
{
    private static readonly string[] Cultures = ["es", "fr", "de", "ru", "ja", "zh-Hans", "zh-Hant"];

    private static readonly string[] LatinCultures = ["es", "fr", "de"];

    private static readonly string[] OtherScripts = ["ru", "ja", "zh-Hans", "zh-Hant"];

    // text with words the glossary leaves in English everywhere: names of products, files and mods, and its keep-in-English terms
    private static readonly string[] SameInEveryLanguage =
    [
        "Resources.SourceMo2", "Resources.SourceAmethyst", "Resources.SourceVortex", "Resources.FieldMo2Instance", "Resources.FieldPluginsFile",
        "Resources.WindowTitle", "Resources.PreviewRecordEditorId", "Resources.PreviewRecordFormId", "Resources.FilterSourceEditorId",
        "OutfitKeywords.GroupBare", "OutfitKeywords.GroupCaekd", "OutfitKeywords.GroupOrf", "OutfitKeywords.GroupSla", "Vanilla.CategoryVATS",
        "Fis.ChoiceEcoWorkbenches", "Fis.ChoiceAwkcrWorkbenches", "Fis.TreeSimSettlements", "Fis.TreeStoryWealth",
        "Resources.MeshSiblingsPatcher", "Resources.BodySlideTitle",
    ];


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

        var neutralPath = Path.Combine(Repo.Root(), neutralRelative);
        var neutral = ResxFile.Read(neutralPath);
        var translated = ResxFile.Read(Path.ChangeExtension(neutralPath, $"{culture}.resx"));
        foreach (var latin in LatinCultures)
        {
            var other = ResxFile.Read(Path.ChangeExtension(neutralPath, $"{latin}.resx"));
            translated.Where(t => other.TryGetValue(t.Key, out var o) && o == t.Value && t.Value != neutral[t.Key] && t.Value.Contains(' ', StringComparison.Ordinal))
                .Select(t => t.Key).ShouldBeEmpty($"{culture} copies {latin}");
        }
    }

    public static IEnumerable<object[]> Pairs() =>
        Repo.Sources("src", ".resx").Where(p => Path.GetFileName(p) == "Strings.resx")
            .SelectMany(p => Cultures.Select(c => new object[] { Path.GetRelativePath(Repo.Root(), p), c }));

    // Trait and Edit are words of the app, translated like any other, unlike the terms the glossary keeps in English
    [Theory]
    [MemberData(nameof(Pairs))]
    public void TraitAndEditAreTranslatedInOtherScripts(string neutralRelative, string culture)
    {
        if (!OtherScripts.Contains(culture))
        {
            return;
        }

        ResxFile.Read(Path.ChangeExtension(Path.Combine(Repo.Root(), neutralRelative), $"{culture}.resx"))
            .Where(t => EnglishTermRegex().IsMatch(t.Value))
            .Select(t => $"{t.Key}: {t.Value}")
            .ShouldBeEmpty();
    }

    private static readonly string[] ModsNamedForKeywords =
        ["Skimpy Armor Keyword Resource", "Outfit Keyword Tagger", "Keyword Item Distributor", "Clothing & Armor Exposure Keyword Distribution",
            "Armor and Weapon Keywords Community Resource"];

    // the English word, not a mod named with it nor an editor ID or file name containing it
    [Theory]
    [MemberData(nameof(Pairs))]
    public void KeywordIsTranslatedInEveryLanguage(string neutralRelative, string culture) =>
        ResxFile.Read(Path.ChangeExtension(Path.Combine(Repo.Root(), neutralRelative), $"{culture}.resx"))
            .Where(t => KeywordRegex().IsMatch(ModsNamedForKeywords.Aggregate(t.Value, (v, mod) => v.Replace(mod, "", StringComparison.Ordinal))))
            .Select(t => $"{t.Key}: {t.Value}")
            .ShouldBeEmpty();

    public static TheoryData<string> Neutrals() =>
        [.. Repo.Sources("src", ".resx").Where(p => Path.GetFileName(p) == "Strings.resx").Select(p => Path.GetRelativePath(Repo.Root(), p))];

    // a key is left out only where its text is the same in every language, so it is left out of all of them or of none
    [Theory]
    [MemberData(nameof(Neutrals))]
    public void AKeyIsInEveryLanguageOrInNone(string neutralRelative)
    {
        var neutralPath = Path.Combine(Repo.Root(), neutralRelative);
        var assembly = Path.GetFileName(Path.GetDirectoryName(neutralPath))!;
        var cultures = Cultures.ToDictionary(c => c, c => ResxFile.Read(Path.ChangeExtension(neutralPath, $"{c}.resx")).Keys.ToHashSet());
        var neutral = ResxFile.Read(neutralPath);
        var missing = neutral.Keys.Select(k => (Key: k, Missing: Cultures.Where(c => !cultures[c].Contains(k)).ToList())).ToList();

        missing.Where(k => k.Missing.Count > 0 && k.Missing.Count < Cultures.Length).Select(k => $"{k.Key}: missing from {string.Join(' ', k.Missing)}").ShouldBeEmpty();
        missing.Where(k => k.Missing.Count == Cultures.Length && WordsRegex().IsMatch(PlaceholderRegex().Replace(neutral[k.Key], "")) && !SameInEveryLanguage.Contains($"{assembly}.{k.Key}"))
            .Select(k => k.Key)
            .ShouldBe(AwaitingTranslation.Of(assembly), ignoreOrder: true, "keys in no language but English");
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void TranslationKeepsNeutralKeysAndPlaceholders(string neutralRelative, string culture)
    {
        var neutralPath = Path.Combine(Repo.Root(), neutralRelative);
        var path = Path.ChangeExtension(neutralPath, $"{culture}.resx");
        File.Exists(path).ShouldBeTrue($"{path} is missing");

        var neutral = ResxFile.Read(neutralPath);
        var translated = ResxFile.Read(path);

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
        var app = Path.Combine(Repo.Root(), "src", "PatchStudio.App");
        var used = Repo.Sources(Path.Combine("src", "PatchStudio.App"), ".cs", ".axaml")
            .SelectMany(p => WordRegex().Matches(File.ReadAllText(p)).Select(m => m.Value))
            .ToHashSet(StringComparer.Ordinal);

        // slot names are read by a key made from the game and the slot, and the shipped presets' by keys made from their IDs
        var presets = PresetText.Keys(Core.Presets.PresetCatalog.Shipped).ToHashSet(StringComparer.Ordinal);
        // field names are read by a key made from Mutagen's name for each field the regression checks report
        presets.UnionWith(new[] { Mutagen.Bethesda.GameRelease.SkyrimSE, Mutagen.Bethesda.GameRelease.Fallout4 }
            .SelectMany(Core.Records.Regressions.RegressionFields.Of).Select(f => "FieldName" + f));
        ResxFile.Read(Path.Combine(app, "Resources", "Strings.resx")).Keys
            .Where(k => !used.Contains(k) && !SlotKeyRegex().IsMatch(k) && !presets.Contains(k))
            .ShouldBeEmpty("strings nothing shows");
    }

    [GeneratedRegex(@"\w+")]
    private static partial Regex WordRegex();

    [GeneratedRegex(@"^Slot[A-Za-z0-9]+_\d+$")]
    private static partial Regex SlotKeyRegex();

    [GeneratedRegex(@"\{(\d+)(?:[:,][^}]*)?\}")]
    private static partial Regex PlaceholderRegex();

    [GeneratedRegex("[A-Za-z]")]
    private static partial Regex WordsRegex();

    // the English word, not a file named for it such as Edits.json
    [GeneratedRegex(@"\b(?:Traits?|Edits?)\b(?!\.json)")]
    private static partial Regex EnglishTermRegex();

    [GeneratedRegex(@"\bkeywords?\b", RegexOptions.IgnoreCase)]
    private static partial Regex KeywordRegex();
}
