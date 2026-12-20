// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A head part an NPC takes that its FaceGen mesh has no shape of.</summary>
/// <param name="EditorId">The head part's editor ID, which names its shape in a mesh made for it.</param>
/// <param name="Slot">Its slot type as the game names it, such as <c>Eyes</c> or <c>Hair</c>.</param>
/// <param name="FromRace">Whether it is the race's default for a slot the NPC leaves unset, rather than one of the NPC's own.</param>
/// <param name="InMesh">The mesh's shapes of head parts of the same slot type, which it was made with instead.</param>
public sealed record MissingFacePart(string EditorId, string Slot, bool FromRace, IReadOnlyList<string> InMesh);

/// <summary>An NPC whose winning FaceGen mesh was made for other head parts than its winning record gives it, which the game draws with a dark
/// face.</summary>
/// <param name="Npc">The NPC.</param>
/// <param name="Winner">The plugin winning its record.</param>
/// <param name="FaceGenMod">The mod whose FaceGen mesh the game uses.</param>
/// <param name="Missing">Its head parts the mesh has no shape of.</param>
/// <param name="Unresolved">Its head part links no active plugin gives.</param>
/// <param name="NullLinks">Its empty head part links.</param>
/// <param name="Unreadable">Whether the mesh could not be read, so nothing else was compared.</param>
public sealed record FaceGenMismatch(
    FormKey Npc, ModKey Winner, string FaceGenMod, IReadOnlyList<MissingFacePart> Missing, IReadOnlyList<FormKey> Unresolved, int NullLinks, bool Unreadable = false);

/// <summary>The NPCs whose FaceGen mesh lacks a head part, and the plugins whose NPCs, head parts or races could not be read for it.</summary>
/// <param name="Mismatches">The NPCs, by NPC.</param>
/// <param name="UnreadablePlugins">Plugins left out of the reading, a lower plugin's version of their records counting instead.</param>
public sealed record FaceGenReading(IReadOnlyList<FaceGenMismatch> Mismatches, IReadOnlyList<ModKey> UnreadablePlugins);
