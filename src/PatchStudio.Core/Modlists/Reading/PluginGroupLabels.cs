// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Headers;
using Mutagen.Bethesda.Plugins.Meta;

namespace PatchStudio.Core.Modlists.Reading;

/// <summary>The labels of a plugin's top-level groups, read from their headers alone.</summary>
internal static class PluginGroupLabels
{
    /// <returns>Null when the file is not laid out as a plugin of the game: a header cut short, a top-level record that is not a group, or a group running past the end.</returns>
    public static IReadOnlySet<RecordType>? Read(Stream stream, GameConstants constants)
    {
        var buffer = new byte[Math.Max(constants.ModHeaderLength, constants.GroupConstants.HeaderLength)];
        if (!Fill(stream, buffer.AsSpan(0, constants.ModHeaderLength)))
        {
            return null;
        }
        var mod = new ModHeader(constants, buffer);
        var labels = new HashSet<RecordType>();
        var length = stream.Length;
        for (var position = mod.TotalLength; position < length;)
        {
            stream.Position = position;
            if (!Fill(stream, buffer.AsSpan(0, constants.GroupConstants.HeaderLength)))
            {
                return null;
            }
            var group = new GroupHeader(constants, buffer);
            if (!group.IsGroup || !group.IsTopLevel || group.TotalLength < group.HeaderLength || position + group.TotalLength > length)
            {
                return null;
            }
            labels.Add(group.ContainedRecordType);
            position += group.TotalLength;
        }
        return labels;
    }

    private static bool Fill(Stream stream, Span<byte> into) => stream.ReadAtLeast(into, into.Length, throwOnEndOfStream: false) == into.Length;
}
