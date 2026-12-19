// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

internal static class RuntimeFrameworks
{
    /// <summary>One per DLL, named after its first layer; a layer that fails to list its rules counts none.</summary>
    public static IReadOnlyList<RuntimeFramework> Of(IEnumerable<IRuntimeLayer> layers) =>
    [
        .. layers.GroupBy(l => l.Info.Stage.Path, StringComparer.OrdinalIgnoreCase).Select(g =>
        {
            var rules = g.SelectMany(l => Untrusted.Try(() => l.Rules) ?? []).ToList();
            return new RuntimeFramework(g.First().Info.Name, g.Key, rules.Count,
                [.. rules.Select(r => r.Source?.Path).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)]);
        }),
    ];
}
