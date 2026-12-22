// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Previs;

/// <summary>One plugin's version of a static or static collection.</summary>
/// <param name="Plugin">The plugin.</param>
/// <param name="Model">Its model's path; null when none.</param>
/// <param name="Date">Its version control date; 0 when none.</param>
internal sealed record PrevisBaseVersion(ModKey Plugin, string? Model, ushort Date);
