// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Derives a project's Edits from its actions with the patchers installed now.</summary>
public static class ProjectReplay
{
    /// <summary>Replays the actions from nothing, as a session opening does.</summary>
    /// <param name="actions">The project's actions, oldest first, with no gestures but dismissals.</param>
    /// <param name="sessions">The installed patchers, opened for the modlist.</param>
    /// <param name="records">Looks up a record as the load order leaves it; null when it no longer exists.</param>
    /// <param name="modlist">Resolves the keywords the project's rules name; null when no rule filters on more than forms and record types.</param>
    /// <param name="ofType">The records of a type, for a rule limited to types rather than forms; null when no rule needs it.</param>
    /// <param name="only">The records to replay; null for every record the actions reach.</param>
    public static ReplayResult Replay(
        IEnumerable<ProjectAction> actions, PatcherSessions sessions, Func<FormKey, IRecordContext?> records, IModlistContext? modlist = null,
        Func<string, IEnumerable<IRecordContext>>? ofType = null, IReadOnlySet<FormKey>? only = null)
    {
        var engine = new ReplayEngine(records, modlist, ofType);
        List<ProjectAction> all = [.. actions];
        var replay = only is null ? engine.Apply(all, sessions, []) : engine.Trial(all, sessions, only, LayerMasks.None);
        return replay.With(Project.Of([.. all.OfType<DismissSuggestion>()]).Dismissals, ReplayResult.None);
    }

    /// <summary>The project's own rules in order, as its actions leave them.</summary>
    /// <param name="actions">The project's actions, oldest first, with no gestures.</param>
    public static IReadOnlyList<Rule> Rules(IEnumerable<ProjectAction> actions) => [.. Steps(actions, []).Select(s => s.Rule)];

    /// <summary>The ordered rules the actions leave, each with its place.</summary>
    /// <param name="actions">The project's actions, oldest first, with no gestures.</param>
    /// <param name="flags">Given each record's last flag.</param>
    internal static IEnumerable<(Rule Rule, IReadOnlyList<int> Place, RuleLayer? Layer)> Steps(IEnumerable<ProjectAction> actions, Dictionary<FormKey, FlagKind> flags)
    {
        var steps = new ReplaySteps();
        foreach (var action in actions)
        {
            switch (action)
            {
                case AddRule add:
                    steps.Add(add.Rule, add.Layer);
                    break;
                case RemoveRule remove:
                    steps.Remove(remove.Rule);
                    break;
                case ReplaceRule replace:
                    steps.Replace(replace.Old, replace.New);
                    break;
                case CreateRecord:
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
                case DismissSuggestion:
                    break;
                case ApplyTrait or RemoveTrait:
                    throw new ArgumentException($"{action} is a gesture ProjectSession.Do records as rules", nameof(actions));
                default:
                    throw new UnreachableException();
            }
        }
        return steps.All;
    }
}
