// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Health;

/// <param name="Name">Unique within the patcher; qualified as <c>patcherId:name</c> elsewhere, and part of each finding's identity.</param>
/// <param name="DisplayName">What the user sees.</param>
/// <param name="Description">What the check looks for.</param>
/// <param name="Thorough">Whether it also has a fuller, slower run the user can ask for, told by <see cref="HealthAsk.Thorough"/>.</param>
public sealed record HealthCheckInfo(string Name, string DisplayName, string? Description = null, bool Thorough = false);
