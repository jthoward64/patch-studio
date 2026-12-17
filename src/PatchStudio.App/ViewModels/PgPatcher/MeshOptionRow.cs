// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.PgPatcher;

/// <summary>A switch of PGPatcher's.</summary>
/// <param name="option">Which.</param>
/// <param name="name">What it is called.</param>
/// <param name="tip">What it does; null when its name says it.</param>
/// <param name="on">Whether it starts on.</param>
internal sealed class MeshOptionRow(MeshOption option, string name, string? tip, bool on) : ReactiveObject
{
    public MeshOption Option => option;

    public string Name => name;

    public string? Tip => tip;

    public bool IsOn
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = on;

    /// <summary>Whether the switches it needs are on.</summary>
    public bool IsEnabled
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;
}
