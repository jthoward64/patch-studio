// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Core.Modlists.Discovery;

internal static class ModlistIds
{
    /// <returns>A name-based UUID (version 8) of the source's identifying values.</returns>
    public static Guid For(ModlistSource source)
    {
        string[] parts = source switch
        {
            Mo2Profile s => ["mo2", s.Instance, s.Profile],
            AmethystProfile s => ["amethyst", s.StagingDirectory, s.Profile, s.ConfigDirectory ?? ""],
            VortexDeployment s => ["vortex", s.Release.ToString(), s.GameDirectory, s.PluginsFile, s.WinePrefix ?? "", s.IniDirectory ?? ""],
            GameDataFolder s => ["gameData", s.Release.ToString(), s.GameDirectory, s.PluginsFile, s.IniDirectory ?? ""],
        };
        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\0', parts)), hash);
        hash[6] = (byte)((hash[6] & 0x0F) | 0x80);
        hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
        return new Guid(hash[..16], bigEndian: true);
    }
}
