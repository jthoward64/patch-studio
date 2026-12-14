// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
using PatchStudio.Contract;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Settings;

namespace PatchStudio.Settings;

/// <summary>The settings each type of Recipe run was last run with, kept in <c>runs.xml</c> for every project; each run's are written at once.</summary>
internal sealed class RunSettings
{
    private static readonly XNamespace Namespace = "urn:patchstudio:runs";

    private static readonly XmlFormat Format = new(
        Namespace + "runs",
        XmlSchemas.FromResource(typeof(RunSettings).Assembly, "PatchStudio.Settings.runs.xsd"));

    private readonly SettingsFile _file;
    private readonly Dictionary<string, IReadOnlyDictionary<string, object>> _types;

    private RunSettings(SettingsFile file)
    {
        _file = file;
        _types = (file.Root?.Elements(Namespace + "type") ?? []).ToDictionary(
            t => (string)t.Attribute("id")!,
            t => (IReadOnlyDictionary<string, object>)t.Elements().ToDictionary(
                v => (string)v.Attribute("id")!,
                v => v.Name == Namespace + "table"
                    ? (object)(IReadOnlyList<TableRow>)[.. v.Elements(Namespace + "row").Select(r => new TableRow([.. r.Elements(Namespace + "cell").Select(c => c.Value)]))]
                    : v.Value,
                StringComparer.Ordinal),
            StringComparer.Ordinal);
    }

    public static RunSettings Load(string path) => new(SettingsFile.Load(path, Format));

    /// <summary>What a type was last run with, by setting id: a table's rows, any other setting's value as text; none for a type never run.</summary>
    public IReadOnlyDictionary<string, object> Of(string type) => _types.GetValueOrDefault(type) ?? new Dictionary<string, object>();

    /// <summary>Keeps what a type was run with, in place of what it was run with before.</summary>
    /// <param name="type">The type's id.</param>
    /// <param name="values">The values picked, as <see cref="RecipeAsk.Settings"/> carries them.</param>
    public void Keep(string type, IReadOnlyDictionary<string, object> values)
    {
        _types[type] = values.ToDictionary(v => v.Key, v => v.Value is IReadOnlyList<TableRow> ? v.Value : Text(v.Value), StringComparer.Ordinal);
        _file.Save(new XElement(
            Namespace + "runs",
            _types.Select(t => new XElement(
                Namespace + "type",
                new XAttribute("id", t.Key),
                t.Value.Select(v => v.Value is IReadOnlyList<TableRow> rows
                    ? new XElement(Namespace + "table", new XAttribute("id", v.Key), rows.Select(r => new XElement(Namespace + "row", r.Cells.Select(c => new XElement(Namespace + "cell", c)))))
                    : new XElement(Namespace + "value", new XAttribute("id", v.Key), v.Value))))));
    }

    private static string Text(object value) => value switch
    {
        bool on => on ? "true" : "false",
        double number => number.ToString("R", CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };
}
