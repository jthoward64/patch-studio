// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

public static class ExportPresets
{
    public static readonly ExportPreset Plugin = new("Plugin only", [EspWriter.Id]);

    /// <summary>Runtime frameworks where they can express an Edit, the plugin for the rest.</summary>
    public static readonly ExportPreset Frameworks = new("Frameworks, then plugin", ["kid", "robco", "skypatcher", "spid", "flm", EspWriter.Id]);

    public static IReadOnlyList<ExportPreset> BuiltIn { get; } = [Frameworks, Plugin];
}
