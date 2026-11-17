// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers;

/// <summary>How one mod manager turns its mod folders into data.</summary>
internal interface IModManagerRules
{
    IDataPathMap OverwriteMap { get; }

    bool IgnoresFolder(string folderName);

    ModMetadata Metadata(string modName, string modRoot);

    IDataPathMap ModMap(string modName);
}
