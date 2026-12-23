// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>A record as rules applied one after another leave it, and the rule that last changed each part.</summary>
/// <param name="record">The record as the layer is handed it.</param>
/// <param name="modlist">Resolves keywords' editor IDs.</param>
public sealed class RuleRun(IRecordContext record, IModlistContext modlist)
{
    // the last change to touch a part decides it, whether it adds or removes; each made once a rule applies
    private Dictionary<ChangePart, RuleSource>? _decided;

    // the rank the last addition gave each list entry
    private Dictionary<(RecordList List, FormKey Form), short>? _ranks;
    private HashSet<RecordList>? _lists;
    private List<RuntimeEdit>? _listed;
    private readonly List<RuleMatch> _matches = [];

    /// <summary>The record as the rules so far leave it.</summary>
    public EffectiveContext Current { get; } = new(record, modlist);

    /// <summary>Every rule applied, in order, and those whose match could not be told; each change a later rule overrides names that rule.</summary>
    public IReadOnlyList<RuleMatch> Matches => RuleOverrides.Mark(_matches, m => m.Source, m => m.Decided, m => m.Changes, (m, changes) => m with { Changes = changes });

    /// <summary>Whether something holds of the record as the rules so far leave it.</summary>
    public Verdict Try(RecordMatch match) => Try(static (r, m) => m(r), match);

    /// <inheritdoc cref="Verdicts.Of{T, TAsked}"/>
    public Verdict Try<TAsked>(Func<EffectiveContext, TAsked, bool?> holds, TAsked asked) => Verdicts.Of(holds, asked, Current, Current.Possible);

    /// <summary>Whether an installed rule applies to the record as the rules so far leave it.</summary>
    public Verdict Try(CompiledRule rule) => rule.Percent < 100 ? Try(rule.Matches).And(Verdict.Possible) : Try(rule.Matches);

    /// <summary>Whether giving the record what it may hold already does anything.</summary>
    public Verdict Lacks<TAsked>(Func<EffectiveContext, TAsked, bool> holds, TAsked asked) => Verdicts.Lacks(holds, asked, Current, Current.Possible);

    /// <summary>Applies an installed rule when it matches the record as the rules so far leave it, and notes it when that cannot be told.</summary>
    public void Apply(CompiledRule rule)
    {
        var source = rule.Rule.Source ?? throw new ArgumentException("An installed rule has the line it was read from", nameof(rule));
        switch (Try(rule))
        {
            case Verdict.Yes:
                Apply(rule.Rule.Changes, source);
                break;
            case Verdict.Possible:
                Possible(rule.Rule.Changes, source, rule.Percent);
                break;
            case Verdict.Unknown:
                Undecided(rule.Rule.Changes, source);
                break;
            case Verdict.No:
            default:
                break;
        }
    }

    /// <summary>Notes a rule whose match cannot be told, without applying it.</summary>
    /// <param name="changes">What it would do.</param>
    /// <param name="source">The rule.</param>
    public void Undecided(IReadOnlyList<Change> changes, RuleSource source) => _matches.Add(new RuleMatch(source, [.. changes.Select(c => new MatchedChange(c))], Decided: false));

    /// <summary>Notes a rule the game rolls for, without applying it.</summary>
    /// <param name="changes">What it does whenever it applies.</param>
    /// <param name="source">The rule.</param>
    /// <param name="percent">The chance the rule itself gives.</param>
    /// <param name="oneOf">Changes it makes one of besides.</param>
    public void Possible(IReadOnlyList<Change> changes, RuleSource source, double percent, IReadOnlyList<Change>? oneOf = null)
    {
        _matches.Add(new RuleMatch(source, [.. changes.Select(c => new MatchedChange(c))], Decided: false, new RuleRoll(percent, oneOf ?? [])));
        Current.Possible ??= EffectiveContext.Of(record, _matches.Where(m => m.Decided).SelectMany(Done), modlist);
        foreach (var change in changes.Concat(oneOf ?? []))
        {
            Current.Possible.Apply(change);
        }
    }

    /// <summary>Notes a rule that matches but gives way whole to another, as a framework that applies only one of its rules does, without applying it.</summary>
    /// <param name="changes">What it would do.</param>
    /// <param name="source">The rule.</param>
    /// <param name="by">The rule applied instead.</param>
    public void Overridden(IReadOnlyList<Change> changes, RuleSource source, RuleSource by) =>
        _matches.Add(new RuleMatch(source, [.. changes.Select(c => new MatchedChange(c, by))]));

    /// <summary>Applies changes outright, in order.</summary>
    public void Apply(IReadOnlyList<Change> changes, RuleSource source)
    {
        // one line applied in steps is one match
        if (_matches is [.., { Decided: true } last] && last.Source == source)
        {
            _matches[^1] = last with { Changes = [.. last.Changes, .. changes.Select(c => new MatchedChange(c))] };
        }
        else
        {
            _matches.Add(new RuleMatch(source, [.. changes.Select(c => new MatchedChange(c))]));
        }
        var decided = _decided ??= [with(capacity: 16)];
        foreach (var change in changes)
        {
            if (change is SwapObjectModPropertyForm swap && Current.ObjectModProperties is { } properties)
            {
                // the properties it rewrites are decided by this rule, as they were and as it leaves them
                foreach (var swapped in properties.Where(swap.Swaps))
                {
                    decided[new ChangePart(ChangePartKind.ObjectModProperty, swapped)] = source;
                    decided[new ChangePart(ChangePartKind.ObjectModProperty, swapped with { Form = swap.To })] = source;
                }
            }
            if (change is DropObjectModProperties drop && Current.ObjectModProperties is { } held)
            {
                foreach (var dropped in held.Where(drop.Drops))
                {
                    decided[new ChangePart(ChangePartKind.ObjectModProperty, dropped)] = source;
                }
                foreach (var keyword in Current.KeywordRefs.Where(drop.DropsKeyword))
                {
                    decided[new ChangePart(ChangePartKind.Keyword, keyword)] = source;
                }
            }
            var touched = Current.Apply(change);
            if (ChangeParts.Of(change) is { } part)
            {
                decided[part] = source;
            }
            switch (change)
            {
                case AddEntry add:
                    (_ranks ??= [])[(add.List, add.Form)] = add.Rank;
                    (_lists ??= []).Add(add.List);
                    break;
                case RemoveEntry remove:
                    (_lists ??= []).Add(remove.List);
                    break;
                case DistributeItem or RemoveItem or ClearItems or AddToFormList or RemoveFromFormList:
                case AddEffect or RemoveEffect or ClearEffects or SetEffectValues or AddToEffectValues when touched:
                    (_listed ??= []).Add(new RuntimeEdit(new Edit(record.FormKey, change), source));
                    break;
                default:
                    break;
            }
        }
    }

