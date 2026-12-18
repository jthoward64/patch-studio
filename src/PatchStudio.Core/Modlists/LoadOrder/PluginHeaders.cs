// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Headers;
using Mutagen.Bethesda.Plugins.Masters;
using Mutagen.Bethesda.Plugins.Records.Internals;
using PatchStudio.Contract;

namespace PatchStudio.Core.Modlists.LoadOrder;

internal static class PluginHeaders
{
    /// <returns>What the plugin's header says, or null when it cannot be read.</returns>
    public static PluginHeader? Read(ModKey key, DataFile file, GameRelease release) =>
        Untrusted.Try(() =>
        {
            var frame = ModHeaderFrame.FromPath(new ModPath(key, file.FullPath), release);
            var version = frame.Where(s => s.RecordType == RecordTypes.HEDR).Select(s => BinaryPrimitives.ReadSingleLittleEndian(s.Content.Span[..4])).FirstOrDefault();
            short? form = frame.Meta.MajorConstants.FormVersionLocationOffset is { } at ? BinaryPrimitives.ReadInt16LittleEndian(frame.HeaderAndContentData.Span[at..]) : null;
            return new PluginHeader(
                [.. MasterReferenceCollection.FromModHeader(key, frame).Masters.Select(m => m.Master)], key.Type == ModType.Light || frame.MasterStyle == MasterStyle.Small, version, form);
        });
}
