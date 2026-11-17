// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

public static class ExportPresets
{
    public static readonly ExportPreset Plugin = new("Plugin only", [EspWriter.Id]);

    /// <summary>Runtime frameworks where they can express an Edit, the plugin for the rest.</summary>
    public static readonly ExportPreset Frameworks = new("Frameworks, then plugin", ["kid", "robco", "skypatcher", "spid", "flm", EspWriter.Id]);

    /// <summary>Armor keywords into Outfit Keyword Tagger's Edits.json, the rest into the plugin.</summary>
    public static readonly ExportPreset OutfitKeywordTagger = new("Outfit Keyword Tagger, then plugin", ["okt", EspWriter.Id]);

    /// <summary>The plugin as Spriggit text, through the user's Spriggit CLI.</summary>
    public static readonly ExportPreset Spriggit = new("Spriggit text", [SpriggitWriter.Id]);

    public static IReadOnlyList<ExportPreset> BuiltIn { get; } = [Frameworks, OutfitKeywordTagger, Plugin, Spriggit];
}
