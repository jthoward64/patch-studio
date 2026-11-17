// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace PatchStudio.Patchers.Fis;

/// <summary>FallUI's named colours as RGB, merged across tag configuration files in load order.</summary>
internal sealed partial class FisColors
{
    private readonly Dictionary<string, int> _colors = [with(StringComparer.Ordinal)];

    public int? Get(string name) => _colors.TryGetValue(name, out var rgb) ? rgb : null;

    /// <summary>Merges a <c>&lt;TagConfiguration&gt;</c> file's colours; an alias takes the colour its target has now.</summary>
    public void Read(XElement configuration)
    {
        foreach (var color in configuration.Elements("colors").Elements("color"))
        {
            var name = (string?)color.Attribute("name") ?? "";
            if ((string?)color.Attribute("hex") is { Length: > 0 } hex)
            {
                if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
                {
                    _colors[name] = value;
                }
            }
            else if ((string?)color.Attribute("alias") is { Length: > 0 } alias)
            {
                if (_colors.TryGetValue(alias, out var target))
                {
                    _colors[name] = target;
                }
                else
                {
                    _colors.Remove(name);
                }
            }
            else
            {
                _colors[name] = Rgb((string?)color.Attribute("rgb") ?? "");
            }
        }
    }

    // white when the value does not parse
    private static int Rgb(string csv) => Csv().Match(csv) is { Success: true } m
        ? (Channel(m.Groups[1].Value) << 16) | (Channel(m.Groups[2].Value) << 8) | Channel(m.Groups[3].Value)
        : 0xFFFFFF;

    private static int Channel(string digits) => int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var v) ? Math.Clamp(v, 0, 255) : 255;

    [GeneratedRegex(@"(\d+),\s*(\d+),\s*(\d+)")]
    private static partial Regex Csv();
}
