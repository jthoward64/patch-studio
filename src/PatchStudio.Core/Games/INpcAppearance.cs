// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Games;

/// <summary>What one game's NPCs take their look from: the only place choosing a face mod differs between games.</summary>
internal interface INpcAppearance
{
    /// <summary>Every field a face mod can give, the defaults first.</summary>
    IReadOnlyList<NpcField> Fields { get; }

    /// <summary>The getters of the records merging takes in through the linked fields and <see cref="Links"/>.</summary>
    IReadOnlySet<Type> Reached { get; }

    /// <summary>The records an appearance record links to that merging follows on from it; never a race or a race list.</summary>
    IEnumerable<FormKey> Links(IMajorRecordGetter record);

    /// <summary>The FaceGen files of an NPC, as data paths.</summary>
    /// <param name="npc">The NPC as the plugin defining it names it.</param>
    IReadOnlyList<string> FaceGenFiles(FormKey npc);

    /// <summary>The NPC's race.</summary>
    FormKey Race(IMajorRecordGetter npc);

    /// <summary>The NPC or leveled list its face comes from; null when it has its own.</summary>
    FormKey? FaceTemplate(IMajorRecordGetter npc);

    /// <summary>Makes the NPC use its own face rather than its template's, leaving the rest it takes from the template.</summary>
    void OwnFace(IMajorRecord npc);
}
