// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>What an xVASynth layer makes voice files for, in its file.</summary>
internal static class VoiceChoicesXml
{
    public const string Element = "xVaSynth";

    public static XElement ToXml(VoiceChoices choices) => new(
        Name(Element),
        new XAttribute("player", choices.Player),
        new XAttribute("pace", choices.Pace),
        choices.Plugins.Order(StringComparer.OrdinalIgnoreCase).Select(p => new XElement(Name("plugin"), new XAttribute("name", p))),
        choices.Voices.OrderBy(v => v.Key, StringComparer.OrdinalIgnoreCase).Select(v => new XElement(Name("voice"), new XAttribute("type", v.Key), new XAttribute("model", v.Value))),
        new XElement(
            Name("shared"), new XAttribute("made", choices.Shared), new XAttribute("over", choices.Many),
            choices.SharedFemale is { } female ? new XAttribute("female", female) : null, choices.SharedMale is { } male ? new XAttribute("male", male) : null));

    public static VoiceChoices FromXml(XElement element)
    {
        var shared = element.Element(Name("shared"));
        var none = VoiceChoices.None;
        return new()
        {
            Plugins = element.Elements(Name("plugin")).Select(p => (string?)p.Attribute("name")).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase),
            Voices = element.Elements(Name("voice")).Select(v => (Type: (string?)v.Attribute("type"), Model: (string?)v.Attribute("model"))).Where(v => v is { Type: not null, Model: not null })
                .DistinctBy(v => v.Type, StringComparer.OrdinalIgnoreCase).ToDictionary(v => v.Type!, v => v.Model!),
            Shared = Enum.TryParse<SharedLines>((string?)shared?.Attribute("made"), out var made) ? made : none.Shared,
            Many = (int?)shared?.Attribute("over") ?? none.Many,
            SharedFemale = (string?)shared?.Attribute("female"),
            SharedMale = (string?)shared?.Attribute("male"),
            Player = Enum.TryParse<PlayerLines>((string?)element.Attribute("player"), out var player) ? player : none.Player,
            Pace = Math.Clamp((double?)element.Attribute("pace") ?? none.Pace, VoiceChoices.Slowest, VoiceChoices.Fastest),
        };
    }
}
