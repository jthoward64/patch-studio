// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>One plugin's version of an NPC, as far as choosing its face needs.</summary>
/// <param name="Plugin">The plugin with the version.</param>
/// <param name="Race">Its race.</param>
/// <param name="Template">What it takes its face from; null when it has its own.</param>
/// <param name="Face">A copy of the version when it is the first or changes a default field from the first; null otherwise.</param>
/// <param name="Changes">The default fields it changes from the first.</param>
internal sealed record NpcVersion(ModKey Plugin, FormKey Race, FormKey? Template, IMajorRecordGetter? Face, IReadOnlyList<string> Changes);
