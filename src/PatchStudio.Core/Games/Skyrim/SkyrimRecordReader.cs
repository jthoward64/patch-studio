// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Import;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Games.Skyrim;

internal sealed class SkyrimRecordReader : IRecordReader
{
    public double? Get(IMajorRecordGetter record, RecordField field) => SkyrimFields.Table.Get(record, field);

    public double Stored(IMajorRecordGetter record, RecordField field, double value) => SkyrimFields.Table.Stored(record, field, value);

    public FormKey? Link(IMajorRecordGetter record, RecordLink link) => SkyrimLinks.Table.Form(record, link);

    public bool HasLink(IMajorRecordGetter record, RecordLink link) => SkyrimLinks.Table.Has(record, link);

    public bool? Flag(IMajorRecordGetter record, RecordFlagKind flag) => SkyrimFlags.Table.Get(record, flag);

    public IEnumerable<(FormKey Cell, FormKey Worldspace)> ExteriorCells(IModGetter mod) =>
        mod.EnumerateMajorRecords<IWorldspaceGetter>().SelectMany(w => w.EnumerateMajorRecords<ICellGetter>().Select(c => (c.FormKey, w.FormKey)));

    public IEnumerable<PlacedReference> PlacedReferences(IModGetter mod)
    {
        foreach (var cell in mod.EnumerateMajorRecords<ICellGetter>())
        {
            foreach (var placed in cell.Persistent.Concat(cell.Temporary))
            {
                switch (placed)
                {
                    case IPlacedObjectGetter reference:
                        yield return new PlacedReference(reference.FormKey, reference.Base.FormKey, cell.FormKey, PlacedKinds.ObjectReference);
                        break;
                    case IPlacedNpcGetter reference:
                        yield return new PlacedReference(reference.FormKey, reference.Base.FormKey, cell.FormKey, PlacedKinds.Npc);
                        break;
                    default:
                        break;
                }
            }
        }
    }

    public IReadOnlySet<FormKey>? AttachParentSlots(IMajorRecordGetter record) => null;

    public IReadOnlyList<Contract.RecordEffect>? Effects(IMajorRecordGetter record) => SkyrimEffectLists.Of(record);

    public IReadOnlyList<ObjectModProperty>? ObjectModProperties(IMajorRecordGetter record) => null;

    // Skyrim's condition data has a class per function
    public IReadOnlyList<Contract.RecordCondition>? Conditions(IMajorRecordGetter record) => SkyrimRecipes.Conditions(record);

    public IReadOnlyList<Contract.RecordIngredient>? Ingredients(IMajorRecordGetter record) => SkyrimRecipes.Ingredients(record);

    public string? Text(IMajorRecordGetter record, Contract.Edits.RecordText text, int? index) => SkyrimTexts.Of(record, text, index);

