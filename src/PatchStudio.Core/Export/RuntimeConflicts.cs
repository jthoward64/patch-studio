// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <summary>Something an export changes that is not so in game.</summary>
/// <param name="Record">The record.</param>
/// <param name="RecordName">Its name, or editor ID when it has none.</param>
/// <param name="Change">What the export changes, such as <c>keyword ArmorHeavy</c>.</param>
/// <param name="UndoneBy">The rule that last changes it; null when nothing applies it.</param>
public sealed record RuntimeConflict(FormKey Record, string RecordName, string Change, RuntimeOrigin? UndoneBy);

public static class RuntimeConflicts
{
    private static readonly HashSet<string> PluginWriters = [EspWriter.Id, SpriggitWriter.Id];

    /// <summary>What an export changes that does not last in game, with the export installed after every other mod.</summary>
    /// <remarks>The game has the plugin's Edits before any runtime framework patches; the frameworks then patch in game order, reading
    /// the rule files installed, the export's among them.</remarks>
    /// <param name="plan">Which writer writes which Edits.</param>
    /// <param name="export">Writes the export into a folder as the user's export will.</param>
    /// <param name="records">The records the Edits target.</param>
    /// <param name="modlist">The modlist exported from.</param>
    /// <param name="modOf">The mod that installs a data file, null for none.</param>
    /// <param name="patchers">The installed patchers, opened again with the export installed.</param>
    /// <param name="recordsOf">Every record of a type, for runtime layers that read across records.</param>
    public static IReadOnlyList<RuntimeConflict> Find(
        ExportPlan plan, Func<string, ExportResult> export, IReadOnlyDictionary<FormKey, IRecordContext> records, IModlistContext modlist, Func<string, string?> modOf,
        IEnumerable<IPatcher> patchers, Func<string, IReadOnlyList<IRecordContext>> recordsOf)
    {
        var planned = plan.Assignments.SelectMany(a => a.Edits.Select(e => (Plugin: PluginWriters.Contains(a.Writer.Info.Id), e.Edit))).ToList();
        if (planned.Count == 0)
        {
            return [];
        }
        var folder = Directory.CreateTempSubdirectory("patchstudio-conflicts-").FullName;
        try
        {
            var installed = new ExportOverlay(modlist, folder, export(folder).Files);
            // the game has the export's plugin Edits on every record before any framework patches
            var plugin = planned.Where(p => p.Plugin).ToLookup(p => p.Edit.Target, p => p.Edit);
            var chain = new RuntimeChain([.. PatcherSessions.Open(patchers, installed).RuntimeLayers], installed, modOf, recordsOf, () => plugin);
            var conflicts = new List<RuntimeConflict>();
            foreach (var edits in planned.GroupBy(p => p.Edit.Target))
            {
                if (!records.TryGetValue(edits.Key, out var record))
                {
                    continue;
                }
                var runtime = chain.Effects(record, chain.Layers.Count);
                var game = EffectiveRecord.Of(record, [.. plugin[edits.Key], .. runtime.Select(e => e.Edit)]);
                var intended = EffectiveRecord.Of(record, edits.Select(e => e.Edit));
                foreach (var change in edits.Select(e => Aspect.Of(e.Edit)).OfType<Aspect>().Distinct())
                {
                    if (!Equals(change.In(intended), change.In(game)))
                    {
                        conflicts.Add(new RuntimeConflict(
                            record.FormKey, record.Name ?? record.EditorId ?? record.FormKey.ToString(), change.Describe(modlist),
                            runtime.LastOrDefault(e => change.Touches(e.Edit))?.Origin as RuntimeOrigin));
                    }
                }
            }
            return conflicts;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // one thing an Edit changes, compared between what the project means and what the game has
    private abstract record Aspect
    {
        public static Aspect? Of(Edit edit) => edit.Change switch
        {
            AddKeyword add => new KeywordAspect(add.Keyword),
            RemoveKeyword remove => new KeywordAspect(remove.Keyword),
            SetName or AddNameTag => new NameAspect(),
            SetField set => new FieldAspect(set.Field),
            AddToField add => new FieldAspect(add.Field),
            MultiplyField multiply => new FieldAspect(multiply.Field),
            SetLink set => new LinkAspect(set.Link),
            SetRecordFlag set => new FlagAspect(set.Flag),
            AddAttachParentSlot add => new AttachParentSlotAspect(add.Slot),
            RemoveAttachParentSlot remove => new AttachParentSlotAspect(remove.Slot),
            AddObjectModProperty add => new ObjectModPropertyAspect(add.Property.Name),
            RemoveObjectModProperty remove => new ObjectModPropertyAspect(remove.Property.Name),
            AddEntry add => new EntryAspect(add.List, add.Form),
            RemoveEntry remove => new EntryAspect(remove.List, remove.Form),
            AddBipedSlot add => new SlotAspect(add.Slot),
            RemoveBipedSlot remove => new SlotAspect(remove.Slot),
            _ => null,
        };

        public abstract object? In(EffectiveRecord record);

        public abstract bool Touches(Edit edit);

        public abstract string Describe(IModlistContext modlist);
    }

    private sealed record KeywordAspect(KeywordRef Keyword) : Aspect
    {
        public override object? In(EffectiveRecord record) => record.Keywords.Contains(Keyword);

        public override bool Touches(Edit edit) => edit.Change switch
        {
            AddKeyword add => add.Keyword == Keyword,
            RemoveKeyword remove => remove.Keyword == Keyword,
            _ => false,
        };

        public override string Describe(IModlistContext modlist) => "keyword " + Keyword switch
        {
            KeywordForm form => modlist.KeywordEditorId(form.FormKey) ?? form.FormKey.ToString(),
            RuntimeKeyword runtime => runtime.EditorId,
            _ => Keyword.ToString(),
        };
    }

    private sealed record NameAspect : Aspect
    {
        public override object? In(EffectiveRecord record) => record.Name;

        public override bool Touches(Edit edit) => edit.Change is SetName or AddNameTag;

        public override string Describe(IModlistContext modlist) => "name";
    }

    private sealed record FieldAspect(RecordField Field) : Aspect
    {
        public override object? In(EffectiveRecord record) => record.Fields.TryGetValue(Field, out var value) ? value : null;

        public override bool Touches(Edit edit) => edit.Change switch
        {
            SetField set => set.Field == Field,
            AddToField add => add.Field == Field,
            MultiplyField multiply => multiply.Field == Field,
            _ => false,
        };

        public override string Describe(IModlistContext modlist) => Field.ToString();
    }

    private sealed record LinkAspect(RecordLink Link) : Aspect
    {
        public override object? In(EffectiveRecord record) => record.Links.TryGetValue(Link, out var value) ? value : null;

        public override bool Touches(Edit edit) => edit.Change is SetLink set && set.Link == Link;

        public override string Describe(IModlistContext modlist) => Link.ToString();
    }

    private sealed record FlagAspect(RecordFlagKind Flag) : Aspect
    {
        public override object? In(EffectiveRecord record) => record.Flags.TryGetValue(Flag, out var on) ? on : null;

        public override bool Touches(Edit edit) => edit.Change is SetRecordFlag set && set.Flag == Flag;

        public override string Describe(IModlistContext modlist) => Flag.ToString();
    }

    private sealed record EntryAspect(RecordList List, FormKey Form) : Aspect
    {
        public override object? In(EffectiveRecord record) => record.Entries.TryGetValue(List, out var entries) ? entries.Contains(Form) : null;

        public override bool Touches(Edit edit) => edit.Change is AddEntry add ? add.List == List && add.Form == Form : edit.Change is RemoveEntry remove && remove.List == List && remove.Form == Form;

        public override string Describe(IModlistContext modlist) => $"{List} {Form}";
    }

    private sealed record AttachParentSlotAspect(FormKey Slot) : Aspect
    {
        public override object? In(EffectiveRecord record) => record.AttachParentSlots?.Contains(Slot);

        public override bool Touches(Edit edit) => (edit.Change is AddAttachParentSlot add && add.Slot == Slot) || (edit.Change is RemoveAttachParentSlot remove && remove.Slot == Slot);

        public override string Describe(IModlistContext modlist) => $"attach parent slot {modlist.KeywordEditorId(Slot) ?? Slot.ToString()}";
    }

    private sealed record ObjectModPropertyAspect(string Name) : Aspect
    {
        public override object? In(EffectiveRecord record) =>
            record.ObjectModProperties is { } properties ? string.Join(';', properties.Where(p => p.Name == Name)) : null;

        public override bool Touches(Edit edit) =>
            (edit.Change is AddObjectModProperty add && add.Property.Name == Name) || (edit.Change is RemoveObjectModProperty remove && remove.Property.Name == Name);

        public override string Describe(IModlistContext modlist) => $"object mod property {Name}";
    }

    private sealed record SlotAspect(int Slot) : Aspect
    {
        public override object? In(EffectiveRecord record) => record.BipedSlots?.Contains(Slot);

        public override bool Touches(Edit edit) => edit.Change switch
        {
            AddBipedSlot add => add.Slot == Slot,
            RemoveBipedSlot remove => remove.Slot == Slot,
            _ => false,
        };

        public override string Describe(IModlistContext modlist) => $"slot {Slot}";
    }
}
