// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The bases a placed reference may have in game, where the game rolls for them.</summary>
internal sealed class PossibleBases
{
    private readonly IReadOnlyList<(double Percent, IReadOnlyList<FormKey> Bases)> _lines;

    private PossibleBases(IReadOnlyList<(double, IReadOnlyList<FormKey>)> lines) => _lines = lines;

    /// <param name="rules">The rules touching the reference.</param>
    /// <returns>Null when the game rolls for no base.</returns>
    public static PossibleBases? Of(IReadOnlyList<RecordRule> rules)
    {
        List<(double, IReadOnlyList<FormKey>)> lines =
        [
            .. rules.Where(r => r.Roll is not null)
                .Select(r => (r.Roll!.Percent, (IReadOnlyList<FormKey>)[.. r.Changes.Select(c => c.Change).Concat(r.Roll.OneOf).OfType<SetLink>().Where(s => s.Link == RecordLink.BaseObject).Select(s => s.Value).OfType<FormKey>()]))
                .Where(l => l.Item2.Count > 0),
        ];
        return lines.Count == 0 ? null : new PossibleBases(lines);
    }

    /// <summary>Every base a line may give, once each.</summary>
    public IReadOnlyList<FormKey> Forms => [.. _lines.SelectMany(l => l.Bases).Distinct()];

    // a line that always applies once reached leaves nothing unchanged
    private bool MayStay => _lines.All(l => l.Percent < 100);

    /// <summary>How many bases it may have, its own included when it may keep it.</summary>
    /// <param name="own">The base the load order gives it.</param>
    public int Count(FormKey own) => Forms.Union(MayStay ? [own] : []).Count();

    /// <summary>A line for each base, in the order tried, with the chance its rule gives.</summary>
    /// <param name="name">A base's name.</param>
    public string Text(Func<FormKey, string> name) => string.Join('\n',
    [
        .. _lines.SelectMany((l, i) => l.Bases.Select(b => Described(name(b), l.Bases.Count, l.Percent, first: i == 0))),
        .. MayStay ? [Strings.ReferencesUnchanged] : Array.Empty<string>(),
    ]);

    private static string Described(string name, int picks, double percent, bool first)
    {
        List<string> parts = [];
        if (picks > 1)
        {
            parts.Add(Formats.Format(Formats.ReferencesOneOf, picks));
        }
        if (percent < 100)
        {
            parts.Add(Formats.Format(Formats.ReferencesChance, RecordLabels.Number(percent)));
        }
        if (!first)
        {
            parts.Add(Strings.ReferencesFallback);
        }
        return parts.Count == 0 ? name : Punctuation.Qualified(name, Punctuation.List(parts));
    }
}
