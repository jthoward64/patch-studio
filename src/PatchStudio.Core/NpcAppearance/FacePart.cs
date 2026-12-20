// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>What matching a FaceGen mesh to its head parts reads from a head part.</summary>
/// <param name="EditorId">Its editor ID, which names its shape in a FaceGen mesh.</param>
/// <param name="Slot">Its slot type as the game names it; null when it has none.</param>
/// <param name="Singular">Whether an NPC takes only one part of its slot type, the first listed.</param>
/// <param name="Modeled">Whether it has a mesh, so FaceGen bakes it.</param>
/// <param name="Model">Its mesh, relative to <c>Meshes</c>; null for none.</param>
/// <param name="Extras">Its Extra Parts in order; null for an empty link.</param>
internal sealed record FacePart(string? EditorId, string? Slot, bool Singular, bool Modeled, string? Model, IReadOnlyList<FormKey?> Extras);
