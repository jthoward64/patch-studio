// SPDX-FileCopyrightText: 2026 Justin Swanson
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/Mutagen-Modding/Synthesis 14cf3fa045e72da68430fbcf7470e9552b0ea8ad: Synthesis.Bethesda.Execution/Patchers/Git/Services/ModifyProject/SwapToProperNetVersion.cs

using System.Globalization;
using System.Xml.Linq;

namespace PatchStudio.Synthesis;

/// <summary>Moves a patcher's target framework up to the one the host's Mutagen needs, keeping a platform suffix such as <c>-windows</c>.</summary>
internal static class PatcherFramework
{
    // Mutagen 0.54 and later need .NET 10
    private const int Needed = 10;

    /// <returns>Whether any target framework changed.</returns>
    public static bool Swap(XElement project)
    {
        var changed = false;
        foreach (var framework in project.Elements().Where(e => e.Name.LocalName == "PropertyGroup").Elements().Where(e => e.Name.LocalName == "TargetFramework"))
        {
            var dash = framework.Value.IndexOf('-', StringComparison.Ordinal);
            var (name, platform) = dash < 0 ? (framework.Value, "") : (framework.Value[..dash], framework.Value[dash..]);
            if (!Older(name))
            {
                continue;
            }
            framework.Value = $"net{Needed}.0{platform}";
            changed = true;
        }
        return changed;
    }

    private static bool Older(string name) =>
        name.StartsWith("netcoreapp", StringComparison.OrdinalIgnoreCase)
        || (name.StartsWith("net", StringComparison.OrdinalIgnoreCase) && double.TryParse(name[3..], CultureInfo.InvariantCulture, out var version) && version < Needed);
}
