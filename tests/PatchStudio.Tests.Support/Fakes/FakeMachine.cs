// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;

namespace PatchStudio.Tests.Support.Fakes;

/// <summary>A computer whose facts are as set.</summary>
public sealed class FakeMachine : IMachine
{
    public string FolderHelper { get; set; } = "C:/PatchStudio/PatchStudio.VirtualFolder.Helper.exe";

    public bool DefenderScans { get; set; }

    public bool FolderHelperExcluded { get; set; }
}
