// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Settings;

namespace PatchStudio.Tests.Projects;

/// <summary>Saved filters and presets in files of their own, empty to start.</summary>
internal static class TestFilters
{
    public static UserPresets Presets() => UserPresets.Load(Path.Combine(Path.GetTempPath(), "patchstudio-presets-" + Guid.NewGuid().ToString("N"), "presets.xml"));

    public static SavedFilters New() => SavedFilters.Load(Path.Combine(Path.GetTempPath(), "patchstudio-filters-" + Guid.NewGuid().ToString("N"), "filters.xml"));
}
