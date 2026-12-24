// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;

namespace PatchStudio.Core.Games.Skyrim;

internal sealed class SkyrimRecordMutator : IRecordMutator
{
    public bool CanSet(IMajorRecordGetter record, RecordField field) => SkyrimFields.Table.CanSet(record, field);

    public void Set(IMajorRecord record, RecordField field, double value) => SkyrimFields.Table.Set(record, field, value);

    public bool CanSetLink(IMajorRecordGetter record, RecordLink link) => SkyrimLinks.Table.CanSet(record, link);

    public void SetLink(IMajorRecord record, RecordLink link, FormKey? value) => SkyrimLinks.Table.Set(record, link, value);

    public bool CanSetFlag(IMajorRecordGetter record, RecordFlagKind flag) => SkyrimFlags.Table.CanSet(record, flag);

    public void SetFlag(IMajorRecord record, RecordFlagKind flag, bool on) => SkyrimFlags.Table.Set(record, flag, on);

    public bool HasAttachParentSlots(IMajorRecordGetter record) => false;

    public bool HasNamingRules(IMajorRecordGetter record) => false;

    public bool HasObjectTemplates(IMajorRecordGetter record) => false;

    public void RenameObjectTemplates(IMajorRecord record, string from, string to) =>
        throw new ArgumentException($"{record.GetType().Name} has no object templates", nameof(record));

    public void AddNamingRuleEntries(IMajorRecord record, IReadOnlyList<(int Set, int Order, string Text, IReadOnlyList<FormKey> Keywords)> entries) =>
        throw new ArgumentException($"{record.GetType().Name} has no naming rules", nameof(record));

    public bool CanCarry(IMajorRecordGetter record, ObjectModProperty property) => false;

    public void ChangeObjectModProperties(IMajorRecord record, IReadOnlyList<ObjectModProperty> removed, IReadOnlyList<ObjectModProperty> added) =>
        throw new ArgumentException($"{record.GetType().Name} has no object mod properties", nameof(record));

    public bool HasEffects(IMajorRecordGetter record) => SkyrimEffectLists.Has(record);

    public bool HasDescription(IMajorRecordGetter record) => SkyrimDescriptions.Has(record);

    public void SetDescription(IMajorRecord record, string text) => SkyrimDescriptions.Set(record, text);

    public bool HasText(IMajorRecordGetter record, RecordText text, int? index) => SkyrimTexts.Has(record, text, index);

    public void SetText(IMajorRecord record, RecordText text, int? index, string value) => SkyrimTexts.Set(record, text, index, value);

    public void SetEffects(IMajorRecord record, IReadOnlyList<Contract.RecordEffect> effects) => SkyrimEffectLists.Set(record, effects);

    public bool IsRecipe(IMajorRecordGetter record) => record is IConstructibleObjectGetter;

    public bool CanWrite(Contract.RecordCondition condition) => SkyrimRecipes.CanWrite(condition);

    public void SetIngredients(IMajorRecord record, IReadOnlyList<Contract.RecordIngredient> ingredients) => SkyrimRecipes.SetIngredients(record, ingredients);

    public void SetConditions(IMajorRecord record, IReadOnlyList<Contract.RecordCondition> conditions) => SkyrimRecipes.SetConditions(record, conditions);

    public bool HasEntries(IMajorRecordGetter record, Contract.RecordList list) =>
        (record is INpcGetter && list is not (Contract.RecordList.Regions or Contract.RecordList.Categories or Contract.RecordList.Effects or Contract.RecordList.ArmorAddons)) || (record is IRaceGetter && list == Contract.RecordList.Spells)
        || (record is IArmorAddonGetter && list == Contract.RecordList.Races);

