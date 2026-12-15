// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>Sets a link to one form, such as the workbench a recipe is crafted at.</summary>
/// <param name="info">Identity and grouping.</param>
/// <param name="link">The link it sets.</param>
/// <param name="value">The form it sets the link to.</param>
/// <param name="recordTypes">The record types it applies to.</param>
public sealed class LinkTrait(TraitInfo info, RecordLink link, FormKey value, IReadOnlySet<string> recordTypes) : ITrait
{
    public TraitInfo Info => info;

    public bool AppliesTo(IRecordContext record) => recordTypes.Contains(record.RecordType);

    public IReadOnlySet<string>? RecordTypes => recordTypes;

    public bool IsPresent(IRecordContext record) => record.Link(link) == value;

    public IEnumerable<Edit> Expand(IRecordContext record) => [new Edit(record.FormKey, new SetLink(link, value))];
}
