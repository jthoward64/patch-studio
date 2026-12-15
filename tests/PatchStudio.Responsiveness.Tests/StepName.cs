// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Responsiveness.Tests;

/// <summary>A step of the run: its place, which tells apart steps of the same name, and its name.</summary>
internal sealed record StepName(int Number, string Name);
