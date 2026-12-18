// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Health;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class AcknowledgementsXml
{
    public static XElement ToXml(IReadOnlyList<Acknowledgement> acknowledged) => new(Name("acknowledgements"), acknowledged.Select(Element));

    /// <summary>The acknowledgements; one that does not read is skipped, and a repeat dropped.</summary>
    public static IReadOnlyList<Acknowledgement> FromXml(XElement root) =>
        [.. root.Elements().Select(Read).OfType<Acknowledgement>().Distinct()];

    private static XElement Element(Acknowledgement acknowledgement) => acknowledgement switch
    {
        CheckAcknowledged all => new(Name("check"), new XAttribute("check", all.Check)),
        CodeAcknowledged code => new(Name("code"), new XAttribute("check", code.Check), new XAttribute("code", code.Code)),
        FindingAcknowledged one => new(
            Name("finding"), new XAttribute("check", one.Check), new XAttribute("code", one.Code), one.Stamps.Select(s => Subject(s.Key, s.Value))),
    };

    private static XElement Subject(Subject subject, string? stamp) => subject switch
    {
        PluginSubject plugin => new(Name("plugin"), new XAttribute("name", plugin.Plugin.FileName.String), Stamp(stamp)),
        RecordSubject record => new(Name("record"), new XAttribute("form", record.Record.ToString()), new XAttribute("type", record.RecordType)),
        FileSubject file => new(Name("file"), new XAttribute("path", file.Path), Stamp(stamp)),
        ModSubject mod => new(Name("mod"), new XAttribute("name", mod.Name), Stamp(stamp)),
        LayerSubject layer => new(Name("layer"), new XAttribute("id", layer.Layer)),
    };

    private static XAttribute? Stamp(string? stamp) => stamp is null ? null : new XAttribute("stamp", stamp);

    private static Acknowledgement? Read(XElement element)
    {
        if ((string?)element.Attribute("check") is not { Length: > 0 } check)
        {
            return null;
        }
        var code = (string?)element.Attribute("code");
        return element.Name.LocalName switch
        {
            "check" => new CheckAcknowledged(check),
            "code" when code is not null => new CodeAcknowledged(check, code),
            "finding" when code is not null && Subjects(element) is { } stamps => new FindingAcknowledged(check, code, stamps),
            _ => null,
        };
    }

    // null when any subject does not read, so the acknowledgement is not taken for a narrower one
    private static Dictionary<Subject, string?>? Subjects(XElement finding)
    {
        var stamps = new Dictionary<Subject, string?>();
        foreach (var element in finding.Elements())
        {
            if (SubjectOf(element) is not { } subject)
            {
                return null;
            }
            stamps[subject] = (string?)element.Attribute("stamp");
        }
        return stamps;
    }

    private static Subject? SubjectOf(XElement element) => element.Name.LocalName switch
    {
        "plugin" when ModKey.TryFromFileName((string?)element.Attribute("name") ?? "", out var plugin) => new PluginSubject(plugin),
        "record" when FormKey.TryFactory((string?)element.Attribute("form"), out var form) && (string?)element.Attribute("type") is { Length: > 0 } type =>
            new RecordSubject(form, type),
        "file" when (string?)element.Attribute("path") is { Length: > 0 } path => new FileSubject(path),
        "mod" when (string?)element.Attribute("name") is { Length: > 0 } name => new ModSubject(name),
        "layer" when (string?)element.Attribute("id") is { Length: > 0 } id => new LayerSubject(id),
        _ => null,
    };
}
