// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using PatchStudio.Core.Logging;

namespace PatchStudio.Core.Documents;

/// <summary>A versioned XML file format: its root element and its schema.</summary>
/// <param name="root">The root element's name.</param>
/// <param name="schema">The schema files of the current version must satisfy.</param>
public sealed class XmlFormat(XName root, XmlSchemaSet schema)
{
    public const int CurrentVersion = 0;

    private const string VersionAttribute = "version";

    /// <returns>The root as written; a problem when the file is not this format or, unless a newer version wrote it, fails its schema.</returns>
    public Result<LoadedXml> Load(string path)
    {
        var loaded = Read(path);
        var log = Log.For("Files");
        if (!loaded.TryGet(out var xml, out var problem))
        {
            log.DocumentUnreadable(path, problem);
        }
        else if (xml.FromNewerVersion)
        {
            log.DocumentFromNewer(path);
        }
        else
        {
            log.DocumentRead(path);
        }
        return loaded;
    }

    private Result<LoadedXml> Read(string path)
    {
        XDocument document;
        try
        {
            document = XDocument.Load(path, LoadOptions.SetLineInfo);
        }
        catch (XmlException e)
        {
            return new NotWellFormed(path, e.Message);
        }
        var element = document.Root!;
        if (element.Name != root)
        {
            return new WrongRoot(path, root.LocalName, element.Name.LocalName);
        }
        if (VersionOf(element) is not { } version)
        {
            return new NoVersion(path);
        }
        if (version > CurrentVersion)
        {
            XmlEscapes.UnescapeAll(element);
            return Result.Ok(new LoadedXml(element, FromNewerVersion: true));
        }
        FailsSchema? invalid = null;
        document.Validate(schema, (_, e) =>
        {
            if (e.Severity == XmlSeverityType.Error)
            {
                invalid ??= new FailsSchema(path, e.Exception.LineNumber, e.Exception.LinePosition, e.Message);
            }
        });
        if (invalid is not null)
        {
            return invalid;
        }
        XmlEscapes.UnescapeAll(element);
        return Result.Ok(new LoadedXml(element, FromNewerVersion: false));
    }

    /// <summary>Whether the file on disk was written by a newer version, so saving over it is refused.</summary>
    public static bool FromNewer(string path) => File.Exists(path) && VersionOnDisk(path) > CurrentVersion;

    /// <exception cref="ProblemException">With <see cref="WrittenByNewer"/>: the file on disk was written by a newer version.</exception>
    public static void Save(string path, XElement content)
    {
        if (FromNewer(path))
        {
            throw new ProblemException(new WrittenByNewer(path));
        }
        Write(path, Bytes(content));
    }

    /// <summary>The file's bytes as <see cref="Save"/> writes them.</summary>
    internal static byte[] Bytes(XElement content)
    {
        content.SetAttributeValue(VersionAttribute, CurrentVersion);
        XmlEscapes.EscapeAll(content);
        using var bytes = new MemoryStream();
        new XDocument(content).Save(bytes);
        return bytes.ToArray();
    }

    /// <summary>Writes bytes <see cref="Bytes"/> gave, whatever version wrote the file on disk.</summary>
    internal static void Write(string path, byte[] bytes)
    {
        AtomicFile.Write(path, stream => stream.Write(bytes));
        Log.For("Files").DocumentWritten(path);
    }

    private static int? VersionOf(XElement element) =>
        int.TryParse((string?)element.Attribute(VersionAttribute), NumberStyles.Integer, CultureInfo.InvariantCulture, out var version) && version >= 0 ? version : null;

    private static int? VersionOnDisk(string path)
    {
        using var reader = XmlReader.Create(path);
        try
        {
            reader.MoveToContent();
        }
        catch (XmlException)
        {
            return null;
        }
        return int.TryParse(reader.GetAttribute(VersionAttribute), NumberStyles.Integer, CultureInfo.InvariantCulture, out var version) ? version : null;
    }
}
