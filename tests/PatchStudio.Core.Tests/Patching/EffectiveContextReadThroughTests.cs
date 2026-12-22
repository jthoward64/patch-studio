// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class EffectiveContextReadThroughTests
{
    private static readonly SkyrimMod Master = Made();
    private static readonly TestModlist Modlist = new(GameRelease.SkyrimSE, Master);
    private static readonly SamplePools Pools = new([.. Master.Keywords.Select(k => k.FormKey)], [.. Master.Keywords.Select(k => k.EditorID!)]);

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(3u)]
    [InlineData(4u)]
    [InlineData(5u)]
    [InlineData(6u)]
    public void AContextReadingThroughUntilChangedReadsAsOneCopyingItsRecordWholeAfterEveryChange(uint seed)
    {
        var random = new Lcg(seed);
        var kinds = new HashSet<Type>();
        for (var round = 0; round < 300; round++)
        {
            var loaded = new SampleRecord(random, Pools, Master.Armors.First(), Modlist.FindKeyword);
            // over a record as the load order leaves it, or over one as earlier changes leave it, as a framework layer is handed it
            IRecordContext below = random.Next(2) == 0
                ? loaded
                : EffectiveContext.Of(loaded, [.. Enumerable.Range(0, random.Next(6)).Select(_ => new Edit(loaded.FormKey, Pools.Change(random)))], Modlist);
            var reading = new EffectiveContext(below, Modlist);
            var copying = new EffectiveContext(new FrozenRecord(below, Pools.EditorIds, ReferenceEquals(below, loaded)), Modlist);
            Read(reading).ShouldBe(Read(copying), $"round {round}, before any change");
            for (var step = 0; step < 12; step++)
            {
                var change = Pools.Change(random);
                kinds.Add(change.GetType());
                reading.Apply(change).ShouldBe(copying.Apply(change), $"round {round}, {change.GetType().Name}");
                Read(reading).ShouldBe(Read(copying), $"round {round}, after {change.GetType().Name}");
            }
        }
        kinds.ShouldBe(typeof(Change).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Change)) && !t.IsAbstract), ignoreOrder: true);
    }

    // every member a reader can ask, each as text
    private static List<string> Read(EffectiveContext context)
    {
        List<string> read =
        [
            $"{context.FormKey} {context.Plugin} {context.RecordType} {context.EditorId} {context.Name} {context.Changes}",
            $"base {context.Base.FormKey} record {context.Record.FormKey}",
            $"keywords {Set(context.Keywords)} refs {Set(context.KeywordRefs)}",
            $"slots {Set(context.BipedSlots)} attach {Set(context.AttachParentSlots)} effect keywords {Set(context.EffectKeywords)}",
            $"properties {List(context.ObjectModProperties)} conditions {List(context.Conditions?.Select(c => (c.Function, c.Parameter, c.Operator, c.Value, c.Global, c.Or, c.Source, c.RunOn, c.Reference)))} ingredients {List(context.Ingredients)}",
            $"naming {List(context.NamingRuleEntries.Select(e => $"{e.Set} {e.Text} {List(e.Keywords)} {e.Order}"))}",
            $"naming sets {List(context.NamingRuleSets?.Select(s => List(s.Select(n => $"{n.Text} {List(n.Keywords)}"))))}",
            $"form list {List(context.FormListItems)} items {List(context.Items)} effects {List(context.Effects)}",
            $"changed fields {Map(context.ChangedFields)} links {Map(context.ChangedLinks)} flags {Map(context.ChangedFlags)}",
            $"changed lists {List(context.ChangedLists.Order())} replaced {Map(context.Replaced)} texts {Map(context.ChangedTexts)} stats {Map(context.StatRanges)}",
            // lowered editor IDs are searched only, so compared in any order
            $"editor IDs {Set(context.KeywordEditorIds)} lowered {Set(context.LoweredKeywordEditorIds)}",
            $"lowered {context.LoweredEditorId} {context.LoweredName}",
        ];
        read.AddRange(Enum.GetValues<RecordField>().Select(f => $"{f} {context.Field(f)?.ToString(CultureInfo.InvariantCulture)}"));
        read.AddRange(Enum.GetValues<RecordLink>().Select(l => $"{l} {context.Link(l)}"));
        read.AddRange(Enum.GetValues<RecordFlagKind>().Select(f => $"{f} {context.Flag(f)}"));
        read.AddRange(Enum.GetValues<RecordList>().Select(l => $"{l} {Set(context.Entries(l))}"));
        read.AddRange(Enum.GetValues<RecordTrait>().Select(t => $"{t} {context.Trait(t)}"));
        read.AddRange(Enum.GetValues<RecordText>().SelectMany(t => new int?[] { null, 0, 1 }.Select(i => $"{t} {i} {context.Text(t, i)}")));
        read.AddRange(Pools.EditorIds.Select(id => $"has {id} {context.HasKeyword(id)}"));
        read.AddRange(Pools.Keywords.Select((k, i) =>
            $"any of {i} {new AnyOf([new HasKeyword(new KeywordForm(k)), new HasKeyword(new KeywordForm(Pools.Keywords[(i + 1) % Pools.Keywords.Count]))]).Compile(Modlist)(context)}"));
        read.Add($"any of all {new AnyOf([.. Pools.Keywords.Select(k => new HasKeyword(new KeywordForm(k)))]).Compile(Modlist)(context)}");
        return read;
    }

    private static string Set<T>(IEnumerable<T>? set) => set is null ? "null" : string.Join(',', set.Select(i => i!.ToString()).Order(StringComparer.Ordinal));

    private static string List<T>(IEnumerable<T>? list) => list is null ? "null" : string.Join(',', list.Select(i => i!.ToString()));

    private static string Map<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> map) => Set(map.Select(p => $"{p.Key}={p.Value}"));

    private static SkyrimMod Made()
    {
        var master = new SkyrimMod(ModKey.FromFileName("ReadThrough.esm"), SkyrimRelease.SkyrimSE);
        foreach (var editorId in new[] { "KwOne", "KwTwo", "KwThree", "KwFour", "KwFive" })
        {
            master.Keywords.AddNew(editorId);
        }
        master.Armors.AddNew("Sampled");
        return master;
    }
}
