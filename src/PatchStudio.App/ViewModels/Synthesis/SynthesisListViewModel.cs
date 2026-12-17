// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Synthesis.Settings;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>A list, set or dictionary in a patcher's settings.</summary>
internal sealed class SynthesisListViewModel : SettingRowViewModel
{
    public SynthesisListViewModel(ListNode list, SynthesisRows rows, string label, string? description)
        : base(label, description)
    {
        Order = new(() => Task.FromResult<SynthesisItemViewModel?>(new SynthesisItemViewModel(list.New(), rows, list.Keyed, isNew: true)));
        Order.Fill(list.Items.Select(i => new SynthesisItemViewModel(i, rows, list.Keyed, isNew: false)));
        Order.Rows.CollectionChanged += (_, _) => list.Items = [.. Order.Rows.Select(r => r.Item)];
    }

    public OrderedRows<SynthesisItemViewModel> Order { get; }
}
