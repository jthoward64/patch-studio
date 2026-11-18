// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Responsiveness.Tests;

/// <param name="Step">What the user did.</param>
/// <param name="Ready">How long until its result was on screen.</param>
internal sealed record StepTime(string Step, TimeSpan Ready);
