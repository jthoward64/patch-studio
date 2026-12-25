// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Tools;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Runs a tool whose program the user has, asking for it when it is not found.</summary>
/// <typeparam name="TSettings">What such a layer sets.</typeparam>
/// <typeparam name="TSetup">What it runs with.</typeparam>
/// <typeparam name="TProgram">The program.</typeparam>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Runs a change to the project as the project view does.</param>
/// <param name="builds">Runs it into the project's mod.</param>
/// <param name="programs">Asks for the program; null when the user does not go on.</param>
/// <param name="setup">What it runs with.</param>
/// <param name="downloads">As <see cref="ToolProgramViewModel"/> takes it.</param>
internal abstract class ToolProgramRunner<TSettings, TSetup, TProgram>(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    Interaction<ToolProgramViewModel, string?> programs,
    Func<TSetup> setup,
    Func<ToolDownloads> downloads) : ToolRunner<TSettings>(session, change, builds)
    where TSettings : class, Contract.Projects.ILayerSettings
    where TProgram : class
{
    /// <summary>What the window that asks for the program says, the file it wants, and its page.</summary>
    protected abstract (string Title, string File, Uri Page) Wanted { get; }

    /// <summary>The name that window gives the program.</summary>
    protected virtual string ProgramName => Name;

    /// <summary>The version to download; null when its authors do not let anyone.</summary>
    protected virtual ToolDownload? Download => null;

    protected TSetup Setup => setup();

    protected abstract TProgram? Find(TSetup setup, DataSource source);

    /// <summary>Keeps the program the user chose; null when it cannot be run.</summary>
    protected abstract TProgram? Keep(TSetup setup, string path);

    /// <summary>The program, asked for when it is not found; null when the user does not go on.</summary>
    protected async Task<TProgram?> ProgramAsync(ProjectSession open)
    {
        var known = setup();
        if (await Task.Run(() => Find(known, open.Records.Data.Source)).ConfigureAwait(true) is { } found)
        {
            return found;
        }
        using var asked = new ToolProgramViewModel(ProgramName, Wanted.Title, Wanted.File, Wanted.Page, Download, downloads());
        return await programs.Handle(asked).ConfigureAwait(true) is { } path ? Keep(known, path) : null;
    }

    protected async Task RunAsync(string layer, Func<TProgram, TSetup, LayerBuilds.Program> run, CancellationToken batch)
    {
        if (Session is { } asked && await ProgramAsync(asked).ConfigureAwait(true) is { } program)
        {
            await RunAsync(layer, run(program, setup()), batch).ConfigureAwait(true);
        }
    }
}
