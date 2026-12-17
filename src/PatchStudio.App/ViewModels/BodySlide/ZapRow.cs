// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>A part of an outfit the user can take away: removed, kept, or as the preset and outfit have it when null.</summary>
internal sealed class ZapRow(string name, bool? removed, Action<bool?> set) : ReactiveObject
{
    public string Name => name;

    public bool? Removed
    {
        get;
        set
        {
            if (value != field)
            {
                this.RaiseAndSetIfChanged(ref field, value);
                set(value);
            }
        }
    } = removed;
}
