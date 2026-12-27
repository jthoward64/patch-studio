// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Whether two entries stand for the same thing: key, label, tip, count, section and whether they can be picked, and the same set of record types.</summary>
internal sealed class TraitOptionSameness : IEqualityComparer<TraitOptionViewModel>
{
    public static TraitOptionSameness Instance { get; } = new();

    public bool Equals(TraitOptionViewModel? x, TraitOptionViewModel? y) =>
        ReferenceEquals(x, y) || (x is not null && y is not null && x.Key == y.Key && x.Label == y.Label && x.Section == y.Section && x.Tip == y.Tip && x.Count == y.Count && x.IsEnabled == y.IsEnabled && ReferenceEquals(x.UsedOn, y.UsedOn));

    public int GetHashCode(TraitOptionViewModel obj) => HashCode.Combine(obj.Key, obj.Label, obj.Section, obj.Count, obj.IsEnabled, obj.UsedOn is null ? 0 : RuntimeHelpers.GetHashCode(obj.UsedOn));

    /// <returns>Each option, or in its place the first of those shown that stands for the same thing, so it keeps its control.</returns>
    public static List<TraitOptionViewModel> Kept(IEnumerable<TraitOptionViewModel> shown, IEnumerable<TraitOptionViewModel> options)
    {
        Dictionary<TraitOptionViewModel, TraitOptionViewModel> first = [with(Instance)];
        foreach (var option in shown)
        {
            first.TryAdd(option, option);
        }
        return [.. options.Select(o => first.GetValueOrDefault(o) ?? o)];
    }
}
