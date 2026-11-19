// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using PatchStudio.Core.Logging;

namespace PatchStudio.Core.Tests.Logging;

/// <summary>Tests that swap <see cref="Log.Factory"/>, run alone so no other test logs into it.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
[SuppressMessage("Maintainability", "CA1515", Justification = "xUnit1027 requires collection definitions to be public")]
public sealed class GlobalLog
{
    public const string Name = "Global log";

    /// <summary>The action's result and what Core logs at any level while it runs.</summary>
    public static (T Result, string Logged) Capture<T>(Func<T> action)
    {
        using var output = new StringWriter();
        var previous = Log.Factory;
        using var factory = LoggerFactory.Create(b => b.SetMinimumLevel(LogLevel.Trace).AddProvider(new TextWriterLoggerProvider(output)));
        Log.Factory = factory;
        try
        {
            return (action(), output.ToString());
        }
        finally
        {
            Log.Factory = previous;
        }
    }
}
