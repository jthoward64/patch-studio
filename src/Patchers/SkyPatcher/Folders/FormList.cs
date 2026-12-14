// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>formlist.cpp: named lists, or every list; <c>filterByModNames</c> applies to named lists too, and deleted lists are skipped.</summary>
internal sealed class FormList : SkyPatcherFolder
{
    public override string Name => "formList";

    public override string Switch => "iEnableFormListPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["FormList"];

    public override string Filter => "filterByFormLists";

    public override IEnumerable<Rule> Read(SkyPatcherLineReader line) =>
        One(
            RuleFilters.All(
                RuleFilters.Types(RecordTypes),
                line.ModNames(),
                new Negated(new IsDeleted()),
                line.Listed(Filter) ? line.Named(Filter) : null),
            [
                .. line.ValueActions("clear"),
                .. line.Forms("formsToRemove").Select(f => (Change)new RemoveFromFormList(f)),
                .. line.Forms("formsToAdd").Select(f => (Change)new AddToFormList(f)),
                .. line.ListActions("formsToReplace"),
            ]);
}
