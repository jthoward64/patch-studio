// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>What a reference's record says beside its placement.</summary>
[Flags]
public enum PrevisFacts
{
    None = 0,
    EnableParent = 1,
    Attach = 2,
    Emittance = 4,
    LocationRefType = 8,
    Scripted = 16,

    /// <summary>A COBJ creates the base and the reference lies in a workbench's buildable area.</summary>
    Workshop = 32,

    /// <summary>A door that leads to another place.</summary>
    LoadDoor = 64,
}
