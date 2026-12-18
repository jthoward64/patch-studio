// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Sets;

/// <summary>One of a mod's armors as grouping reads it.</summary>
/// <param name="Key">The armor.</param>
/// <param name="Name">The name the game shows.</param>
/// <param name="EditorId">The editor ID; empty when it has none.</param>
/// <param name="Slots">The biped slots it takes, as flags from slot 30.</param>
/// <param name="Meshes">Its addons' world model paths, upper case, below the meshes folder.</param>
/// <param name="Materials">The editor IDs of its material keywords, such as <c>ArmorMaterialIron</c>.</param>
internal sealed record SetPiece(FormKey Key, string Name, string EditorId, uint Slots, IReadOnlySet<string> Meshes, IReadOnlySet<string> Materials);
