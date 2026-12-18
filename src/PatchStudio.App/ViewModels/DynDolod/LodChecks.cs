// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Every check of DynDOLOD's options.</summary>
internal static class LodChecks
{
    public static IReadOnlyList<ILodCheck> All { get; } = [new GrassCheck()];

    /// <summary>What they found, by the option each is about.</summary>
    /// <inheritdoc cref="ILodCheck.Of"/>
    public static IReadOnlyDictionary<string, SwitchHint> Of(ProjectSession session, string? layer) =>
        All.Select(c => (c.Option, Hint: c.Of(session, layer))).Where(c => c.Hint is not null).ToDictionary(c => c.Option, c => c.Hint!, StringComparer.Ordinal);
}
