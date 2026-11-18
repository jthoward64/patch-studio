// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;

namespace PatchStudio.Core;

/// <summary>Runs code over third-party input, which can fail in any way; failures are reported, not thrown.</summary>
internal static class Untrusted
{
    [SuppressMessage("Design", "CA1031", Justification = "Third-party files and code can throw anything; the caller reports the failure")]
    public static T? Try<T>(Func<T> read, out Exception? error)
        where T : class?
    {
        try
        {
            error = null;
            return read();
        }
        catch (Exception e)
        {
            error = e;
            return null;
        }
    }

    public static T? Try<T>(Func<T> read)
        where T : class? => Try(read, out _);

    /// <returns>The test's answer; false when it throws.</returns>
    [SuppressMessage("Design", "CA1031", Justification = "Third-party code can throw anything; a test that fails does not hold")]
    public static bool Holds<TA, TB>(Func<TA, TB, bool> test, TA a, TB b)
    {
        try
        {
            return test(a, b);
        }
        catch (Exception)
        {
            return false;
        }
    }
}
