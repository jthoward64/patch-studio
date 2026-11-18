// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Settings;

namespace PatchStudio.Settings;

/// <summary>The user's settings for the app's windows that leave what PatchStudio builds alone, kept in <c>gui.xml</c>.</summary>
internal sealed class GuiSettings
{
    private static readonly XNamespace Namespace = "urn:patchstudio:gui";

    private static readonly XmlFormat Format = new(
        Namespace + "gui",
        XmlSchemas.FromResource(typeof(GuiSettings).Assembly, "PatchStudio.Settings.gui.xsd"),
        []);

    private readonly SettingsFile _file;

    private GuiSettings(SettingsFile file)
    {
        _file = file;
        var projects = file.Root?.Element(Namespace + "projects");
        ReopenLastProject = (bool?)projects?.Attribute("reopenLast") ?? true;
        LastProject = (string?)projects?.Attribute("last");
    }

    public static string DefaultPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PatchStudio", "gui.xml");

    /// <summary>Whether the app opens <see cref="LastProject"/> as it starts.</summary>
    public bool ReopenLastProject { get; set; }

    /// <summary>The project file last opened or saved.</summary>
    public string? LastProject { get; set; }

    public static GuiSettings Load(string path) => new(SettingsFile.Load(path, Format));

    public void Save() =>
        _file.Save(new XElement(
            Namespace + "gui",
            new XElement(
                Namespace + "projects",
                new XAttribute("reopenLast", ReopenLastProject),
                LastProject is null ? null : new XAttribute("last", LastProject))));
}
