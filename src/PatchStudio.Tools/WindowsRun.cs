// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>A Windows program to run to its end.</summary>
/// <param name="Program">Its path.</param>
/// <param name="Folder">The folder it runs in, which it sees; programs run at once may both write into theirs.</param>
/// <param name="Arguments">Its arguments, the paths among them as <see cref="IWindowsHost.PathOf"/> gives them.</param>
public sealed record WindowsRun(string Program, string Folder, IReadOnlyList<string> Arguments);
