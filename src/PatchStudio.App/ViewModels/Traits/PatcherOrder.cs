// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The order the Traits panel shows patchers in: the base game's first, then by name.</summary>
internal static class PatcherOrder
{
    private const string First = "vanilla";

    public static IOrderedEnumerable<T> ByPatcher<T>(this IEnumerable<T> items, Func<T, PatcherManifest> patcher) =>
        items.OrderBy(i => patcher(i).Id == First ? 0 : 1).ThenBy(i => patcher(i).Name, StringComparer.CurrentCulture);
}
