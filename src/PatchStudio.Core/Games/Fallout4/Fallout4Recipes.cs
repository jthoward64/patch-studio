// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;

namespace PatchStudio.Core.Games.Fallout4;

/// <summary>A Fallout 4 recipe's components and conditions, read and written.</summary>
internal static class Fallout4Recipes
{
    public static IReadOnlyList<RecordIngredient>? Ingredients(IMajorRecordGetter record) =>
        record is IConstructibleObjectGetter recipe ? [.. (recipe.Components ?? []).Select(c => new RecordIngredient(c.Component.FormKey, (int)c.Count))] : null;

    public static void SetIngredients(IMajorRecord record, IReadOnlyList<RecordIngredient> ingredients)
    {
        var recipe = (IConstructibleObject)record;
        recipe.Components = ingredients.Count == 0
            ? null
            : [.. ingredients.Select(i => new ConstructibleObjectComponent { Component = new FormLink<IItemGetter>(i.Item), Count = (uint)Math.Max(0, i.Count) })];
    }

    public static IReadOnlyList<RecordCondition>? Conditions(IMajorRecordGetter record) =>
        record is IConstructibleObjectGetter recipe ? [.. recipe.Conditions.Select(Read)] : null;

    /// <summary>Whether a condition can be written: its function is one the game has.</summary>
    public static bool CanWrite(RecordCondition condition) => Enum.TryParse<Condition.Function>(condition.Function, out _);

    public static void SetConditions(IMajorRecord record, IReadOnlyList<RecordCondition> conditions)
    {
        var list = ((IConstructibleObject)record).Conditions;
        var own = list.ToArray();
        list.Clear();
        list.AddRange(conditions.Select(c => c.Source is { } at && Read(own[at], at) == c ? own[at] : Written(c, c.Source is { } source ? own[source] : null)));
    }

    private static RecordCondition Read(IConditionGetter condition, int at) => new(
        condition.Data is IFunctionConditionDataGetter function ? function.Function.ToString() : condition.Data.GetType().Name,
        condition.Data is IFunctionConditionDataGetter { ParameterOneRecord.IsNull: false } named ? named.ParameterOneRecord.FormKey : null,
        condition.CompareOperator.ToString(),
        condition is IConditionFloatGetter compared ? compared.ComparisonValue : null,
        condition is IConditionGlobalGetter global && !global.ComparisonValue.IsNull ? global.ComparisonValue.FormKey : null,
        condition.Flags.HasFlag(Condition.Flag.OR),
        at);

    // the record's own condition data where its function is kept, so what this view leaves out stays
    private static Condition Written(RecordCondition wanted, Condition? own)
    {
        var function = Enum.Parse<Condition.Function>(wanted.Function);
        var data = own?.Data is FunctionConditionData kept && kept.Function == function ? kept : new FunctionConditionData { Function = function };
        if (wanted.Parameter is { } parameter)
        {
            data.ParameterOneRecord.SetTo(parameter);
        }
        Condition written = wanted.Global is { } compared
            ? new ConditionGlobal { ComparisonValue = new FormLink<IGlobalGetter>(compared) }
            : new ConditionFloat { ComparisonValue = (float)(wanted.Value ?? 0) };
        written.Data = data;
        written.CompareOperator = Enum.Parse<CompareOperator>(wanted.Operator);
        var flags = (own?.Flags ?? 0) & ~Condition.Flag.OR;
        written.Flags = wanted.Or ? flags | Condition.Flag.OR : flags;
        return written;
    }
}
