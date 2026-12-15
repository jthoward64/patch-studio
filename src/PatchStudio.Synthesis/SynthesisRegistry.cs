// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;

namespace PatchStudio.Synthesis;

/// <summary>A patcher Synthesis's public registry lists.</summary>
/// <param name="Repository">Its repository, as git clones it.</param>
/// <param name="Project">Its project file, relative to the repository.</param>
/// <param name="Name">What it is called.</param>
/// <param name="Description">One line on what it does; empty when it gives none.</param>
/// <param name="Games">The games it patches, as Mutagen's game categories name them.</param>
/// <param name="Commit">The commit the registry last saw.</param>
public sealed record RegistryPatcher(string Repository, string Project, string Name, string Description, IReadOnlyList<string> Games, string Commit);

/// <summary>Synthesis's public registry of patchers, fetched at most once a day and kept.</summary>
public static class SynthesisRegistry
{
    public const string ListingUrl = "https://raw.githubusercontent.com/Mutagen-Modding/Synthesis.Registry/release/mutagen-automatic-listing.json";

    /// <summary>The listing's patchers, those it marks hidden left out.</summary>
    public static IReadOnlyList<RegistryPatcher> Read(string json)
    {
        using var listing = JsonDocument.Parse(json);
        List<RegistryPatcher> found = [];
        foreach (var repository in listing.RootElement.GetProperty("Repositories").EnumerateArray())
        {
            var (user, name, commit) = (repository.GetProperty("User").GetString(), repository.GetProperty("Repository").GetString(), repository.GetProperty("Sha").GetString());
            foreach (var patcher in repository.GetProperty("Patchers").EnumerateArray())
            {
                var custom = patcher.TryGetProperty("Customization", out var c) ? c : default;
                if (custom.ValueKind == JsonValueKind.Object && custom.TryGetProperty("Visibility", out var visible) && visible.GetString() is "Exclude" or "Hidden")
                {
                    continue;
                }
                var project = patcher.GetProperty("ProjectPath").GetString() ?? "";
                found.Add(new RegistryPatcher(
                    $"https://github.com/{user}/{name}.git", project,
                    Text(custom, "Nickname") ?? Path.GetFileNameWithoutExtension(project.Replace('\\', '/')),
                    Text(custom, "OneLineDescription") ?? "",
                    patcher.TryGetProperty("IncludedLibraries", out var games) ? [.. games.EnumerateArray().Select(g => g.GetString()).OfType<string>()] : [],
                    commit ?? ""));
            }
        }
        return [.. found.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>The listing, read again from the registry when the kept copy is a day old or missing.</summary>
    /// <param name="kept">Where the listing is kept.</param>
    /// <param name="http">Fetches the listing.</param>
    /// <param name="cancel">Stops the fetch.</param>
    public static async Task<IReadOnlyList<RegistryPatcher>> LoadAsync(string kept, HttpClient http, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(http);
        if (!File.Exists(kept) || File.GetLastWriteTimeUtc(kept) < DateTime.UtcNow.AddDays(-1))
        {
            var json = await http.GetStringAsync(new Uri(ListingUrl), cancel).ConfigureAwait(false);
            Directory.CreateDirectory(Path.GetDirectoryName(kept)!);
            await File.WriteAllTextAsync(kept, json, cancel).ConfigureAwait(false);
        }
        return Read(await File.ReadAllTextAsync(kept, cancel).ConfigureAwait(false));
    }

    private static string? Text(JsonElement custom, string name) =>
        custom.ValueKind == JsonValueKind.Object && custom.TryGetProperty(name, out var value) && value.GetString() is { Length: > 0 } text ? text : null;
}
