// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Caching;

/// <summary>What builds of a project's layers keep for their next build, a folder for each layer. Any of it can be made again.</summary>
/// <param name="caches">The cache folder, as <see cref="CacheFolder.Root"/>.</param>
/// <param name="project">The project's ID.</param>
public sealed class BuildData(string caches, Guid project)
{
    /// <summary>The project's folder, which may not exist.</summary>
    public string Root { get; } = Path.Combine(caches, "projects", project.ToString("N"));

    /// <summary>A layer's folder, which may not exist.</summary>
    /// <param name="layer">The layer's ID; null for one that is still to be made.</param>
    public string Of(string? layer) => Path.Combine(Root, layer ?? "new");

    /// <summary>Deletes what is kept for any other layer that was made; what cannot be deleted stays.</summary>
    /// <param name="layers">The IDs of the project's layers.</param>
    public void KeepOnly(IEnumerable<string> layers)
    {
        var kept = layers.Append(null).Select(Of).ToHashSet(StringComparer.Ordinal);
        Delete(f => !kept.Contains(f));
    }

    /// <summary>Deletes what is kept for every layer; what cannot be deleted stays.</summary>
    public void Clear() => Delete(_ => true);

    private void Delete(Func<string, bool> gone)
    {
        if (!Directory.Exists(Root))
        {
            return;
        }
        try
        {
            foreach (var folder in Directory.GetDirectories(Root).Where(gone))
            {
                if (CacheFolder.Clear(folder).Count == 0)
                {
                    Directory.Delete(folder);
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // the next save tries again
        }
    }
}
