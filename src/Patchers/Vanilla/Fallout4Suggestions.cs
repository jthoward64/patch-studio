// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>Vanilla keywords a Fallout 4 item's record type and slots call for.</summary>
/// <remarks>Only slots that name one body part are used; which head and torso slots vanilla tags how is not known here.</remarks>
internal sealed class Fallout4Suggestions(IReadOnlyList<KeywordTrait> traits) : IRecipe
{
    private readonly Dictionary<string, KeywordTrait> _byName = traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);

    public RecipeInfo Info { get; } = new("suggest", "Suggested vanilla keywords", "Object type and body part keywords from the item's type and slots");

    public IEnumerable<string> TraitsFor(IRecordContext record) => Suggest(record, new HashSet<string>()).Select(s => s.Trait);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, IReadOnlySet<string> dismissed) =>
        Candidates(record)
            .Where(c => _byName.TryGetValue(c.EditorId, out var trait) && !GroupPresent(trait, record) && !dismissed.Contains($"vanilla:{c.EditorId}"))
            .Select(c => new Suggestion($"vanilla:{c.EditorId}", c.Reason));

    private bool GroupPresent(KeywordTrait trait, IRecordContext record) =>
        trait.Info.ExclusiveGroup is { } group
            ? traits.Where(t => t.Info.ExclusiveGroup == group).Any(t => t.IsPresent(record))
            : trait.IsPresent(record);

    private static IEnumerable<(string EditorId, string Reason)> Candidates(IRecordContext record)
    {
        switch (record.Record)
        {
            case IArmorGetter armor:
                yield return ("ObjectTypeArmor", "An armor record");
                var slots = armor.BipedBodyTemplate?.FirstPersonFlags ?? default;
                foreach (var (slot, keyword) in new[] { (BipedObjectFlag.Ring, "ArmorBodyPartRing"), (BipedObjectFlag.Neck, "ArmorBodyPartNecklace"), (BipedObjectFlag.Eyes, "ArmorBodyPartEyes") })
                {
                    if (slots.HasFlag(slot))
                    {
                        yield return (keyword, $"Covers the {slot} slot");
                    }
                }
                break;
            case IWeaponGetter:
                yield return ("ObjectTypeWeapon", "A weapon record");
                break;
            case IAmmunitionGetter:
                yield return ("ObjectTypeAmmo", "An ammunition record");
                break;
            default:
                break;
        }
    }
}
