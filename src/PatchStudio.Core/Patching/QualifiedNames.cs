// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>Traits and Recipes are named <c>patcherId:name</c> outside their patcher.</summary>
public static class QualifiedNames
{
    public static string Of(string patcherId, string name) => $"{patcherId}:{name}";

    public static string PatcherOf(string qualifiedName) => qualifiedName[..Math.Max(0, qualifiedName.IndexOf(':', StringComparison.Ordinal))];
}
