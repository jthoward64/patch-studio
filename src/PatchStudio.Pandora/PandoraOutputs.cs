// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Pandora;

/// <summary>What Pandora itself, run outside PatchStudio, left in mods.</summary>
public static class PandoraOutputs
{
    private const string Choice = "ActiveMods.json";

    private const string Folder = "Pandora_Engine";

    private static readonly string[] Marks = [Choice, "PreviousOutput.txt"];

    /// <summary>Pandora's earlier output, which a layer makes anew.</summary>
    public static EarlierOutputs Earlier { get; } = EarlierOutputs.Named(BehaviorPatcher.Generator, [.. Marks.Select(m => $"{Folder}/{m}")]);

    /// <summary>The modlist's layers holding its output, overwrite and the game's own folder among them, lowest first.</summary>
    public static IReadOnlyList<string> Enabled(DataSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return [.. source.Layers.Where(l => Marks.Any(m => Find(l.Root, m) is not null)).Select(l => l.Name).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>The patches the modlist's author had Pandora apply, from a layer holding its output: the highest enabled one first, else the mod turned off most recently written.</summary>
    /// <param name="source">The modlist's data.</param>
    /// <param name="patches">The modlist's patches, by name.</param>
    /// <returns>The choice and the layer it is from; null when none holds one.</returns>
    public static (BehaviorPatching Patching, string Mod)? Choose(DataSource source, IReadOnlyList<BehaviorPatch> patches)
    {
        ArgumentNullException.ThrowIfNull(source);
        var enabled = Enumerable.Reverse(source.Layers).Select(l => (l.Name, File: Find(l.Root, Choice))).ToList();
        var others = source.ModsDirectory is { } mods && Directory.Exists(mods)
            ? Directory.EnumerateDirectories(mods).Select(m => (Name: Path.GetFileName(m), File: Find(m, Choice))).Where(m => m.File is not null).OrderByDescending(m => File.GetLastWriteTimeUtc(m.File!))
            : Enumerable.Empty<(string, string?)>();
        foreach (var (mod, file) in enabled.Concat(others))
        {
            if (file is not null && Read(file) is { } choice)
            {
                return (PatchingOf(choice, patches), mod);
            }
        }
        return null;
    }

    /// <summary>What Pandora last ran with, from the highest enabled layer holding its output, beside the patches installed now; null when no enabled
    /// layer holds a choice it can read.</summary>
    public static OutsideRun? LastRun(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        foreach (var layer in Enumerable.Reverse(data.Source.Layers))
        {
            if (Find(layer.Root, Choice) is { } file && Read(file) is { } choice)
            {
                return new OutsideRun(ToolKind.Pandora, layer.Name,
                    [.. choice.Select(c => c.Code).Where(c => !c.Equals(BehaviorPatches.Own, StringComparison.OrdinalIgnoreCase))],
                    [.. BehaviorInputs.Of(data).Patches.Select(p => new RunInput(p.Code, p.Name, p.Mod))]);
            }
        }
        return null;
    }

    private static BehaviorPatching PatchingOf(IReadOnlyList<(string Code, bool Active)> choice, IReadOnlyList<BehaviorPatch> patches)
    {
        var known = patches.Select(p => p.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<string> order = [.. choice.Where(c => known.Contains(c.Code)).Select(c => c.Code)];
        var ordered = new BehaviorPatching { Off = [.. choice.Where(c => !c.Active && known.Contains(c.Code)).Select(c => c.Code)], Order = order };
        return BehaviorPatches.Ordered(patches, ordered).SequenceEqual(patches) ? ordered with { Order = null } : ordered;
    }

    // an object by code, or a list in later versions
    private static List<(string Code, bool Active)>? Read(string file)
    {
        try
        {
            using var read = JsonDocument.Parse(File.ReadAllText(file));
            var patches = read.RootElement.ValueKind == JsonValueKind.Object
                ? read.RootElement.EnumerateObject().Select(p => (Code: p.Name, Patch: p.Value))
                : read.RootElement.EnumerateArray().Select(p => (Code: Value(p, "code")?.GetString() ?? "", Patch: p));
            return [.. patches.Select(p => (p.Code, Active: Value(p.Patch, "active")?.GetBoolean() ?? true, Priority: Value(p.Patch, "priority")?.GetInt64() ?? long.MaxValue))
                .OrderBy(p => p.Priority).Select(p => (p.Code, p.Active)).DistinctBy(p => p.Code, StringComparer.OrdinalIgnoreCase)];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    private static JsonElement? Value(JsonElement of, string name) =>
        of.EnumerateObject().Where(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Select(p => (JsonElement?)p.Value).FirstOrDefault();

    // the folder can be in any case
    private static string? Find(string root, string name)
    {
        var any = new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive, IgnoreInaccessible = true };
        return Directory.Exists(root)
            ? Directory.EnumerateDirectories(root, Folder, any).SelectMany(d => Directory.EnumerateFiles(d, name, any)).FirstOrDefault()
            : null;
    }
}
