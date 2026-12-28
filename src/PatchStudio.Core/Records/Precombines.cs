// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records;

/// <summary>What a Fallout 4 cell's precombined meshes are built from.</summary>
/// <param name="Date">When they were built, as the low half of a record's version control gives dates.</param>
/// <param name="References">The placed references built into them.</param>
public sealed record Precombines(ushort Date, IReadOnlySet<FormKey> References);
