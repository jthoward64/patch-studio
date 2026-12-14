// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>The forms a record links to in place of others.</summary>
internal sealed partial class RecordEdits
{
    // each form replaced, with the form it ends up as; never a form a replacement puts in, so mapping twice maps once
    private readonly Dictionary<FormKey, FormKey> _replaced = [];

    /// <summary>Each form replaced, with the form linked to in its place.</summary>
    public IReadOnlyDictionary<FormKey, FormKey> Replaced => _replaced;

    private FormKey Mapped(FormKey form) => _replaced.GetValueOrDefault(form, form);

    private FormKey? Mapped(FormKey? form) => form is { } set ? Mapped(set) : null;

    // a later change naming a replaced form names its replacement instead
    public Change Remapped(Change change) => _replaced.Count == 0 ? change : change switch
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
        _ => change,
    };

    private RecordPart Replace(FormKey from, FormKey to)
    {
        if (from == to)
        {
            return RecordPart.None;
        }
        _replaced.Remove(to);
        foreach (var replaced in _replaced.Where(r => r.Value == from).Select(r => r.Key).ToList())
        {
            _replaced[replaced] = to;
        }
        _replaced[from] = to;

        var keywords = Keywords.Remove(new KeywordForm(from));
        if (keywords)
        {
            Keywords.Add(new KeywordForm(to));
        }
        var other = false;
        foreach (var link in Enum.GetValues<RecordLink>().Where(l => Link(l) == from))
        {
            Links[link] = to;
            other = true;
        }
        foreach (var list in Enum.GetValues<RecordList>().Where(l => l != RecordList.Effects && EntriesOf(l)?.Contains(from) == true))
        {
            var entries = Touched(list)!;
            entries.Remove(from);
            entries.Add(to);
            other = true;
        }
        if (AttachParentSlots?.Remove(from) == true)
        {
            AttachParentSlots.Add(to);
            other = true;
        }
        if (ObjectModProperties is { } properties)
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
        if (Effects?.Any(e => e.Effect == from) == true)
        {
            other |= ChangeEffects(e => ReplaceAll(e, x => x.Effect == from, x => x with { Effect = to })) != RecordPart.None;
        }
        return keywords ? RecordPart.Keywords : other ? RecordPart.Link : RecordPart.None;
    }
}
