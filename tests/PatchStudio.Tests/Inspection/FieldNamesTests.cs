// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records.Regressions;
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

    [Theory]
    [InlineData(GameRelease.SkyrimSE)]
    [InlineData(GameRelease.Fallout4)]
    public void EveryFieldTheRegressionChecksReportHasItsOwnName(GameRelease release)
    {
        var fields = RegressionFields.Of(release);

        fields.Count.ShouldBeGreaterThan(50);
        fields.Where(f => Strings.ResourceManager.GetString("FieldName" + f, CultureInfo.InvariantCulture) is null).ShouldBeEmpty();
        (FieldNames.Of("Keywords"), FieldNames.Of("PickUpSound")).ShouldBe(("Keywords", "Pick up sound"));
    }
}
