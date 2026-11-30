// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits;

/// <summary>What is folded away in a project's Traits panels, one <see cref="Fold"/> per part, shared by every selection and tab.</summary>
internal sealed class Folds
{
    private readonly Dictionary<string, Fold> _folds = [with(StringComparer.Ordinal)];

    /// <param name="key">The part, such as a layout node's path.</param>
    /// <param name="open">Whether it starts open, the first time it is asked for.</param>
    public Fold Of(string key, bool open = true)
    {
        if (!_folds.TryGetValue(key, out var fold))
        {
            _folds[key] = fold = new Fold(open);
        }
        return fold;
    }
}
