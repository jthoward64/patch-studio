// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Previs;

/// <summary>A cell's landscape as one plugin gives it.</summary>
/// <param name="Record">The landscape.</param>
/// <param name="Date">Its version control date; 0 when none.</param>
internal sealed record PrevisLand(FormKey Record, ushort Date);
