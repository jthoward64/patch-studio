// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace PatchStudio.Core.Logging;

/// <summary>Where PatchStudio's loggers come from; silent until the app sets <see cref="Factory"/>.</summary>
public static class Log
{
    public static ILoggerFactory Factory { get; set; } = NullLoggerFactory.Instance;

    public static ILogger For(string category) => Factory.CreateLogger(category);

    public static ILogger For<T>() => Factory.CreateLogger<T>();
}
