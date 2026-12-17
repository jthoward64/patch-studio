// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.Tests.Support;

/// <summary>Runs shell scripts in the place of Windows programs.</summary>
public sealed class ShellHost(string folder) : IWindowsHost
{
    public bool Installed => true;

    public string LocalAppData => Path.Combine(folder, "local");

    public string Documents => Path.Combine(folder, "documents");

    public string PathOf(string path) => path;

    public void Prepare(HiddenDisplay display, CancellationToken cancel = default) =>
        ToolProcess.Run(display.On(new ToolCommand("/bin/mkdir", ["-p", LocalAppData], folder)), cancel: cancel);

    public ToolCommand Command(string program, IReadOnlyList<string> arguments) => new("/bin/sh", [program, .. arguments], folder);
}
