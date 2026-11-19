// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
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
        IEnumerable<ProjectAction> actions, SessionRecords records, ModlistContext modlist, Func<Func<ILookup<FormKey, Edit>>, SessionFrameworks> frameworks)
    {
        (_history, _records, _modlist) = (new ActionHistory(actions), records, modlist);
        Frameworks = frameworks(() => EditsOn);
        Replay = new ReplayResult([], new Dictionary<FormKey, IReadOnlyDictionary<string, string?>>(), [], new Dictionary<FormKey, IReadOnlySet<string>>(), new Dictionary<FormKey, FlagKind>());
    }

    public SessionFrameworks Frameworks { get; private set; }

    /// <summary>The project's Edits as the current actions produce them.</summary>
    public ReplayResult Replay
    {
        get;
        private set
        {
            field = value;
            EditsOn = value.Edits.ToLookup(e => e.Edit.Target, e => e.Edit);
            EditVersion++;
        }
    }

    /// <summary>The Edits of <see cref="Replay"/> by record.</summary>
    public ILookup<FormKey, Edit> EditsOn { get; private set; } = null!;

    /// <summary>Counts each change to <see cref="Replay"/>.</summary>
    public long EditVersion { get; private set; }

    /// <summary>The actions in effect, oldest first, with the plugins-only setting.</summary>
    public (IReadOnlyList<ProjectAction> Actions, bool PluginsOnly) Saved
    {
        get
        {
            lock (_lock)
            {
                return ([.. _history.Actions], Frameworks.PluginsOnly);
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
        lock (_lock)
        {
            Frameworks = Frameworks.WithPluginsOnly(value);
        }
    }

    /// <summary>Replays the actions as loaded.</summary>
    public ReplayResult Start() => Change(() => { });

    /// <summary>Records actions as one undo step, the Traits panel's gestures as the rules they come to.</summary>
    public ReplayResult Do(IReadOnlyList<ProjectAction> step) => Change(() => _history.Do(TraitGestures.Resolve(step, _history.Actions, Trial)));

    public ReplayResult Undo() => Change(_history.Undo);

    public ReplayResult Redo() => Change(_history.Redo);

    private ReplayResult Change(Action change)
    {
        lock (_lock)
        {
            change();
            return Replay = Refresh();
        }
    }

    // takes in the files the actions take in, creates the records they create, resolves every record they and their Edits name, then replays
    private ReplayResult Refresh()
    {
        var started = Since.Now();
        Frameworks = Frameworks.WithIgnored(_history.Actions.OfType<IgnoreRuleFiles>().SelectMany(i => i.Files).ToHashSet(StringComparer.OrdinalIgnoreCase));
        var createProblems = _records.Create(_history.Actions);
        _records.Resolve(_history.Actions.SelectMany(ActionTargets.Of));
        var replay = ProjectReplay.Replay(_history.Actions, Frameworks.Patchers, _records.Known, _modlist, _records.Of);
        _records.Resolve(replay.Edits.Select(e => e.Edit.Target));
        var result = createProblems.Count == 0 ? replay : replay with { Problems = [.. replay.Problems, .. createProblems] };
        Log.For("Replay").Replayed(_history.Actions.Count, result.Edits.Count, result.Problems.Count, started);
        return result;
    }

    // replays actions not yet recorded, for some records only
    private ReplayResult Trial(IReadOnlyList<ProjectAction> actions, IReadOnlySet<FormKey> records)
    {
        _records.Resolve([.. records, .. actions.SelectMany(ActionTargets.Of)]);
        return ProjectReplay.Replay(actions, Frameworks.Patchers, _records.Known, _modlist, _records.Of, records);
    }
}
