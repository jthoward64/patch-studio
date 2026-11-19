// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Aaf;

/// <summary>The keywords whose armors AAF's protected equipment files keep on through a scene, and the file naming each first.</summary>
/// <remarks>
/// AAF's own files are the loose <c>.xml</c> directly in <c>AAF</c>, which NAFicator converts for the NAF Bridge; the Bridge also reads
/// <c>NAF</c> at any depth (NAFicate.cpp:75-104, Global.h:351-360). Each <c>protectKeyword</c>'s <c>form</c> is read by its last six hex
/// digits and its <c>source</c> in any case (IdentifiableObject.h:28-52, ParsedObject.cpp:436-465); NAF keeps on an armor carrying one
/// (OrderedActionQueue.h:131-147).
/// </remarks>
internal static class ProtectedKeywords
{
    private const string Element = "protectKeyword";

    public static IReadOnlyDictionary<FormKey, string> Read(IModlistContext modlist)
    {
        var files = FolderWalk.BreadthFirst(modlist, "AAF").Where(p => p.Count(c => c == '/') == 1)
            .Concat(FolderWalk.BreadthFirst(modlist, "NAF"))
            .Where(p => p.EndsWith(".xml", StringComparison.Ordinal) && modlist.IsLoose(p));
        var keywords = new Dictionary<FormKey, string>();
        foreach (var file in files)
        {
            foreach (var keyword in Listed(modlist, file).Where(k => modlist.KeywordEditorId(k) is not null))
            {
                keywords.TryAdd(keyword, file);
            }
        }
        return keywords;
    }

    // the files are fragments as often as documents; one that does not parse gives nothing
    private static List<FormKey> Listed(IModlistContext modlist, string file)
    {
        using var stream = modlist.OpenFile(file)!;
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { ConformanceLevel = ConformanceLevel.Fragment, DtdProcessing = DtdProcessing.Ignore });
        var listed = new List<FormKey>();
        try
        {
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Element && reader.LocalName == Element
                    && Form(reader.GetAttribute("form"), reader.GetAttribute("source"), modlist) is { } form)
                {
                    listed.Add(form);
                }
            }
        }
        catch (XmlException)
        {
            return [];
        }
        return listed;
    }

    private static FormKey? Form(string? form, string? source, IModlistContext modlist)
    {
        if (string.IsNullOrEmpty(form) || string.IsNullOrEmpty(source))
        {
            return null;
        }
        var digits = (form.Length > 6 ? form[^6..] : form).TrimStart('0');
        digits = digits is ['x', ..] ? digits[1..] : digits;
        return CNumbers.Stoul(digits, 16) is { Value: { } id } ? FormRefs.Local(source, (uint)id, modlist) : null;
    }
}
