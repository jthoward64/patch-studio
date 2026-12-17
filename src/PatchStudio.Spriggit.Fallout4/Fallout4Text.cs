// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Serialization.Yaml;
using Mutagen.Bethesda.Fallout4;

namespace PatchStudio.Spriggit.Fallout4;

/// <summary>Plugins as the text Spriggit's YAML package for the game writes.</summary>
public static class Fallout4Text
{
    /// <summary>Writes the plugin's text into the folder, which must not exist yet.</summary>
    /// <param name="plugin">The plugin's path.</param>
    /// <param name="release">The game release it is of.</param>
    /// <param name="source">The package and version the text names as its own.</param>
    /// <param name="folder">Where to write it.</param>
    public static void Write(ModPath plugin, GameRelease release, SpriggitSource source, string folder)
    {
        using var mod = Fallout4Mod.Create(release.ToFallout4Release()).FromPath(plugin).ThrowIfUnknownSubrecord().Construct();
        MutagenYamlConverter.Instance.Serialize(mod, folder, extraMeta: source).GetAwaiter().GetResult();
    }
}
