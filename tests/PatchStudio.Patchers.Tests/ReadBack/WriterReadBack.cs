// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using Shouldly;

namespace PatchStudio.Patchers.Tests.ReadBack;

/// <summary>Writes Edits and rules with a patcher's writer, then opens the patcher again with what it wrote installed.</summary>
/// <param name="patcher">The patcher's ID.</param>
/// <param name="modlist">Makes the modlist as it is before the write; called again for the one read back.</param>
internal sealed class WriterReadBack(string patcher, Func<TestModlist> modlist)
{
    public const string Group = "Group";

    /// <summary>The written files' text, by data path.</summary>
    public Dictionary<string, string> Written { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Writes each plugin's records in a request of its own, as an export does for a writer that does not take every Edit at once, then the rules
    /// in one; each Edit must be one the writer can express and nothing may be refused.</summary>
    public IWriter Write(IReadOnlyList<(IMajorRecordGetter Record, Change Change)> edits, IReadOnlyList<WrittenRule>? rules = null)
    {
        var before = modlist();
        var writer = BuiltPatchers.Open(patcher, before).Writers.ShouldHaveSingleItem();
        var records = edits.Select(e => e.Record).DistinctBy(r => r.FormKey).ToDictionary(r => r.FormKey, before.Context);
        foreach (var (record, change) in edits)
        {
            writer.CanExpress(new Edit(record.FormKey, change), records[record.FormKey]).ShouldBeTrue($"{writer.Info.Id} cannot express {change} on {record.EditorID}");
        }
        foreach (var rule in rules ?? [])
        {
            writer.AsRead(rule).ShouldNotBeNull($"{writer.Info.Id} cannot write {rule.Filter}");
        }
        using var output = new TempTree();
        var requests = writer.Info.OneFile
            ? edits.GroupBy(_ => (ModKey?)null)
            : edits.GroupBy(e => (ModKey?)e.Record.FormKey.ModKey);
        var files = new List<string>();
        foreach (var request in requests)
        {
            var result = writer.Write(new WriteRequest(
                [.. request.Select(e => new Edit(e.Record.FormKey, e.Change))], records, before, output.Root, request.Key is { } plugin ? $"{Group} - {plugin.FileName}" : "Out", Group, request.Key));
            result.Problems.ShouldBeEmpty();
            files.AddRange(result.Files);
        }
        if (rules is { Count: > 0 })
        {
            var result = writer.Write(new WriteRequest([], records, before, output.Root, "Rules", Group, Rules: rules));
            result.Problems.ShouldBeEmpty();
            files.AddRange(result.Files);
        }
        foreach (var file in files.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            Written[file] = File.ReadAllText(output.Path(file));
        }
        return writer;
    }

    /// <summary>The modlist with the written files installed.</summary>
    public TestModlist Installed()
    {
        var after = modlist();
        foreach (var (path, text) in Written)
        {
            after.Files[path] = text;
        }
        return after;
    }

    /// <summary>Every record written for comes back from the patcher's runtime layers with exactly the changes written for it, and nothing it wrote is a problem.</summary>
    /// <param name="edits">The Edits written.</param>
    /// <param name="connect">Hands a layer reading across records the records it reads.</param>
    public void ShouldExpandAsWritten(IReadOnlyList<(IMajorRecordGetter Record, Change Change)> edits, Func<TestModlist, IRuntimeRecords>? connect = null)
    {
        var after = Installed();
        var layers = BuiltPatchers.Open(patcher, after).RuntimeLayers;
        layers.ShouldNotBeEmpty();
        foreach (var layer in layers)
        {
            layer.Problems.ShouldBeEmpty();
            if (connect is not null && layer.Info.Reads is { Count: > 0 })
            {
                layer.Connect(connect(after));
            }
        }
        foreach (var written in edits.GroupBy(e => e.Record.FormKey))
        {
            var record = after.Context(written.First().Record);
            var read = layers.SelectMany(l => l.ExpandDeclared(record)).Select(e => e.Change).ToList();
            // a writer may say a name change as the name it leaves
            EffectiveContext.Of(record, [.. read.Where(Names).Select(c => new Edit(record.FormKey, c))], after).Name
                .ShouldBe(EffectiveContext.Of(record, [.. written.Where(e => Names(e.Change)).Select(e => new Edit(record.FormKey, e.Change))], after).Name);
            read.Where(c => !Names(c)).ShouldBe([.. written.Select(e => e.Change).Where(c => !Names(c))], ignoreOrder: true, $"{written.First().Record.EditorID} read back otherwise from {string.Join("\n", Written.Values)}\nread as {string.Join("\n", layers.SelectMany(l => l.Rules).Select(r => $"{Text(r.Filter)} => {string.Join(", ", r.Changes)}"))}");
        }
    }

    /// <summary>The patcher's importer brings in exactly the Edits written, for a patcher whose files are imported rather than run.</summary>
    /// <param name="edits">The Edits written.</param>
    public void ShouldImportAsWritten(IReadOnlyList<(IMajorRecordGetter Record, Change Change)> edits)
    {
        var imported = BuiltPatchers.Open(patcher, Installed()).Importers.ShouldHaveSingleItem().Import();
        imported.Skipped.ShouldBeEmpty();
        imported.Edits.ShouldBe([.. edits.Select(e => new Edit(e.Record.FormKey, e.Change))], ignoreOrder: true, string.Join("\n", Written.Values));
    }

    /// <summary>The patcher gives each record exactly the changes of the written rules whose filter, as the writer says the patcher reads it, matches it;
    /// each rule matches at least one of the records and misses at least one.</summary>
    /// <param name="writer">The writer the rules were written with.</param>
    /// <param name="rules">The rules written.</param>
    /// <param name="records">Records to try the rules on.</param>
    /// <param name="connect">Hands a layer reading across records the records it reads.</param>
    public void ShouldApplyRulesAsRead(IWriter writer, IReadOnlyList<WrittenRule> rules, IReadOnlyList<IMajorRecordGetter> records, Func<TestModlist, IRuntimeRecords>? connect = null)
    {
        var after = Installed();
        var layers = BuiltPatchers.Open(patcher, after).RuntimeLayers;
        foreach (var layer in layers)
        {
            layer.Problems.ShouldBeEmpty();
            if (connect is not null && layer.Info.Reads is { Count: > 0 })
            {
                layer.Connect(connect(after));
            }
        }
        var readings = rules.Select(r => (Rule: r, Filter: writer.AsRead(r)!)).ToList();
        foreach (var (rule, filter) in readings)
        {
            var matched = records.Select(r => filter.Matches(after.Context(r), after)).ToList();
            matched.ShouldContain(true, $"{Text(filter)} matches none of the records");
            matched.ShouldContain(false, $"{Text(filter)} matches every record");
        }
        foreach (var record in records)
        {
            var context = after.Context(record);
            List<Change> read = [.. layers.SelectMany(l => l.ExpandDeclared(context)).Select(e => e.Change)];
            List<Change> given = [.. readings.Where(r => r.Filter.Matches(context, after) == true).SelectMany(r => r.Rule.Changes)];
            var message = $"{record.EditorID} from {string.Join("\n", Written.Values)}";
            // a keyword taken off a record without it changes nothing, so a patcher may leave it out
            Leaves(context, read, after).KeywordRefs.ShouldBe(Leaves(context, given, after).KeywordRefs, ignoreOrder: true, message);
            Leaves(context, read, after).Name.ShouldBe(Leaves(context, given, after).Name, message);
            read.Where(c => !Names(c) && !Keywords(c)).Distinct().ShouldBe([.. given.Where(c => !Names(c) && !Keywords(c)).Distinct()], ignoreOrder: true, message);
        }
    }

    /// <summary>The patcher reads the written rules back with exactly the filters the writer says it reads them with, the changes the same, one rule per line
    /// however the writer splits them; for a patcher whose rules carry the filters it applies.</summary>
    public void ShouldReadFiltersAsWritten(IWriter writer, IReadOnlyList<WrittenRule> rules)
    {
        var layers = BuiltPatchers.Open(patcher, Installed()).RuntimeLayers;
        var read = layers.SelectMany(l => l.Rules).Where(r => r.Source?.Path.Contains("Rules", StringComparison.OrdinalIgnoreCase) == true).ToList();
        read.SelectMany(r => r.Changes.Select(c => $"{Text(r.Filter)} => {c}"))
            .ShouldBe([.. rules.SelectMany(r => r.Changes.Select(c => $"{Text(writer.AsRead(r)!)} => {c}"))], ignoreOrder: true, string.Join("\n", Written.Values));
    }

    private static bool Names(Change change) => change is SetName or AddNameTag;

    private static bool Keywords(Change change) => change is AddKeyword or RemoveKeyword;

    private static EffectiveContext Leaves(IRecordContext record, IEnumerable<Change> changes, TestModlist modlist) =>
        EffectiveContext.Of(record, [.. changes.Select(c => new Edit(record.FormKey, c))], modlist);

    private static string Text(RuleFilter filter) => filter switch
    {
        AllOf all => $"all({string.Join(", ", all.Filters.Select(Text))})",
        AnyOf any => $"any({string.Join(", ", any.Filters.Select(Text))})",
        Negated negated => $"not({Text(negated.Filter)})",
        _ => filter.ToString(),
    };
}
