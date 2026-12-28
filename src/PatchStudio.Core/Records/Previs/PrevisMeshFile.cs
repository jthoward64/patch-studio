// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Previs;

/// <summary>Where the game reads a precombined mesh or tome from.</summary>
/// <param name="Loose">Whether it is a loose file.</param>
/// <param name="Plugins">The plugins its archive's name can belong to; none for a loose file.</param>
/// <param name="Folder">The root of the mod, or data folder, that installs it.</param>
internal sealed record PrevisMeshFile(bool Loose, IReadOnlyList<ModKey> Plugins, string Folder);
