// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Shouldly;

namespace PatchStudio.Tests.Localization;

public sealed partial class ManualTermsTests
{
    // buttons with a glyph for their text, and Traits named from their keywords
    private static readonly HashSet<string> NotInResources = [with(StringComparer.Ordinal), "⋯", "+", "WARM", "COLD"];

    [Fact]
    public void EveryTermTheManualNamesIsInTheApp()
    {
        var shown = Repo.Sources("src", ".resx").Where(p => Path.GetFileName(p) == "Strings.resx")
            .SelectMany(p => ResxFile.Read(p).Values).Select(Plain).ToHashSet(StringComparer.Ordinal);
        var pages = Repo.Sources("manual", ".md").Where(IsPage).ToList();

        var unknown = pages
            .SelectMany(p => BoldRegex().Matches(File.ReadAllText(p))
                .SelectMany(m => SpaceRegex().Replace(m.Groups[1].Value, " ").Split(" > "))
                .Where(t => Plain(t) is var term && !NotInResources.Contains(term) && !shown.Any(s => Names(s, term)))
                .Select(t => $"{Path.GetRelativePath(Repo.Root(), p)}: {t}"))
            .Distinct();

        pages.ShouldNotBeEmpty();
        unknown.ShouldBeEmpty();
    }

    private static bool IsPage(string path) =>
        Path.GetFileName(path) != "README.md" && !Path.GetRelativePath(Repo.Root(), path).Split(Path.DirectorySeparatorChar).Any(f => f is "generated" or "_site");

    // a label can go on with a count, a remark or what it does
    private static bool Names(string shown, string term) =>
        shown == term || shown.StartsWith(term + " (", StringComparison.Ordinal) || shown.StartsWith(term + ": ", StringComparison.Ordinal);

    private static string Plain(string text) =>
        SpaceRegex().Replace(text.Replace("_", "", StringComparison.Ordinal), " ").Trim().TrimEnd('…', ':', '.').ToUpperInvariant();

    [GeneratedRegex(@"\*\*([^*]+)\*\*")]
    private static partial Regex BoldRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpaceRegex();
}
