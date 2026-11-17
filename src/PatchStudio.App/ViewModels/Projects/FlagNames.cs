// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

internal static class FlagNames
{
    public static string Of(FlagKind flag) => flag switch
    {
        FlagKind.Suspect => Strings.FlagSuspect,
        FlagKind.Important => Strings.FlagImportant,
        FlagKind.Done => Strings.FlagDone,
        FlagKind.Flagged => Strings.FlagFlagged,
        _ => Strings.FlagNone,
    };
}
