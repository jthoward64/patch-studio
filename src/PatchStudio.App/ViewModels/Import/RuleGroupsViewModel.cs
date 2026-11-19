// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Import;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>Picks which groups of imported rules' changes to take in, every one ticked to begin with.</summary>
internal sealed class RuleGroupsViewModel : ReactiveObject
{
    /// <param name="groups">The groups, as <see cref="ImportGroups.In"/> lists them.</param>
    public RuleGroupsViewModel(IReadOnlyList<(ImportGroup Group, int Rules)> groups)
    {
        Groups = [.. groups.Select(g => new RuleGroupRowViewModel(g.Group, g.Rules))];
        var picked = Observable.Merge(Groups.Select(r => r.WhenAnyValue(g => g.Picked))).Select(_ => Groups.Any(g => g.Picked)).StartWith(Groups.Any(g => g.Picked));
        Choose = ReactiveCommand.Create(() => (IReadOnlySet<ImportGroup>?)Groups.Where(g => g.Picked).Select(g => g.Group).ToHashSet(), picked);
        Cancel = ReactiveCommand.Create(() => (IReadOnlySet<ImportGroup>?)null);
    }

    public IReadOnlyList<RuleGroupRowViewModel> Groups { get; }

    /// <summary>The ticked groups, so the dialog can close with them.</summary>
    public ReactiveCommand<Unit, IReadOnlySet<ImportGroup>?> Choose { get; }

    public ReactiveCommand<Unit, IReadOnlySet<ImportGroup>?> Cancel { get; }
}
