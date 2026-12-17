// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml;
using System.Xml.Serialization;
using Pandora.API.Patch;
using Pandora.Core.Patch.Mod;

namespace PatchStudio.Pandora.Helper;

/// <summary>What a patch says of itself, in either format.</summary>
internal static class PatchInfo
{
    private static readonly XmlSerializer Pandora = new(typeof(PandoraModInfo));

    /// <param name="folder">The patch's folder.</param>
    /// <exception cref="InvalidOperationException">It is not whole.</exception>
    public static IModInfo Read(string folder)
    {
        var xml = new FileInfo(Path.Combine(folder, "info.xml"));
        if (!xml.Exists)
        {
            var nemesis = NemesisModInfo.ParseMetadata(new FileInfo(Path.Combine(folder, "info.ini")));
            return nemesis.Valid ? nemesis : throw new InvalidOperationException("info.ini is missing a name, an author or a site");
        }
        using var reader = XmlReader.Create(xml.FullName);
        var read = (PandoraModInfo)Pandora.Deserialize(reader)!;
        read.FillData(xml.Directory!);
        return read;
    }
}
