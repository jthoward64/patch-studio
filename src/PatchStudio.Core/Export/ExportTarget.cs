// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Export;

/// <summary>Where an export puts what its writers wrote.</summary>
public abstract record ExportTarget
{
    private protected ExportTarget()
    {
    }

    /// <summary>Why nothing may be written there; null when the export may go ahead.</summary>
    internal abstract Problem? Refused();

    /// <summary>Whether a <c>meta.ini</c> goes with the files.</summary>
    internal abstract bool WantsMeta();

    /// <summary>Puts the written files in place.</summary>
    /// <returns>The result with the paths placed, relative to the target's folder, and what was refused.</returns>
    internal abstract ExportResult Place(ExportResult result, MemoryFiles output);
}
