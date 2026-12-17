// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Support;

/// <summary>The fixture patchers' sources, as a git checkout would have them.</summary>
public static class FixturePatchers
{
    public static string Folder(string name)
    {
        var at = new DirectoryInfo(AppContext.BaseDirectory);
        while (at is not null && !Directory.Exists(Path.Combine(at.FullName, "tests", "fixtures", name)))
        {
            at = at.Parent;
        }
        return Path.Combine((at ?? throw new DirectoryNotFoundException(name)).FullName, "tests", "fixtures", name);
    }
}
