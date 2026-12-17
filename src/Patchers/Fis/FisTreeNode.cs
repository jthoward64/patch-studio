// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis;

/// <summary>A group of the FIS picker.</summary>
/// <param name="Name">Shown in the picker.</param>
/// <param name="Groups">The FIS taggroups whose own tags it shows.</param>
/// <param name="Children">Its subgroups.</param>
/// <param name="Takes">Which tags in no FIS taggroup it shows, when no group before it in the tree takes them.</param>
/// <param name="Addons">Whether FIS taggroups the tree does not name, shown for its tab's category, go under it.</param>
internal sealed record FisTreeNode(
    string Name, IReadOnlyList<string> Groups, IReadOnlyList<FisTreeNode> Children, Func<string, bool>? Takes = null, bool Addons = false)
{
    public FisTreeNode(string name, params string[] groups)
        : this(name, groups, [])
    {
    }

    /// <summary>Which tags it shows beside its own, wherever else they are; null for none.</summary>
    public Func<string, bool>? Also { get; init; }

    /// <summary>It and every group under it, in tree order.</summary>
    public IEnumerable<FisTreeNode> All => [this, .. Children.SelectMany(c => c.All)];
}
