// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A panel layout to apply: one that ships, by its ID, or one the user saved, by its name.</summary>
internal sealed record LayoutChoice(bool Preset, string Name);

/// <summary>The panel layouts kept beside the modlists file: the one in use, the ones saved by name, and which is the default.</summary>
internal static class LayoutLibrary
{
    public const string StandardPreset = "standard";
    public const string ColumnsPreset = "columns";
    public const string RecordsPreset = "records";

    /// <summary>The layouts that ship, by ID, standard first.</summary>
    public static IReadOnlyList<string> Presets { get; } = [StandardPreset, ColumnsPreset, RecordsPreset];

    public static string PresetName(string id) => id switch
    {
        ColumnsPreset => Strings.LayoutColumns,
        RecordsPreset => Strings.LayoutRecords,
        _ => Strings.LayoutStandard,
    };

    private static string Folder => Path.GetDirectoryName(ModlistStore.DefaultPath)!;

    /// <summary>The layout in use, saved as the window closes.</summary>
    public static string Current => Path.Combine(Folder, "layout.xml");

    private static string Named => Path.Combine(Folder, "layouts");

    private static string DefaultFile => Path.Combine(Named, "default.txt");

    /// <summary>The names of the saved layouts, in order.</summary>
    public static IReadOnlyList<string> Saved() =>
        Directory.Exists(Named) ? [.. Directory.EnumerateFiles(Named, "*.xml").Select(Path.GetFileNameWithoutExtension).OfType<string>().Order(StringComparer.CurrentCultureIgnoreCase)] : [];

    /// <summary>Where a saved layout lives; null for a name that cannot be a file name.</summary>
    public static string? PathOf(string name) =>
        name.Trim() is { Length: > 0 } trimmed && trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && trimmed is not ("." or "..")
            ? Path.Combine(Named, trimmed + ".xml")
            : null;

    public static void Delete(string name)
    {
        if (PathOf(name) is { } path)
        {
            File.Delete(path);
        }
        if (Default is { Preset: false } chosen && chosen.Name == name)
        {
            Default = new LayoutChoice(true, StandardPreset);
        }
    }

    /// <summary>What a project opens with when no layout is in use, and what resetting the layout applies.</summary>
    public static LayoutChoice Default
    {
        get => Safely(() => File.ReadAllText(DefaultFile).Split(':', 2) is [var kind, var name] ? new LayoutChoice(kind == "preset", name.Trim()) : null)
            ?? new LayoutChoice(true, StandardPreset);
        set
        {
            Directory.CreateDirectory(Named);
            File.WriteAllText(DefaultFile, $"{(value.Preset ? "preset" : "saved")}:{value.Name}");
        }
    }

    // a missing or unreadable default falls back to the standard preset
    [SuppressMessage("Design", "CA1031", Justification = "Any failure to read the default falls back to the standard layout")]
    private static T? Safely<T>(Func<T?> read)
        where T : class
    {
        try
        {
            return read();
        }
        catch (Exception)
        {
            return null;
        }
    }
}