    public void ChangeEntries(IMajorRecord record, Contract.RecordList list, IReadOnlyList<(FormKey Form, short Rank)> added, IReadOnlyList<FormKey> removed)
    {
        if (record is IRace race && list == Contract.RecordList.Spells)
        {
            race.ActorEffect ??= [];
            race.ActorEffect.RemoveAll(s => removed.Contains(s.FormKey));
            race.ActorEffect.AddRange(added.Select(a => new FormLink<ISpellRecordGetter>(a.Form)));
            return;
        }
        if (record is IArmorAddon addon && list == Contract.RecordList.Races)
        {
            addon.AdditionalRaces.RemoveAll(r => removed.Contains(r.FormKey));
            addon.AdditionalRaces.AddRange(added.Select(a => new FormLink<IRaceGetter>(a.Form)));
            return;
        }
        if (record is not INpc npc)
        {
            throw new ArgumentException($"{record.GetType().Name} has no {list}", nameof(record));
        }
        switch (list)
        {
            case Contract.RecordList.Factions:
                npc.Factions.RemoveAll(f => removed.Contains(f.Faction.FormKey));
                npc.Factions.AddRange(added.Select(a => new RankPlacement { Faction = new FormLink<IFactionGetter>(a.Form), Rank = (sbyte)Math.Clamp((int)a.Rank, 0, sbyte.MaxValue) }));
                break;
            case Contract.RecordList.Spells:
                npc.ActorEffect ??= [];
                npc.ActorEffect.RemoveAll(s => removed.Contains(s.FormKey));
                npc.ActorEffect.AddRange(added.Select(a => new FormLink<ISpellRecordGetter>(a.Form)));
                break;
            case Contract.RecordList.Perks:
                npc.Perks ??= [];
                npc.Perks.RemoveAll(p => removed.Contains(p.Perk.FormKey));
                // a perk without a rank is taken at rank 1, as the game and SPID give it
                npc.Perks.AddRange(added.Select(a => new PerkPlacement { Perk = new FormLink<IPerkGetter>(a.Form), Rank = (byte)Math.Clamp((int)a.Rank, 1, byte.MaxValue) }));
                break;
            case Contract.RecordList.Packages:
                npc.Packages.RemoveAll(p => removed.Contains(p.FormKey));
                npc.Packages.AddRange(added.Select(a => new FormLink<IPackageGetter>(a.Form)));
                break;
            case Contract.RecordList.Regions:
            case Contract.RecordList.Categories:
            case Contract.RecordList.Effects:
            case Contract.RecordList.ArmorAddons:
            case Contract.RecordList.Races:
            default:
                throw new ArgumentOutOfRangeException(nameof(list), list, null);
        }
    }

    public void ChangeAttachParentSlots(IMajorRecord record, IReadOnlyList<FormKey> added, IReadOnlyList<FormKey> removed) =>
        throw new ArgumentException($"{record.GetType().Name} has no attach parent slots", nameof(record));

    public Func<FormKey, Type, IMajorRecord> NestedOverrides(IMod patch, IModGetter winner)
    {
        var links = ((ISkyrimModGetter)winner).ToImmutableLinkCache();
        return (key, getter) => links.ResolveContext(key, getter).GetOrAddAsOverride((ISkyrimMod)patch);
    }

    public IEnumerable<PatchRecord> Records(IMod patch) =>
        ((ISkyrimMod)patch).EnumerateMajorRecordContexts<IMajorRecord, IMajorRecordGetter>(patch.ToUntypedImmutableLinkCache())
            .Select(c => new PatchRecord(c.Record, PatchRecord.ParentsOf(c), into => c.GetOrAddAsOverride((ISkyrimMod)into), (into, key) => c.DuplicateIntoAsNewRecord((ISkyrimMod)into, key)));

    public bool CanDistributeTo(IMajorRecordGetter record) =>
        record is ILeveledItemGetter or ILeveledNpcGetter or ILeveledSpellGetter or IContainerGetter or IOutfitGetter or INpcGetter;

    public bool HasEntryChances(IMajorRecordGetter record) => false;

