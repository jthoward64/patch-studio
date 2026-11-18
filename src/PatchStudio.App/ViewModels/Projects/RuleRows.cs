// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The rows of the Rules view: each rule's outcome on the records, records it touches alike counted in one row.</summary>
internal static class RuleRows
{
    /// <param name="rules">Each record's rules, as the session lists them.</param>
    /// <param name="formName">A form's name or editor ID.</param>
    /// <param name="line">An installed line as written.</param>
    public static IReadOnlyList<RuleRowViewModel> Of(IReadOnlyList<IReadOnlyList<RecordRule>> rules, Func<FormKey, string> formName, Func<RuleSource, string> line)
    {
        var total = rules.Count;
        return
        [
            .. rules.SelectMany(r => r)
                .Select(rule => (rule.Framework, rule.Source, rule.Mod, Does: Does(rule, formName), Outcome: Outcome(rule)))
                .GroupBy(r => r)
                .Select(g => new RuleRowViewModel(
                    g.Key.Framework ?? Strings.RulesProject, g.Key.Source?.ToString() ?? "", g.Key.Mod ?? "", g.Key.Source is { } source ? line(source) : "",
                    g.Key.Does, Formats.Format(Formats.RulesRecords, g.Count(), total), g.Key.Outcome)),
        ];
    }

    /// <summary>Every form the rules' changes name, to look their names up at once.</summary>
    public static IReadOnlySet<FormKey> Forms(IEnumerable<RecordRule> rules)
    {
        HashSet<FormKey> forms = [];
        foreach (var change in rules.SelectMany(r => r.Changes))
        {
            ChangeText.Of(change.Change, form =>
            {
                forms.Add(form);
                return "";
            });
        }
        return forms;
    }

    private static string Does(RecordRule rule, Func<FormKey, string> formName) =>
        rule.Changes.Count == 0
            ? Strings.RulesNoChange
            : string.Join("; ", rule.Changes.Select(c => c.OverriddenBy is { } by
                ? Formats.Format(Formats.ChangeOverridden, ChangeText.Of(c.Change, formName), by)
                : ChangeText.Of(c.Change, formName)));

    private static string Outcome(RecordRule rule)
    {
        if (!rule.Decided)
        {
            return Strings.RulesUndecided;
        }
        var by = rule.Changes.Select(c => c.OverriddenBy).OfType<RuleSource>().Distinct().ToList();
        return by.Count == 0 ? Strings.RulesApplies
            : Formats.Format(rule.Changes.All(c => c.OverriddenBy is not null) ? Formats.RulesOverridden : Formats.RulesPartlyOverridden, string.Join(", ", by));
    }
}
