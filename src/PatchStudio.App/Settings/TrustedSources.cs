// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Settings;

namespace PatchStudio.Settings;

/// <summary>Where the user let code be built from on this computer, kept in <c>sources.xml</c> and never in a project.</summary>
internal sealed class TrustedSources
{
    private static readonly XNamespace Namespace = "urn:patchstudio:sources";

    private static readonly XmlFormat Format = new(
        Namespace + "sources",
        XmlSchemas.FromResource(typeof(TrustedSources).Assembly, "PatchStudio.Settings.sources.xsd"));

    private readonly SettingsFile? _file;
    private readonly HashSet<string> _sources = [with(StringComparer.Ordinal)];

    /// <summary>None, and what is trusted is forgotten with the app.</summary>
    public TrustedSources()
    {
    }

    private TrustedSources(SettingsFile file)
    {
        _file = file;
        _sources.UnionWith(file.Root?.Elements(Namespace + "source").Select(s => s.Value) ?? []);
    }

    public static TrustedSources Load(string path) => new(SettingsFile.Load(path, Format));

    /// <summary>Whether the user let code be built from it.</summary>
    /// <param name="source">A repository or a folder, as it was kept.</param>
    public bool Has(string source) => _sources.Contains(source);

    /// <summary>Keeps that the user let code be built from it; written at once.</summary>
    /// <param name="source">A repository or a folder.</param>
    public void Keep(string source)
    {
        if (_sources.Add(source))
        {
            _file?.Save(new XElement(Namespace + "sources", _sources.Order(StringComparer.Ordinal).Select(s => new XElement(Namespace + "source", s))));
        }
    }
}
