// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Models;

/// <summary>Where a 3D view's camera looks from, around what it frames: shared by views whose cameras are linked.</summary>
internal sealed class Orbit : ReactiveObject
{
    /// <summary>Around the up axis, in degrees.</summary>
    public float Yaw
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = 30;

    /// <summary>Above or below level, in degrees.</summary>
    public float Pitch
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = 10;

    /// <summary>How much nearer or further than the distance that frames what is drawn, as a factor of it.</summary>
    public float Zoom
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = 1;

    public Orbit Copy() => new() { Yaw = Yaw, Pitch = Pitch, Zoom = Zoom };
}
