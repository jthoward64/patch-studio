// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Synthesis;
using Shouldly;

namespace PatchStudio.Tests.Synthesis;

/// <summary>Finds a form's rows by their labels.</summary>
internal static class SettingRowsOf
{
    public static T Row<T>(this SynthesisSettingsViewModel settings, string label)
        where T : SettingRowViewModel => settings.Rows.Row<T>(label);

    public static T Row<T>(this IEnumerable<SettingRowViewModel> rows, string label)
        where T : SettingRowViewModel => rows.Single(r => r.Label == label).ShouldBeOfType<T>();
}
