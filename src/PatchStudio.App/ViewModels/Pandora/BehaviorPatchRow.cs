// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Pandora;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Pandora;

/// <summary>A behavior patch to apply or leave out.</summary>
/// <param name="patch">The patch.</param>
/// <param name="theirs">Whether the modlist's author applies it, and the mod that tells; null when nothing does.</param>
internal sealed class BehaviorPatchRow(BehaviorPatch patch, (bool On, string Mod)? theirs) : ReactiveObject
{
    public string Code => patch.Code;

    public string Name => patch.Name;

    /// <summary>Who made it, and the mod it is in.</summary>
    public string Detail => Punctuation.List(new[] { patch.Author, patch.Mod }.Where(t => !string.IsNullOrEmpty(t)));

    public bool IsOn
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Difference));
        }
    }

    /// <summary>How it differs from what the modlist's author applies; null when it does not.</summary>
    public string? Difference =>
        theirs is { } choice && choice.On != IsOn ? Formats.Format(choice.On ? Formats.PandoraOnThere : Formats.PandoraOffThere, choice.Mod)
        : null;
}
