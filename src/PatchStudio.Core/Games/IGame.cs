// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Games;

/// <summary>What Core knows of one game's record shapes; a game is supported by implementing this in its own folder and listing it in <see cref="KnownGames"/>.</summary>
internal interface IGame
{
    GameCategory Category { get; }

    /// <summary>Reads what Edits change from the game's records.</summary>
    IRecordReader Reader { get; }

    /// <summary>Writes Edits into the game's records.</summary>
    IRecordMutator Mutator { get; }

    /// <summary>What its NPCs take their look from.</summary>
    INpcAppearance NpcAppearance { get; }

    /// <summary>Which sound files it looks for when an actor speaks; null where that is not read.</summary>
    IVoiceLines? VoiceLines { get; }

    /// <summary>Whether the record is one of the game's.</summary>
    bool Owns(IMajorRecordGetter record);

    /// <summary>The getter of its armors.</summary>
    Type Armor { get; }

    /// <summary>The getters of the records that carry biped slots.</summary>
    IReadOnlySet<Type> Slotted { get; }

    /// <summary>The getters of the records built for races through armor addons.</summary>
    IReadOnlySet<Type> Raced { get; }

    /// <summary>The getters of the records flagged playable or not, as <see cref="Playable"/> reads them.</summary>
    IReadOnlySet<Type> PlayableFlagged { get; }

    /// <summary>The getters of the records with a type, as <see cref="IRecordReader.Type"/> gives it.</summary>
    IReadOnlySet<Type> Typed { get; }

    /// <summary>The getter of what each record type items are distributed to holds, by the type's name, such as <c>Outfit</c>.</summary>
    IReadOnlyDictionary<string, Type> Holds { get; }

    /// <summary>The getters of its placed references and placed simple records, which record lists leave out.</summary>
    IReadOnlyList<Type> PlacedRoots { get; }

    /// <summary>Its placed reference types whose base object can be swapped.</summary>
    IReadOnlyList<RecordKind> PlacedReferenceKinds { get; }

    /// <summary>Its biped slots grouped by the part of the body they cover.</summary>
    IReadOnlyList<BipedSlotGroup> SlotGroups { get; }

    /// <summary>The biped slot a shield takes.</summary>
    int ShieldSlot { get; }

    /// <summary>The biped slots a record takes, as a flag per slot from 30; null for a record without them.</summary>
    uint? BipedSlotFlags(IMajorRecordGetter record);

    /// <summary>Whether a record is playable: not when its header or its own data says otherwise; null for a record without the flag.</summary>
    bool? Playable(IMajorRecordGetter record);

    /// <summary>A copy of the record without the records nested in it.</summary>
    IMajorRecordGetter WithoutChildren(IMajorRecordGetter record);

    /// <summary>Follows records to their effects; null where the game's are not read.</summary>
    /// <param name="resolve">A record's winning version by FormKey; null when the load order lacks it.</param>
    IRecordEffects? Effects(Func<FormKey, IMajorRecordGetter?> resolve);

    /// <summary>The keywords a record adds through its properties rather than a keyword list, such as a Fallout 4 object mod's; null for other records.</summary>
    IReadOnlySet<FormKey>? PropertyKeywords(IMajorRecordGetter record);

    /// <returns>Whether the record adds keywords through its properties, which now add this one.</returns>
    bool AddPropertyKeyword(IMajorRecord record, FormKey keyword);

    /// <returns>Whether the record adds keywords through its properties, which no longer add this one.</returns>
    bool RemovePropertyKeyword(IMajorRecord record, FormKey keyword);

    /// <summary>The object mod type that targets each record type, by name, such as <c>ArmorModification</c> for <c>Armor</c>.</summary>
    IReadOnlyDictionary<string, string> ObjectModKinds { get; }

    /// <summary>The keywords an object mod needs on what it attaches to; null for other records.</summary>
    IEnumerable<FormKey>? ObjectModTargetKeywords(IMajorRecordGetter record);

    /// <summary>The enum whose members name an object mod type's properties and whose values are the game's ids for them; null for another type.</summary>
    /// <param name="recordType">The mod's type, such as <c>WeaponModification</c>.</param>
    Type? ObjectModPropertyIds(string recordType);
}
