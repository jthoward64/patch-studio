// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Core.NpcAppearance.Import;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>Reads an EasyNPC or NPC2 file's face choices against the modlist, shows what they come to, and adds them as a new NPC Appearance layer.</summary>
internal sealed class NpcChoicesImportViewModel : ImportDialogViewModel
{
    /// <param name="path">The file.</param>
    /// <param name="read">What the file's choices come to; null when it is neither tool's.</param>
    /// <param name="add">Adds a layer of the name given choosing the faces given.</param>
    public NpcChoicesImportViewModel(string path, Func<Task<NpcImported?>> read, Func<string, NpcFaceChoices, Task> add)
    {
        File = Path.GetFileName(path);
        Reading = ReadAsync(read);
        Imports(
            async () =>
            {
                var imported = Imported!;
                var name = Formats.Format(Formats.NpcChoicesLayer, ToolName(imported.Tool));
                await add(name, imported.Choices).ConfigureAwait(true);
                Result = Formats.Format(Formats.NpcChoicesImported, name, imported.Choices.Chosen.Count);
                Done = true;
            },
            this.WhenAnyValue(m => m.Imported, m => m.Done, (imported, done) => imported is { Choices.Chosen.Count: > 0 } && !done));
    }

    /// <summary>The file's name.</summary>
    public string File { get; }

    /// <summary>Completes once the file is read.</summary>
    public Task Reading { get; }

    /// <summary>Whether the file is still being read.</summary>
    public bool IsReading
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>What the file's choices come to; null until read, or when it is neither tool's.</summary>
    public NpcImported? Imported
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>How many faces the file chooses and how many can be taken, or why it cannot be read.</summary>
    public string? Summary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What the layer leaves to the load order that the tool chose; null when nothing.</summary>
    public string? Defaults
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Each face left out, or taken with less than the tool gave, and why.</summary>
    public IReadOnlyList<string> Problems
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Whether the layer was added, so importing again would add another.</summary>
    public bool Done
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    private async Task ReadAsync(Func<Task<NpcImported?>> read)
    {
        try
        {
            var imported = await read().ConfigureAwait(true);
            if (imported is null)
            {
                Summary = Strings.NpcChoicesUnknown;
                return;
            }
            var tool = ToolName(imported.Tool);
            var left = imported.Problems.Count(p => p.Problem != NpcImportProblem.NoFaceGen);
            Summary = Formats.Format(Formats.NpcChoicesFound, tool, imported.Choices.Chosen.Count + left, imported.Choices.Chosen.Count);
            Defaults = imported.OtherDefaults > 0 ? Formats.Format(Formats.NpcChoicesOtherDefaults, tool, imported.OtherDefaults) : null;
            Problems = [.. imported.Problems.Select(Text)];
            Imported = imported;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Summary = ProblemText.Of(e);
        }
        finally
        {
            IsReading = false;
        }
    }

    private static string Text(NpcImportSkip skip)
    {
        var npc = skip.EditorId is { } id ? Punctuation.Qualified(id, skip.Npc) : skip.Npc.ToString();
        return skip.Problem switch
        {
            NpcImportProblem.NoNpc => Formats.Format(Formats.NpcChoicesNoNpc, npc),
            NpcImportProblem.NoFace => Formats.Format(Formats.NpcChoicesNoFace, npc, skip.Named),
            _ => Formats.Format(Formats.NpcChoicesNoFaceGen, npc, skip.Named),
        };
    }

    private static string ToolName(NpcChoiceTool tool) => tool == NpcChoiceTool.EasyNpc ? Strings.NpcChoiceToolEasyNpc : Strings.NpcChoiceToolNpc2;
}
