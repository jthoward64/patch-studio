// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>Reads the presets of a preset file.</summary>
internal static class PresetReader
{
    /// <param name="file">The file's path under <c>SliderPresets</c>.</param>
    /// <param name="root">What it holds.</param>
    public static IEnumerable<Preset> Read(string file, XElement root) =>
        root.Elements("Preset").Where(p => p.Attribute("name") is not null)
            // the first of a name is the one BodySlide keeps
            .DistinctBy(p => (string)p.Attribute("name")!, StringComparer.Ordinal)
            .Select(p => new Preset(new PresetId(file, (string)p.Attribute("name")!), [.. p.Elements("Group").Select(g => (string?)g.Attribute("name")).OfType<string>()], Sliders(p)));

    /// <returns>The preset under another name, as <see cref="Read"/> takes it.</returns>
    public static XElement Write(string name, Preset preset) => new(
        "Preset", new XAttribute("name", name), new XAttribute("set", name),
        preset.Sliders.SelectMany(s => new[] { (s.Key, Size: "small", Value: s.Value.Small), (s.Key, Size: "big", Value: s.Value.Big) })
            .Where(s => s.Value is not null)
            .Select(s => new XElement("SetSlider", new XAttribute("name", s.Key), new XAttribute("size", s.Size), new XAttribute("value", s.Value!.Value))));

    private static Dictionary<string, SliderValue> Sliders(XElement preset)
    {
        var sliders = new Dictionary<string, SliderValue>(StringComparer.Ordinal);
        foreach (var slider in preset.Elements("SetSlider"))
        {
            if ((string?)slider.Attribute("name") is { } name && (string?)slider.Attribute("size") is "small" or "big" or "both")
            {
                var (size, value, before) = ((string?)slider.Attribute("size"), slider.Number("value"), sliders.GetValueOrDefault(name));
                sliders[name] = new(size == "big" ? before.Small : value, size == "small" ? before.Big : value);
            }
        }
        return sliders;
    }
}
