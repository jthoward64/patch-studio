// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using PatchStudio.Core.Documents;
using Shouldly;

namespace PatchStudio.Core.Tests.Documents;

public sealed class XmlFormatTests
{
    private const string Ns = "urn:test";

    private static readonly XmlFormat Format = new(XName.Get("item", Ns), Schema());

    [Fact]
    public void FilesAtTheCurrentVersionLoadAsWritten()
    {
        using var tree = new TempTree();
        var path = tree.File("item.xml", $"""<item xmlns="{Ns}" version="0" new="x"/>""");

        var loaded = Format.Load(path).Unwrap();

        loaded.FromNewerVersion.ShouldBeFalse();
        ((string?)loaded.Root.Attribute("new")).ShouldBe("x");
    }

    [Theory]
    [InlineData($"""<item xmlns="{Ns}" version="0" old="x"/>""", nameof(FailsSchema))]
    [InlineData($"""<other xmlns="{Ns}" version="0" new="x"/>""", nameof(WrongRoot))]
    [InlineData($"""<item version="0" new="x"/>""", nameof(WrongRoot))]
    [InlineData($"""<item xmlns="{Ns}" new="x"/>""", nameof(NoVersion))]
    [InlineData($"""<item xmlns="{Ns}" version="-1" new="x"/>""", nameof(NoVersion))]
    [InlineData("<item not well-formed", nameof(NotWellFormed))]
    public void RejectsFilesNotInTheFormat(string xml, string problem)
    {
        using var tree = new TempTree();

        Format.Load(tree.File("item.xml", xml)).Problem.ShouldNotBeNull().GetType().Name.ShouldBe(problem);
    }

    [Fact]
    public void AFileFailingItsSchemaSaysWhereInTheFile()
    {
        using var tree = new TempTree();
        var path = tree.File("item.xml", $"""
            <item xmlns="{Ns}" version="0" new="x">

              <bogus/>
            </item>
            """);

        var problem = Format.Load(path).Problem.ShouldBeOfType<FailsSchema>();

        (problem.Path, problem.Line, problem.Column).ShouldBe((path, 3, 4));
        problem.Message.ShouldContain("bogus");
    }

    [Fact]
    public void NewerFilesLoadAsWrittenAndAreNotSavedOver()
    {
        using var tree = new TempTree();
        var xml = $"""<item xmlns="{Ns}" version="1" renamed="x"/>""";
        var path = tree.File("item.xml", xml);

        var loaded = Format.Load(path).Unwrap();

        loaded.FromNewerVersion.ShouldBeTrue();
        ((string?)loaded.Root.Attribute("renamed")).ShouldBe("x");
        Should.Throw<ProblemException>(() => XmlFormat.Save(path, new XElement(XName.Get("item", Ns), new XAttribute("new", "y")))).Problem.ShouldBe(new WrittenByNewer(path));
        File.ReadAllText(path).ShouldBe(xml);
    }

    [Fact]
    public void SavesAtTheCurrentVersion()
    {
        using var tree = new TempTree();
        var path = tree.Path("nested/item.xml");

        XmlFormat.Save(path, new XElement(XName.Get("item", Ns), new XAttribute("new", "y")));

        ((string?)Format.Load(path).Unwrap().Root.Attribute("new")).ShouldBe("y");
        Directory.GetFiles(tree.Path("nested")).ShouldBe([path]);
    }

    [Fact]
    public void SavesOverAFileThatIsNotXml()
    {
        using var tree = new TempTree();
        var path = tree.File("item.xml", "<item not well-formed");

        XmlFormat.Save(path, new XElement(XName.Get("item", Ns), new XAttribute("new", "y")));

        ((string?)Format.Load(path).Unwrap().Root.Attribute("new")).ShouldBe("y");
    }

    private static XmlSchemaSet Schema()
    {
        using var text = new StringReader($"""
            <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" targetNamespace="{Ns}" elementFormDefault="qualified">
              <xs:element name="item">
                <xs:complexType>
                  <xs:attribute name="version" type="xs:nonNegativeInteger" use="required"/>
                  <xs:attribute name="new" type="xs:string" use="required"/>
                </xs:complexType>
              </xs:element>
            </xs:schema>
            """);
        using var reader = XmlReader.Create(text);
        var set = new XmlSchemaSet();
        set.Add(Ns, reader);
        return set;
    }
}
