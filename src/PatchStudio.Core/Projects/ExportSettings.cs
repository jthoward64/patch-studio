// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;

namespace PatchStudio.Core.Projects;

/// <summary>How the project was last exported, which the next export starts from.</summary>
/// <param name="Folder">The folder the last folder export went to.</param>
/// <param name="Name">The name of the mod folder or archive.</param>
/// <param name="Format">How the Plugin target was written.</param>
/// <param name="Zip">Whether it went into one archive.</param>
/// <param name="Split">Whether plugins were split by masters.</param>
/// <param name="Light">Whether plugins were flagged light where they fit.</param>
/// <param name="SpreadNew">Whether created records too many for one light plugin were spread over several; null when it was not asked.</param>
public sealed record ExportSettings(string Folder, string Name, ExportFormat Format, bool Zip, bool Split, bool Light, bool? SpreadNew);
