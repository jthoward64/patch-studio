// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A session's actions with undo, the frameworks they run with, and the Edits they replay to.</summary>
/// <remarks>Members are safe to call from any thread; changes take turns, and what they publish is read without waiting.</remarks>
internal sealed class SessionHistory
{
    private readonly Lock _lock = new();
    private readonly ActionHistory _history;
    private readonly SessionRecords _records;
    private readonly ModlistContext _modlist;

    /// <param name="actions">The project's actions as saved.</param>
    /// <param name="records">The session's records.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="frameworks">Opens the frameworks, before the actions take any rule files in, on the project's Edits by record.</param>
    public SessionHistory(
        IEnumerable<ProjectAction> actions, SessionRecords records, ModlistContext modlist, Func<Func<ILookup<FormKey, AppliedEdit>>, SessionFrameworks> frameworks)
    {
        (_history, _records, _modlist) = (new ActionHistory(actions), records, modlist);
        ReplayResult none = new([], new Dictionary<FormKey, IReadOnlyDictionary<string, string?>>(), [], new Dictionary<FormKey, IReadOnlySet<string>>(), new Dictionary<FormKey, FlagKind>());
        State = new SessionState(none, 0, frameworks(() => State.Replay.EditsOn));
    }

    /// <summary>The replay and frameworks now; take it once and read only it.</summary>
    public SessionState State { get => Volatile.Read(ref field); private set => Volatile.Write(ref field, value); }

    /// <summary>The actions in effect, oldest first, with the plugins-only setting.</summary>
    public (IReadOnlyList<ProjectAction> Actions, bool PluginsOnly) Saved
    {
        get
        {
            lock (_lock)
            {
                return ([.. _history.Actions], State.Frameworks.PluginsOnly);
            }
        }
    }

    public bool CanUndo
    {
        get
        {
            lock (_lock)
            {
                return _history.CanUndo;
            }
        }
    }

    public bool CanRedo
    {
        get
        {
            lock (_lock)
            {
                return _history.CanRedo;
            }
        }
    }

    /// <summary>Changes whether the editor reads only plugins.</summary>
    public void PluginsOnly(bool value)
    {
        Log.For("Project").ReadingPluginsOnly(value);
        lock (_lock)
        {
            State = State with { Frameworks = State.Frameworks.WithPluginsOnly(value) };
        }
    }

    /// <summary>Replays the actions as loaded.</summary>
    public ReplayResult Start() => Change(() => { });

    /// <summary>Records actions as one undo step, the Traits panel's gestures as the rules they come to.</summary>
    public ReplayResult Do(IReadOnlyList<ProjectAction> step, IProgress<ChangeProgress>? progress = null)
    {
        var log = Log.For("Project");
        if (log.IsEnabled(LogLevel.Information))
        {
            log.Doing(ActionText.Of(step));
        }
        return Change(() => _history.Do(TraitGestures.Resolve(step, _history.Actions, Trial, ChangeStages.Of(progress, ChangeStage.Resolving))), progress);
    }

    public ReplayResult Undo(IProgress<ChangeProgress>? progress = null)
    {
        Log.For("Project").Undoing();
        return Change(_history.Undo, progress);
    }

    public ReplayResult Redo(IProgress<ChangeProgress>? progress = null)
    {
        Log.For("Project").Redoing();
        return Change(_history.Redo, progress);
    }

    private ReplayResult Change(Action change, IProgress<ChangeProgress>? progress = null)
    {
        lock (_lock)
        {
            change();
            State = Refresh(State, ChangeStages.Of(progress, ChangeStage.Replaying));
            return State.Replay;
        }
    }

    // takes in the files the actions take in, creates the records they create, resolves every record they and their Edits name, then replays
    private SessionState Refresh(SessionState before, IProgress<double>? progress)
    {
        var started = Since.Now();
        var frameworks = before.Frameworks.WithIgnored(_history.Actions.OfType<IgnoreRuleFiles>().SelectMany(i => i.Files).ToHashSet(StringComparer.OrdinalIgnoreCase));
        var createProblems = _records.Create(_history.Actions);
        _records.Resolve(_history.Actions.SelectMany(ActionTargets.Of));
        var replay = ProjectReplay.Replay(_history.Actions, frameworks.Patchers, _records.Known, _modlist, _records.Of, progress: progress);
        _records.Resolve(replay.Edits.Select(e => e.Edit.Target));
        var result = createProblems.Count == 0 ? replay : replay with { Problems = [.. replay.Problems, .. createProblems] };
        Log.For("Replay").Replayed(_history.Actions.Count, result.Edits.Count, result.Problems.Count, started);
        return new SessionState(result, before.EditVersion + 1, frameworks);
    }

    // replays actions not yet recorded, for some records only
    private ReplayResult Trial(IReadOnlyList<ProjectAction> actions, IReadOnlySet<FormKey> records)
    {
        _records.Resolve([.. records, .. actions.SelectMany(ActionTargets.Of)]);
        return ProjectReplay.Replay(actions, State.Frameworks.Patchers, _records.Known, _modlist, _records.Of, records);
    }
}
