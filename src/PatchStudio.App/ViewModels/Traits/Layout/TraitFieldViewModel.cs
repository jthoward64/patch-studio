// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>A box typing the value of a Trait that takes one, empty for none.</summary>
internal sealed class TraitFieldViewModel : TraitNodeViewModel, IDisposable
{
    private readonly PlanOnStates _plan;
    private readonly IDisposable _refusals;

    /// <param name="name">Shown as a label.</param>
    /// <param name="row">The Trait, with what is suggested of it.</param>
    /// <param name="plan">Records the change as it finds the Trait.</param>
    public TraitFieldViewModel(string? name, TraitRowViewModel row, PlanOnStates plan)
        : base(name)
    {
        (Row, _plan) = (row, plan);
        Field = new RecordFieldViewModel(name ?? row.DisplayName, text => Task.FromResult(Set(text)));
        _refusals = Field.Commit.ThrownExceptions.Subscribe(e => Refused = e.Message);
    }

    /// <summary>The Trait and where it is applied.</summary>
    public TraitRowViewModel Row
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What is typed.</summary>
    public RecordFieldViewModel Field { get; }

    /// <summary>Why what was typed was not set; null when it was.</summary>
    public string? Refused
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public TraitFieldViewModel Update(TraitRowViewModel row)
    {
        Row = row;
        Refused = null;
        Field.Show(true, TraitValues.Text(row.State.Value), row.State.Differs);
        return this;
    }

    public void Dispose() => _refusals.Dispose();

    // emptying it takes off what the project applied; what a framework or plugin gives shows again
    private bool Set(string? text)
    {
        var name = Row.State.Trait.QualifiedName;
        Refused = null;
        if (text is null)
        {
            if (Row.State.Applied == 0)
            {
                return false;
            }
            _plan(now => now.GetValueOrDefault(name) is { Applied: > 0 } state ? [new RemoveTrait(name, state.Records)] : []);
            return true;
        }
        var value = TraitValues.Read(text, Row.State.Trait);
        _plan(now => now.TryGetValue(name, out var state) ? [new ApplyTrait(name, state.Records, Value: value)] : []);
        return true;
    }
}
