// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;

namespace PatchStudio.Tests.Logging;

/// <summary>Tests that swap the process's log or Avalonia's sink, run alone so no other test logs into them or puts them back early.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
[SuppressMessage("Maintainability", "CA1515", Justification = "xUnit1027 requires collection definitions to be public")]
public sealed class GlobalLog
{
    public const string Name = "Global log";
}
