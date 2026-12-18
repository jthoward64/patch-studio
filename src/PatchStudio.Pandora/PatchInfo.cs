// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml;
using System.Xml.Serialization;
using Pandora.API.Patch;
using Pandora.Core.Patch.Mod;

namespace PatchStudio.Pandora;

/// <summary>What a patch says of itself, read as Pandora reads it.</summary>
internal static class PatchInfo
{
    private static readonly XmlSerializer Pandora = new(typeof(PandoraModInfo));

    /// <param name="info">Its info.xml, or info.ini in Nemesis' format; the folder it is in is the patch's.</param>
    /// <exception cref="InvalidOperationException">It is not whole.</exception>
    public static IModInfo Read(FileInfo info)
    {
        if (!info.Name.Equals("info.xml", StringComparison.OrdinalIgnoreCase))
        {
            var nemesis = NemesisModInfo.ParseMetadata(info);
            return nemesis.Valid ? nemesis : throw new InvalidOperationException("info.ini is missing a name, an author or a site");
        }
        using var reader = XmlReader.Create(info.FullName);
        var read = (PandoraModInfo)Pandora.Deserialize(reader)!;
        read.FillData(info.Directory!);
        return read;
    }
}
