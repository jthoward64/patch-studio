// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Where a framework reads the project's framework layers back from their written files otherwise than the layers' Edits mean, each record
/// worked out again only once what it is worked out from changes.</summary>
internal sealed class ReadBack
{
    // by record, the frameworks reading it otherwise, with what that was worked out from; only records written in the latest pass
    private volatile Dictionary<FormKey, Verdict> _last = [];

    /// <returns>For each framework layer, the records the framework gives otherwise than the layer's Edits there; null while the frameworks have not
    /// read the layers as they stand.</returns>
    /// <param name="state">The project's Edits and frameworks.</param>
    /// <param name="known">A record as the load order leaves it; null for one not read.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="cancel">Stops between records.</param>
    public IReadOnlyDictionary<string, IReadOnlySet<FormKey>>? Otherwise(
        SessionState state, Func<FormKey, IRecordContext?> known, IModlistContext modlist, CancellationToken cancel)
    {
        var (frameworks, replay) = (state.Frameworks, state.Replay);
        if (state.FrameworksPending || !frameworks.Layers.WrittenFrom(replay.WrittenOn))
        {
            return null;
        }
        var keywords = new Lazy<PreviewKeywords>(() => new PreviewKeywords(modlist));
        var found = new Dictionary<string, HashSet<FormKey>>(StringComparer.Ordinal);
        var (last, next) = (_last, new Dictionary<FormKey, Verdict>());
        var order = new Order(frameworks);
        foreach (var (record, written) in replay.WrittenOn)
        {
            cancel.ThrowIfCancellationRequested();
            if (known(record) is not { } context)
            {
                continue;
            }
            var effects = frameworks.Runtime.Effects(context, frameworks.Runtime.Layers.Count, replay.EditsOn);
            List<AppliedEdit> own = [.. replay.EditsOn[record]];
            if (!last.TryGetValue(record, out var verdict) || !verdict.Holds(effects, written, own))
            {
                List<Edit> plain = [.. own.Select(e => e.Edit)];
                verdict = new Verdict(effects, written, own, [
                    .. written.GroupBy(w => w.Layer.Framework, StringComparer.Ordinal)
                        .Where(f => !Same(context, plain, effects, f.Key, [.. f.Select(w => w.Edit.Edit)], frameworks.Layers, order, modlist, keywords.Value))
                        .SelectMany(f => f.Select(w => w.Layer.Id))
                        .Distinct(StringComparer.Ordinal),
                ]);
            }
            next[record] = verdict;
            foreach (var layer in verdict.Layers)
            {
                (found.TryGetValue(layer, out var records) ? records : found[layer] = []).Add(record);
            }
        }
        _last = next;
        return found.ToDictionary(f => f.Key, f => (IReadOnlySet<FormKey>)f.Value, StringComparer.Ordinal);
    }

    // the same Edits, else the record as everything leaves it, field by field, against the same with the framework's Edits put back as meant where it
    // applies them, as a framework gives nothing a record already holds and a line may leave out what changes nothing
    private static bool Same(
        IRecordContext record, List<Edit> own, IReadOnlyList<AppliedEdit> effects, string? framework, IReadOnlyList<Edit> meant, FrameworkLayers layers, Order order,
        IModlistContext modlist, PreviewKeywords keywords)
    {
        List<Edit> read = [], others = [];
        var (at, place) = (-1, order.Of(framework));
        foreach (var effect in effects)
        {
            if (layers.WriterOf(effect.Origin) == framework)
            {
                read.Add(effect.Edit);
                at = at < 0 ? others.Count : at;
            }
            else
            {
                at = at < 0 && order.Of(effect.Origin) > place ? others.Count : at;
                others.Add(effect.Edit);
            }
        }
        if (meant.Count == read.Count && meant.CountBy(e => e).All(c => read.Count(e => e == c.Key) == c.Value))
        {
            return true;
        }
        others.InsertRange(at < 0 ? others.Count : at, meant);
        return !RecordInspection.Compare(
            [RecordFields.Read(EditPreview.Of(record, [.. own, .. others], modlist, keywords)), RecordFields.Read(EditPreview.Of(record, [.. own, .. effects.Select(e => e.Edit)], modlist, keywords))])
            .Any(Differs);
    }

    private static bool Differs(InspectedField field) => field.Changed || field.Children.Any(Differs);

    /// <summary>Where each runtime framework applies in game, by its place among the runtime layers.</summary>
    private sealed class Order(SessionFrameworks frameworks)
    {
        private readonly Dictionary<string, int> _layers = frameworks.Runtime.Layers.Select((l, i) => (l.Info.Name, i)).DistinctBy(l => l.Name)
            .ToDictionary(l => l.Name, l => l.i, StringComparer.Ordinal);

        private readonly Dictionary<string, int> _writers = [with(StringComparer.Ordinal)];

        /// <summary>The place of the last runtime layer of the patcher writing the framework's files; last of all for one with none.</summary>
        public int Of(string? framework)
        {
            if (framework is null)
            {
                return int.MaxValue;
            }
            if (!_writers.TryGetValue(framework, out var place))
            {
                _writers[framework] = place = frameworks.Patchers.Sessions
                    .Where(s => (Untrusted.Try(() => s.Session.Writers) ?? []).Any(w => w.Info.Id == framework))
                    .SelectMany(s => Untrusted.Try(() => s.Session.RuntimeLayers) ?? [])
                    .Select(l => _layers.GetValueOrDefault(l.Info.Name, -1))
                    .DefaultIfEmpty(int.MaxValue)
                    .Max();
            }
            return place;
        }

        /// <summary>The place of the runtime layer giving the Edit.</summary>
        public int Of(EditOrigin origin) => origin switch
        {
            RuntimeOrigin runtime => _layers.GetValueOrDefault(runtime.Framework, -1),
            LayerOrigin layer => _layers.GetValueOrDefault(layer.Runtime.Framework, -1),
            _ => -1,
        };
    }

    /// <param name="Effects">What the frameworks gave the record.</param>
    /// <param name="Written">The framework layers' Edits on it.</param>
    /// <param name="Own">The project's other Edits on it.</param>
    /// <param name="Layers">The IDs of the layers read back otherwise on it.</param>
    private sealed record Verdict(
        IReadOnlyList<AppliedEdit> Effects, IReadOnlyList<(RuleLayer Layer, AppliedEdit Edit)> Written, IReadOnlyList<AppliedEdit> Own, IReadOnlyList<string> Layers)
    {
        public bool Holds(IReadOnlyList<AppliedEdit> effects, IReadOnlyList<(RuleLayer Layer, AppliedEdit Edit)> written, IReadOnlyList<AppliedEdit> own) =>
            ReferenceEquals(effects, Effects) && (ReferenceEquals(written, Written) || written.SequenceEqual(Written)) && own.SequenceEqual(Own);
    }
}
