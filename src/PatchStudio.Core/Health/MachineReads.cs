// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;

namespace PatchStudio.Core.Health;

/// <summary>What a check read of the computer, each fact as it was; null for one it did not read.</summary>
public sealed record MachineReads(string? FolderHelper, bool? DefenderScans, bool? FolderHelperExcluded)
{
    /// <summary>Whether every fact read is the same on the computer now.</summary>
    public bool SameIn(IMachine machine)
    {
        ArgumentNullException.ThrowIfNull(machine);
        return (FolderHelper is null || FolderHelper == machine.FolderHelper)
            && (DefenderScans is null || DefenderScans == machine.DefenderScans)
            && (FolderHelperExcluded is null || FolderHelperExcluded == machine.FolderHelperExcluded);
    }
}
