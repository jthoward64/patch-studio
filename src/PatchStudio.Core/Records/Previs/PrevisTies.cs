// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Records.Previs;

/// <summary>What keeps a placed reference out of precombined meshes, as it has to be drawn by itself (140508d20).</summary>
[Flags]
internal enum PrevisTies
{
    None = 0,
    EnableParent = 1,
    AttachRef = 2,
    Emittance = 4,
    LocationRefType = 8,
    Script = 16,

    /// <summary>A link by any keyword but MultirefLOD.</summary>
    Link = 32,
}
