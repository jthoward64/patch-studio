// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace PatchStudio.Tests;

/// <param name="Name">Its name on NuGet.</param>
/// <param name="Version">The version that ships.</param>
/// <param name="Folder">Where NuGet restored it.</param>
internal sealed record ShippedPackage(string Name, string Version, string Folder);

/// <summary>What others made whose files run with the app, its patchers or PGPatcher, as the lists beside the test give it.</summary>
internal static class ShippedPackages
{
    private static readonly string PgPatcher = Path.Combine(AppContext.BaseDirectory, "pgpatcher");

    /// <returns>Each NuGet package, once for each version of it.</returns>
    public static IReadOnlyCollection<ShippedPackage> All()
    {
        var app = AppRoot();
        var pgPatcher = Path.Combine(Repo.Root(), "src", "PatchStudio.PgPatcher", "obj", "pgpatcher", "PGMutagenNE", ".nuget", "packages");
        return [.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "patchers"), "*.deps.json", SearchOption.AllDirectories)
            .Append(Path.Combine(AppContext.BaseDirectory, "PatchStudio.deps.json"))
            .SelectMany(list => Listed(list, app))
            .Concat(Listed(Path.Combine(PgPatcher, "dotnetlib", "PGMutagen.deps.json"), pgPatcher))
            .DistinctBy(p => (p.Name, p.Version))];
    }

    /// <returns>The licence texts of PGPatcher and what is compiled into it, by name without version.</returns>
    public static IReadOnlyCollection<string> Native() =>
        [.. Directory.GetFiles(Path.Combine(PgPatcher, "licenses"), "*.txt").Select(f => Path.GetFileNameWithoutExtension(f).Split(' ')[0]).Distinct()];

    [SuppressMessage("Globalization", "CA1308", Justification = "NuGet lays packages out under their lower-case names")]
    private static List<ShippedPackage> Listed(string list, string root)
    {
        using var deps = JsonDocument.Parse(File.ReadAllText(list));
        var libraries = deps.RootElement.GetProperty("libraries");
        List<ShippedPackage> shipped = [];
        foreach (var library in deps.RootElement.GetProperty("targets").EnumerateObject().SelectMany(t => t.Value.EnumerateObject()))
        {
            var runs = library.Value.TryGetProperty("runtime", out _) || library.Value.TryGetProperty("native", out _) || library.Value.TryGetProperty("runtimeTargets", out _);
            if (runs && libraries.GetProperty(library.Name).GetProperty("type").GetString() == "package")
            {
                var parts = library.Name.Split('/');
                shipped.Add(new(parts[0], parts[1], Path.Combine(root, parts[0].ToLowerInvariant(), parts[1].ToLowerInvariant())));
            }
        }
        return shipped;
    }

    private static string AppRoot()
    {
        using var assets = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo.Root(), "src", "PatchStudio.App", "obj", "project.assets.json")));
        return assets.RootElement.GetProperty("packageFolders").EnumerateObject().First().Name;
    }
}
