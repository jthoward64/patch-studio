// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Tests.Support;

/// <summary>Replays actions with the Traits panel's gestures among them, recorded as rules as a session records them.</summary>
public static class GestureReplay
{
    public static ReplayResult Replay(
        IReadOnlyList<ProjectAction> actions, PatcherSessions sessions, Func<FormKey, IRecordContext?> records, IModlistContext? modlist = null,
        Func<string, IEnumerable<IRecordContext>>? ofType = null) =>
        ProjectReplay.Replay(Record(actions, sessions, records, modlist, ofType), sessions, records, modlist, ofType);

    /// <summary>The rule actions the gestures come to, each gesture its own step.</summary>
    public static IReadOnlyList<ProjectAction> Record(
        IReadOnlyList<ProjectAction> actions, PatcherSessions sessions, Func<FormKey, IRecordContext?> records, IModlistContext? modlist = null,
        Func<string, IEnumerable<IRecordContext>>? ofType = null)
    {
        var done = new List<ProjectAction>();
        foreach (var action in actions)
        {
            done.AddRange(TraitGestures.Resolve([action], ProjectReplay.Rules(done), (resolved, only) => ProjectReplay.Replay([.. done, .. resolved], sessions, records, modlist, ofType, only)));
        }
        return done;
    }
}
