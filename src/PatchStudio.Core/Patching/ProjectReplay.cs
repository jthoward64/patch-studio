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
        return replay;
    }

    /// <summary>The project's own rules in order, as its actions leave them.</summary>
    /// <param name="actions">The project's actions, oldest first, with no gestures.</param>
    public static IReadOnlyList<Rule> Rules(IEnumerable<ProjectAction> actions) => [.. Steps(actions).Select(s => s.Rule)];

    /// <summary>The ordered rules the actions leave, each with its layer, edited as <see cref="LayerEdits.Apply"/> edits a layer's.</summary>
    /// <param name="actions">The project's actions, oldest first, with no gestures.</param>
    /// <exception cref="InvalidOperationException">An action takes out or replaces a rule the actions before it do not leave.</exception>
    internal static IEnumerable<(Rule Rule, RuleLayer? Layer)> Steps(IEnumerable<ProjectAction> actions)
    {
        var steps = new RuleList();
        foreach (var action in actions)
        {
            switch (action)
            {
                case AddRule add:
                    steps.Add(add.Rule, add.Layer);
                    break;
                case RemoveRule remove:
                    if (!steps.Remove(remove.Rule))
                    {
                        throw new InvalidOperationException($"No rule to take out: {remove.Rule.Filter}");
                    }
                    break;
                case ReplaceRule replace:
                    if (!steps.Replace(replace.Old, replace.New))
                    {
                        throw new InvalidOperationException($"No rule to replace: {replace.Old.Filter}");
                    }
                    break;
                case CreateRecord or SetFlag or DismissSuggestion:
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
