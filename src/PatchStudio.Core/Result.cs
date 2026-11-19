// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using PatchStudio.Contract;

namespace PatchStudio.Core;

/// <summary>A value, or the problem that kept it from being made.</summary>
public sealed record Result<T>
{
    private readonly T? _value;

    internal Result(T? value, Problem? problem) => (_value, Problem) = (value, problem);

    /// <summary>Why there is no value; null when there is one.</summary>
    public Problem? Problem { get; }

    [SuppressMessage("Usage", "CA2225", Justification = "Result.Err is the named alternative")]
    public static implicit operator Result<T>(Problem problem) => new(default, problem);

    public bool TryGet([MaybeNullWhen(false)] out T value, [NotNullWhen(false)] out Problem? problem)
    {
        (value, problem) = (_value, Problem);
        return problem is null;
    }

    /// <returns>The value; throws a <see cref="ProblemException"/> carrying the problem when there is none.</returns>
    public T Unwrap() => Problem is null ? _value! : throw new ProblemException(Problem);

    public Result<TOut> Map<TOut>(Func<T, TOut> map) => Problem is null ? Result.Ok(map(_value!)) : Problem;

    public Result<TOut> Then<TOut>(Func<T, Result<TOut>> next) => Problem is null ? next(_value!) : Problem;
}

public static class Result
{
    public static Result<T> Ok<T>(T value) => new(value, null);

    public static Result<T> Err<T>(Problem problem) => new(default, problem);
}
