// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Hhs;

/// <summary>Where HHS looks for a mesh's height.</summary>
internal static class HhsPaths
{
    /// <summary>The mesh's data folder path (file.cpp GetRelativeDir): under <c>Meshes</c>, a leading <c>Data</c> dropped.</summary>
    public static string Mesh(string model) => Relative(model, '/', "Meshes/");

    /// <summary>The mesh as HHS's height cache keys it (cache.cpp, a hash of GetRelativeDir's text): in the case written, under a <c>meshes</c>
    /// it adds in lower case.</summary>
    public static string Key(string model) => Relative(model, '\\', "meshes\\");

    private static string Relative(string model, char separator, string meshes)
    {
        var path = string.Join(separator, model.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries).Where(p => p != "."));
        return path.StartsWith("meshes" + separator, StringComparison.OrdinalIgnoreCase) ? path
            : path.StartsWith("data" + separator, StringComparison.OrdinalIgnoreCase) ? path[5..]
            : meshes + path;
    }

    /// <summary>The <c>.txt</c> beside the mesh.</summary>
    public static string Beside(string mesh) => Path.ChangeExtension(mesh, ".txt");

    /// <summary>The <c>.txt</c> of the mesh's file name in <see cref="HhsFramework.Folder"/>.</summary>
    public static string Named(string mesh) => $"{HhsFramework.Folder}/{Path.GetFileNameWithoutExtension(mesh)}.txt";
}
