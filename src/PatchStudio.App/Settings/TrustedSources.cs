// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Settings;

namespace PatchStudio.Settings;

/// <summary>What the user let code be built from and which programs of others' projects they let run on this computer, kept in <c>sources.xml</c> and never in a project.</summary>
internal sealed class TrustedSources
{
    private static readonly XNamespace Namespace = "urn:patchstudio:sources";

    private static readonly XmlFormat Format = new(
        Namespace + "sources",
        XmlSchemas.FromResource(typeof(TrustedSources).Assembly, "PatchStudio.Settings.sources.xsd"));

    private readonly SettingsFile? _file;
    private readonly HashSet<string> _sources = [with(StringComparer.Ordinal)];
    private readonly HashSet<(string Path, string Arguments)> _programs = [];

    /// <summary>None, and what is trusted is forgotten with the app.</summary>
    public TrustedSources()
    {
    }

    private TrustedSources(SettingsFile file)
    {
        _file = file;
        _sources.UnionWith(file.Root?.Elements(Namespace + "source").Select(s => s.Value) ?? []);
        _programs.UnionWith(file.Root?.Elements(Namespace + "program").Select(p => ((string)p.Attribute("path")!, (string)p.Attribute("arguments")!)) ?? []);
    }

    public static TrustedSources Load(string path) => new(SettingsFile.Load(path, Format));

    /// <summary>Whether the user let code be built from it.</summary>
    /// <param name="source">A repository or a folder, as it was kept.</param>
    public bool Has(string source) => _sources.Contains(source);

    /// <summary>Whether the user let the program run with its arguments, whatever it is called.</summary>
    public bool Has(CustomProgram program) => _programs.Contains((program.Path, program.Arguments));

    /// <summary>Keeps that the user let code be built from it; written at once.</summary>
    /// <param name="source">A repository or a folder.</param>
    public void Keep(string source)
    {
        if (_sources.Add(source))
        {
            Save();
        }
    }

    /// <summary>Keeps that the user let the program run with its arguments; written at once.</summary>
    public void Keep(CustomProgram program)
    {
        if (_programs.Add((program.Path, program.Arguments)))
        {
            Save();
        }
    }

    private void Save() => _file?.Save(new XElement(
        Namespace + "sources",
        _sources.Order(StringComparer.Ordinal).Select(s => new XElement(Namespace + "source", s)),
        _programs.OrderBy(p => p.Path, StringComparer.Ordinal).ThenBy(p => p.Arguments, StringComparer.Ordinal)
            .Select(p => new XElement(Namespace + "program", new XAttribute("path", p.Path), new XAttribute("arguments", p.Arguments)))));
}
