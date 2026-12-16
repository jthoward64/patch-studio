// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Responsiveness.Tests;

/// <param name="Step">What the user did.</param>
/// <param name="Ready">How long until its result was on screen.</param>
/// <param name="GcPaused">How long the garbage collector held every thread still, settling included.</param>
/// <param name="FullCollections">How many gen 2 collections ran, settling included.</param>
/// <param name="UiCpu">The UI thread's CPU time, settling included.</param>
/// <param name="UiAllocated">The bytes the UI thread allocated, settling included.</param>
/// <param name="Heap">The live heap once settled, after a full collection; null unless asked for.</param>
internal sealed record StepTime(StepName Step, TimeSpan Ready, TimeSpan GcPaused, int FullCollections, TimeSpan UiCpu, long UiAllocated, long? Heap);
