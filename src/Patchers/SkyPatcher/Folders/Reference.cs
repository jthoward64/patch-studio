// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>reference.cpp: placed references, changed only at runtime when <c>[Features] iUpdateRefs</c> is on; kept as written.</summary>
internal sealed class Reference : SkyPatcherFolder
{
    public override string Name => "reference";

    public override string Switch => "iEnableReferencePatching";

    // placed references are not records PatchStudio lists, so no record reaches these rules
    public override IReadOnlyList<string> RecordTypes { get; } = [];

    public override IEnumerable<Rule> Read(SkyPatcherLineReader line) =>
        One(
            SkyPatcherLineReader.All(new AnyOf([.. line.Forms("filterByRefs").Select(f => new FormIs(f))]), new Negated(new AnyOf([.. line.Forms("filterByRefsExcluded").Select(f => new FormIs(f))]))),
            line.ValueActions("replaceBaseObject", "disable"));
}
