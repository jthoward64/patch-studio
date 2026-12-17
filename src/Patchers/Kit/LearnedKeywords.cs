// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>Which of a patcher's keywords a model decides, in place of the rules written for them.</summary>
/// <param name="Model">The model.</param>
/// <param name="Head">The model's keyword deciding a patcher's, as a men's keyword or a see-through grade shares its garment's; null for one left to its rules.</param>
/// <param name="Kept">The terms of a keyword's rules that still must hold beside the model, as how see-through its cloth is; null for none.</param>
public sealed record LearnedKeywords(MeshShapeModel Model, Func<string, string?> Head, Func<MeshShapeRule, MeshShapeTerm, bool>? Kept = null)
{
    /// <summary>The group of keywords a keyword excludes on one item, of which only the likeliest holding is said; null for a keyword that excludes none.</summary>
    public Func<string, string?>? Group { get; init; }

    /// <summary>
    /// The rules as they run: a keyword the model has a head for is one rule, the head's likelihood over its threshold for
    /// that wearer with the terms kept, under its rules' gate and everything outranking any of them; the rest are as written.
    /// </summary>
    /// <param name="rules">The rules as written.</param>
    public IReadOnlyList<MeshShapeRule> Over(IReadOnlyList<MeshShapeRule> rules) =>
    [
        .. rules.GroupBy(r => (r.Keyword, r.Sex)).SelectMany(own => Head(own.Key.Keyword) is { } head && Model.Keywords.Contains(head)
            ? [new MeshShapeRule(
                own.Key.Keyword,
                own.Key.Sex,
                [new MeshShapeTerm(new LearnedLikelihood(head), AtLeast: Model.Threshold(head, own.Key.Sex)), .. own.SelectMany(r => r.Terms.Where(t => Kept?.Invoke(r, t) == true)).Distinct()],
                own.First().Requires,
                Outranked: own.SelectMany(r => r.Outranked ?? []).Distinct().ToList() is { Count: > 0 } over ? over : null)]
            : own.AsEnumerable()),
    ];
}
