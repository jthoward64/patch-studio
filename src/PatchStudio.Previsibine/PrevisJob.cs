// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>A cell of a run and what is built of it; neither is only read, for a cluster beside it.</summary>
/// <param name="Cell">The cell.</param>
/// <param name="Precombine">Whether its combined meshes are built again.</param>
/// <param name="Previs">Whether its tome is built again.</param>
public sealed record PrevisJob(FormKey Cell, bool Precombine, bool Previs)
{
    /// <summary>Whether the run builds anything of it, so its record is written.</summary>
    public bool Built => Precombine || Previs;
}
