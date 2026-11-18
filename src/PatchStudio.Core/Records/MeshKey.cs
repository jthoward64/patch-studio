// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Records;

/// <summary>Text that is equal for records drawn from the same model files, in any order.</summary>
public static class MeshKey
{
    /// <param name="models">Model paths relative to the data folder; null or empty ones are left out.</param>
    /// <param name="textures">What overrides the models' textures; empty when textures are not matched.</param>
    /// <returns>Null when there are no models.</returns>
    public static string? Of(IEnumerable<string?> models, IEnumerable<string> textures)
    {
        List<string> paths = [.. models.OfType<string>().Where(m => m.Length > 0).Select(Normal).Distinct().Order(StringComparer.Ordinal)];
        return paths.Count == 0 ? null : string.Join('|', paths) + "#" + string.Join('|', textures.Select(Normal).Distinct().Order(StringComparer.Ordinal));
    }

    /// <summary>Several records' keys as one, in any order.</summary>
    /// <returns>Null when none of them has one.</returns>
    public static string? Combine(IEnumerable<string?> keys)
    {
        List<string> parts = [.. keys.OfType<string>().Distinct().Order(StringComparer.Ordinal)];
        return parts.Count == 0 ? null : string.Join('+', parts);
    }

    private static string Normal(string path) => path.Replace('/', '\\').ToUpperInvariant();
}
