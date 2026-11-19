// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits;

/// <summary>Spells out the Trait groups a label names by short name, such as OCF in <c>OCF: Body</c>.</summary>
/// <param name="traits">The Traits whose groups labels can name.</param>
internal sealed partial class GroupTips(IEnumerable<SessionTrait> traits)
{
    private readonly Dictionary<string, string> _names = traits.Where(t => t.GroupName != t.Group)
        .DistinctBy(t => t.Group)
        .ToDictionary(t => t.Group, t => t.GroupName, StringComparer.Ordinal);

    /// <returns>A line per group the label names, with its full name; null when it names none.</returns>
    public string? Of(string? label) =>
        label is null || _names.Count == 0
            ? null
            : string.Join('\n', Word().Matches(label).Select(m => m.Value).Distinct().Where(_names.ContainsKey)
                .Select(g => Formats.Format(Formats.GroupStandsFor, g, _names[g]))) is { Length: > 0 } tip ? tip : null;

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Word();
}
