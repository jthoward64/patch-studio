// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Health;

/// <summary>A line of the Health Checks list, the same one for as long as what it stands for is listed, so it keeps its place and selection.</summary>
/// <param name="check">The qualified name of the check it belongs to; null for a line of none.</param>
internal abstract class HealthItem(string? check) : ReactiveObject
{
    public string? Check => check;
}
