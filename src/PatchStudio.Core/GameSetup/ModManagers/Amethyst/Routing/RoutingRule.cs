// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst.Routing;

/// <summary>An Amethyst routing rule (<c>CustomRule</c>). Companion, mirror and sibling options need the whole mod and are not applied.</summary>
/// <param name="Id">Stable identity that <c>routing_rules.json</c> refers to.</param>
/// <param name="Dest">Destination relative to the game root.</param>
internal sealed record RoutingRule(string Id, string Dest)
{
    public IReadOnlyList<string> Extensions { get; init; } = [];

    public IReadOnlyList<string> Folders { get; init; } = [];

    public IReadOnlyList<string> Filenames { get; init; } = [];

    public IReadOnlyList<string> ExcludeExtensions { get; init; } = [];

    public bool LooseOnly { get; init; }

    public bool Flatten { get; init; }

    public bool IncludeSiblings { get; init; }

    public bool ToPrefix { get; init; }
}
