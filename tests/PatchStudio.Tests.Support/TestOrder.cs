// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Tests.Support;

public static class TestOrder
{
    /// <summary>The plugin's section, then every framework's by writer ID, as with no patchers open.</summary>
    public static LayerOrder Plain { get; } = new([]);
}
