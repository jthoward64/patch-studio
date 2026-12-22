// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Patching;

/// <summary>The records a project creates, held in a plugin of the project's own that its actions describe and that is never saved.</summary>
public static class ProjectRecords
{
    /// <summary>The plugin created records belong to until export.</summary>
    public static readonly ModKey Plugin = ModKey.FromFileName("PatchStudioProject.esp");

    private static readonly ConcurrentDictionary<(GameRelease, bool?), uint> Firsts = new();

    /// <summary>The lowest ID the project's own forms take in a plugin of the game: 0x001 where the lower range is allowed, otherwise 0x800.</summary>
    /// <param name="release">The game.</param>
    /// <param name="lowerRange">Whether it is allowed; null for Mutagen's rule for the game and header.</param>
    public static uint First(GameRelease release, bool? lowerRange) =>
        Firsts.GetOrAdd((release, lowerRange), static k => Math.Max(1u, ModFactory.Activator(Plugin, k.Item1).GetDefaultInitialNextFormID(k.Item2)));

    /// <summary>The records the actions create, each once.</summary>
    public static IReadOnlyList<CreateRecord> Created(IEnumerable<ProjectAction> actions) => [.. actions.OfType<CreateRecord>().DistinctBy(c => c.Record)];

    /// <summary>Whether the Edit is on a record the project creates or names one, which only a writer that creates records can write.</summary>
    public static bool Names(Edit edit) => edit.Target.ModKey == Plugin || Forms(edit.Change).Any(f => f.ModKey == Plugin);

    /// <summary>The forms a change names besides its target.</summary>
    internal static IEnumerable<FormKey> Forms(Change change) => change switch
    {
        AddKeyword { Keyword: KeywordForm form } => [form.FormKey],
        RemoveKeyword { Keyword: KeywordForm form } => [form.FormKey],
        DistributeItem item => [item.Item],
        RemoveItem item => [item.Item],
        AddToFormList item => [item.Item],
        RemoveFromFormList item => [item.Item],
        SetLink { Value: { } value } => [value],
        AddAttachParentSlot slot => [slot.Slot],
        AddObjectModProperty { Property.Form: { } form } => [form],
        RemoveObjectModProperty { Property.Form: { } form } => [form],
        SwapObjectModPropertyForm swap => [swap.From, swap.To],
        DropObjectModProperties { Form: { } form } => [form],
        AddEntry entry => [entry.Form],
        RemoveEntry entry => [entry.Form],
        RemoveAttachParentSlot slot => [slot.Slot],
        AddEffect effect => [effect.Effect],
        RemoveEffect effect => [effect.Effect],
        SetEffectValues { Effect: { } effect } => [effect],
        AddToEffectValues effect => [effect.Effect],
        ReplaceLinks replace => [replace.From, replace.To],
        SetIngredient set => [set.Item],
        RemoveIngredient remove => [remove.Item],
        AddCondition add => ConditionForms(add.Condition),
        RemoveCondition remove => ConditionForms(remove.Condition),
        AddNamingRuleEntry entry => entry.Keywords.OfType<KeywordForm>().Select(k => k.FormKey),
        AddKeyword or RemoveKeyword or SetLink or SetRecordFlag or AddObjectModProperty or RemoveObjectModProperty or DropObjectModProperties or SetName or AddNameTag or SetDescription or SetText or SetField or AddToField or MultiplyField or AddBipedSlot or RemoveBipedSlot
            or ClearItems or FrameworkAction or HasTrait or NotTrait or ClearEffects or SetEffectValues or RenameObjectTemplates or CarryField or SetStatRange => [],
    };

    private static IEnumerable<FormKey> ConditionForms(RecordCondition condition) => new[] { condition.Parameter, condition.Global, condition.Reference }.OfType<FormKey>();

    /// <summary>The created records as records of the game, with the types they name.</summary>
    /// <param name="release">The game.</param>
    /// <param name="kinds">The record types the game has.</param>
    /// <param name="created">The records to create.</param>
    /// <param name="problems">Told of a record whose type the game lacks or that cannot stand on its own in a plugin.</param>
    public static IReadOnlyDictionary<FormKey, ResolvedRecord> Build(
        GameRelease release, IReadOnlyList<RecordKind> kinds, IEnumerable<CreateRecord> created, ICollection<Problem> problems)
    {
        var mod = ModFactory.Activator(Plugin, release);
        var records = new Dictionary<FormKey, ResolvedRecord>();
        foreach (var create in created)
        {
            if (kinds.FirstOrDefault(k => k.Name == create.RecordType) is not { } kind
                || Untrusted.Try(() => mod.TryGetTopLevelGroup(kind.Getter)) is not { } group)
            {
                problems.Add(new CannotCreate(create.Record, create.EditorId, create.RecordType));
                continue;
            }
            var record = group.AddNew(create.Record);
            record.EditorID = create.EditorId;
            records[create.Record] = new ResolvedRecord(kind, record, Plugin);
        }
        return records;
    }
}