    /// <summary><see cref="Edits"/>, and what the rules do if every roll comes out right.</summary>
    public RuntimeOutcome Outcome() => new([.. Edits()], _matches.Exists(m => m.Roll is not null) ? [.. _matches.Where(m => m.Decided || m.Roll is not null).SelectMany(Done)] : null);

    // what a rule does where it applies, but what gives way to another
    private IEnumerable<Edit> Done(RuleMatch match) =>
        match.Changes.Where(c => c.OverriddenBy is null).Select(c => c.Change).Concat(match.Roll?.OneOf ?? []).Select(c => new Edit(record.FormKey, c));

    /// <summary>
    /// What the rules change, each with the rule that last decided it; field arithmetic as the value it leaves, changes to effects that touched them as made,
    /// and no <see cref="FrameworkAction"/>, which is not simulated.
    /// </summary>
    public IEnumerable<RuntimeEdit> Edits() => Current.Changes == 0 ? [] : Made();

    private IEnumerable<RuntimeEdit> Made()
    {
        var (keywords, held) = (Current.KeywordRefs, record.KeywordRefs);
        foreach (var keyword in keywords.Where(k => !held.Contains(k)))
        {
            yield return Make(new AddKeyword(keyword));
        }
        foreach (var keyword in held.Where(k => !keywords.Contains(k)))
        {
            yield return Make(new RemoveKeyword(keyword));
        }
        if (Current.Name is { } name && name != record.Name)
        {
            yield return Make(new SetName(name));
        }
        if (Current.Trait(RecordTrait.Description) is { } description && description != record.Trait(RecordTrait.Description))
        {
            yield return Make(new SetDescription(description));
        }
        foreach (var ((text, index), value) in Current.ChangedTexts.Where(t => t.Value != record.Text(t.Key.Text, t.Key.Index)))
        {
            yield return Make(new SetText(text, value, index));
        }
        foreach (var (field, value) in Current.ChangedFields)
        {
            yield return Make(new SetField(field, value));
        }
        foreach (var (link, value) in Current.ChangedLinks.Where(l => l.Value != record.Link(l.Key)))
        {
            yield return Make(new SetLink(link, value));
        }
        foreach (var (flag, on) in Current.ChangedFlags.Where(f => f.Value != record.Flag(f.Key)))
        {
            yield return Make(new SetRecordFlag(flag, on));
        }
        foreach (var (stat, range) in Current.StatRanges.Where(r => record.StatRanges.GetValueOrDefault(r.Key) != r.Value))
        {
            yield return Make(new SetStatRange(stat, range));
        }
        foreach (var list in _lists ?? [])
        {
            if (Current.Entries(list) is not { } entries || record.Entries(list) is not { } entriesBefore)
            {
                continue;
            }
            foreach (var form in entries.Except(entriesBefore))
            {
                yield return Make(new AddEntry(list, form, _ranks![(list, form)]));
            }
            foreach (var form in entriesBefore.Except(entries))
            {
                yield return Make(new RemoveEntry(list, form));
            }
        }
        if (Current.ObjectModProperties is { } properties && record.ObjectModProperties is { } propertiesBefore)
        {
            var left = properties.ToList();
            foreach (var gone in propertiesBefore.Where(p => !left.Remove(p)))
            {
                yield return Make(new RemoveObjectModProperty(gone));
            }
            var before = propertiesBefore.ToList();
            foreach (var added in properties.Where(p => !before.Remove(p)))
            {
                yield return Make(new AddObjectModProperty(added));
            }
        }
        if (Current.AttachParentSlots is { } attachSlots && record.AttachParentSlots is { } attachSlotsBefore)
        {
            foreach (var slot in attachSlots.Except(attachSlotsBefore))
            {
                yield return Make(new AddAttachParentSlot(slot));
            }
            foreach (var slot in attachSlotsBefore.Except(attachSlots))
            {
                yield return Make(new RemoveAttachParentSlot(slot));
            }
        }
        if (Current.BipedSlots is { } slots && record.BipedSlots is { } slotsBefore)
        {
            foreach (var slot in slots.Except(slotsBefore).Order())
            {
                yield return Make(new AddBipedSlot(slot));
            }
            foreach (var slot in slotsBefore.Except(slots).Order())
            {
                yield return Make(new RemoveBipedSlot(slot));
            }
        }
        foreach (var listed in _listed ?? [])
        {
            yield return listed;
        }
    }

    // the rule that last changed the part the change decides
    private RuntimeEdit Make(Change change) => new(new Edit(record.FormKey, change), _decided![ChangeParts.Of(change)!.Value]);
}
