// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using DynamicData;
using DynamicData.Binding;

namespace PatchStudio.ViewModels.Modlists;

/// <summary>The modlists of one game.</summary>
internal sealed class ModlistGroupViewModel : IDisposable
{
    private readonly IDisposable _binding;

    public ModlistGroupViewModel(IGroup<ModlistItemViewModel, string> group)
    {
        Game = group.GroupKey;
        _binding = group.List.Connect()
            .AutoRefresh(i => i.Name)
            .AutoRefresh(i => i.Starred)
            .Sort(SortExpressionComparer<ModlistItemViewModel>.Descending(i => i.Starred).ThenByAscending(i => i.Name))
            .Bind(out var modlists)
            .Subscribe();
        Modlists = modlists;
    }

    public string Game { get; }

    public ReadOnlyObservableCollection<ModlistItemViewModel> Modlists { get; }

    public void Dispose() => _binding.Dispose();
}
