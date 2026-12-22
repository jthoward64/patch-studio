// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Projects;

/// <summary>A layer's content with every form it names put through a map: its rules, the records it creates and its mask.</summary>
internal static class FormRemap
{
    public static RulesLayer Layer(RulesLayer layer, Func<FormKey, FormKey> map) => layer with
    {
        Rules = [.. layer.Rules.Select(r => r with { Filter = Filter(r.Filter, map), Changes = [.. r.Changes.Select(c => Change(c, map))] })],
        Created = [.. layer.Created.Select(c => c with { Record = map(c.Record) })],
        Mask = [.. layer.Mask.Select(m => new MaskEntry(map(m.Record), m.Change is { } change ? Change(change, map) : null))],
    };

    /// <summary>Every form the layer's content names.</summary>
    public static IReadOnlySet<FormKey> Named(RulesLayer layer)
    {
        var named = new HashSet<FormKey>();
        Layer(layer, f =>
        {
            named.Add(f);
            return f;
        });
        return named;
    }

    private static RuleFilter Filter(RuleFilter filter, Func<FormKey, FormKey> map) => filter switch
    {
        AllOf f => new AllOf([.. f.Filters.Select(x => Filter(x, map))]),
        AnyOf f => new AnyOf([.. f.Filters.Select(x => Filter(x, map))]),
        Negated f => new Negated(Filter(f.Filter, map)),
        LinkedRecord f => f with { Filter = Filter(f.Filter, map) },
        FormIs f => new FormIs(map(f.Form)),
        LinksTo f => f with { Form = map(f.Form) },
        InList f => f with { Form = map(f.Form) },
        HasKeyword f => new HasKeyword(Keyword(f.Keyword, map)),
        EffectHasKeyword f => new EffectHasKeyword(Keyword(f.Keyword, map)),
        RecordTypeIs or DefinedIn or IsDeleted or TextMatches or HasBipedSlot or InRange or TraitIs or Chance or FrameworkFilter => filter,
    };

    private static Change Change(Change change, Func<FormKey, FormKey> map) => change switch
    {
        AddKeyword c => new AddKeyword(Keyword(c.Keyword, map)),
        RemoveKeyword c => new RemoveKeyword(Keyword(c.Keyword, map)),
        AddNamingRuleEntry c => c with { Keywords = [.. c.Keywords.Select(k => Keyword(k, map))] },
        AddAttachParentSlot c => new AddAttachParentSlot(map(c.Slot)),
        RemoveAttachParentSlot c => new RemoveAttachParentSlot(map(c.Slot)),
        AddEntry c => c with { Form = map(c.Form) },
        RemoveEntry c => c with { Form = map(c.Form) },
        SetIngredient c => c with { Item = map(c.Item) },
        RemoveIngredient c => new RemoveIngredient(map(c.Item)),
        ReplaceLinks c => new ReplaceLinks(map(c.From), map(c.To)),
        SetLink c => c with { Value = c.Value is { } value ? map(value) : null },
        DistributeItem c => c with { Item = map(c.Item) },
        RemoveItem c => c with { Item = map(c.Item) },
        AddToFormList c => new AddToFormList(map(c.Item), c.Pair is { } pair ? new FormListEntry(map(pair.List), map(pair.Item)) : null),
        RemoveFromFormList c => new RemoveFromFormList(map(c.Item)),
        AddCondition c => c with { Condition = Condition(c.Condition, map) },
        RemoveCondition c => new RemoveCondition(Condition(c.Condition, map)),
        AddEffect c => c with { Effect = map(c.Effect) },
        RemoveEffect c => new RemoveEffect(map(c.Effect)),
        SetEffectValues c => c with { Effect = c.Effect is { } effect ? map(effect) : null },
        AddToEffectValues c => c with { Effect = map(c.Effect) },
        AddObjectModProperty c => new AddObjectModProperty(Property(c.Property, map)),
        RemoveObjectModProperty c => new RemoveObjectModProperty(Property(c.Property, map)),
        SwapObjectModPropertyForm c => new SwapObjectModPropertyForm(map(c.From), map(c.To)),
        DropObjectModProperties c => c with { Form = c.Form is { } form ? map(form) : null },
        AddBipedSlot or RemoveBipedSlot or SetName or AddNameTag or SetDescription or SetText or SetField or AddToField or MultiplyField or SetRecordFlag
            or RenameObjectTemplates or ClearItems or ClearEffects or FrameworkAction or HasTrait or NotTrait or CarryField or SetStatRange => change,
    };

    private static KeywordRef Keyword(KeywordRef keyword, Func<FormKey, FormKey> map) => keyword switch
    {
        KeywordForm form => new KeywordForm(map(form.FormKey)),
        RuntimeKeyword => keyword,
    };

    private static RecordCondition Condition(RecordCondition condition, Func<FormKey, FormKey> map) => condition with
    {
        Parameter = condition.Parameter is { } parameter ? map(parameter) : null,
        Global = condition.Global is { } global ? map(global) : null,
        Reference = condition.Reference is { } reference ? map(reference) : null,
    };

    private static ObjectModProperty Property(ObjectModProperty property, Func<FormKey, FormKey> map) =>
        property with { Form = property.Form is { } form ? map(form) : null };
}
