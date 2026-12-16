// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>The forms a record links to in place of others.</summary>
internal sealed partial class RecordEdits
{
    // each form replaced, with the form it ends up as; never a form a replacement puts in, so mapping twice maps once
    private Dictionary<FormKey, FormKey>? _replaced;

    private static readonly Dictionary<FormKey, FormKey> NoneReplaced = [];

    /// <summary>Each form replaced, with the form linked to in its place.</summary>
    public IReadOnlyDictionary<FormKey, FormKey> Replaced => _replaced ?? NoneReplaced;

    private FormKey Mapped(FormKey form) => _replaced is { } replaced ? replaced.GetValueOrDefault(form, form) : form;

    private FormKey? Mapped(FormKey? form) => form is { } set ? Mapped(set) : null;

    private RecordCondition Mapped(RecordCondition condition) =>
        condition with { Parameter = Mapped(condition.Parameter), Global = Mapped(condition.Global), Reference = Mapped(condition.Reference) };

    // a later change naming a replaced form names its replacement instead
    public Change Remapped(Change change) => _replaced is null ? change : change switch
    {
        AddKeyword { Keyword: KeywordForm form } add => add with { Keyword = new KeywordForm(Mapped(form.FormKey)) },
        RemoveKeyword { Keyword: KeywordForm form } remove => remove with { Keyword = new KeywordForm(Mapped(form.FormKey)) },
        SetLink set => set with { Value = Mapped(set.Value) },
        AddEntry add => add with { Form = Mapped(add.Form) },
        RemoveEntry remove => remove with { Form = Mapped(remove.Form) },
        AddAttachParentSlot add => add with { Slot = Mapped(add.Slot) },
        RemoveAttachParentSlot remove => remove with { Slot = Mapped(remove.Slot) },
        AddObjectModProperty add => add with { Property = add.Property with { Form = Mapped(add.Property.Form) } },
        SwapObjectModPropertyForm swap => swap with { From = Mapped(swap.From), To = Mapped(swap.To) },
        AddEffect add => add with { Effect = Mapped(add.Effect) },
        SetIngredient set => set with { Item = Mapped(set.Item) },
        RemoveIngredient remove => remove with { Item = Mapped(remove.Item) },
        AddCondition add => add with { Condition = Mapped(add.Condition) },
        RemoveCondition remove => remove with { Condition = Mapped(remove.Condition) },
        _ => change,
    };

    private RecordPart Replace(FormKey from, FormKey to)
    {
        if (from == to)
        {
            return RecordPart.None;
        }
        var all = _replaced ??= [];
        all.Remove(to);
        foreach (var replaced in all.Where(r => r.Value == from).Select(r => r.Key).ToList())
        {
            all[replaced] = to;
        }
        all[from] = to;

        var keywords = Keywords.Contains(new KeywordForm(from)) && WrittenKeywords.Remove(new KeywordForm(from));
        if (keywords)
        {
            WrittenKeywords.Add(new KeywordForm(to));
        }
        var other = false;
        foreach (var link in Enum.GetValues<RecordLink>().Where(l => Link(l) == from))
        {
            WrittenLinks[link] = to;
            other = true;
        }
        foreach (var list in Enum.GetValues<RecordList>().Where(l => l != RecordList.Effects && EntriesOf(l)?.Contains(from) == true))
        {
            var entries = Touched(list)!;
            entries.Remove(from);
            entries.Add(to);
            other = true;
        }
        if (AttachParentSlots?.Contains(from) == true && WrittenAttachParentSlots!.Remove(from))
        {
            WrittenAttachParentSlots.Add(to);
            other = true;
        }
        if (ObjectModProperties?.Any(p => p.Form == from) == true && WrittenObjectModProperties is { } properties)
        {
            for (var i = 0; i < properties.Count; i++)
            {
                if (properties[i].Form == from)
                {
                    properties[i] = properties[i] with { Form = to };
                    other = true;
                }
            }
        }
        if (Ingredients?.Any(i => i.Item == from) == true)
        {
            other |= ChangeIngredients(i =>
            {
                for (var at = 0; at < i.Count; at++)
                {
                    i[at] = i[at].Item == from ? i[at] with { Item = to } : i[at];
                }
                return true;
            }) != RecordPart.None;
        }
        if (Conditions?.Any(c => c.Parameter == from || c.Global == from) == true)
        {
            other |= ChangeConditions(c =>
            {
                for (var i = 0; i < c.Count; i++)
                {
                    c[i] = c[i] with { Parameter = c[i].Parameter == from ? to : c[i].Parameter, Global = c[i].Global == from ? to : c[i].Global };
                }
                return true;
            }) != RecordPart.None;
        }
        if (Effects?.Any(e => e.Effect == from) == true)
        {
            other |= ChangeEffects(e => ReplaceAll(e, x => x.Effect == from, x => x with { Effect = to })) != RecordPart.None;
        }
        return keywords ? RecordPart.Keywords : other ? RecordPart.Link : RecordPart.None;
    }
}
