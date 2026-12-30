// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Merges;

/// <summary>Entries merged over an override chain.</summary>
/// <param name="Entries">The merged entries, the very ones the versions hold.</param>
/// <param name="RemovedBy">The plugin that last took out each form taken out; one given again since stays listed.</param>
internal sealed record MergeResult<T>(IReadOnlyList<T> Entries, IReadOnlyDictionary<FormKey, ModKey> RemovedBy);
