// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>Tells whether an outfit would come out otherwise than before, by everything it is made from.</summary>
/// <param name="data">The modlist's data.</param>
/// <param name="version">What builds it, as <see cref="BodySlideProgram.Version"/> tells.</param>
public sealed class OutfitRecipes(GameData data, string version)
{
    private readonly ConcurrentDictionary<PresetId, string> _shapes = [];

    /// <returns>The same for as long as nothing it is made from or how changes.</returns>
    public string Of(OutfitBuild build)
    {
        ArgumentNullException.ThrowIfNull(build);
        var outfit = build.Outfit;
        return Hash(string.Join('\n',
        [
            version,
            outfit.Definition,
            _shapes.GetOrAdd(build.Preset.Id, _ => Shape(build.Preset)),
            build.Morphs && outfit.Morphs ? "morphs" : "",
            .. build.Zaps.OrderBy(z => z.Key, StringComparer.Ordinal).Select(z => $"zap|{z.Key}|{z.Value}"),
            .. outfit.Data.Prepend(outfit.Mesh ?? "").Select(Stamp),
        ]));
    }

    private static string Shape(Preset preset) =>
        Hash(string.Join('\n', preset.Sliders.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s => string.Create(CultureInfo.InvariantCulture, $"{s.Key}|{s.Value.Small}|{s.Value.Big}"))));

    private string Stamp(string path) =>
        data.LoosePath(path) is { } real && new FileInfo(real) is { Exists: true } file ? $"{path.ToUpperInvariant()}|{file.Length}|{file.LastWriteTimeUtc.Ticks}" : $"{path}|gone";

    internal static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..32];
}
