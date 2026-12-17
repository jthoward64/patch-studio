// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.BodySlide;

/// <summary>One outfit built one way.</summary>
/// <param name="Layer">The ID of the layer that has it built.</param>
/// <param name="Outfit">The outfit.</param>
/// <param name="Preset">The body shape.</param>
/// <param name="Morphs">Whether its morph file is built too.</param>
/// <param name="Zaps">The zaps the user set, and whether each is on.</param>
public sealed record OutfitBuild(string Layer, Outfit Outfit, Preset Preset, bool Morphs, IReadOnlyDictionary<string, bool> Zaps)
{
    /// <summary>The files layers above hold, which win over what this gives.</summary>
    public IReadOnlySet<string> Above { get; init; } = new HashSet<string>();

    /// <summary>The files it gives, relative to the data folder.</summary>
    public IEnumerable<string> Files => Outfit.Files(Morphs).Where(f => !Above.Contains(f));
}
