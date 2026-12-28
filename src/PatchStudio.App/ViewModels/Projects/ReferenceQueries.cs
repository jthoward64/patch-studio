// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The placed references of base objects, and what to swap their bases for, read off the UI thread.</summary>
/// <param name="session">The project as it is open now, once it is.</param>
internal sealed class ReferenceQueries(Func<Task<ProjectSession>> session)
{
    // the references of a tab's base objects; a tab of references or of nothing has none
    public async Task<IReadOnlyList<ReferenceRowViewModel>> RowsAsync(TraitsTarget target)
    {
        var open = await session().ConfigureAwait(false);
        if (target is not { Kind: { } kind, Rows.Count: > 0 } || open.Records.PlacedKinds.Contains(kind))
        {
            return [];
        }
        var bases = target.Rows.ToDictionary(r => r.Record.FormKey, r => r.Record.Name ?? r.Record.EditorId ?? r.Record.FormKey.ToString());
        var references = await open.ReferencesOf(bases.Keys).ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var cells = open.Records.Catalog(open.Records.Kind("Cell"));
            var now = open.Now;
            // the base the last runtime framework to swap it gives each reference, such as Base Object Swapper
            var contexts = references.GroupBy(r => r.Kind).SelectMany(g => open.Contexts(open.Records.PlacedKind(g.Key), g.Select(r => r.Summary))).ToList();
            var swapped = contexts
                .Select(c => (c.FormKey, Base: now.Baseline(c).Select(e => e.Edit.Change).OfType<Contract.Edits.SetLink>()
                    .LastOrDefault(s => s.Link == Contract.Edits.RecordLink.BaseObject)?.Value))
                .Where(c => c.Base is not null)
                .ToDictionary(c => c.FormKey, c => c.Base!.Value);
            var possible = contexts.Select(c => (c.FormKey, Bases: PossibleBases.Of(open.Rules(c)))).Where(c => c.Bases is not null).ToDictionary(c => c.FormKey, c => c.Bases!);
            var names = open.Records.Resolve(swapped.Values.Concat(possible.Values.SelectMany(p => p.Forms)).Distinct(), [])
                .ToDictionary(r => r.Key, r => (r.Value.Record as Mutagen.Bethesda.Plugins.Aspects.INamedGetter)?.Name ?? r.Value.Record.EditorID ?? r.Key.ToString());
            var precombined = open.Precombined.Of(references).Select(r => r.Reference).ToHashSet();
            string Named(FormKey form) => names.GetValueOrDefault(form) ?? form.ToString();
            return (IReadOnlyList<ReferenceRowViewModel>)[.. references.Select(r =>
            {
                var may = possible.GetValueOrDefault(r.Reference);
                return new ReferenceRowViewModel(
                    r, bases.GetValueOrDefault(r.Base) ?? r.Base.ToString(), cells.Find(r.Cell)?.EditorId ?? r.Cell.ToString(),
                    may is not null ? Formats.Format(Formats.ReferencesPossible, may.Count(r.Base)) : swapped.TryGetValue(r.Reference, out var runtime) ? Named(runtime) : "",
                    may?.Text(Named), precombined.Contains(r.Reference));
            })];
        }).ConfigureAwait(false);
    }

    // the records of the types the references' base objects are, so a chair is swapped for furniture
    public async Task<IReadOnlyList<LinkChoice>> BasesAsync(IReadOnlyList<IndexedReference> references)
    {
        var open = await session().ConfigureAwait(false);
        return await Task.Run(() => (IReadOnlyList<LinkChoice>)[.. open.Records.Resolve([.. references.Select(r => r.Base).Distinct()], []).Values
            .Select(r => r.Kind).Distinct().SelectMany(k => open.Catalog(k).Records)
            .Select(r => new LinkChoice(r.FormKey, LinkChoice.Of(r))).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)]).ConfigureAwait(false);
    }
}
