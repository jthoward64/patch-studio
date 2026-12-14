// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_formlist.cpp: the named form lists, or every one; forms removed, added, then replaced.</summary>
internal sealed class FormList : RobCoFolder
{
    public override string Name => "formList";

    public override string Switch => "iEnableFormlistPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["FormList"];

    public override string Filter => "filterByFormLists";

    public override IEnumerable<Rule> Read(RobCoLineReader line) =>
        One(
            RuleFilters.All(
                RuleFilters.Types(RecordTypes), line.ModNames(), line.Listed(Filter) ? line.Named(Filter) : new Negated(new IsDeleted())),
            [
                .. line.Forms("formsToRemove").Select(f => (Change)new RemoveFromFormList(f)),
                .. line.Forms("formsToAdd").Select(f => (Change)new AddToFormList(f)),
                .. line.UnmodelledActions("formsToReplace"),
            ]);
}
