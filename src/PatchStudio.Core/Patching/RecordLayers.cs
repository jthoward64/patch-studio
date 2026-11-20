// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Patching;

/// <summary>A record after the plugins, layer by layer.</summary>
/// <param name="Layers">Each runtime framework's layer named for it, then the project's Edits; a layer only where something changes.</param>
/// <param name="KeywordName">Names a keyword the layers hold, including those a runtime framework creates that no plugin defines.</param>
public sealed record RecordLayers(IReadOnlyList<(string Name, IMajorRecordGetter Record)> Layers, Func<FormKey, string?> KeywordName);
