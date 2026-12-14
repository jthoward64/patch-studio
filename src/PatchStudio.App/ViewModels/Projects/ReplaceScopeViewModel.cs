// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Which of the records linking to a form to link to another in its place: those placing it, or everything.</summary>
/// <param name="form">What the form is called.</param>
/// <param name="linking">The records linking to it.</param>
internal sealed class ReplaceScopeViewModel(string form, LinkingRecords linking) : ReactiveObject
{
    public string Intro => Formats.Format(Formats.ReplaceScopeIntro, form);

    public string BasedLabel => Formats.Format(Formats.ReplaceScopeBased, linking.Count(false));

    public string EverythingLabel => Formats.Format(Formats.ReplaceScopeEverything, linking.Count(true));

    /// <summary>Every placed reference linking to the form, rather than those placing it.</summary>
    public bool Everything
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Based));
            this.RaisePropertyChanged(nameof(CanReplace));
        }
    }

    public bool Based
    {
        get => !Everything;
        set => Everything = !value;
    }

    public bool CanReplace => linking.Count(Everything) > 0;
}