    public string? Trait(IMajorRecordGetter record, Contract.RecordTrait trait) => (record, trait) switch
    {
        (_, Contract.RecordTrait.Description) => SkyrimDescriptions.Of(record),
        (IArmorGetter { BodyTemplate: { } body }, Contract.RecordTrait.ArmorType) => body.ArmorType.ToString(),
        (IArmorGetter armor, Contract.RecordTrait.Enchanted) => Flag(!armor.ObjectEffect.IsNull),
        (IWeaponGetter weapon, Contract.RecordTrait.Enchanted) => Flag(!weapon.ObjectEffect.IsNull),
        (IArmorGetter armor, Contract.RecordTrait.Templated) => Flag(!armor.TemplateArmor.IsNull),
        (IWeaponGetter weapon, Contract.RecordTrait.Templated) => Flag(!weapon.Template.IsNull),
        (IWeaponGetter { Data: { } data }, Contract.RecordTrait.WeaponAnimation) => data.AnimationType.ToString(),
        (IAmmunitionGetter ammo, Contract.RecordTrait.Bolt) => Flag(!ammo.Flags.HasFlag(Ammunition.Flag.NonBolt)),
        (ICellGetter cell, Contract.RecordTrait.InteriorCell) => Flag(cell.Flags.HasFlag(Cell.Flag.IsInteriorCell)),
        (INpcGetter npc, Contract.RecordTrait.Female) => Flag(npc.Configuration.Flags.HasFlag(NpcConfiguration.Flag.Female)),
        (INpcGetter npc, Contract.RecordTrait.Unique) => Flag(npc.Configuration.Flags.HasFlag(NpcConfiguration.Flag.Unique)),
        (INpcGetter npc, Contract.RecordTrait.Summonable) => Flag(npc.Configuration.Flags.HasFlag(NpcConfiguration.Flag.Summonable)),
        (INpcGetter npc, Contract.RecordTrait.PcLevelMult) => Flag(npc.Configuration.Level is IPcLevelMultGetter),
        (IRaceGetter race, Contract.RecordTrait.Child) => Flag(race.Flags.HasFlag(Race.Flag.Child)),
        (IRaceGetter race, Contract.RecordTrait.MaleSkeletonModel) => race.SkeletalModel?.Male?.File.GivenPath,
        (IRaceGetter race, Contract.RecordTrait.FemaleSkeletonModel) => race.SkeletalModel?.Female?.File.GivenPath,
        (IModeledGetter { Model: { } model }, Contract.RecordTrait.Model) => model.File.GivenPath,
        (IIngestibleGetter potion, Contract.RecordTrait.Poison) => Flag(potion.Flags.HasFlag(Ingestible.Flag.Poison)),
        (IIngestibleGetter potion, Contract.RecordTrait.Food) => Flag(potion.Flags.HasFlag(Ingestible.Flag.FoodItem) && !potion.Flags.HasFlag(Ingestible.Flag.Poison)),
        (IIngredientGetter ingredient, Contract.RecordTrait.Food) => Flag(ingredient.Flags.HasFlag(Ingredient.Flag.FoodItem)),
        (IBookGetter book, Contract.RecordTrait.BookTeaches) => book.Teaches switch
        {
            IBookSpellGetter => "Spell",
            IBookSkillGetter => "Skill",
            _ => "Nothing",
        },
        (ISoulGemGetter gem, Contract.RecordTrait.SoulCapacity) => Number((int)gem.MaximumCapacity),
        (ISoulGemGetter gem, Contract.RecordTrait.ContainedSoul) => Number((int)gem.ContainedSoul),
        (ISoulGemGetter gem, Contract.RecordTrait.HoldsNpcSoul) => Flag(gem.MajorFlags.HasFlag(SoulGem.MajorFlag.CanHoldNpcSoul)),
        (ISpellGetter spell, Contract.RecordTrait.CastType) => Number((int)spell.CastType),
        (ISpellGetter spell, Contract.RecordTrait.Delivery) => Number((int)spell.TargetType),
        (ISpellGetter spell, Contract.RecordTrait.SpellType) => Number((int)spell.Type),
        (IScrollGetter scroll, Contract.RecordTrait.CastType) => Number((int)scroll.CastType),
        (IScrollGetter scroll, Contract.RecordTrait.Delivery) => Number((int)scroll.TargetType),
        (IScrollGetter scroll, Contract.RecordTrait.SpellType) => Number((int)scroll.Type),
        (IObjectEffectGetter enchantment, Contract.RecordTrait.CastType) => Number((int)enchantment.CastType),
        (IObjectEffectGetter enchantment, Contract.RecordTrait.Delivery) => Number((int)enchantment.TargetType),
        (IObjectEffectGetter enchantment, Contract.RecordTrait.SpellType) => Number((int)enchantment.EnchantType),
        (IMagicEffectGetter effect, Contract.RecordTrait.CastType) => Number((int)effect.CastType),
        (IMagicEffectGetter effect, Contract.RecordTrait.Delivery) => Number((int)effect.TargetType),
        (IMagicEffectGetter effect, Contract.RecordTrait.Hostile) => Flag(effect.Flags.HasFlag(MagicEffect.Flag.Hostile)),
        (IMagicEffectGetter effect, Contract.RecordTrait.DispelWithKeywords) => Flag(effect.Flags.HasFlag(MagicEffect.Flag.DispelWithKeywords)),
        (IMagicEffectGetter effect, Contract.RecordTrait.ResistValue) => Number((int)effect.ResistValue),
        _ => null,
    };

    public IReadOnlySet<FormKey>? Entries(IMajorRecordGetter record, Contract.RecordList list) => (record, list) switch
    {
        (INpcGetter npc, Contract.RecordList.Factions) => Set(npc.Factions.Select(f => f.Faction.FormKey)),
        (INpcGetter npc, Contract.RecordList.Spells) => Set((npc.ActorEffect ?? []).Select(s => s.FormKey)),
        (INpcGetter npc, Contract.RecordList.Perks) => Set((npc.Perks ?? []).Select(p => p.Perk.FormKey)),
        (INpcGetter npc, Contract.RecordList.Packages) => Set(npc.Packages.Select(p => p.FormKey)),
        (IRaceGetter race, Contract.RecordList.Spells) => Set((race.ActorEffect ?? []).Select(s => s.FormKey)),
        (ICellGetter cell, Contract.RecordList.Regions) => Set((cell.Regions ?? []).Select(r => r.FormKey)),
        (IArmorGetter armor, Contract.RecordList.ArmorAddons) => Set(armor.Armature.Select(a => a.FormKey)),
        (IArmorAddonGetter addon, Contract.RecordList.Races) => Set(addon.AdditionalRaces.Select(r => r.FormKey)),
        (_, Contract.RecordList.Effects) => Effects(record) is { } effects ? Set(effects.Select(e => e.Effect).OfType<FormKey>()) : null,
        _ => null,
    };

