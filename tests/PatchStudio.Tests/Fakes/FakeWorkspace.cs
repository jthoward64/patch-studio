// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;

namespace PatchStudio.Tests.Fakes;

/// <summary>A workspace for layers writing with a target, or for every layer with none.</summary>
internal sealed class FakeWorkspace(string? target) : ReactiveObject, IWorkspace, IWorkspaceList
{
    public string? Target => target;

    public bool EditorShown { get; private set; } = true;

    public int Moves { get; private set; }

    public int Left { get; private set; }

    /// <summary>The IDs of the layers it was told of.</summary>
    public List<string?> Followed { get; } = [];

    public IWorkspaceList List => this;

    public string ListTitle => "List";

    public object Editor => this;

    public string EditorTitle => "Editor";

    public bool IsEditorShown
    {
        set => EditorShown = value;
    }

    public ISubject? Focused
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IObservable<ISubject> Focuses => this.WhenAnyValue(w => w.Focused).Skip(1).WhereNotNull();

    public ReactiveCommand<Unit, int> SelectNext { get; } = ReactiveCommand.Create(() => 1);

    public ReactiveCommand<Unit, int> SelectPrevious { get; } = ReactiveCommand.Create(() => -1);

    public ReactiveCommand<Unit, int>? DoneAndNext => null;

    public ReactiveCommand<Unit, int>? DoneAndPrevious => null;

    public bool Takes(RulesLayer? layer) => target is null || layer?.Target == target;

    public void Follow(RulesLayer? layer) => Followed.Add(layer?.Id);

    public void Leave() => Left++;

    public void Focus(string name) => Focused = new FakeSubject(name);

    public Task MoveAsync()
    {
        Moves++;
        return Task.CompletedTask;
    }
}
