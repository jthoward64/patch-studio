// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <param name="Edits">Every Edit the project's actions produce, in action order.</param>
/// <param name="Traits">The Traits applied to each record, by qualified name, with the Recipe that applied each.</param>
/// <param name="Problems">Traits, Recipes or records the installed patchers and modlist no longer provide.</param>
public sealed record ReplayResult(
    IReadOnlyList<AppliedEdit> Edits, IReadOnlyDictionary<FormKey, IReadOnlyDictionary<string, string?>> Traits, IReadOnlyList<string> Problems);
