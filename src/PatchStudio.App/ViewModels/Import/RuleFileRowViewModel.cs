// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Import;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>An installed rule file in the import dialog, ticked to take it in.</summary>
internal sealed class RuleFileRowViewModel(RuleFile file) : ReactiveObject
{
    public RuleFile File => file;

    public string Mod => file.Mod ?? "";

    public string Path => file.Path;

    public int Lines => file.Rules.Count;

    public bool CanPick => file.Unimportable is null;

    /// <summary>Why the file cannot be taken in; empty when it can.</summary>
    public string Note => file.Unimportable ?? "";

    public bool Picked
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value && CanPick);
    }

    /// <summary>How many Edits its rules make on the modlist; empty until counted.</summary>
    public string Edits
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";
}
