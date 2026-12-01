// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The panel layouts kept in a folder: the one in use, the ones saved by name, and which is the default.</summary>
/// <param name="folder">Where they are kept.</param>
internal sealed class LayoutLibrary(string folder)
{
    public const string StandardPreset = "standard";
    public const string StackedPreset = "stacked";
    public const string RecordsPreset = "records";
    public const string PreviewsPreset = "previews";

    /// <summary>The layouts that ship, by ID, standard first.</summary>
    public static IReadOnlyList<string> Presets { get; } = [StandardPreset, StackedPreset, RecordsPreset, PreviewsPreset];

    public static string PresetName(string id) => id switch
    {
        StackedPreset => Strings.LayoutStacked,
        RecordsPreset => Strings.LayoutRecords,
        PreviewsPreset => Strings.LayoutPreviews,
        _ => Strings.LayoutStandard,
    };

    /// <summary>The layout in use, saved as the window closes.</summary>
    public string Current => Path.Combine(folder, "layout.xml");

    private string Named => Path.Combine(folder, "layouts");

    private string DefaultFile => Path.Combine(Named, "default.txt");

    /// <summary>The layouts that ship, then the saved ones, the default marked.</summary>
    public IReadOnlyList<LayoutEntry> Entries()
    {
        var chosen = Default;
        return
        [
            .. Presets.Select(id => new LayoutEntry(new LayoutChoice(true, id), PresetName(id), chosen == new LayoutChoice(true, id))),
            .. Saved().Select(name => new LayoutEntry(new LayoutChoice(false, name), name, chosen == new LayoutChoice(false, name))),
        ];
    }

    /// <summary>The names of the saved layouts, in order.</summary>
    public IReadOnlyList<string> Saved() =>
        Directory.Exists(Named) ? [.. Directory.EnumerateFiles(Named, "*.xml").Select(Path.GetFileNameWithoutExtension).OfType<string>().Order(StringComparer.CurrentCultureIgnoreCase)] : [];

    /// <summary>Where a saved layout lives; null for a name that cannot be a file name.</summary>
    public string? PathOf(string name) =>
        name.Trim() is { Length: > 0 } trimmed && trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && trimmed is not ("." or "..")
            ? Path.Combine(Named, trimmed + ".xml")
            : null;

    public void Delete(string name)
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
    public LayoutChoice Default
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
