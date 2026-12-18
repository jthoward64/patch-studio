// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.DynDolod;

/// <summary>What TexGen made for a layer, kept in the project with what it was made from, to use again while none of that changes.</summary>
/// <param name="layer">The layer's own folder.</param>
internal sealed class LodTextures(string layer)
{
    private const string Presets = "Presets";

    // the records TexGen could read
    private static readonly HashSet<string> Types = new(LodSources.Detail.Types, StringComparer.Ordinal) { "Flora", "TextureSet" };

    private readonly string _folder = Path.Combine(layer, "texgen");

    private string Files => Path.Combine(_folder, "files");

    // written last, so a copy cut short is not taken
    private string Record => Path.Combine(_folder, "made-from.xml");

    /// <summary>What TexGen made earlier for the layer.</summary>
    /// <param name="Files">The files it read or looked for.</param>
    /// <param name="Folders">The folders it listed.</param>
    /// <param name="Messages">Its errors and warnings then.</param>
    /// <param name="Ran">When it ran.</param>
    public sealed record Kept(IReadOnlyCollection<string> Files, IReadOnlyCollection<string> Folders, IReadOnlyList<string> Messages, DateTimeOffset Ran);

    /// <summary>What a run of TexGen is made from but for the files it reads: its preset and the INI files it is given, DynDOLOD's own files, the
    /// load order and the Edits below on records it could read.</summary>
    /// <param name="session">The project.</param>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="data">The modlist it is shown.</param>
    /// <param name="program">DynDOLOD.</param>
    /// <param name="given">The files it is given as written for the run, such as its preset.</param>
    public static string Print(ProjectSession session, string layer, GameData data, LodProgram program, IEnumerable<string> given)
    {
        var parts = program.Files().Where(f => !f.Split(Path.DirectorySeparatorChar).Contains(Presets, StringComparer.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal).Select(f => (Path: f, Info: new FileInfo(Path.Combine(program.Folder, f)))).Select(f => $"{f.Path}|{f.Info.Length}|{f.Info.LastWriteTimeUtc.Ticks}");
        var written = given.Order(StringComparer.Ordinal).Select(f => $"{Path.GetFileName(f)}|{Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(f)))}");
        string[] records = [InputFingerprints.PluginsNow(data), session.EditsBelow(layer, Types)];
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', records.Concat(written).Concat(parts)))));
    }

    /// <summary>What TexGen made earlier, while it was made from what a run now would be.</summary>
    /// <param name="session">The project.</param>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="print">What a run now is made from, as <see cref="Print"/> gives it.</param>
    /// <returns>Null when nothing is kept or something changed.</returns>
    public Kept? Fitting(ProjectSession session, string layer, string print)
    {
        if (!File.Exists(Record) || !Directory.Exists(Files))
        {
            return null;
        }
        var kept = XElement.Load(Record);
        if ((string?)kept.Attribute("print") != print || kept.Elements().FirstOrDefault(e => e.Name.LocalName == "inputs") is not { } read)
        {
            return null;
        }
        var then = RunInputsXml.FromXml(read);
        var now = session.FileInputsBelow([.. then.Files.Keys], [.. then.Listings.Keys], layer);
        return now.SameAs(then)
            ? new([.. then.Files.Keys], [.. then.Listings.Keys], [.. kept.Elements("message").Select(m => m.Value)],
                DateTimeOffset.Parse((string)kept.Attribute("ran")!, CultureInfo.InvariantCulture))
            : null;
    }

    /// <summary>Keeps what TexGen just made, in place of what was kept.</summary>
    /// <param name="made">The folder it made it in.</param>
    /// <param name="print">What it was made from, as <see cref="Print"/> gives it.</param>
    /// <param name="read">What it read.</param>
    /// <param name="messages">Its errors and warnings.</param>
    public void Keep(string made, string print, RunInputs read, IReadOnlyList<string> messages)
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
        Copy(made, Files);
        new XElement(
            "texgen",
            new XAttribute("print", print),
            new XAttribute("ran", DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture)),
            messages.Select(m => new XElement("message", m)),
            RunInputsXml.ToXml(read)).Save(Record);
    }

    /// <summary>Puts what is kept where TexGen would have made it.</summary>
    public void CopyTo(string made) => Copy(Files, made);

    private static void Copy(string from, string into)
    {
        foreach (var file in Directory.Exists(from) ? Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories) : [])
        {
            var copy = Path.Combine(into, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy, overwrite: true);
        }
        Directory.CreateDirectory(into);
    }
}
