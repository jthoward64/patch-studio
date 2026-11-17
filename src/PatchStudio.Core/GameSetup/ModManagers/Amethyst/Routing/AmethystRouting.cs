// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst.Routing;

/// <summary>Where Amethyst deploys a mod's file: the first rule that claims it decides (<c>compute_routed_dest</c>).</summary>
internal sealed class AmethystRouting
{
    private const string OverridesFile = "routing_rules.json";

    private readonly IReadOnlyList<RuleMatcher> _rules;

    private AmethystRouting(IEnumerable<RoutingRule> rules) => _rules = [.. rules.Select(r => new RuleMatcher(r))];

    /// <param name="gameName">Amethyst's name for the game.</param>
    /// <param name="gameConfigDirectory">Amethyst's per-game config folder, when there is one.</param>
    public static AmethystRouting Load(string gameName, string? gameConfigDirectory)
    {
        var builtIn = BuiltInRoutingRules.For(gameName);
        using var overrides = gameConfigDirectory is null ? null : JsonElements.ParseFile(Path.Combine(gameConfigDirectory, OverridesFile));
        return new AmethystRouting(overrides is null ? builtIn : RoutingOverrides.Apply(builtIn, overrides.RootElement));
    }

    /// <param name="layerPath">Relative to the mod's folder, <c>/</c> separated, cased as on disk.</param>
    public RouteResult Route(string layerPath)
    {
        foreach (var matcher in _rules)
        {
            if (matcher.Match(layerPath) is { } stripLength)
            {
                return matcher.Rule.ToPrefix ? new RouteResult(true, null) : new RouteResult(true, Destination(matcher.Rule, layerPath, stripLength));
            }
        }
        return RouteResult.Unclaimed;
    }

    private static string Destination(RoutingRule rule, string layerPath, int stripLength)
    {
        var tail = rule switch
        {
            { IncludeSiblings: true } when layerPath.Contains('/', StringComparison.Ordinal) => layerPath,
            { Flatten: true } when stripLength >= 0 => layerPath[stripLength..].TrimStart('/'),
            { Flatten: true } => DataPath.FileName(layerPath),
            _ => layerPath,
        };
        var dest = DataPath.Normalize(rule.Dest);
        return dest.Length == 0 ? tail : dest + "/" + tail;
    }
}
