// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Previs;

/// <summary>What the rules need of an active plugin's header.</summary>
/// <param name="Master">Whether it is flagged as a master.</param>
/// <param name="Light">Whether it is flagged as light.</param>
/// <param name="Masters">Its masters.</param>
/// <param name="Folder">The root of the mod, or data folder, that installs it; null when no file does.</param>
/// <param name="Index">Its place among the plugins that are not light, which its forms\' ids start with; null for a light one.</param>
internal sealed record PrevisPlugin(bool Master, bool Light, IReadOnlyList<ModKey> Masters, string? Folder, int? Index = null);
