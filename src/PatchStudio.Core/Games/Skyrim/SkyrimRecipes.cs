// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reflection;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;

namespace PatchStudio.Core.Games.Skyrim;

/// <summary>A Skyrim recipe's ingredients and conditions, read and written.</summary>
internal static class SkyrimRecipes
{
    // each function's own data class, as Mutagen gives one per function
    private static readonly Lazy<Dictionary<string, Type>> DataTypes = new(() => typeof(ConditionData).Assembly.GetTypes()
        .Where(t => t.IsSubclassOf(typeof(ConditionData)) && !t.IsAbstract && t != typeof(UnknownConditionData))
        .Select(t => (Type: t, Function: ((IConditionDataGetter)System.Activator.CreateInstance(t)!).Function.ToString()))
        .GroupBy(t => t.Function, StringComparer.Ordinal)
        .ToDictionary(g => g.Key, g => g.FirstOrDefault(t => t.Type.Name == g.Key + "ConditionData").Type ?? g.First().Type, StringComparer.Ordinal));

    private static readonly ConcurrentDictionary<Type, MethodInfo?> LinkSetters = [];

    private static readonly ConcurrentDictionary<Type, PropertyInfo?> Links = [];

    public static IReadOnlyList<RecordIngredient>? Ingredients(IMajorRecordGetter record) =>
        record is IConstructibleObjectGetter recipe ? [.. (recipe.Items ?? []).Select(e => new RecordIngredient(e.Item.Item.FormKey, e.Item.Count))] : null;

    public static void SetIngredients(IMajorRecord record, IReadOnlyList<RecordIngredient> ingredients)
    {
        var recipe = (IConstructibleObject)record;
        var own = recipe.Items?.ToList() ?? [];
        recipe.Items ??= [];
        recipe.Items.Clear();
        foreach (var ingredient in ingredients)
        {
            var kept = own.FindIndex(e => e.Item.Item.FormKey == ingredient.Item && e.Item.Count == ingredient.Count);
            if (kept >= 0)
            {
                recipe.Items.Add(own[kept]);
                own.RemoveAt(kept);
            }
            else
            {
                recipe.Items.Add(new ContainerEntry { Item = new ContainerItem { Item = new FormLink<IItemGetter>(ingredient.Item), Count = ingredient.Count } });
            }
        }
        if (recipe.Items.Count == 0)
        {
            recipe.Items = null;
        }
    }

    public static IReadOnlyList<RecordCondition>? Conditions(IMajorRecordGetter record) =>
        record is IConstructibleObjectGetter recipe ? [.. recipe.Conditions.Select(Read)] : null;

    /// <summary>Whether a condition can be written: its function is one the game has, and a form it names goes in a parameter taking a form.</summary>
    public static bool CanWrite(RecordCondition condition) =>
        DataTypes.Value.TryGetValue(condition.Function, out var type) && (condition.Parameter is null || LinkOf(New(type)) is not null)
        && (condition.RunOn is null || Enum.TryParse<Condition.RunOnType>(condition.RunOn, out _));

    public static void SetConditions(IMajorRecord record, IReadOnlyList<RecordCondition> conditions)
    {
        var list = ((IConstructibleObject)record).Conditions;
        var own = list.ToArray();
        list.Clear();
        list.AddRange(conditions.Select(c => c.Source is { } at && Read(own[at], at) == c ? own[at] : Written(c, c.Source is { } source ? own[source] : null)));
    }

    private static RecordCondition Read(IConditionGetter condition, int at) => new(
        condition.Data.Function.ToString(),
        LinkOf(condition.Data) is IFormLinkGetter { FormKeyNullable: { IsNull: false } parameter } ? parameter : null,
        condition.CompareOperator.ToString(),
        condition is IConditionFloatGetter number ? number.ComparisonValue : null,
        condition is IConditionGlobalGetter global && !global.ComparisonValue.IsNull ? global.ComparisonValue.FormKey : null,
        condition.Flags.HasFlag(Condition.Flag.OR),
        at,
        condition.Data.RunOnType == Condition.RunOnType.Subject ? null : condition.Data.RunOnType.ToString(),
        condition.Data.Reference.FormKeyNullable is { IsNull: false } reference ? reference : null);

    // the record's own condition where its function is kept, so what this view leaves out stays
    private static Condition Written(RecordCondition wanted, Condition? own)
    {
        var data = own is not null && ((IConditionDataGetter)own.Data).Function.ToString() == wanted.Function ? own.Data : New(DataTypes.Value[wanted.Function]);
        if (wanted.Parameter is { } parameter)
        {
            var link = LinkOf(data) ?? throw new ArgumentException($"{wanted.Function} takes no form", nameof(wanted));
            LinkSetters.GetOrAdd(link.GetType(), static t => t.GetMethod("SetTo", [typeof(FormKey?)]))!.Invoke(link, [parameter]);
        }
        data.RunOnType = wanted.RunOn is { } on ? Enum.Parse<Condition.RunOnType>(on) : Condition.RunOnType.Subject;
        data.Reference.SetTo(wanted.Reference ?? FormKey.Null);
        Condition written = wanted.Global is { } compared
            ? new ConditionGlobal { ComparisonValue = new FormLink<IGlobalGetter>(compared) }
            : new ConditionFloat { ComparisonValue = (float)(wanted.Value ?? 0) };
        written.Data = data;
        written.CompareOperator = Enum.Parse<CompareOperator>(wanted.Operator);
        var flags = (own?.Flags ?? 0) & ~Condition.Flag.OR;
        written.Flags = wanted.Or ? flags | Condition.Flag.OR : flags;
        return written;
    }

    private static ConditionData New(Type type) => (ConditionData)System.Activator.CreateInstance(type)!;

    // the first parameter's own form link, for a function whose first parameter is a form; Mutagen types it by the form it takes
    private static object? LinkOf(IConditionDataGetter data) =>
        data is IConditionParametersGetter { Parameter1: IFormLinkContainerGetter parameter }
            ? Links.GetOrAdd(parameter.GetType(), static t => t.GetProperty("Link"))?.GetValue(parameter)
            : null;
}
