// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Export;

/// <summary>Layers written in memory as one plugin.</summary>
/// <param name="Plugin">The plugin, owned by whoever asked for it.</param>
/// <param name="Defined">The keywords it defines that no plugin does, by their FormKey in it, with their editor IDs.</param>
public sealed record PluginBelow(IMod Plugin, IReadOnlyDictionary<FormKey, string> Defined);
