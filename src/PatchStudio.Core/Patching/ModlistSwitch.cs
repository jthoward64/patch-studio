// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>An open project's session on the modlist as it is now, ready to take over from the one it was opened from.</summary>
/// <param name="Next">The session; closed by whoever does not go on to <see cref="ProjectSession.HandOver"/>.</param>
/// <param name="Changes">How its modlist differs.</param>
/// <param name="Gone">The records the project names that the modlist had and no longer has.</param>
public sealed record ModlistSwitch(ProjectSession Next, ModlistChanges Changes, IReadOnlyList<FormKey> Gone)
{
    /// <summary>How many times the modlist is read while it keeps changing.</summary>
    internal const int Tries = 3;

    /// <summary>Reads the modlist again and, when it changed, opens the project on it beside the session, which is left as it is.</summary>
    /// <param name="session">The project's session.</param>
    /// <param name="now">Where the modlist's files are now.</param>
    /// <param name="progress">Told each step of opening as it starts; nothing when the modlist did not change.</param>
    /// <param name="cancel">Stops between steps.</param>
    /// <returns>Null when nothing changed.</returns>
    /// <exception cref="ProblemException">With <see cref="NeededPluginNotLoading"/> or <see cref="ModlistStillChanging"/>: the modlist cannot be used as it is.</exception>
    public static ModlistSwitch? Prepare(ProjectSession session, Func<DataSource> now, IProgress<OpenStage>? progress = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(now);
        var reading = session.ReadAgain(now());
        for (var read = 0; read < Tries; read++)
        {
            cancel.ThrowIfCancellationRequested();
            if (!reading.Changes.Any)
            {
                return null;
            }
            Refuse(session, reading.Data);
            var next = session.On(reading, progress);
            var settled = false;
            try
            {
                cancel.ThrowIfCancellationRequested();
                var again = next.ReadAgain(now());
                if (!again.Changes.Any)
                {
                    settled = true;
                    return new ModlistSwitch(next, reading.Changes, [.. Missing(next).Except(Missing(session))]);
                }
                reading = session.Compared(again.Data, again.Output);
            }
            finally
            {
                if (!settled)
                {
                    next.Close();
                }
            }
        }
        throw new ProblemException(new ModlistStillChanging());
    }

    private static IEnumerable<FormKey> Missing(ProjectSession session) => session.Replay.Problems.OfType<RecordGone>().Select(p => p.Record);

    // one switched off or taken off the list is gone as the user wants it; one still to load that does not is a modlist half written or broken
    private static void Refuse(ProjectSession session, GameData now)
    {
        var had = session.Modlist.Data.LoadOrder.Active.Select(p => p.ModKey).ToHashSet();
        if (now.LoadOrder.Dropped.Where(p => had.Contains(p.ModKey)).ToList() is not { Count: > 0 } dropped)
        {
            return;
        }
        var needed = session.Actions.SelectMany(Forms).Select(f => f.ModKey).ToHashSet();
        if (dropped.Find(p => needed.Contains(p.ModKey)) is { } plugin)
        {
            throw new ProblemException(new NeededPluginNotLoading(plugin));
        }
    }

    // the forms the action names: records, and what its rules put on them
    private static IEnumerable<FormKey> Forms(ProjectAction action) =>
        action is AddRule add ? ActionTargets.Of(action).Concat(add.Rule.Changes.SelectMany(ProjectRecords.Forms)) : ActionTargets.Of(action);
}

/// <summary>A plugin the project's Edits name records of is enabled but no longer loads.</summary>
/// <param name="Plugin">The plugin, with why.</param>
public sealed record NeededPluginNotLoading(Plugin Plugin) : Problem;

/// <summary>The modlist's files keep changing while they are read, as when a mod manager is deploying.</summary>
public sealed record ModlistStillChanging : Problem;
