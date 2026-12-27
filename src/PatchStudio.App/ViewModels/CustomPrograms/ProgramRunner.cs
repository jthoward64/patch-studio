// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Settings;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.CustomPrograms;

/// <summary>Runs programs the user added into layers.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="layers">Runs them into layers.</param>
/// <param name="questions">What it asks the user.</param>
/// <param name="setup">The programs, and what they run with.</param>
/// <param name="problems">Shows what went wrong.</param>
/// <param name="trusted">Which programs of others' projects the user let run on this computer.</param>
internal sealed class ProgramRunner(Func<ProjectSession?> session, ToolLayers layers, ProgramQuestions questions, Func<ProgramSetup> setup, Action<string[]> problems, Func<TrustedSources> trusted) : ILayerBuilder
{
    // a program opens its window and can hold work done by hand, so it runs only when asked to
    bool ILayerBuilder.Unattended => false;

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Run?.Generator == CustomTool.Made;

    async Task<bool> ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch)
    {
        await RerunAsync(layer.Id, last: false, batch).ConfigureAwait(true);
        return false;
    }

    /// <summary>Asks for a program, then runs it into a new layer.</summary>
    public async Task AddAsync()
    {
        var known = setup();
        var asked = new ProgramsViewModel(known.Programs());
        if (session() is null || await questions.Programs.Handle(asked).ConfigureAwait(true) is not { } run)
        {
            return;
        }
        known.Keep(asked.Programs);
        if (run)
        {
            await RunAsync(asked.Selected!.Program, null, last: false, CancellationToken.None).ConfigureAwait(true);
        }
    }

    /// <summary>Runs the program that made a layer into it again; first asks whether to when only the project names it and it never ran so on this computer.</summary>
    /// <param name="layer">The layer.</param>
    /// <param name="last">Whether it finds what the layer holds, to go on with; it starts from the layers below alone otherwise.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    public async Task RerunAsync(string layer, bool last, CancellationToken batch = default)
    {
        if (session()?.Project.Layers.FirstOrDefault(l => l.Id == layer) is { } made && setup().Of(made.Run) is { } program && await MayRunAsync(program).ConfigureAwait(true))
        {
            await RunAsync(program, made, last, batch).ConfigureAwait(true);
        }
    }

    private async Task<bool> MayRunAsync(CustomProgram program)
    {
        if (setup().Programs().Contains(program) || trusted().Has(program))
        {
            return true;
        }
        if (!File.Exists(program.Path))
        {
            problems([Formats.Format(Formats.ProgramGone, PlainText.Of(program.Name), PlainText.Of(program.Path))]);
            return false;
        }
        var what = Punctuation.Labeled(Strings.ProgramsPath, PlainText.Of(Path.GetFullPath(program.Path)))
            + (program.Arguments.Length == 0 ? "" : "\n" + Punctuation.Labeled(Strings.ProgramNewArguments, PlainText.Of(program.Arguments)));
        if (!await questions.Unknown.AskAsync(new Confirmation(
            Strings.ProgramNewTitle, Formats.Format(Formats.ProgramNewIntro, PlainText.Of(program.Name), what), Strings.ProgramNewConfirm)).ConfigureAwait(true))
        {
            return false;
        }
        trusted().Keep(program);
        return true;
    }

    private async Task RunAsync(CustomProgram program, RulesLayer? again, bool last, CancellationToken batch)
    {
        var with = setup();
        CustomTool? ran = null;
        await layers.RunAsync(
            program.Name, again?.Id, async work => ran = await Task.Run(() => Prepare(program, again, last, with, work), work.Cancel).ConfigureAwait(true), with.Cache, batch).ConfigureAwait(true);
        if (ran?.Error is { } code)
        {
            problems([Formats.Format(Formats.ProgramExit, program.Name, code)]);
        }
    }

    private CustomTool Prepare(CustomProgram program, RulesLayer? again, bool last, ProgramSetup with, ToolWork work)
    {
        if (!File.Exists(program.Path))
        {
            throw new ToolUnavailableException(Formats.Format(Formats.ProgramGone, program.Name, program.Path));
        }
        var cache = ToolCache.Hold(with.Cache, with.Host) ?? throw new ToolUnavailableException(Strings.ProgramBusy);
        if (program.ForWindows && !cache.Host.Installed)
        {
            cache.Dispose();
            throw new ToolUnavailableException(Formats.Format(Formats.ProgramNoWine, program.Name, WineFlatpak.App));
        }
        var done = work.UntilDone ?? throw new InvalidOperationException("Custom programs run where the user can say they are done");
        return new CustomTool(program, cache, again?.Run?.Settings, last, uses => Ask(program.Name, uses, work.Cancel), () => done(Formats.Format(Formats.ProgramWaiting, program.Name)));
    }

    // the run waits off the UI thread for what the user answers on it
    private IReadOnlyDictionary<string, PluginUse>? Ask(string program, IReadOnlyDictionary<string, PluginUse> uses, CancellationToken cancel) =>
        Observable.Start(
            async () =>
            {
                var asked = new PluginUsesViewModel(program, uses);
                return await questions.Plugins.Handle(asked).ConfigureAwait(true) ? asked.Uses : null;
            },
            RxSchedulers.MainThreadScheduler).SelectMany(a => a).ToTask(cancel).GetAwaiter().GetResult();
}
