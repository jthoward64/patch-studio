// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels;

internal static class CommandRuns
{
    /// <summary>Runs the command without waiting for it; a failure reaches its <c>ThrownExceptions</c> alone.</summary>
    /// <remarks>A failure also ends what <c>Execute</c> returns in error, which a subscriber without an error handler throws back into the command.</remarks>
    public static void Run<TParam, TResult>(this ReactiveCommand<TParam, TResult> command, TParam parameter) =>
        command.Execute(parameter).Subscribe(_ => { }, _ => { });

    /// <inheritdoc cref="Run{TParam, TResult}(ReactiveCommand{TParam, TResult}, TParam)"/>
    public static void Run<TResult>(this ReactiveCommand<Unit, TResult> command) => command.Run(Unit.Default);
}
