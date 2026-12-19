// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Bash;

/// <summary>What a masterlist tag's condition asks of the modlist.</summary>
internal interface ITagFacts
{
    /// <summary>Whether a file is in the data folder, by its path there.</summary>
    bool Exists(string path);

    /// <summary>Whether a plugin is active.</summary>
    bool Active(string plugin);

    /// <summary>The file's CRC-32; null when it is not there.</summary>
    uint? Checksum(string path);
}
