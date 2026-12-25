// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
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
    public override bool AbortsApplying(RobCoText text) =>
        Throwing.Any(k => text.Value(k) is { } value && (k == "weight" ? CNumbers.Stof(value) : CNumbers.Stoi(value)).Error == CNumberError.OutOfRange);

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        var effects = line.Listed("filterByMgefs") || line.Listed("filterByMgefsOr")
            ? RuleFilters.All(
                line.Listed("filterByMgefs") ? new AllOf([.. line.Text.List("filterByMgefs").Select(r => Effect(line, r) is { } effect ? HasEffect(effect) : RuleFilters.Nothing)]) : null,
                line.Listed("filterByMgefsOr") ? AnyEffect(line, "filterByMgefsOr") : null)
            : null;
        var positive = new[] { line.Listed(Filter) ? line.Named(Filter) : null, line.KeywordGroup("filterByKeywords", "filterByKeywordsOr"), effects };
        var everything = !Positive.Any(line.Listed);
        var excluded = new[] { line.AnyKeyword("filterByKeywordsExcluded"), AnyEffect(line, "filterByMgefsExcluded"), line.Named("filterByAlchsExcluded") };
        return One(line.Scan(RecordTypes, positive, everything, excluded),
        [
            .. line.AddKeywords("keywordsToAdd"),
            .. line.RemoveKeywords("keywordsToRemove"),
            .. Effects(line),
            .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
            .. line.Set("value", RecordField.Value, CNumbers.Stoi),
            .. line.Name(),
        ]);
    }

    // clear, then mgefsToRemove, mgefsToAdd and mgefsToChange; mgefsToAdd builds its effect through a game function, so it is kept as written (object_alch.cpp:296-405)
    private static IEnumerable<Change> Effects(RobCoLineReader line) =>
    [
        .. line.Text.Value("clear") is { } clear && (clear.Equals("true", StringComparison.OrdinalIgnoreCase) || clear.Equals("yes", StringComparison.OrdinalIgnoreCase))
            ? [new ClearEffects()] : Array.Empty<Change>(),
        .. line.Forms("mgefsToRemove", "MagicEffect").Select(e => new RemoveEffect(e)),
        .. line.UnmodelledActions("mgefsToAdd"),
        .. line.Rows("mgefsToChange", 4).SelectMany(parts => Changed(line, parts)),
    ];

    // FORM~magnitude~duration~area, each part kept when exactly null; nothing when a number throws
    private static IEnumerable<Change> Changed(RobCoLineReader line, string[] parts)
    {
        if (Effect(line, parts[0]) is not { } effect)
        {
            return [];
        }
        var magnitude = parts[1] == "null" ? null : CNumbers.Stof(parts[1]).Value;
        var duration = parts[2] == "null" ? null : CNumbers.Stoi(parts[2]).Value;
        var area = parts[3] == "null" ? null : CNumbers.Stoi(parts[3]).Value;
        if ((parts[1] != "null" && magnitude is null) || (parts[2] != "null" && duration is null) || (parts[3] != "null" && area is null))
        {
            return [];
        }
        return [new SetEffectValues(effect, (float?)magnitude, (int?)area, (int?)duration)];
    }

    private static FormKey? Effect(RobCoLineReader line, string reference) =>
        RobCoForms.Resolve(reference, line.Modlist) is { } form && line.Modlist.IsRecordType(form, "MagicEffect") == true ? form : null;

    private static RuleFilter HasEffect(FormKey effect) => new InList(RecordList.Effects, effect);

    // any resolved magic effect of the list; nothing when none resolves
    private static AnyOf AnyEffect(RobCoLineReader line, string key) => new([.. line.Forms(key, "MagicEffect").Select(HasEffect)]);
}
