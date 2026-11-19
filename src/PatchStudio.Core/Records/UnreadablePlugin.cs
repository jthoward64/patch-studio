// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records;

/// <param name="Plugin">The plugin.</param>
/// <param name="Error">Why reading it failed.</param>
public sealed record UnreadablePlugin(ModKey Plugin, Contract.Problem Error);
