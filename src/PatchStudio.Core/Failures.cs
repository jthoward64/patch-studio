// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using PatchStudio.Contract;

namespace PatchStudio.Core;

/// <summary>A failure in the words of the code that threw it: the system, a library or a patcher.</summary>
/// <param name="Message">The exception's message.</param>
public sealed record Failed(string Message) : Problem;

/// <summary>Carries a problem out of code that can only throw, such as an interface Core implements for a library.</summary>
public sealed class ProblemException : Exception
{
    public ProblemException(Problem problem)
        : base(problem.ToString()) => Problem = problem;

    public ProblemException(Problem problem, Exception innerException)
        : base(problem.ToString(), innerException) => Problem = problem;

    public ProblemException()
        : this(new Failed(""))
    {
    }

    public ProblemException(string message)
        : this(new Failed(message))
    {
    }

    public ProblemException(string message, Exception innerException)
        : base(message, innerException) => Problem = new Failed(message);

    public Problem Problem { get; }
}

public static class Failures
{
    /// <returns>The problem a <see cref="ProblemException"/> carries, or the exception's own message.</returns>
    public static Problem Of(Exception error) => error switch
    {
        ProblemException carried => carried.Problem,
        TargetInvocationException { InnerException: { } inner } => Of(inner),
        _ => new Failed(error.Message),
    };
}
