// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class StableAllocatorTests
{
    private static FormKey Local(uint id) => new(ProjectRecords.Plugin, id);

    [Fact]
    public void AKeptFormKeyGoesToTheFirstRecordOfItsEditorIdAndARepeatTakesAFreeId()
    {
        var allocator = new StableAllocator(new Dictionary<string, FormKey> { ["PS_Kept"] = Local(0x900) }, new HashSet<uint>(), 0x800);

        allocator.GetNextFormKey("PS_Kept").ShouldBe(Local(0x900));
        allocator.GetNextFormKey("PS_Kept").ShouldBe(Local(0x800));
        allocator.GetNextFormKey("PS_Kept").ShouldBe(Local(0x801));
    }

    [Fact]
    public void ARerunKeepsItsEditorIdsFormKeysAndANewEditorIdNeverTakesTheIdOfARecordTheRunDropped()
    {
        var first = ProjectRecords.First(GameRelease.SkyrimSE, null);
        var project = Project.Of([new CreateRecord("Keyword", Local(first), "PS_Kept"), new CreateRecord("Keyword", Local(first + 1), "")]);

        var allocator = StableAllocator.For(project, GameRelease.SkyrimSE, Project.FirstLayer);

        allocator.GetNextFormKey("PS_New").ShouldBe(Local(first + 2));
        allocator.GetNextFormKey("PS_Kept").ShouldBe(Local(first));
    }

    [Fact]
    public void ANamingRuleEntryWithAKeywordTheProjectCreatesNeedsAWriterThatCreatesRecords()
    {
        var naming = FormKey.Factory("000801:Base.esm");

        ProjectRecords.Names(new Edit(naming, new AddNamingRuleEntry(0, "[Made]", [new KeywordForm(Local(0x800))]))).ShouldBeTrue();
        ProjectRecords.Names(new Edit(naming, new AddNamingRuleEntry(0, "[Base]", [new KeywordForm(FormKey.Factory("000802:Base.esm"))]))).ShouldBeFalse();
    }
}
