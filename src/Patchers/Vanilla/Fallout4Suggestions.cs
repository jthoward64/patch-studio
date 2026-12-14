// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>The object type keywords Fallout4.esm gives consistently: to playable weapons and to ammunition.</summary>
internal sealed class Fallout4Suggestions(string patcher, IReadOnlyList<KeywordTrait> traits)
    : KeywordSuggestions(patcher, new RecipeInfo("suggest", Strings.RecipeName, Strings.RecipeFallout4Description), traits)
{
    private static readonly IReadOnlySet<string> Types = new HashSet<string> { "Weapon", "Ammunition" };

    public override IReadOnlySet<string> RecordTypes => Types;

    protected override IEnumerable<string> EditorIds => ["ObjectTypeWeapon", "ObjectTypeAmmo"];

    protected override IEnumerable<(string EditorId, string Reason)> Candidates(IRecordContext record, bool running)
    {
        switch (record.Record)
        {
            case IWeaponGetter weapon when !weapon.MajorFlags.HasFlag(Weapon.MajorFlag.NonPlayable) && weapon.Name?.String is { Length: > 0 }:
                yield return ("ObjectTypeWeapon", Strings.ReasonPlayableWeapon);
                break;
            case IAmmunitionGetter:
                yield return ("ObjectTypeAmmo", Strings.ReasonAmmunition);
                break;
            default:
                break;
        }
    }
}
