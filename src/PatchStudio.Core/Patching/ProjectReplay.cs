// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Derives a project's Edits from its actions with the patchers installed now.</summary>
public static class ProjectReplay
{
    /// <param name="actions">The project's actions, oldest first.</param>
    /// <param name="sessions">The installed patchers, opened for the modlist.</param>
    /// <param name="records">Looks up a record as the load order leaves it; null when it no longer exists.</param>
    public static ReplayResult Replay(IEnumerable<ProjectAction> actions, PatcherSessions sessions, Func<FormKey, IRecordContext?> records)
    {
        var traits = new Dictionary<FormKey, Dictionary<string, string?>>();
        var manual = new List<Edit>();
        var dismissed = new Dictionary<FormKey, HashSet<string>>();
        var problems = new List<string>();
        var flags = new Dictionary<FormKey, FlagKind>();
        foreach (var action in actions)
        {
            switch (action)
            {
                case ApplyTrait apply:
                    foreach (var record in apply.Records)
                    {
                        Apply(traits, sessions, record, apply.Trait, apply.Recipe);
                    }
                    break;
                case RemoveTrait remove:
                    foreach (var record in remove.Records)
                    {
                        traits.GetValueOrDefault(record)?.Remove(remove.Trait);
                    }
                    break;
                case ApplyRecipe recipe:
                    if (sessions.FindRecipe(recipe.Recipe) is not { } found)
                    {
                        problems.Add($"Recipe {recipe.Recipe} is not installed");
                        break;
                    }
                    foreach (var record in recipe.Records)
                    {
                        if (records(record) is { } context)
                        {
                            // a Recipe may suggest Traits of patchers that are not installed
                            var skip = dismissed.GetValueOrDefault(record) ?? [];
                            foreach (var trait in found.Recipe.Suggest(context, skip).Select(s => s.Trait).Where(t => sessions.FindTrait(t) is not null))
                            {
                                Apply(traits, sessions, record, trait, recipe.Recipe);
                            }
                        }
                    }
                    break;
                case AddManualEdit add:
                    manual.Add(add.Edit);
                    break;
                case RemoveManualEdit remove:
                    manual.Remove(remove.Edit);
                    break;
                case DismissSuggestion dismiss:
                    foreach (var record in dismiss.Records)
                    {
                        if (!dismissed.TryGetValue(record, out var set))
                        {
                            dismissed[record] = set = [with(StringComparer.Ordinal)];
                        }
                        set.Add(dismiss.Trait);
                    }
                    break;
                case SetFlag flag:
                    foreach (var record in flag.Records)
                    {
                        if (flag.Flag == FlagKind.None)
                        {
                            flags.Remove(record);
                        }
                        else
                        {
                            flags[record] = flag.Flag;
                        }
                    }
                    break;
                default:
                    throw new UnreachableException();
            }
        }

        var edits = new List<AppliedEdit>();
        foreach (var (record, applied) in traits)
        {
            var context = records(record);
            if (context is null && applied.Count > 0)
            {
                problems.Add($"Record {record} is no longer in the modlist");
                continue;
            }
            var installed = new List<SessionTrait>();
            foreach (var name in applied.Keys)
            {
                if (sessions.FindTrait(name) is { } trait)
                {
                    installed.Add(trait);
                }
                else
                {
                    problems.Add($"Trait {name} is not installed");
                }
            }
            edits.AddRange(sessions.Expand(context!, installed).Select(e => new AppliedEdit(e.Edit, new TraitOrigin(e.Trait.QualifiedName, applied[e.Trait.QualifiedName]))));
        }
        edits.AddRange(manual.Select(e => new AppliedEdit(e, new ManualOrigin())));
        return new ReplayResult(
            edits,
            traits.Where(t => t.Value.Count > 0).ToDictionary(t => t.Key, t => (IReadOnlyDictionary<string, string?>)t.Value),
            [.. problems.Distinct(StringComparer.Ordinal)],
            dismissed.ToDictionary(d => d.Key, d => (IReadOnlySet<string>)d.Value),
            flags);
    }

    // applying a Trait takes off the others in its exclusive group
    private static void Apply(Dictionary<FormKey, Dictionary<string, string?>> traits, PatcherSessions sessions, FormKey record, string trait, string? recipe)
    {
        if (!traits.TryGetValue(record, out var applied))
        {
            traits[record] = applied = [with(StringComparer.Ordinal)];
        }
        if (sessions.FindTrait(trait)?.Trait.Info.ExclusiveGroup is { } group)
        {
            foreach (var other in applied.Keys.Where(t => t != trait && sessions.FindTrait(t)?.Trait.Info.ExclusiveGroup == group).ToList())
            {
                applied.Remove(other);
            }
        }
        applied[trait] = recipe;
    }
}
