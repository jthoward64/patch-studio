// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Export;

namespace PatchStudio.Resources;

internal static class WriterText
{
    /// <returns>The name of one of PatchStudio's own writers, or what a patcher calls its writer.</returns>
    public static string Name(WriterInfo writer) => writer.Id switch
    {
        EspWriter.Id => Strings.WriterPlugin,
        SpriggitWriter.Id => Strings.WriterSpriggit,
        _ => writer.DisplayName,
    };
}
