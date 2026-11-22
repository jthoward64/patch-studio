// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

/// <summary>The models learned from curated outfits that patchers carry, against the rules and features they now have.</summary>
public sealed partial class LearnedModelsTests
{
    [Theory]
    [InlineData("outfit")]
    [InlineData("sakr")]
    public void APatchersModelDecidesOnlyItsWomensKeywordsFromFeaturesTheKitGives(string patcher)
    {
        var assembly = BuiltPatchers.Get(patcher).GetType().Assembly;
        var model = CoverageModel.Embedded(assembly, "CoverageModel.json.gz").ShouldNotBeNull();
        // the patcher's own rules, in its own load context
        var rules = ((System.Collections.IEnumerable)assembly.GetTypes().Single(t => t.Name == "CoverageRules").GetProperty("All")!.GetValue(null)!).Cast<dynamic>().ToList();
        var womens = rules.Where(r => (MaleFemaleGender)r.Sex == MaleFemaleGender.Female).Select(r => (string)r.Keyword).ToHashSet(StringComparer.Ordinal);
        var all = rules.Select(r => (string)r.Keyword).ToHashSet(StringComparer.Ordinal);
        var raw = CoverageFeatures.Raw.Select(r => r.Name).ToHashSet(StringComparer.Ordinal);

        model.Keywords.ShouldNotBeEmpty();
        model.Keywords.Where(k => !womens.Contains(k)).ShouldBeEmpty();
        model.Features.Where(f => !(raw.Contains(f) || Slot().IsMatch(f) || Word().IsMatch(f) || (f.StartsWith("rule:", StringComparison.Ordinal) && all.Contains(f[5..])))).ShouldBeEmpty();
    }

    [GeneratedRegex(@"^slot\d+$")]
    private static partial Regex Slot();

    [GeneratedRegex("^word:[A-Z]+$")]
    private static partial Regex Word();
}
