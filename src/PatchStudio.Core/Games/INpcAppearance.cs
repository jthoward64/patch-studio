// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Games;

/// <summary>What one game's NPCs take their look from: the only place choosing a face mod differs between games.</summary>
internal interface INpcAppearance
{
    /// <summary>Every field a face mod can give, the defaults first.</summary>
    IReadOnlyList<CopiedField> Fields { get; }

    /// <summary>The fields an override can change without giving a face of its own, such as fixing a head part or a tint.</summary>
    IReadOnlySet<string> TouchUps { get; }

    /// <summary>The getters of the records merging takes in through the linked fields and <see cref="Links"/>.</summary>
    IReadOnlySet<Type> Reached { get; }

    /// <summary>The records an appearance record links to that merging follows on from it; never a race or a race list.</summary>
    IEnumerable<FormKey> Links(IMajorRecordGetter record);

    /// <summary>The FaceGen files of an NPC, as data paths.</summary>
    /// <param name="npc">The NPC as the plugin defining it names it.</param>
    IReadOnlyList<string> FaceGenFiles(FormKey npc);

    /// <summary>The NPC's race.</summary>
    FormKey Race(IMajorRecordGetter npc);

    /// <summary>The armor the NPC wears as its body.</summary>
    FormKey Skin(IMajorRecordGetter npc);

    MaleFemaleGender Sex(IMajorRecordGetter npc);

    /// <summary>Its weight from 0 to 100, which picks between its body's thinnest and heaviest meshes; null where the game shapes bodies otherwise.</summary>
    float? Weight(IMajorRecordGetter npc);

    /// <summary>The form list of the races a head part is for; null for none.</summary>
    FormKey? RaceList(IMajorRecordGetter headPart);

    /// <summary>The data files a record of <see cref="Reached"/> names, relative to the data folder.</summary>
    IEnumerable<string> Files(IMajorRecordGetter record);

    /// <summary>The NPC or leveled list its face comes from; null when it has its own.</summary>
    FormKey? FaceTemplate(IMajorRecordGetter npc);

    /// <summary>The getters of NPCs, head parts and races.</summary>
    (Type Npc, Type HeadPart, Type Race) FaceGetters { get; }

    /// <summary>The NPC's own head parts in order; null for an empty link.</summary>
    IReadOnlyList<FormKey?> HeadParts(IMajorRecordGetter npc);

    /// <summary>What matching FaceGen to head parts reads from a head part.</summary>
    NpcAppearance.FacePart FacePart(IMajorRecordGetter headPart);

    /// <summary>The race's default head parts for one sex, filling slots its NPCs leave unset; empty when its head data overlays theirs instead.</summary>
    IReadOnlyList<FormKey> RaceHeadParts(IMajorRecordGetter race, MaleFemaleGender sex);
}
