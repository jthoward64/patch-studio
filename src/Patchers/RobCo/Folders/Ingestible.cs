// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_alch.cpp: one scan over names, keywords and effects; <c>filterByType</c> is read but never used.</summary>
internal sealed class Ingestible : RobCoFolder
{
    private static readonly string[] Positive = ["filterByAlchs", "filterByKeywords", "filterByKeywordsOr", "filterByMgefs", "filterByMgefsOr"];

    private static readonly string[] Throwing = ["weight", "value"];

    public override string Name => "ingestible";

    public override string Switch => "iEnableIngestiblePatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Ingestible"];

    public override string Filter => "filterByAlchs";

    // weight and value catch only invalid_argument (object_alch.cpp:408-421)
    public override bool Aborts(RobCoText text) =>
        Throwing.Any(k => text.Value(k) is { } value && (k == "weight" ? CNumbers.Stof(value) : CNumbers.Stoi(value)).Error == CNumberError.OutOfRange);

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        var effects = line.Listed("filterByMgefs") || line.Listed("filterByMgefsOr")
            ? RuleFilters.All(line.UnmodelledFilter("filterByMgefs"), line.UnmodelledFilter("filterByMgefsOr"))
            : null;
        var positive = new[] { line.Listed(Filter) ? line.Named(Filter) : null, line.KeywordGroup("filterByKeywords", "filterByKeywordsOr"), effects };
        var everything = !Positive.Any(line.Listed);
        var excluded = new[] { line.AnyKeyword("filterByKeywordsExcluded"), line.UnmodelledFilter("filterByMgefsExcluded"), line.Named("filterByAlchsExcluded") };
        return One(line.Scan(RecordTypes, positive, everything, excluded),
        [
            .. line.AddKeywords("keywordsToAdd"),
            .. line.RemoveKeywords("keywordsToRemove"),
            .. line.UnmodelledActions("clear", "mgefsToRemove", "mgefsToAdd", "mgefsToChange"),
            .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
            .. line.Set("value", RecordField.Value, CNumbers.Stoi),
            .. line.Name(),
        ]);
    }
}
