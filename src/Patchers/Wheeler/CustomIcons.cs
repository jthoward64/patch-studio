// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Wheeler;

/// <summary>The custom icons Wheeler loads, as <c>Texture::load_custom_icon_images</c> reads them.</summary>
/// <remarks>Only loose <c>.svg</c> files directly in the folder count; the extension and the prefixes compare with case.</remarks>
internal sealed class CustomIcons
{
    public const string Folder = "SKSE/Plugins/Wheeler/resources/icons_custom";

    private CustomIcons(IReadOnlyDictionary<FormKey, string> forms, IReadOnlyList<(string Keyword, string File)> keywords)
    {
        Forms = forms;
        Keywords = keywords;
    }

    /// <summary>Icons for one form each, from <c>FID_&lt;plugin&gt;_0x&lt;ID&gt;.svg</c>.</summary>
    public IReadOnlyDictionary<FormKey, string> Forms { get; }

    /// <summary>Icons for a keyword each, from <c>KWD_&lt;keyword&gt;.svg</c>, in the order Wheeler tries them.</summary>
    public IReadOnlyList<(string Keyword, string File)> Keywords { get; }

    public static CustomIcons Load(IModlistContext modlist)
    {
        var forms = new Dictionary<FormKey, string>();
        var keywords = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in modlist.FilesUnder(Folder))
        {
            var name = path[(Folder.Length + 1)..];
            if (name.Contains('/', StringComparison.Ordinal) || !name.EndsWith(".svg", StringComparison.Ordinal) || !modlist.IsLoose(path))
            {
                continue;
            }
            if (name.StartsWith("FID_", StringComparison.Ordinal))
            {
                if (Form(name, modlist) is { } form)
                {
                    forms[form] = name;
                }
            }
            else if (name.StartsWith("KWD_", StringComparison.Ordinal))
            {
                keywords[name[4..name.IndexOf(".svg", StringComparison.Ordinal)]] = name;
            }
        }
        return new CustomIcons(forms, [.. keywords.Select(k => (k.Key, k.Value))]);
    }

    // the plugin runs to the first "_0x" (or "_0X"), the form ID from there to ".svg"; LookupForm needs the plugin loaded
    private static FormKey? Form(string name, IModlistContext modlist)
    {
        var end = name.IndexOf("_0x", 4, StringComparison.Ordinal);
        end = end >= 0 ? end : name.IndexOf("_0X", 4, StringComparison.Ordinal);
        if (end < 0)
        {
            return null;
        }
        var digits = name[(end + 3)..name.IndexOf(".svg", StringComparison.Ordinal)];
        if (!ModKey.TryFromFileName(name[4..end], out var plugin) || !modlist.IsActive(plugin)
            || !uint.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id))
        {
            return null;
        }
        return new FormKey(plugin, id & 0xFFFFFF);
    }
}
