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

    // version 1 wrote "old"; version 2 writes "new"
    private static readonly XmlFormat Format = new(
        XName.Get("item", Ns),
        Schema(),
        [root => { root.SetAttributeValue("new", (string?)root.Attribute("old")); root.SetAttributeValue("old", null); return root; }]);

    [Fact]
    public void MigratesOlderFilesThenValidates()
    {
        using var tree = new TempTree();
        var path = tree.File("item.xml", $"""<item xmlns="{Ns}" version="1" old="x"/>""");

        var loaded = Format.Load(path);

        loaded.FromNewerVersion.ShouldBeFalse();
        ((string?)loaded.Root.Attribute("new")).ShouldBe("x");
        ((string?)loaded.Root.Attribute("version")).ShouldBe("2");
    }

    [Theory]
    [InlineData($"""<item xmlns="{Ns}" version="2" old="x"/>""")]
    [InlineData($"""<other xmlns="{Ns}" version="2" new="x"/>""")]
    [InlineData($"""<item version="2" new="x"/>""")]
    [InlineData($"""<item xmlns="{Ns}" new="x"/>""")]
    [InlineData($"""<item xmlns="{Ns}" version="0" new="x"/>""")]
    [InlineData("<item not well-formed")]
    public void RejectsFilesNotInTheFormat(string xml)
    {
        using var tree = new TempTree();

        Should.Throw<InvalidDataException>(() => Format.Load(tree.File("item.xml", xml)));
    }

    [Fact]
    public void NewerFilesLoadAsWrittenAndAreNotSavedOver()
    {
        using var tree = new TempTree();
        var xml = $"""<item xmlns="{Ns}" version="3" renamed="x"/>""";
        var path = tree.File("item.xml", xml);

        var loaded = Format.Load(path);

        loaded.FromNewerVersion.ShouldBeTrue();
        ((string?)loaded.Root.Attribute("renamed")).ShouldBe("x");
        Should.Throw<InvalidOperationException>(() => Format.Save(path, new XElement(XName.Get("item", Ns), new XAttribute("new", "y"))));
        File.ReadAllText(path).ShouldBe(xml);
    }

    [Fact]
    public void SavesAtTheCurrentVersion()
    {
        using var tree = new TempTree();
        var path = tree.Path("nested/item.xml");

        Format.Save(path, new XElement(XName.Get("item", Ns), new XAttribute("new", "y")));

        ((string?)Format.Load(path).Root.Attribute("new")).ShouldBe("y");
        Directory.GetFiles(tree.Path("nested")).ShouldBe([path]);
    }

    [Fact]
    public void SavesOverAFileThatIsNotXml()
    {
        using var tree = new TempTree();
        var path = tree.File("item.xml", "<item not well-formed");

        Format.Save(path, new XElement(XName.Get("item", Ns), new XAttribute("new", "y")));

        ((string?)Format.Load(path).Root.Attribute("new")).ShouldBe("y");
    }

    private static XmlSchemaSet Schema()
    {
        using var text = new StringReader($"""
            <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" targetNamespace="{Ns}" elementFormDefault="qualified">
              <xs:element name="item">
                <xs:complexType>
                  <xs:attribute name="version" type="xs:positiveInteger" use="required"/>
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
