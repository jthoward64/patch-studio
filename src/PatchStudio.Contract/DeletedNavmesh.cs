// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Health;

namespace PatchStudio.Contract;

/// <summary>A navmesh of a plugin's masters that the load order leaves deleted.</summary>
/// <param name="Plugin">The plugin that deletes it, which no later one undoes.</param>
/// <param name="Navmesh">The navmesh.</param>
/// <param name="NamedBy">The winning records that still point at it, such as the navmesh index, neighboring navmeshes and doors.</param>
public sealed record DeletedNavmesh(ModKey Plugin, FormKey Navmesh, IReadOnlyList<RecordSubject> NamedBy);
