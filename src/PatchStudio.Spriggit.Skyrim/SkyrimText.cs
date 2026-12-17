// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Serialization.Yaml;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Spriggit.Skyrim;

/// <summary>Plugins as the text Spriggit's YAML package for the game writes.</summary>
public static class SkyrimText
{
    /// <summary>Writes the plugin's text into the folder, which must not exist yet.</summary>
    /// <param name="plugin">The plugin's path.</param>
    /// <param name="release">The game release it is of.</param>
    /// <param name="source">The package and version the text names as its own.</param>
    /// <param name="folder">Where to write it.</param>
    public static void Write(ModPath plugin, GameRelease release, SpriggitSource source, string folder)
    {
        using var mod = SkyrimMod.Create(release.ToSkyrimRelease()).FromPath(plugin).ThrowIfUnknownSubrecord().Construct();
        MutagenYamlConverter.Instance.Serialize(mod, folder, extraMeta: source).GetAwaiter().GetResult();
    }
}
