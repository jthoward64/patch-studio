// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>The parts of a change to a project, in order.</summary>
public enum ChangeStage
{
    /// <summary>Turning the Traits panel's gestures into rules.</summary>
    Resolving,

    /// <summary>Replaying the project's actions to its Edits.</summary>
    Replaying,
}

/// <summary>How far a change to a project has got.</summary>
/// <param name="Stage">The part under way.</param>
/// <param name="Done">How much of that part is done, from 0 to 1.</param>
public readonly record struct ChangeProgress(ChangeStage Stage, double Done);

internal static class ChangeStages
{
    /// <summary>Reports a stage's share done as that stage's progress; null when there is no one to tell.</summary>
    public static IProgress<double>? Of(IProgress<ChangeProgress>? progress, ChangeStage stage) => progress is null ? null : new StageProgress(progress, stage);

    private sealed class StageProgress(IProgress<ChangeProgress> progress, ChangeStage stage) : IProgress<double>
    {
        public void Report(double value) => progress.Report(new ChangeProgress(stage, value));
    }
}
