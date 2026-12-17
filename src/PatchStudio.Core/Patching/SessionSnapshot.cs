// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>The project, its Edits and what runtime frameworks make of them, all from one state of the session, so reading several never pairs parts
/// of two changes.</summary>
public sealed class SessionSnapshot
{
    private readonly Lazy<IReadOnlyList<IWriter>> _writers;

    internal SessionSnapshot(SessionState state, Func<SessionState, IReadOnlyList<IWriter>> writers) =>
        (State, _writers) = (state, new(() => writers(state)));

    internal SessionState State { get; }

    /// <summary>The project's Edits as the actions produce them.</summary>
    public ReplayResult Replay => State.Replay;

    /// <summary>Counts each change to <see cref="Replay"/> and to what the frameworks make of it.</summary>
    public long EditVersion => State.EditVersion;

    /// <summary>The project, as it is saved.</summary>
    public Project Project => State.Project;

    /// <summary>The ID of the layer edits go into; null when the project has no layers.</summary>
    public string? ActiveLayer => State.ActiveLayer;

    /// <summary>The layer edits go into.</summary>
    public RulesLayer? Active => State.Active;

    /// <summary>The project's Edits, with those of the active layer a step into it can change.</summary>
    public HandEdits Hand => HandEdits.Into(State.Replay, State.Project, State.ActiveLayer, State.Frameworks.Order);

    /// <summary>Whether the frameworks still read the framework layers as an earlier change left them, their rebuild running.</summary>
    public bool FrameworksPending => State.FrameworksPending;

    /// <summary>The built-in plugin writer, then those the patchers contribute.</summary>
    public IReadOnlyList<IWriter> Writers => _writers.Value;

    public bool CanUndo => State.CanUndo;

    public bool CanRedo => State.CanRedo;

    /// <summary>What runtime frameworks do to the record.</summary>
    public IReadOnlyList<AppliedEdit> Baseline(IRecordContext record) => ProjectSession.RuntimeEffects(State, record);
}
