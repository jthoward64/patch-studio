// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Health;

/// <summary>A line heading findings, which can all be acknowledged at once.</summary>
internal abstract class HealthGroupItem(string check) : HealthItem(check)
{
    /// <summary>The findings Acknowledge All takes: those listed under it and not yet set aside; none when kinds beneath it take theirs.</summary>
    public IReadOnlyList<FindingRowViewModel> Open
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasOpen));
            this.RaisePropertyChanged(nameof(AcknowledgeAllText));
        }
    } = [];

    public bool HasOpen => Open.Count > 0;

    public string AcknowledgeAllText => Formats.Format(Formats.HealthAcknowledgeAll, Open.Count);
}
