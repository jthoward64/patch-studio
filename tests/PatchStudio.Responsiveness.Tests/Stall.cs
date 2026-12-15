// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Responsiveness.Tests;

/// <param name="Step">The step running when the ping was sent.</param>
/// <param name="At">When the ping was sent, on <see cref="StallWatch.Now"/>'s clock.</param>
/// <param name="Waited">How long the UI thread took to run it.</param>
/// <param name="GcPaused">How long the runtime paused every thread for garbage collection meanwhile.</param>
/// <param name="Ui">The UI thread's time running and waiting for a CPU meanwhile.</param>
internal sealed record Stall(StepName Step, TimeSpan At, TimeSpan Waited, TimeSpan GcPaused, ThreadSchedule Ui);
