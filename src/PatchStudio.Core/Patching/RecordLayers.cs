// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Patching;

/// <summary>A record after the plugins, layer by layer.</summary>
/// <param name="Layers">Each runtime framework's layer named for it, then the project's Edits; a layer only where something changes.</param>
/// <param name="KeywordName">Names a keyword the layers hold, including those a runtime framework creates that no plugin defines.</param>
/// <param name="Decided">By index into <paramref name="Layers"/>, the record as only the layer's changes that decide a value again leave it, for a layer
/// with changes that build on the value before.</param>
public sealed record RecordLayers(IReadOnlyList<(string Name, IMajorRecordGetter Record)> Layers, Func<FormKey, string?> KeywordName, IReadOnlyDictionary<int, IMajorRecordGetter> Decided)
{
    /// <summary>How many of the last layers the project does not have, each shown as it would leave the record alone.</summary>
    public int Offered { get; init; }
}