    public bool Holds(IMajorRecordGetter record, FormKey item) => record switch
    {
        // TESContainer::GetObjectCount sums the counts in 32 bits
        IContainerGetter container => (container.Items ?? []).Where(e => e.Item.Item.FormKey == item).Aggregate(0, (sum, e) => unchecked(sum + e.Item.Count)) != 0,
        INpcGetter npc => (npc.Items ?? []).Where(e => e.Item.Item.FormKey == item).Aggregate(0, (sum, e) => unchecked(sum + e.Item.Count)) != 0,
        _ => KnownGames.Of(record).Reader.Contents(record).Any(e => e.Item == item),
    };

    public void RemoveItems(IMajorRecord record, Func<FormKey, int?, int?, bool> takes)
    {
        // the game holds a leveled list's levels and counts unsigned
        switch (record)
        {
            case ILeveledItem list:
                list.Entries?.RemoveAll(e => e.Data is { } d && takes(d.Reference.FormKey, (ushort)d.Level, (ushort)d.Count));
                break;
            case ILeveledNpc list:
                list.Entries?.RemoveAll(e => e.Data is { } d && takes(d.Reference.FormKey, (ushort)d.Level, (ushort)d.Count));
                break;
            case ILeveledSpell list:
                list.Entries?.RemoveAll(e => e.Data is { } d && takes(d.Reference.FormKey, (ushort)d.Level, (ushort)d.Count));
                break;
            case IContainer container:
                container.Items?.RemoveAll(e => takes(e.Item.Item.FormKey, null, e.Item.Count));
                break;
            case IOutfit outfit:
                outfit.Items?.RemoveAll(i => takes(i.FormKey, null, null));
                break;
            case INpc npc:
                npc.Items?.RemoveAll(e => takes(e.Item.Item.FormKey, null, e.Item.Count));
                break;
            default:
                throw new NotSupportedException($"Taking entries out of {record.GetType().Name}");
        }
    }

    public void Distribute(IMajorRecord record, DistributeItem distributed)
    {
        var (item, level, count) = (distributed.Item, distributed.Level, distributed.Count);
        switch (record)
        {
            case ILeveledItem list:
                (list.Entries ??= []).Add(new LeveledItemEntry
                {
                    Data = new LeveledItemEntryData { Level = level, Count = (short)count, Reference = new FormLink<IItemGetter>(item) },
                });
                break;
            case ILeveledNpc list:
                (list.Entries ??= []).Add(new LeveledNpcEntry
                {
                    Data = new LeveledNpcEntryData { Level = level, Count = (short)count, Reference = new FormLink<INpcSpawnGetter>(item) },
                });
                break;
            case ILeveledSpell list:
                (list.Entries ??= []).Add(new LeveledSpellEntry
                {
                    Data = new LeveledSpellEntryData { Level = level, Count = (short)count, Reference = new FormLink<ISpellRecordGetter>(item) },
                });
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

    public IEnumerable<FormKey> Addons(IMajorRecordGetter record) => record is IArmorGetter armor ? armor.Armature.Select(a => a.FormKey) : [];

    public void SetBipedSlots(IMajorRecord record, uint flags)
    {
        switch (record)
        {
            case IArmor armor:
                (armor.BodyTemplate ??= new BodyTemplate()).FirstPersonFlags = (BipedObjectFlag)flags;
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
        ((IFormList)record).Items.Add(new FormLink<ISkyrimMajorRecordGetter>(item));

    public void RemoveFromFormList(IMajorRecord record, FormKey item) =>
        ((IFormList)record).Items.RemoveAll(l => l.FormKey == item);

    public FormKey DefineKeyword(IMod patch, string editorId, uint? id)
    {
        var keywords = ((ISkyrimMod)patch).Keywords;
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
        var references = ((ISkyrimMod)patch).ModHeader.MasterReferences;
        references.Clear();
        references.AddRange(masters.Select(m => new MasterReference { Master = m }));
    }

    public void SetHeader(IMod patch, string author, string description)
    {
        var header = ((ISkyrimMod)patch).ModHeader;
        header.Author = author;
        header.Description = description;
    }
}
