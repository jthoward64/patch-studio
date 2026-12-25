// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Tools;

/// <summary>Tells how far a program is in the words shown for it, on the thread it is told on.</summary>
/// <param name="progress">Shows them.</param>
/// <param name="said">The words, and how much is done.</param>
internal sealed class StageProgress<T>(IProgress<(string Text, double? Share)> progress, Func<T, (string Text, double? Share)> said) : IProgress<T>
{
    public void Report(T value) => progress.Report(said(value));
}