    public IReadOnlyDictionary<FormKey, int>? FactionRanks(IMajorRecordGetter record) =>
        record is INpcGetter npc ? npc.Factions.GroupBy(f => f.Faction.FormKey).ToDictionary(g => g.Key, g => (int)g.First().Rank) : null;

    private static string Flag(bool value) => value ? "true" : "false";

    private static string Number(int value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static HashSet<FormKey> Set(IEnumerable<FormKey> forms) => [.. forms];

    public IReadOnlyList<(FormKey Item, short Level, short Count)> Contents(IMajorRecordGetter record) => record switch
    {
        ILeveledItemGetter list => [.. (list.Entries ?? []).Select(e => e.Data).OfType<ILeveledItemEntryDataGetter>().Select(d => (d.Reference.FormKey, d.Level, d.Count))],
        ILeveledNpcGetter list => [.. (list.Entries ?? []).Select(e => e.Data).OfType<ILeveledNpcEntryDataGetter>().Select(d => (d.Reference.FormKey, d.Level, d.Count))],
        ILeveledSpellGetter list => [.. (list.Entries ?? []).Select(e => e.Data).OfType<ILeveledSpellEntryDataGetter>().Select(d => (d.Reference.FormKey, d.Level, d.Count))],
        IContainerGetter container => [.. (container.Items ?? []).Select(e => (e.Item.Item.FormKey, (short)1, (short)e.Item.Count))],
        IOutfitGetter outfit => [.. (outfit.Items ?? []).Select(i => (i.FormKey, (short)1, (short)1))],
        INpcGetter npc => [.. (npc.Items ?? []).Select(e => (e.Item.Item.FormKey, (short)1, (short)e.Item.Count))],
        _ => [],
    };

    public IReadOnlyList<FormKey> FormListItems(IMajorRecordGetter record) =>
        record is IFormListGetter list ? [.. list.Items.Select(i => i.FormKey)] : [];

    public string? Type(IMajorRecordGetter record) => record switch
    {
        IArmorGetter { BodyTemplate: { } body } => body.ArmorType.ToString(),
        IWeaponGetter { Data: { } data } => data.AnimationType.ToString(),
        _ => null,
    };

    public IReadOnlyList<FormKey> Addons(IMajorRecordGetter record) =>
        record is IArmorGetter armor ? [.. armor.Armature.Select(a => a.FormKey)] : [];

    public FormKey? Template(IMajorRecordGetter record) => record is IArmorGetter { TemplateArmor.IsNull: false } armor ? armor.TemplateArmor.FormKey : null;

    public IReadOnlyList<string> WorldModels(IMajorRecordGetter record) =>
        record is IArmorAddonGetter addon ? [.. Models(addon.WorldModel).OfType<string>().Where(m => m.Length > 0)] : [];

    public IReadOnlySet<FormKey> Races(IMajorRecordGetter record) =>
        record is IArmorAddonGetter addon ? addon.AdditionalRaces.Select(r => r.FormKey).Append(addon.Race.FormKey).Where(r => !r.IsNull).ToHashSet() : [];

    public string? Meshes(IMajorRecordGetter record, bool textures) => record switch
    {
        IArmorAddonGetter a => MeshKey.Of(
            [.. Models(a.WorldModel), .. Models(a.FirstPersonModel)],
            textures ? [.. Overrides(a.WorldModel), .. Overrides(a.FirstPersonModel), .. Forms(a.TextureSwapList), .. Forms(a.SkinTexture)] : []),
        IArmorGetter => null,
        IModeledGetter { Model: { } model } => MeshKey.Of([Path(model)], textures ? Overrides(model) : []),
        _ => null,
    };

    private static string? Path(IModelGetter? model) => model?.File.DataRelativePath.Path;

    private static IEnumerable<string?> Models(IGenderedItemGetter<IModelGetter?>? models) => [Path(models?.Male), Path(models?.Female)];

    private static IEnumerable<string> Overrides(IGenderedItemGetter<IModelGetter?>? models) => [.. Overrides(models?.Male), .. Overrides(models?.Female)];

    private static IEnumerable<string> Overrides(IModelGetter? model) =>
        model?.AlternateTextures?.Select(t => $"{Path(model)}>{t.Name}:{t.Index}:{t.NewTexture.FormKey}") ?? [];

    private static IEnumerable<string> Forms<T>(IGenderedItemGetter<IFormLinkNullableGetter<T>>? forms) where T : class, Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter =>
        forms is null ? [] : new[] { forms.Male, forms.Female }.Where(f => !f.IsNull).Select(f => f.FormKey.ToString());
}
