// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Settings;

namespace PatchStudio.Settings;

/// <summary>The user's settings for the app's windows that leave what PatchStudio builds alone, kept in <c>gui.xml</c>.</summary>
internal sealed class GuiSettings
{
    private static readonly XNamespace Namespace = "urn:patchstudio:gui";

    private static readonly XmlFormat Format = new(
        Namespace + "gui",
        XmlSchemas.FromResource(typeof(GuiSettings).Assembly, "PatchStudio.Settings.gui.xsd"));

    public const bool DefaultReopenLastProject = true;

    public const MaleFemaleGender DefaultPreviewSex = MaleFemaleGender.Male;

    public const bool DefaultAutoSync = true;

    public const int DefaultUndoLimit = 100;

    private readonly SettingsFile _file;

    private GuiSettings(SettingsFile file)
    {
        _file = file;
        var projects = file.Root?.Element(Namespace + "projects");
        ReopenLastProject = (bool?)projects?.Attribute("reopenLast") ?? DefaultReopenLastProject;
        LastProject = (string?)projects?.Attribute("last");
        UndoLimit = (int?)projects?.Attribute("undoLimit") ?? DefaultUndoLimit;
        Language = (string?)file.Root?.Attribute("language");
        PreviewSex = (string?)file.Root?.Element(Namespace + "preview")?.Attribute("sex") switch
        {
            "female" => MaleFemaleGender.Female,
            "male" => MaleFemaleGender.Male,
            _ => DefaultPreviewSex,
        };
        AutoSync = (bool?)file.Root?.Element(Namespace + "outfit")?.Attribute("autoSync") ?? DefaultAutoSync;
        MainWindow = file.Root?.Element(Namespace + "window") is { } window
            ? new WindowSize((double)window.Attribute("width")!, (double)window.Attribute("height")!, (bool)window.Attribute("maximized")!)
            : null;
        RuleFolderHelpSeen = (bool?)file.Root?.Element(Namespace + "import")?.Attribute("folderHelpSeen") ?? false;
    }

    public static string DefaultPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PatchStudio", "gui.xml");

    /// <summary>Whether the app opens <see cref="LastProject"/> as it starts.</summary>
    public bool ReopenLastProject { get; set; }

    /// <summary>The project folder last opened or saved.</summary>
    public string? LastProject { get; set; }

    /// <summary>The most steps a project keeps for undo, for projects opened from then on.</summary>
    public int UndoLimit { get; set; }

    /// <summary>The culture the app words its text in, or <see langword="null"/> to follow the system's.</summary>
    public string? Language { get; set; }

    /// <summary>Whose model the 3D preview shows first when a record has one for each.</summary>
    public MaleFemaleGender PreviewSex { get; set; }

    /// <summary>Whether the Outfit view's Sync turns itself on where women's and men's keywords match.</summary>
    public bool AutoSync { get; set; }

    /// <summary>The main window's size as the user last left it, for when the compositor does not restore it.</summary>
    public WindowSize? MainWindow { get; set; }

    /// <summary>Whether the user has gone past the help on what folder to pick for Rules From a Folder.</summary>
    public bool RuleFolderHelpSeen { get; set; }

    public static GuiSettings Load(string path) => new(SettingsFile.Load(path, Format));

    public void Save() =>
        _file.Save(new XElement(
            Namespace + "gui",
            Language is null ? null : new XAttribute("language", Language),
            new XElement(
                Namespace + "projects",
                new XAttribute("reopenLast", ReopenLastProject),
                LastProject is null ? null : new XAttribute("last", LastProject),
                UndoLimit == DefaultUndoLimit ? null : new XAttribute("undoLimit", UndoLimit)),
            new XElement(Namespace + "preview", new XAttribute("sex", PreviewSex == MaleFemaleGender.Female ? "female" : "male")),
            new XElement(Namespace + "outfit", new XAttribute("autoSync", AutoSync)),
            MainWindow is null
                ? null
                : new XElement(
                    Namespace + "window",
                    new XAttribute("width", MainWindow.Width),
                    new XAttribute("height", MainWindow.Height),
                    new XAttribute("maximized", MainWindow.Maximized)),
            RuleFolderHelpSeen ? new XElement(Namespace + "import", new XAttribute("folderHelpSeen", true)) : null));
}
