// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Concurrency;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>What a picker last picked, cleared once the picker has finished setting it so it shows none again; it reads back no change made while it sets.</summary>
/// <param name="cleared">Tells the picker it was cleared.</param>
internal sealed class Pick(Action cleared)
{
    public FilterOffer? Value { get; private set; }

    public void Picked(FilterOffer? value)
    {
        Value = value;
        RxSchedulers.MainThreadScheduler.Schedule(() =>
        {
            Value = null;
            cleared();
        });
    }
}
