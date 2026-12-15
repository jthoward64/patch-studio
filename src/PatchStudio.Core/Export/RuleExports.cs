// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <param name="Writer">The format.</param>
/// <param name="Rule">The rule as it writes it.</param>
/// <param name="Origin">What made the rule's Edits, for the group it is written under.</param>
public sealed record RuleAssignment(IWriter Writer, WrittenRule Rule, EditOrigin Origin);

/// <summary>Hands a writer the project's filtered rules as rules where it can write them and the game would find the same records.</summary>
/// <remarks>Plugins load before every framework, so in game a filter sees the plugin's Edits and none of any framework's.</remarks>
public static class RuleExports
{
    /// <param name="plan">The plan writing every Edit record by record.</param>
    /// <param name="matched">The records each of the project's filtered rules matches.</param>
    /// <param name="ofType">Every record of a type, as the load order leaves it.</param>
    /// <param name="modlist">Resolves the keywords filters name.</param>
    /// <param name="before">The Edits each record has in game before the framework reads it; null for those the plan writes in plugins.</param>
    /// <returns>The plan with those rules' Edits moved to <see cref="ExportPlan.Rules"/>, and a note for each rule left record by record.</returns>
    public static ExportPlan Lift(
        ExportPlan plan, IReadOnlyDictionary<Rule, IReadOnlyList<FormKey>> matched, Func<string, IEnumerable<IRecordContext>> ofType, IModlistContext modlist,
        ILookup<FormKey, Edit>? before = null)
    {
        var writerOf = new Dictionary<AppliedEdit, IWriter>(ReferenceEqualityComparer.Instance);
        foreach (var assignment in plan.Assignments)
        {
            foreach (var edit in assignment.Edits)
            {
                writerOf[edit] = assignment.Writer;
            }
        }
        var byRule = writerOf.Keys.Where(e => e.Origin is ProjectOrigin).ToLookup(e => ((ProjectOrigin)e.Origin).Rule);
        var inPlugins = before ?? writerOf.Where(w => IsPlugin(w.Value)).Select(w => w.Key.Edit).ToLookup(e => e.Target);
        var lifted = new HashSet<AppliedEdit>(ReferenceEqualityComparer.Instance);
        var rules = new List<RuleAssignment>();
        var notes = new List<Problem>();
        foreach (var (rule, records) in matched)
        {
            var edits = byRule[rule].ToList();
            if (edits.Count == 0)
            {
                continue;
            }
            var writers = edits.Select(e => writerOf[e]).Distinct().ToList();
            if (writers is not [var writer])
            {
                notes.Add(new RuleAcrossWriters(records.Count, [.. writers.Select(w => w.Info)]));
                continue;
            }
            if (IsPlugin(writer))
            {
                notes.Add(new RuleAsMatchedNow(records.Count, writer.Info));
                continue;
            }
            var (split, asRead) = Check(rule, records, edits, writer, ofType, modlist, inPlugins);
            if (split is not null)
            {
                notes.Add(split);
                continue;
            }
            var type = RuleScope.RecordTypes(rule.Filter)!.Single();
            if (FilterMeaning.Compare(rule.Filter, asRead!, type) is { } difference)
            {
                notes.Add(new RuleReadsDifferently(records.Count, writer.Info, difference.OnlyOther, difference.OnlyFirst));
            }
            rules.Add(new RuleAssignment(writer, new WrittenRule(rule.Filter, type, Changes(edits, records[0])), edits[0].Origin));
            lifted.UnionWith(edits);
        }
        return plan with
        {
            // a writer left only the project's records to create keeps them
            Assignments = [.. plan.Assignments.Where(a => a.Edits.Count == 0 || a.Edits.Any(e => !lifted.Contains(e))).Select(a => a with { Edits = [.. a.Edits.Where(e => !lifted.Contains(e))] })],
            Rules = rules,
            Notes = notes,
        };
    }

    // why the rule cannot be written as one, else the filter the framework reads it as
    private static (RuleRecordByRecord? Split, RuleFilter? AsRead) Check(
        Rule rule, IReadOnlyList<FormKey> records, List<AppliedEdit> edits, IWriter writer, Func<string, IEnumerable<IRecordContext>> ofType, IModlistContext modlist,
        ILookup<FormKey, Edit> inPlugins)
    {
        if (RuleScope.RecordTypes(rule.Filter) is not { Count: 1 } types)
        {
            return (new RuleRecordByRecord(records.Count, writer.Info, RuleSplitReason.NotOneRecordType), null);
        }
        var first = Changes(edits, records[0]);
        if (records.Any(r => !Changes(edits, r).SequenceEqual(first)))
        {
            return (new RuleRecordByRecord(records.Count, writer.Info, RuleSplitReason.DiffersByRecord), null);
        }
        if (Untrusted.Try(() => writer.AsRead(new WrittenRule(rule.Filter, types.Single(), first))) is not { } asRead)
        {
            return (new RuleRecordByRecord(records.Count, writer.Info, RuleSplitReason.WriterCannotWrite), null);
        }
        var match = asRead.Compile(modlist);
        var inGame = ofType(types.Single()).Where(r => match(EffectiveContext.Of(r, inPlugins[r.FormKey], modlist)) == true).Select(r => r.FormKey).ToHashSet();
        return inGame.SetEquals(records)
            ? (null, asRead)
            : (new RuleRecordByRecord(records.Count, writer.Info, RuleSplitReason.FindsDifferently, inGame.Count), null);
    }

    private static List<Change> Changes(List<AppliedEdit> edits, FormKey record) => [.. edits.Where(e => e.Edit.Target == record).Select(e => e.Edit.Change)];

    private static bool IsPlugin(IWriter writer) => writer.Info.Id is EspWriter.Id or SpriggitWriter.Id;
}
