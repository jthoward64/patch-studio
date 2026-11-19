// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Access;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.Core.Export;

internal sealed class Fallout4RecordMutator : IRecordMutator
{
    public bool CanSet(IMajorRecordGetter record, RecordField field) => Fallout4Fields.Table.CanSet(record, field);

    public void Set(IMajorRecord record, RecordField field, double value) => Fallout4Fields.Table.Set(record, field, value);

    public bool CanSetLink(IMajorRecordGetter record, RecordLink link) => Fallout4Links.Table.CanSet(record, link);

    public void SetLink(IMajorRecord record, RecordLink link, FormKey? value) => Fallout4Links.Table.Set(record, link, value);

    public bool CanSetFlag(IMajorRecordGetter record, RecordFlagKind flag) => (record, flag) switch
    {
        (IPlacedObjectGetter or IPlacedNpcGetter, RecordFlagKind.InitiallyDisabled) => true,
        (ICellGetter, _) => Enum.TryParse<Cell.Flag>(flag.ToString(), out _),
        _ => false,
    };

    public void SetFlag(IMajorRecord record, RecordFlagKind flag, bool on)
    {
        if (record is IPlacedObject or IPlacedNpc && flag == RecordFlagKind.InitiallyDisabled)
        {
            record.MajorRecordFlagsRaw = on ? record.MajorRecordFlagsRaw | PlacedFlags.InitiallyDisabled : record.MajorRecordFlagsRaw & ~PlacedFlags.InitiallyDisabled;
            return;
        }
        if (record is not ICell cell || !Enum.TryParse<Cell.Flag>(flag.ToString(), out var bit))
        {
            throw new ArgumentException($"{record.GetType().Name} has no {flag}", nameof(flag));
        }
        cell.Flags = on ? cell.Flags | bit : cell.Flags & ~bit;
    }

    public bool HasEntries(IMajorRecordGetter record, Contract.RecordList list) => false;

    public void ChangeEntries(IMajorRecord record, Contract.RecordList list, IReadOnlyList<(FormKey Form, short Rank)> added, IReadOnlyList<FormKey> removed) =>
        throw new ArgumentException($"{record.GetType().Name} has no {list}", nameof(record));

    public bool CanCarry(IMajorRecordGetter record, ObjectModProperty property) => ObjectModPropertyLists.CanCarry(record, property);

    public void ChangeObjectModProperties(IMajorRecord record, IReadOnlyList<ObjectModProperty> removed, IReadOnlyList<ObjectModProperty> added) =>
        ObjectModPropertyLists.Change(record, removed, added);

    public bool HasAttachParentSlots(IMajorRecordGetter record) => record is IWeaponGetter or IArmorGetter or IAObjectModificationGetter;

    public void ChangeAttachParentSlots(IMajorRecord record, IReadOnlyList<FormKey> added, IReadOnlyList<FormKey> removed)
    {
        var slots = record switch
        {
            IWeapon weapon => weapon.AttachParentSlots ??= [],
            IArmor armor => armor.AttachParentSlots ??= [],
            IAObjectModification mod => mod.AttachParentSlots,
            _ => throw new ArgumentException($"{record.GetType().Name} has no attach parent slots", nameof(record)),
        };
        slots.RemoveAll(s => removed.Contains(s.FormKey));
        slots.AddRange(added.Where(a => !slots.Any(s => s.FormKey == a)).Select(a => new FormLink<IKeywordGetter>(a)));
    }

    public Func<FormKey, Type, IMajorRecord> NestedOverrides(IMod patch, IModGetter winner)
    {
        var links = ((IFallout4ModGetter)winner).ToImmutableLinkCache();
        return (key, getter) => links.ResolveContext(key, getter).GetOrAddAsOverride((IFallout4Mod)patch);
    }

    public bool CanDistributeTo(IMajorRecordGetter record) => record is ILeveledItemGetter or IContainerGetter or IOutfitGetter or INpcGetter;

    public void Distribute(IMajorRecord record, FormKey item, short level, short count)
    {
        switch (record)
        {
            case ILeveledItem list:
                (list.Entries ??= []).Add(new LeveledItemEntry { Data = new LeveledItemEntryData { Level = level, Count = count, Reference = new FormLink<IItemGetter>(item) } });
                break;
            case IContainer container:
                (container.Items ??= []).Add(new ContainerEntry { Item = new ContainerItem { Item = new FormLink<IItemGetter>(item), Count = count } });
                break;
            case IOutfit outfit:
                (outfit.Items ??= []).Add(new FormLink<IOutfitTargetGetter>(item));
                break;
            case INpc npc:
                (npc.Items ??= []).Add(new ContainerEntry { Item = new ContainerItem { Item = new FormLink<IItemGetter>(item), Count = count } });
                break;
            default:
                throw new NotSupportedException($"Distribution to {record.GetType().Name}");
        }
    }

    public IEnumerable<FormKey> Addons(IMajorRecordGetter record) =>
        record is IArmorGetter armor ? armor.Armatures.Select(a => a.ArmorAddon.FormKey).Where(k => !k.IsNull) : [];

    public void SetBipedSlots(IMajorRecord record, uint flags)
    {
        switch (record)
        {
            case IArmor armor:
                (armor.BipedBodyTemplate ??= new BipedBodyTemplate()).FirstPersonFlags = (BipedObjectFlag)flags;
                break;
            case IArmorAddon addon:
                (addon.BodyTemplate ??= new BodyTemplate()).FirstPersonFlags = (BipedObjectFlag)flags;
                break;
            default:
                throw new NotSupportedException($"Biped slots on {record.GetType().Name}");
        }
    }

    public bool IsFormList(IMajorRecordGetter record) => record is IFormListGetter;

    public void AddToFormList(IMajorRecord record, FormKey item) =>
        ((IFormList)record).Items.Add(new FormLink<IFallout4MajorRecordGetter>(item));

    public FormKey DefineKeyword(IMod patch, string editorId, uint? id)
    {
        var keywords = ((IFallout4Mod)patch).Keywords;
        if (id is null)
        {
            return keywords.AddNew(editorId).FormKey;
        }
        var keyword = keywords.AddNew(new FormKey(patch.ModKey, id.Value));
        keyword.EditorID = editorId;
        return keyword.FormKey;
    }

    public void SetMasters(IMod patch, IEnumerable<ModKey> masters)
    {
        var references = ((IFallout4Mod)patch).ModHeader.MasterReferences;
        references.Clear();
        references.AddRange(masters.Select(m => new MasterReference { Master = m }));
    }
}
