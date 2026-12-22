// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>Tells whether an outfit would come out otherwise than before, by everything it is made from.</summary>
/// <param name="data">The modlist's data.</param>
public sealed class OutfitRecipes(GameData data)
{
    private readonly ConcurrentDictionary<IReadOnlyDictionary<string, SliderValue>, string> _shapes = new(ReferenceEqualityComparer.Instance);

    /// <returns>The same for as long as nothing it is made from or how changes.</returns>
    public string Of(OutfitBuild build)
    {
        ArgumentNullException.ThrowIfNull(build);
        var outfit = build.Outfit;
        return Hash(string.Join('\n',
        [
            OutfitRun.Version,
            outfit.Definition,
            _shapes.GetOrAdd(build.Preset.Sliders, Shape),
            build.Morphs && outfit.Morphs ? "morphs" : "",
            .. build.Zaps.OrderBy(z => z.Key, StringComparer.Ordinal).Select(z => $"zap|{z.Key}|{z.Value}"),
            .. outfit.Data.Concat(outfit.LinkedFiles).Prepend(outfit.Mesh ?? "").Select(Stamp),
        ]));
    }

    private static string Shape(IReadOnlyDictionary<string, SliderValue> sliders) =>
        Hash(string.Join('\n', sliders.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s => string.Create(CultureInfo.InvariantCulture, $"{s.Key}|{s.Value.Small}|{s.Value.Big}"))));

    private string Stamp(string path) =>
        data.LoosePath(path) is { } real && new FileInfo(real) is { Exists: true } file ? $"{path.ToUpperInvariant()}|{file.Length}|{file.LastWriteTimeUtc.Ticks}" : $"{path}|gone";

    internal static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..32];

    /// <returns>As <see cref="Hash(string)"/> gives for the text then the element's own XML unformatted, without writing either out whole.</returns>
    internal static string Hash(string text, XElement element)
    {
        using var sha = SHA256.Create();
        using (var hashed = new CryptoStream(Stream.Null, sha, CryptoStreamMode.Write, leaveOpen: true))
        using (var writer = new StreamWriter(hashed, new UTF8Encoding(false), 1 << 16, leaveOpen: true))
        {
            writer.Write(text);
            // as XNode.ToString(SaveOptions.DisableFormatting) writes it
            using (var xml = XmlWriter.Create(writer, new XmlWriterSettings { OmitXmlDeclaration = true }))
            {
                element.WriteTo(xml);
            }
            writer.Flush();
            hashed.FlushFinalBlock();
        }
        return Convert.ToHexStringLower(sha.Hash!)[..32];
    }
}
