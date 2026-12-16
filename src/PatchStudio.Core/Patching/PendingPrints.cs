// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>A replay state's <see cref="LayerPrints"/>, worked out when first asked for from the prints before and the records whose outcome changed.</summary>
internal sealed class PendingPrints
{
    // changes waiting before they are worked out anyway, so a long run of them does not keep every state alive
    private const int MostWaiting = 32;

    private static readonly Lock Gate = new();
    private static readonly ConditionalWeakTable<RecordOutcome, StepPrinted[]> Printed = [];

    private readonly int _waiting;
    private LayerPrints? _done;
    // the change still to be worked out; dropped once it is
    private Change? _change;

    private PendingPrints(LayerPrints done) => _done = done;

    private PendingPrints(Change change, int waiting) => (_change, _waiting) = (change, waiting);

    public static PendingPrints None { get; } = new(LayerPrints.None);

    /// <summary>The prints after a change to some records' outcomes.</summary>
    /// <param name="before">Every outcome before.</param>
    /// <param name="after">Every outcome after.</param>
    /// <param name="changed">The records whose outcome may differ.</param>
    /// <param name="typeOf">The type of a record an Edit targets other than its own; null when it cannot be told.</param>
    public PendingPrints Then(
        ImmutableDictionary<FormKey, RecordOutcome> before, ImmutableDictionary<FormKey, RecordOutcome> after, IReadOnlyCollection<FormKey> changed, Func<FormKey, string?> typeOf)
    {
        var next = new PendingPrints(new Change(this, before, after, changed, typeOf), _done is null ? _waiting + 1 : 1);
        if (next._waiting >= MostWaiting)
        {
            _ = next.Value;
        }
        return next;
    }

    public LayerPrints Value
    {
        get
        {
            lock (Gate)
            {
                var waiting = new Stack<PendingPrints>();
                var link = this;
                while (link._done is null)
                {
                    waiting.Push(link);
                    link = link._change!.Prior;
                }
                var prints = link._done;
                while (waiting.TryPop(out var next))
                {
                    prints = next._done = next._change!.Apply(prints);
                    next._change = null;
                }
                return prints;
            }
        }
    }

    private sealed record Change(
        PendingPrints Prior, ImmutableDictionary<FormKey, RecordOutcome> Before, ImmutableDictionary<FormKey, RecordOutcome> After, IReadOnlyCollection<FormKey> Changed,
        Func<FormKey, string?> TypeOf)
    {
        public LayerPrints Apply(LayerPrints prints)
        {
            List<StepPrinted> removed = [];
            List<StepPrinted> added = [];
            foreach (var key in Changed)
            {
                var (old, now) = (Before.GetValueOrDefault(key), After.GetValueOrDefault(key));
                if (ReferenceEquals(old, now))
                {
                    continue;
                }
                if (old is not null)
                {
                    removed.AddRange(Of(old));
                }
                if (now is not null)
                {
                    added.AddRange(Of(now));
                }
            }
            return prints.With(removed, added);
        }

        private StepPrinted[] Of(RecordOutcome outcome)
        {
            if (!Printed.TryGetValue(outcome, out var printed))
            {
                var own = outcome.Record.FormKey;
                // what a step asserts counts for every type its record's Edits reach
                List<string> types =
                [
                    outcome.Record.RecordType,
                    .. outcome.Edits.Concat(outcome.Written.Select(w => w.Edit)).Select(e => e.Edit.Target).Where(t => t != own).Distinct()
                        .Select(t => TypeOf(t) ?? LayerPrints.AnyType).Where(t => t != outcome.Record.RecordType).Distinct(StringComparer.Ordinal),
                ];
                printed = [.. outcome.Ops.Select(o => (o.Layer, Print: StepsPrint.Of(own, o))).SelectMany(o => types.Select(t => new StepPrinted(o.Layer, t, o.Print)))];
                Printed.AddOrUpdate(outcome, printed);
            }
            return printed;
        }
    }
}
