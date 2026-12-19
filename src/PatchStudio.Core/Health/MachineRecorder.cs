// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;

namespace PatchStudio.Core.Health;

/// <summary>Answers from the computer and notes each fact read.</summary>
internal sealed class MachineRecorder(IMachine machine) : IMachine
{
    private string? _folderHelper;
    private bool? _defenderScans;
    private bool? _folderHelperExcluded;

    public string FolderHelper => _folderHelper = machine.FolderHelper;

    public bool DefenderScans => (_defenderScans = machine.DefenderScans).Value;

    public bool FolderHelperExcluded => (_folderHelperExcluded = machine.FolderHelperExcluded).Value;

    public MachineReads Read => new(_folderHelper, _defenderScans, _folderHelperExcluded);
}
