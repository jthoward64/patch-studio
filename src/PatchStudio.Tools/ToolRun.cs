// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;

namespace PatchStudio.Tools;

/// <summary>What a tool is handed for one run. The folders are its own and go once it ends.</summary>
/// <param name="Session">The project.</param>
/// <param name="Again">The layer it runs into again; null for a first run.</param>
/// <param name="Folder">A folder for anything it needs only while it runs.</param>
/// <param name="Data">The modlist's data folder, which keeps what is done in it off the mods' own files; null when the tool does not ask for it.</param>
/// <param name="Output">An empty folder whose files become the layer's at the end, at their path in it, over any written into <paramref name="Data"/>.</param>
/// <param name="State">A folder holding the files it left there the last time it ran into the layer, and whose files are kept for the next.</param>
/// <param name="Cancel">Stops it.</param>
public sealed record ToolRun(ProjectSession Session, string? Again, string Folder, string? Data, string Output, string State, CancellationToken Cancel);
