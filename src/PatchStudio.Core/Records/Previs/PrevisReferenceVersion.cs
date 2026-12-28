// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Noggog;

namespace PatchStudio.Core.Records.Previs;

/// <summary>One plugin's version of a placed reference a cell combines.</summary>
/// <param name="Plugin">The plugin.</param>
/// <param name="Home">The cell it is placed in, in that plugin.</param>
/// <param name="Date">Its version control date; 0 when none.</param>
/// <param name="Deleted">Whether it is deleted.</param>
/// <param name="Disabled">Whether it is initially disabled.</param>
/// <param name="Persistent">Whether it is persistent.</param>
/// <param name="Position">Its position.</param>
/// <param name="Rotation">Its rotation, in radians.</param>
/// <param name="Scale">Its scale.</param>
/// <param name="Base">Its base object.</param>
/// <param name="Ties">What of it keeps it from being combined.</param>
internal sealed record PrevisReferenceVersion(
    ModKey Plugin, FormKey Home, ushort Date, bool Deleted, bool Disabled, bool Persistent, P3Float Position, P3Float Rotation, float Scale, FormKey Base,
    PrevisTies Ties = PrevisTies.None);
