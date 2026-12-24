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

    // the most project folders kept
    private const int MaxProjects = 10;

    private readonly SettingsFile _file;

    private GuiSettings(SettingsFile file)
    {
        _file = file;
        var projects = file.Root?.Element(Namespace + "projects");
        ReopenLastProject = (bool?)projects?.Attribute("reopenLast") ?? DefaultReopenLastProject;
        LastProject = (string?)projects?.Attribute("last");
        UndoLimit = (int?)projects?.Attribute("undoLimit") ?? DefaultUndoLimit;
        Projects =
        [
            .. (projects?.Elements(Namespace + "project") ?? [])
                .Select(p => (Path: (string?)p.Attribute("path"), Modlist: Guid.TryParse((string?)p.Attribute("modlist"), out var id) ? id : (Guid?)null))
                .Where(p => p.Path is not null)
                .Select(p => (p.Path!, p.Modlist))
                .DistinctBy(p => p.Item1, StringComparer.Ordinal),
        ];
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
        ExcludedHelper = (string?)file.Root?.Element(Namespace + "defender")?.Attribute("excluded");
    }

    public static string DefaultPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PatchStudio", "gui.xml");

    /// <summary>Whether the app opens <see cref="LastProject"/> as it starts.</summary>
    public bool ReopenLastProject { get; set; }

    /// <summary>The project folder last opened or saved.</summary>
    public string? LastProject { get; set; }

    /// <summary>The project folders opened or saved, the latest first, each with the modlist it was last bound to here.</summary>
    public IReadOnlyList<(string Path, Guid? Modlist)> Projects { get; private set; }

    /// <summary>The modlist the project folder was last bound to here; null for none.</summary>
    public Guid? ModlistOf(string path) => Projects.FirstOrDefault(p => p.Path == path).Modlist;

    /// <summary>Puts the project folder first among the recent ones, bound to the modlist; null keeps the one it has.</summary>
    public void Bind(string path, Guid? modlist)
    {
        var kept = modlist ?? ModlistOf(path);
        Projects = [(path, kept), .. Projects.Where(p => p.Path != path).Take(MaxProjects - 1)];
    }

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

    /// <summary>The folder helper the user had PatchStudio exclude from Microsoft Defender's scans; null for none.</summary>
    public string? ExcludedHelper { get; set; }

    /// <summary>Its file, when that could not be read and so gave none of these; null otherwise.</summary>
    public UnreadSettings? Unread => _file.Unread;

    public static GuiSettings Load(string path) => new(SettingsFile.Load(path, Format));

    public void Save() =>
        _file.Save(new XElement(
            Namespace + "gui",
            Language is null ? null : new XAttribute("language", Language),
            new XElement(
                Namespace + "projects",
                new XAttribute("reopenLast", ReopenLastProject),
                LastProject is null ? null : new XAttribute("last", LastProject),
                UndoLimit == DefaultUndoLimit ? null : new XAttribute("undoLimit", UndoLimit),
                Projects.Select(p => new XElement(Namespace + "project", new XAttribute("path", p.Path), p.Modlist is { } id ? new XAttribute("modlist", id) : null))),
            new XElement(Namespace + "preview", new XAttribute("sex", PreviewSex == MaleFemaleGender.Female ? "female" : "male")),
            new XElement(Namespace + "outfit", new XAttribute("autoSync", AutoSync)),
            MainWindow is null
                ? null
                : new XElement(
                    Namespace + "window",
                    new XAttribute("width", MainWindow.Width),
                    new XAttribute("height", MainWindow.Height),
                    new XAttribute("maximized", MainWindow.Maximized)),
            RuleFolderHelpSeen ? new XElement(Namespace + "import", new XAttribute("folderHelpSeen", true)) : null,
            ExcludedHelper is null ? null : new XElement(Namespace + "defender", new XAttribute("excluded", ExcludedHelper))));
}
