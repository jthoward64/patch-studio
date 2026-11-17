// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;
using PatchStudio.Core.Patchers;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels;

internal sealed class MainWindowViewModel(PatcherLoadResult patchers) : ReactiveObject
{
    private static readonly CompositeFormat PatcherSummaryFormat = CompositeFormat.Parse(Strings.PatcherSummary);

    public string PatcherSummary { get; } =
        string.Format(CultureInfo.CurrentCulture, PatcherSummaryFormat, patchers.Loaded.Count, patchers.Failed.Count);
}
