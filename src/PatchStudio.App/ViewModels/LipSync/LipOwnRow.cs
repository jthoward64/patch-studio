// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.LipSync;

/// <summary>Whether to make lip data for the voice files the project's own layers make.</summary>
/// <param name="files">How many they made so far.</param>
/// <param name="on">Whether it starts ticked.</param>
internal sealed class LipOwnRow(int files, bool on) : ReactiveObject
{
    public int Files => files;

    public string Detail => Formats.Format(Formats.LipsOwnFiles, files);

    public bool IsOn
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = on;
}
