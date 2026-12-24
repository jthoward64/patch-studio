// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Access;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.Core.Games.Fallout4;

internal sealed class Fallout4RecordMutator : IRecordMutator
{
    public bool CanSet(IMajorRecordGetter record, RecordField field) => Fallout4Fields.Table.CanSet(record, field);

    public void Set(IMajorRecord record, RecordField field, double value) => Fallout4Fields.Table.Set(record, field, value);

    public bool CanSetLink(IMajorRecordGetter record, RecordLink link) => Fallout4Links.Table.CanSet(record, link);

    public void SetLink(IMajorRecord record, RecordLink link, FormKey? value) => Fallout4Links.Table.Set(record, link, value);

    public bool CanSetFlag(IMajorRecordGetter record, RecordFlagKind flag) => Fallout4Flags.Table.CanSet(record, flag);

    public void SetFlag(IMajorRecord record, RecordFlagKind flag, bool on) => Fallout4Flags.Table.Set(record, flag, on);

    public bool HasEffects(IMajorRecordGetter record) => Fallout4EffectLists.Has(record);

    public bool HasDescription(IMajorRecordGetter record) => Fallout4Descriptions.Has(record);

    public void SetDescription(IMajorRecord record, string text) => Fallout4Descriptions.Set(record, text);

    public void SetEffects(IMajorRecord record, IReadOnlyList<Contract.RecordEffect> effects) => Fallout4EffectLists.Set(record, effects);

    public bool IsRecipe(IMajorRecordGetter record) => record is IConstructibleObjectGetter;

    public bool CanWrite(Contract.RecordCondition condition) => Fallout4Recipes.CanWrite(condition);

    public void SetIngredients(IMajorRecord record, IReadOnlyList<Contract.RecordIngredient> ingredients) => Fallout4Recipes.SetIngredients(record, ingredients);

    public void SetConditions(IMajorRecord record, IReadOnlyList<Contract.RecordCondition> conditions) => Fallout4Recipes.SetConditions(record, conditions);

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
                // a perk without a rank is taken at rank 1, as the game gives it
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

    public bool CanCarry(IMajorRecordGetter record, ObjectModProperty property) => ObjectModPropertyLists.CanCarry(record, property);

    public void ChangeObjectModProperties(IMajorRecord record, IReadOnlyList<ObjectModProperty> removed, IReadOnlyList<ObjectModProperty> added) =>
        ObjectModPropertyLists.Change(record, removed, added);

    public bool HasAttachParentSlots(IMajorRecordGetter record) => record is IWeaponGetter or IArmorGetter or IAObjectModificationGetter;

    public bool HasNamingRules(IMajorRecordGetter record) => record is IInstanceNamingRulesGetter;

    public bool CanName(IMajorRecordGetter record) => record is ILeveledItemGetter || RecordNames.Carries(record);

    public void SetName(IMajorRecord record, string? name)
    {
        if (record is ILeveledItem list)
        {
            list.OverrideName = name;
            return;
        }
        RecordNames.Write(record, name);
    }

    public bool HasObjectTemplates(IMajorRecordGetter record) => record is IWeaponGetter or IArmorGetter;

    public void RenameObjectTemplates(IMajorRecord record, string from, string to)
    {
        var names = record switch
        {
            IWeapon weapon => (weapon.ObjectTemplates ?? []).Select(t => t.Name),
            IArmor armor => (armor.ObjectTemplates ?? []).Select(t => t.Name),
            _ => throw new ArgumentException($"{record.GetType().Name} has no object templates", nameof(record)),
        };
        foreach (var name in names.OfType<Mutagen.Bethesda.Strings.TranslatedString>().Where(n => n.String == from))
        {
            name.String = to;
        }
    }

    public void AddNamingRuleEntries(IMajorRecord record, IReadOnlyList<(int Set, int Order, string Text, IReadOnlyList<FormKey> Keywords)> entries) =>
        Fallout4NamingRules.Prepend((IInstanceNamingRules)record, entries);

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
        return (key, getter) => Override(links.ResolveContext(key, getter), (IFallout4Mod)patch);
    }

    public IEnumerable<PatchRecord> Records(IMod patch) =>
        ((IFallout4Mod)patch).EnumerateMajorRecordContexts<IMajorRecord, IMajorRecordGetter>(patch.ToUntypedImmutableLinkCache())
            .Select(c => new PatchRecord(c.Record, PatchRecord.ParentsOf(c), into => Override(c, (IFallout4Mod)into), (into, key) => c.DuplicateIntoAsNewRecord((IFallout4Mod)into, key)));

    private static IMajorRecord Override(IModContext<IFallout4Mod, IFallout4ModGetter, IMajorRecord, IMajorRecordGetter> context, IFallout4Mod into)
    {
        // a quest Mutagen adds itself lacks its dialog conditions and brings every topic
        if (PatchRecord.ParentsOf(context).Prepend(context.Record).OfType<IQuestGetter>().FirstOrDefault() is { } quest && !into.Quests.ContainsKey(quest.FormKey))
        {
            into.Quests.Add((Quest)Fallout4RecordCopy.WithoutChildren(quest));
        }
        return context.GetOrAddAsOverride(into);
    }

    public bool CanDistributeTo(IMajorRecordGetter record) => record is ILeveledItemGetter or ILeveledNpcGetter or IContainerGetter or IOutfitGetter or INpcGetter;

    public bool HasEntryChances(IMajorRecordGetter record) => record is ILeveledItemGetter or ILeveledNpcGetter;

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
                (list.Entries ??= []).Add(new LeveledItemEntry { Data = new LeveledItemEntryData { Level = level, Count = (short)count, ChanceNone = BytePercent.Of(distributed.ChanceNone), Reference = new FormLink<IItemGetter>(item) } });
                break;
            case ILeveledNpc list:
                (list.Entries ??= []).Add(new LeveledNpcEntry { Data = new LeveledNpcEntryData { Level = level, Count = (short)count, ChanceNone = BytePercent.Of(distributed.ChanceNone), Reference = new FormLink<INpcSpawnGetter>(item) } });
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

    public void RemoveFromFormList(IMajorRecord record, FormKey item) =>
        ((IFormList)record).Items.RemoveAll(l => l.FormKey == item);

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

    public void SetHeader(IMod patch, string author, string description)
    {
        var header = ((IFallout4Mod)patch).ModHeader;
        header.Author = author;
        header.Description = description;
    }
}
