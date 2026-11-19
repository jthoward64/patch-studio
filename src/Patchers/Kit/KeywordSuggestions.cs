// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A Recipe that suggests a patcher's keyword Traits from what a record is.</summary>
/// <remarks>A keyword the record has, one whose exclusive group it already has one of, and one dismissed are not suggested.</remarks>
/// <param name="patcher">The patcher's ID, which qualifies the Traits' names.</param>
/// <param name="info">The Recipe's identity.</param>
/// <param name="traits">The patcher's keyword Traits.</param>
public abstract class KeywordSuggestions(string patcher, RecipeInfo info, IReadOnlyList<KeywordTrait> traits) : IRecipe
{
    private readonly Dictionary<string, KeywordTrait> _byName = (traits ?? throw new ArgumentNullException(nameof(traits))).ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
    private readonly ILookup<string, KeywordTrait> _groups = traits.Where(t => t.Info.ExclusiveGroup is not null).ToLookup(t => t.Info.ExclusiveGroup!, StringComparer.Ordinal);

    /// <inheritdoc/>
    public RecipeInfo Info => info;

    /// <inheritdoc/>
    public IEnumerable<string> TraitsFor(IRecordContext record) => Suggest(record, new HashSet<string>()).Select(s => s.Trait);

    /// <inheritdoc/>
    public IEnumerable<Suggestion> Suggest(IRecordContext record, IReadOnlySet<string> dismissed)
    {
        ArgumentNullException.ThrowIfNull(dismissed);
        return Candidates(record)
            .Where(c => _byName.TryGetValue(c.EditorId, out var trait) && !GroupPresent(trait, record) && !dismissed.Contains(Qualified(c.EditorId)))
            .DistinctBy(c => c.EditorId)
            .Select(c => new Suggestion(Qualified(c.EditorId), c.Reason));
    }

    /// <summary>The keywords the record calls for, by editor ID, each with why; ones the patcher has no Trait for are left out.</summary>
    protected abstract IEnumerable<(string EditorId, string Reason)> Candidates(IRecordContext record);

    private string Qualified(string editorId) => $"{patcher}:{editorId}";

    private bool GroupPresent(KeywordTrait trait, IRecordContext record) =>
        trait.Info.ExclusiveGroup is { } group ? _groups[group].Any(t => t.IsPresent(record)) : trait.IsPresent(record);
}
