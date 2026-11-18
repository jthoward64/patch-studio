// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_formlist.cpp: the named form lists, or every one; forms removed, added, then replaced.</summary>
internal sealed class FormList : RobCoFolder
{
    public override string Name => "formList";

    public override string Switch => "iEnableFormlistPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["FormList"];

    public override IEnumerable<Rule> Read(RobCoLineReader line) =>
        One(
            RobCoLineReader.All(
                RobCoLineReader.Types(RecordTypes), line.ModNames(), line.Listed("filterByFormLists") ? line.Named("filterByFormLists") : new Negated(new IsDeleted())),
            [
                .. line.UnmodelledActions("formsToRemove"),
                .. line.Forms("formsToAdd").Select(f => (Change)new AddToFormList(f)),
                .. line.UnmodelledActions("formsToReplace"),
            ]);
}
