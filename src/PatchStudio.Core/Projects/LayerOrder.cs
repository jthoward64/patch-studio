// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>The order the game applies the stack's sections in: the plugin's, then the frameworks it reads in game by the stage they patch at,
/// then the other targets by ID.</summary>
/// <param name="frameworks">The writer IDs of the frameworks the game reads, in the order it applies them.</param>
public sealed class LayerOrder(IEnumerable<string> frameworks) : IComparer<string>
{
    private readonly List<string> _frameworks = [.. frameworks];

    /// <summary>Compares two sections by their target writer IDs.</summary>
    public int Compare(string? x, string? y) =>
        Rank(x).CompareTo(Rank(y)) is var ranked and not 0 ? ranked : StringComparer.Ordinal.Compare(x, y);

    /// <summary>The layers in game order, those of one section in stack order.</summary>
    public IEnumerable<RulesLayer> Of(IEnumerable<RulesLayer> stacked) => stacked.OrderBy(LayerOperations.SectionOf, this);

    private int Rank(string? section) =>
        section == Export.EspWriter.Id ? -1 : _frameworks.IndexOf(section!) is var at and >= 0 ? at : _frameworks.Count;
}
