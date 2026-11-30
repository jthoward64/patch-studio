// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Models;

/// <summary>What a texture is for, by the letters after the last underscore of its name, as <c>_n</c> marks a normal map.</summary>
internal static class TextureKinds
{
    private const int Longest = 4;

    /// <returns>The suffix in upper case; empty for a texture without one, such as a diffuse map.</returns>
    public static string Of(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path.Replace('\\', '/'));
        var cut = name.LastIndexOf('_', StringComparison.Ordinal);
        var suffix = cut > 0 ? name[(cut + 1)..] : "";
        return suffix.Length is > 0 and <= Longest && suffix.All(char.IsAsciiLetter) ? suffix.ToUpperInvariant() : "";
    }
}
