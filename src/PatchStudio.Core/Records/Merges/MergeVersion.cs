// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Merges;

/// <summary>One plugin's version of a list or inventory record, in an override chain read in load order.</summary>
/// <typeparam name="T">The record's entry, as the plugin stores it.</typeparam>
/// <param name="Plugin">The plugin.</param>
/// <param name="Masters">Its masters.</param>
/// <param name="Tags">Its Bash tags.</param>
/// <param name="Entries">Its entries, in its order.</param>
internal sealed record MergeVersion<T>(ModKey Plugin, IReadOnlySet<ModKey> Masters, IReadOnlySet<string> Tags, IReadOnlyList<T> Entries);
