// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>The project, its Edits and what runtime frameworks make of them, all from one state of the session, so reading several never pairs parts
/// of two changes.</summary>
public sealed class SessionSnapshot
{
    private readonly SessionState _state;

    internal SessionSnapshot(SessionState state) => _state = state;

    /// <summary>The project's Edits as the actions produce them.</summary>
    public ReplayResult Replay => _state.Replay;

    /// <summary>Counts each change to <see cref="Replay"/> and to what the frameworks make of it.</summary>
    public long EditVersion => _state.EditVersion;

    /// <summary>The project, as it is saved.</summary>
    public Project Project => _state.Project;

    /// <summary>The project's Edits, with those of the active layer a step into it can change.</summary>
    public HandEdits Hand => HandEdits.Into(_state.Replay, _state.Project, _state.Frameworks.Order);

    /// <summary>Whether the frameworks still read the framework layers as an earlier change left them, their rebuild running.</summary>
    public bool FrameworksPending => _state.FrameworksPending;

    public bool CanUndo => _state.CanUndo;

    public bool CanRedo => _state.CanRedo;

    /// <summary>What runtime frameworks do to the record.</summary>
    public IReadOnlyList<AppliedEdit> Baseline(IRecordContext record) => ProjectSession.RuntimeEffects(_state, record);
}
