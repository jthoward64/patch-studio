// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Hhs;

/// <summary>Where HHS looks for a mesh's height.</summary>
internal static class HhsPaths
{
    /// <summary>The mesh as HHS keys it (file.cpp GetRelativeDir): under <c>Meshes</c>, a leading <c>Data</c> dropped.</summary>
    public static string Mesh(string model)
    {
        var path = string.Join('/', model.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries).Where(p => p != "."));
        return path.StartsWith("meshes/", StringComparison.OrdinalIgnoreCase) ? path
            : path.StartsWith("data/", StringComparison.OrdinalIgnoreCase) ? path[5..]
            : "Meshes/" + path;
    }

    /// <summary>The <c>.txt</c> beside the mesh.</summary>
    public static string Beside(string mesh) => Path.ChangeExtension(mesh, ".txt");

    /// <summary>The <c>.txt</c> of the mesh's file name in <see cref="HhsFramework.Folder"/>.</summary>
    public static string Named(string mesh) => $"{HhsFramework.Folder}/{Path.GetFileNameWithoutExtension(mesh)}.txt";
}
