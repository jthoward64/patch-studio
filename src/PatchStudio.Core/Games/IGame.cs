// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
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

    /// <summary>Whether the record is one of the game's.</summary>
    bool Owns(IMajorRecordGetter record);

    /// <summary>The getter of its armors.</summary>
    Type Armor { get; }

    /// <summary>The getters of the records that carry biped slots.</summary>
    IReadOnlySet<Type> Slotted { get; }

    /// <summary>The getters of the records built for races through armor addons.</summary>
    IReadOnlySet<Type> Raced { get; }

    /// <summary>The getters of the records with a type, as <see cref="IRecordReader.Type"/> gives it.</summary>
    IReadOnlySet<Type> Typed { get; }

    /// <summary>The getters of its placed references and placed simple records, which record lists leave out.</summary>
    IReadOnlyList<Type> PlacedRoots { get; }

    /// <summary>Its placed reference types whose base object can be swapped.</summary>
    IReadOnlyList<RecordKind> PlacedReferenceKinds { get; }

    /// <summary>Its biped slots grouped by the part of the body they cover.</summary>
    IReadOnlyList<BipedSlotGroup> SlotGroups { get; }

    /// <summary>The biped slots a record takes, as a flag per slot from 30; null for a record without them.</summary>
    uint? BipedSlotFlags(IMajorRecordGetter record);

    /// <summary>A copy of the record without the records nested in it.</summary>
    IMajorRecordGetter WithoutChildren(IMajorRecordGetter record);
}
