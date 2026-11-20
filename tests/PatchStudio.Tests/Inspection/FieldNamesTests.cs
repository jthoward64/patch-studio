// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Inspection;

public sealed class FieldNamesTests
{
    [Theory]
    [InlineData("EditorID", "Editor ID")]
    [InlineData("ObjectBounds", "Object bounds")]
    [InlineData("VirtualMachineAdapter", "Virtual machine adapter")]
    [InlineData("ActsLike44", "Acts like 44")]
    [InlineData("FirstPersonFlags", "First person flags")]
    [InlineData("[3]", "#4")]
    [InlineData("[ArmorHeavy (06BBD2:Skyrim.esm)]", "")]
    [InlineData("[06BBD2:Skyrim.esm]#2", "")]
    public void AFieldTheEditorDoesNotKnowIsNamedInWords(string name, string shown) => FieldNames.Of(name).ShouldBe(shown);

    [Fact]
    public void AFieldTheEditorKnowsTakesItsLabel()
    {
        FieldNames.Of("ArmorRating").ShouldBe(RecordLabels.Field(RecordField.ArmorRating));
        FieldNames.Of("Race").ShouldBe(RecordLabels.Link(RecordLink.Race));
    }
}
