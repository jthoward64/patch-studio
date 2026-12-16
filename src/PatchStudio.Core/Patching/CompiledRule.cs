// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <param name="Match">The compiled filter; null when it only names forms.</param>
/// <param name="Forms">The records it is limited to, in order; null when it names none.</param>
/// <param name="Types">The record types it is limited to when it names no records; null when it names neither.</param>
internal sealed class CompiledRule(RecordMatch? Match, IReadOnlyList<FormKey>? Forms, IReadOnlyList<string>? Types)
{
    public RecordMatch? Match { get; } = Match;

    public IReadOnlyList<FormKey>? Forms { get; } = Forms;

    public IReadOnlyList<string>? Types { get; } = Types;

    private const int Scanned = 16;

    private Dictionary<FormKey, int>? _places;

    /// <summary>The form's place among <see cref="Forms"/>.</summary>
    /// <exception cref="InvalidOperationException">The rule names no forms, or not this one.</exception>
    public int PlaceOf(FormKey form)
    {
        var forms = Forms ?? throw new InvalidOperationException("The rule names no forms");
        if (forms.Count <= Scanned)
        {
            for (var i = 0; i < forms.Count; i++)
            {
                if (forms[i] == form)
                {
                    return i;
                }
            }
        }
        else if (LazyInitializer.EnsureInitialized(ref _places, () => forms.Index().ToDictionary(f => f.Item, f => f.Index)).TryGetValue(form, out var place))
        {
            return place;
        }
        throw new InvalidOperationException($"The rule does not name {form}");
    }

    /// <summary>Compiles each rule instance once, for one modlist.</summary>
    /// <param name="modlist">Resolves the keywords filters name; null when no rule filters on more than forms and record types.</param>
    public static Func<Rule, CompiledRule> Cache(IModlistContext? modlist)
    {
        var compiled = new ConditionalWeakTable<Rule, CompiledRule>();
        return rule => compiled.GetValue(rule, r => Of(r, modlist));
    }

    private static CompiledRule Of(Rule rule, IModlistContext? modlist)
    {
        var forms = RuleForms.Of(rule.Filter);
        return new CompiledRule(
            FormSets.Of(rule.Filter) is not null ? null : rule.Filter.Compile(modlist!),
            forms is null ? null : [.. forms],
            forms is null && RuleScope.RecordTypes(rule.Filter) is { } types ? [.. types] : null);
    }
}
