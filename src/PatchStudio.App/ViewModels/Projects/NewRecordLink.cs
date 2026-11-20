// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What a new record links to through one link, such as its parent location; none until picked.</summary>
internal sealed class NewRecordLink : ReactiveObject
{
    /// <param name="link">The link.</param>
    /// <param name="targets">The records it can hold.</param>
    public NewRecordLink(RecordLink link, IReadOnlyList<RecordSummary> targets)
    {
        Link = link;
        Choices = [new LinkChoice(null, Strings.EditLinkNone), .. targets.Select(t => new LinkChoice(t.FormKey, LinkChoice.Of(t))).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)];
        Picked = Choices[0];
    }

    public RecordLink Link { get; }

    public string Label => RecordLabels.Link(Link);

    /// <summary>None, then every record it can hold.</summary>
    public IReadOnlyList<LinkChoice> Choices { get; }

    public LinkChoice? Picked
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? Choices[0]);
    }
}
