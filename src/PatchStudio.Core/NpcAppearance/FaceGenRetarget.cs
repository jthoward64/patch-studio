// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using NiflySharp;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>Makes a FaceGen mesh copied from another NPC name the NPC's own FaceGen textures, as tools reading the mesh expect; the game finds
/// them by the NPC's own paths either way.</summary>
internal static class FaceGenRetarget
{
    /// <param name="nif">The copied mesh, rewritten in place when a slot names one of the textures.</param>
    /// <param name="textures">The donor's FaceGen texture paths to the NPC's, as data paths.</param>
    /// <returns>How many slots were rewritten.</returns>
    /// <exception cref="ProblemException">The mesh does not parse.</exception>
    /// <exception cref="IOException">The mesh could not be saved.</exception>
    public static int Apply(string nif, IReadOnlyDictionary<string, string> textures)
    {
        var wanted = textures.ToDictionary(t => Normal(t.Key), t => t.Value.Replace('/', '\\'), StringComparer.Ordinal);
        NifFile file;
        using (var read = File.OpenRead(nif))
        {
            file = NifFiles.Load(read);
        }
        var rewritten = 0;
        foreach (var shape in file.GetShapes())
        {
            if (file.GetShader(shape) is not { HasTextureSet: true } shader || file.GetBlock(shader.TextureSetRef) is not { } set)
            {
                continue;
            }
            foreach (var slot in set.Textures)
            {
                var stored = slot.Content ?? "";
                // a slot may carry a prefix such as "data\" before the data path
                if (wanted.FirstOrDefault(w => Normal(stored).EndsWith(w.Key, StringComparison.Ordinal)) is { Key: not null } match)
                {
                    slot.Content = stored[..(stored.Length - match.Key.Length)] + match.Value;
                    rewritten++;
                }
            }
        }
        if (rewritten > 0 && file.Save(nif) != 0)
        {
            throw new IOException($"Could not save {nif}");
        }
        return rewritten;
    }

    private static string Normal(string path) => path.Replace('/', '\\').ToUpperInvariant();
}
