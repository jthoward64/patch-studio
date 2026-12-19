// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class NpcFaceChoicesXml
{
    public const string Element = "npcAppearance";

    public static XElement ToXml(NpcFaceChoices choices) => new(
        Name(Element),
        choices.Chosen.OrderBy(c => c.Key.ToString(), StringComparer.Ordinal).Select(c => new XElement(
            Name("npc"),
            new XAttribute("record", c.Key.ToString()),
            new XAttribute("plugin", c.Value.Plugin.FileName.String),
            c.Value.FaceGenMod is { } faceGen ? new XAttribute("faceGen", faceGen) : null,
            c.Value.Donor is { } donor ? new XAttribute("donor", donor.ToString()) : null,
            c.Value.TakesRace is { } race ? new XAttribute("takesRace", race) : null)),
        choices.Mods.Where(m => m.Value != FaceModSettings.Default).OrderBy(m => m.Key, StringComparer.OrdinalIgnoreCase).Select(m => new XElement(
            Name("mod"),
            new XAttribute("name", m.Key),
            m.Value.KeepAsMaster ? new XAttribute("keepAsMaster", true) : null,
            Fields("add", m.Value.Added),
            Fields("remove", m.Value.Removed))));

    /// <returns>The choices; any the schema would not take are left out.</returns>
    public static NpcFaceChoices FromXml(XElement element) => new()
    {
        Chosen = element.Elements(Name("npc"))
            .Select(n => FormKey.TryFactory((string?)n.Attribute("record"), out var npc) && ModKey.TryFromFileName((string?)n.Attribute("plugin"), out var plugin)
                ? (Npc: npc, Choice: new NpcFaceChoice(plugin, (string?)n.Attribute("faceGen"))
                {
                    Donor = FormKey.TryFactory((string?)n.Attribute("donor"), out var donor) ? donor : null,
                    TakesRace = (bool?)n.Attribute("takesRace"),
                })
                : ((FormKey Npc, NpcFaceChoice Choice)?)null)
            .OfType<(FormKey Npc, NpcFaceChoice Choice)>()
            .DistinctBy(c => c.Npc)
            .ToDictionary(c => c.Npc, c => c.Choice),
        Mods = element.Elements(Name("mod")).Where(m => m.Attribute("name") is not null).DistinctBy(m => (string)m.Attribute("name")!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                m => (string)m.Attribute("name")!,
                m => new FaceModSettings { KeepAsMaster = (bool?)m.Attribute("keepAsMaster") ?? false, Added = Fields(m, "add"), Removed = Fields(m, "remove") },
                StringComparer.OrdinalIgnoreCase),
    };

    private static IEnumerable<XElement> Fields(string element, IReadOnlySet<string> fields) =>
        fields.Order(StringComparer.Ordinal).Select(f => new XElement(Name(element), new XAttribute("field", f)));

    private static HashSet<string> Fields(XElement mod, string element) =>
        mod.Elements(Name(element)).Select(f => (string?)f.Attribute("field")).OfType<string>().ToHashSet(StringComparer.Ordinal);
}
