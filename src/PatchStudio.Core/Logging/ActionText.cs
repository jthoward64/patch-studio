// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Logging;

/// <summary>Project actions in a line each for the log.</summary>
internal static class ActionText
{
    private const int Listed = 5;

    public static string Of(IReadOnlyList<ProjectAction> step)
    {
        var listed = string.Join("; ", step.Take(Listed).Select(Of));
        return step.Count > Listed ? $"{listed}; and {step.Count - Listed} more" : listed;
    }

    public static string Of(ProjectAction action) => action switch
    {
        ApplyTrait a => $"apply Trait {a.Trait}{a.Value switch { NumberValue n => string.Create(System.Globalization.CultureInfo.InvariantCulture, $" = {n.Value}"), TextValue t => $" = {t.Value}", null => "" }}{(a.Recipe is { } recipe ? $" of {recipe}" : "")} to {Records(a.Records)}",
        RemoveTrait a => $"remove Trait {a.Trait} from {Records(a.Records)}",
        AddRule a => $"add {Of(a.Rule)}",
        RemoveRule a => $"remove {Of(a.Rule)}",
        ReplaceRule a => $"replace {Of(a.Old)} with {a.New.Count} rules",
        CreateRecord a => $"create {a.RecordType} {a.EditorId} [{a.Record}]",
        RemoveRecord a => $"remove created [{a.Record}]",
        DismissSuggestion a => $"dismiss Trait {a.Trait} suggested by {a.Recipe} for {Records(a.Records)}",
        SetFlag a => $"flag {Records(a.Records)} {a.Flag}",
        _ => action.GetType().Name,
    };

    private static string Of(Rule rule) =>
        $"rule {(rule.Filter is FormIs only ? $"on [{only.Form}]" : $"by {rule.Filter.GetType().Name}")} doing {string.Join(", ", rule.Changes.Select(c => c.GetType().Name))}";

    private static string Records(IReadOnlyList<FormKey> records) => records is [var one] ? $"[{one}]" : $"{records.Count} records";
}
