// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Health;

/// <summary>What the host knows of the computer it runs on.</summary>
public interface IMachine
{
    /// <summary>The program that serves the folders tools run in.</summary>
    string FolderHelper { get; }

    /// <summary>Whether Microsoft Defender scans files as they are opened.</summary>
    bool DefenderScans { get; }

    /// <summary>Whether the user had PatchStudio exclude <see cref="FolderHelper"/> from Microsoft Defender's scans.</summary>
    bool FolderHelperExcluded { get; }
}
