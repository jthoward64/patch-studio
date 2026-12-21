// SPDX-FileCopyrightText: 2024-2026 wxMichael
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-2.0-or-later
// Ported from https://github.com/wxMichael/CollectiveModdingToolkit 78236f61f539fa89f25f3958675c3fdc712c7ddf: CollectiveModdingToolkit/Services/MaterialChecker.cs
// Ported from https://github.com/wxMichael/CollectiveModdingToolkit 78236f61f539fa89f25f3958675c3fdc712c7ddf: CollectiveModdingToolkit/Services/TextureChecker.cs
// Ported from https://github.com/wxMichael/CollectiveModdingToolkit 78236f61f539fa89f25f3958675c3fdc712c7ddf: CollectiveModdingToolkit/Services/Scanner.Whitelist.cs

using System.Globalization;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Assets;

/// <summary>The faults in the winning Fallout 4 materials and textures mods give; the game's own are taken as they are.</summary>
internal static class AssetScan
{
    public const string Materials = "materials";
    public const string Textures = "textures";

    // Material and Model Fixes' stand-in for no material, meant not to show
    private const string MeantInvisible = "VltNULLforSWAP.BGSM";

    /// <returns>By file.</returns>
    public static IReadOnlyList<AssetFault> Of(GameData data, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        return
        [
            .. Given(data, Materials, ".bgsm", ".bgem").Concat(Given(data, Textures, ".dds")).AsParallel().WithCancellation(cancel)
                .SelectMany(f => Untrusted.Try(() => (f.Path.EndsWith(".dds", StringComparison.OrdinalIgnoreCase) ? Texture(data, f) : Material(data, f)).ToList()) ?? [])
                .OrderBy(f => f.File, StringComparer.OrdinalIgnoreCase).ThenBy(f => f.Problem),
        ];
    }

    private static IEnumerable<GameFile> Given(GameData data, string folder, params string[] extensions) =>
        data.FilesUnder(folder)
            .Where(p => extensions.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase))
            .Select(p => data.TryGet(p, out var file) ? file : null).OfType<GameFile>()
            .Where(f => f.Installed.Layer.Kind != DataLayerKind.Game);

    private static AssetFault Fault(GameFile file, AssetProblem problem, params IReadOnlyList<string> details) => new(problem, file.Path, file.Installed.Layer.Name, details);

    private static IEnumerable<AssetFault> Texture(GameData data, GameFile file)
    {
        if (data.TextureFacts(file) is not { } facts)
        {
            yield break;
        }
        if (!facts.Loads)
        {
            yield return Fault(file, AssetProblem.TextureSize, string.Create(CultureInfo.InvariantCulture, $"{facts.Width}x{facts.Height}"));
        }
        if (facts.Damaged)
        {
            yield return Fault(file, AssetProblem.DamagedCubemap);
        }
    }

    private static IEnumerable<AssetFault> Material(GameData data, GameFile file)
    {
        using var content = new MemoryStream();
        using (var stream = data.OpenRead(file))
        {
            stream.CopyTo(content);
        }
        content.Position = 0;
        if (MaterialFile.Read(content) is not { } material)
        {
            if (IsJson(content.GetBuffer().AsSpan(0, (int)content.Length)))
            {
                yield return Fault(file, AssetProblem.JsonMaterial);
            }
            yield break;
        }
        if (material.Version > MaterialFile.LatestVersion)
        {
            yield return Fault(file, AssetProblem.LaterMaterial, material.Version.ToString(CultureInfo.InvariantCulture));
            yield break;
        }
        if (material is { Effect: false, AnyBlend: true, Decal: false } && !Path.GetFileName(file.Path).Equals(MeantInvisible, StringComparison.OrdinalIgnoreCase))
        {
            yield return Fault(file, AssetProblem.BlendWithoutDecal);
        }
        // a name without an extension is not found either, even when the .dds exists
        List<string> missing =
        [
            .. material.Textures.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => DataPathOf(t!))
                .Where(t => Path.GetExtension(t) is var extension && (extension.Length == 0 || (extension.Equals(".dds", StringComparison.OrdinalIgnoreCase) && !data.TryGet(t, out _))))
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
        if (missing.Count > 0)
        {
            yield return Fault(file, AssetProblem.MissingTexture, missing);
        }
    }

    // materials leave out the leading Textures, and some tools add Data
    private static string DataPathOf(string texture)
    {
        var path = texture.Trim().TrimStart('/');
        path = path.StartsWith("data/", StringComparison.OrdinalIgnoreCase) ? path[5..] : path;
        return path.StartsWith(Textures + "/", StringComparison.OrdinalIgnoreCase) ? path : $"{Textures}/{path}";
    }

    private static bool IsJson(ReadOnlySpan<byte> content)
    {
        content = content.StartsWith("\uFEFF"u8) ? content[3..] : content;
        return content.TrimStart(" \t\r\n"u8) is [(byte)'{' or (byte)'/', ..];
    }
}
