// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Export;

/// <summary>How two filters over one record type differ in meaning.</summary>
/// <param name="OnlyOther">Tests only the second filter makes.</param>
/// <param name="OnlyFirst">Tests only the first filter makes.</param>
/// <remarks>Both may be empty when the filters combine the same tests differently.</remarks>
public sealed record FilterDifference(IReadOnlyList<RuleFilter> OnlyOther, IReadOnlyList<RuleFilter> OnlyFirst);

/// <summary>Whether two filters mean the same over one record type, taking each test as free to hold or not on some record.</summary>
/// <remarks>Tests are compared as written, so two that always agree on real records but are written differently count as different. A deleted record is not
/// in the game, so a test for one never holds.</remarks>
public static class FilterMeaning
{
    // combinations tried at most 2^16; past that the filters count as different
    private const int MostTests = 16;

    /// <returns>Null when they agree under every combination of their tests.</returns>
    public static FilterDifference? Compare(RuleFilter first, RuleFilter other, string recordType)
    {
        var ofFirst = Tests(first).ToHashSet();
        var ofOther = Tests(other).ToHashSet();
        var tests = ofFirst.Union(ofOther).ToList();
        if (tests.Count <= MostTests)
        {
            var bit = tests.Select((t, i) => (t, i)).ToDictionary(p => p.t, p => p.i);
            var same = true;
            for (var holding = 0; same && holding < 1 << tests.Count; holding++)
            {
                same = Holds(first, recordType, bit, holding) == Holds(other, recordType, bit, holding);
            }
            if (same)
            {
                return null;
            }
        }
        return new FilterDifference([.. ofOther.Except(ofFirst)], [.. ofFirst.Except(ofOther)]);
    }

    // the leaves, those fixed by the type or the game left out
    private static IEnumerable<RuleFilter> Tests(RuleFilter filter) => filter switch
    {
        AllOf all => all.Filters.SelectMany(Tests),
        AnyOf any => any.Filters.SelectMany(Tests),
        Negated not => Tests(not.Filter),
        RecordTypeIs or IsDeleted => [],
        _ => [filter],
    };

    private static bool Holds(RuleFilter filter, string recordType, Dictionary<RuleFilter, int> bit, int holding) => filter switch
    {
        AllOf all => all.Filters.All(f => Holds(f, recordType, bit, holding)),
        AnyOf any => any.Filters.Any(f => Holds(f, recordType, bit, holding)),
        Negated not => !Holds(not.Filter, recordType, bit, holding),
        RecordTypeIs type => type.RecordType == recordType,
        IsDeleted => false,
        _ => (holding & (1 << bit[filter])) != 0,
    };
}
