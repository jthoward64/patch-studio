// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace PatchStudio.Tests;

/// <summary>The NuGet packages whose files run with the app or its patchers, as their dependency lists beside the test give them.</summary>
internal static class ShippedPackages
{
    /// <returns>Each package by name, with its version.</returns>
    public static IReadOnlyDictionary<string, string> Versions()
    {
        var lists = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "patchers"), "*.deps.json", SearchOption.AllDirectories)
            .Append(Path.Combine(AppContext.BaseDirectory, "PatchStudio.deps.json"));
        Dictionary<string, string> shipped = [];
        foreach (var list in lists)
        {
            using var deps = JsonDocument.Parse(File.ReadAllText(list));
            var libraries = deps.RootElement.GetProperty("libraries");
            foreach (var library in deps.RootElement.GetProperty("targets").EnumerateObject().SelectMany(t => t.Value.EnumerateObject()))
            {
                var runs = library.Value.TryGetProperty("runtime", out _) || library.Value.TryGetProperty("native", out _) || library.Value.TryGetProperty("runtimeTargets", out _);
                if (runs && libraries.GetProperty(library.Name).GetProperty("type").GetString() == "package")
                {
                    var parts = library.Name.Split('/');
                    shipped[parts[0]] = parts[1];
                }
            }
        }
        return shipped;
    }

    /// <returns>The folder NuGet restored a package's version to.</returns>
    [SuppressMessage("Globalization", "CA1308", Justification = "NuGet lays packages out under their lower-case names")]
    public static string Folder(string package, string version)
    {
        using var assets = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo.Root(), "src", "PatchStudio.App", "obj", "project.assets.json")));
        var root = assets.RootElement.GetProperty("packageFolders").EnumerateObject().First().Name;
        return Path.Combine(root, package.ToLowerInvariant(), version.ToLowerInvariant());
    }
}
