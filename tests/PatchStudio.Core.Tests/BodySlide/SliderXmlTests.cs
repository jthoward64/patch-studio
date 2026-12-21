// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.BodySlide;
using Shouldly;

namespace PatchStudio.Core.Tests.BodySlide;

public sealed class SliderXmlTests
{
    [Theory]
    [InlineData("meshes/armor/boots.nif", "meshes/armor/boots.nif")]
    [InlineData("meshes\\armor\\boots.nif", "meshes/armor/boots.nif")]
    [InlineData("/meshes//armor/./boots.nif/", "meshes/armor/boots.nif")]
    [InlineData("meshes/old/../armor/boots.nif", "meshes/armor/boots.nif")]
    [InlineData("../boots.nif", null)]
    [InlineData("C:/boots.nif", null)]
    [InlineData("./.", null)]
    [InlineData("", null)]
    public void APathWithinAFolderComesBackWithForwardSlashesAndNoEmptyOrRelativePartsAndOneLeavingItIsNull(string path, string? within) =>
        SliderXml.Within(path).ShouldBe(within);

    [Fact]
    public void ASetHashedAsItIsWrittenIsTheHashOfItsUnformattedXml()
    {
        var set = XElement.Parse("""
            <SliderSet name="Q &amp; A &quot;Set&quot;">
              <!-- a comment -->
              <OutputFile GenWeights="true">Ünïcode &lt;Out&gt;</OutputFile>
              <Note><![CDATA[raw <text> & more]]></Note>
              <Slider name="Breasts" invert="false" small="0" big="100">
                <Data target="Body">Body\Breasts.bsd</Data>
              </Slider>
              <Empty />
            </SliderSet>
            """, LoadOptions.PreserveWhitespace);

        OutfitRecipes.Hash("True", set).ShouldBe(OutfitRecipes.Hash($"True{set.ToString(SaveOptions.DisableFormatting)}"));
    }
}
