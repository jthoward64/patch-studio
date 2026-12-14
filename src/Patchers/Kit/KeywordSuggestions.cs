// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A Recipe that suggests a patcher's keyword Traits from what a record is.</summary>
/// <remarks>A dismissed keyword is not suggested.</remarks>
/// <param name="patcher">The patcher's ID, which qualifies the Traits' names.</param>
/// <param name="info">The Recipe's identity.</param>
/// <param name="traits">The patcher's keyword Traits.</param>
public abstract class KeywordSuggestions(string patcher, RecipeInfo info, IReadOnlyList<KeywordTrait> traits) : IRecipe
{
    private readonly HashSet<string> _names = [.. (traits ?? throw new ArgumentNullException(nameof(traits))).Select(t => t.Info.Name)];

    /// <inheritdoc/>
    public RecipeInfo Info => info;

    /// <inheritdoc/>
    public virtual RecipeType? Type => null;

    /// <inheritdoc/>
    public abstract IReadOnlySet<string> RecordTypes { get; }

    /// <inheritdoc/>
    public IReadOnlySet<string> Traits => field ??= Offered(EditorIds).Select(Qualified).ToHashSet(StringComparer.Ordinal);

    /// <inheritdoc/>
    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        return Candidates(record, ask.Running)
            .Where(c => _names.Contains(c.EditorId) && !ask.Dismissed.Contains(Qualified(c.EditorId)))
            .DistinctBy(c => c.EditorId)
            .Select(c => new Suggestion(Qualified(c.EditorId), c.Reason));
    }

    /// <summary>The editor IDs of every keyword <see cref="Candidates"/> can give.</summary>
    protected abstract IEnumerable<string> EditorIds { get; }

    /// <summary>The keywords the record calls for, by editor ID, each with why; ones the patcher has no Trait for are left out.</summary>
    /// <param name="record">The record.</param>
    /// <param name="running">Whether the user runs the Recipe, so ones it is less sure of are wanted too.</param>
    protected abstract IEnumerable<(string EditorId, string Reason)> Candidates(IRecordContext record, bool running);

    private IEnumerable<string> Offered(IEnumerable<string> editorIds) => editorIds.Where(_names.Contains);

    private string Qualified(string editorId) => $"{patcher}:{editorId}";
}
