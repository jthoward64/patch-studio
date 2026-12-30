// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Health;

/// <summary>One thing a finding is about, or one reason, with its details listed under it until hidden.</summary>
/// <param name="name">Its name.</param>
/// <param name="details">What is wrong with it; empty when the finding's text says it all.</param>
internal sealed class SubjectRowViewModel(string name, IReadOnlyList<DetailRow> details) : ReactiveObject
{
    public string Name => name;

    public IReadOnlyList<DetailRow> Details => details;

    public bool HasDetails => details.Count > 0;

    public bool IsExpanded
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>Its name, then each detail on a line of its own.</summary>
    public string Listed => string.Join('\n', details.Select(d => $"  {d.Mark} {(d.Code is { Length: > 0 } code ? $"{d.Text}: {code}" : d.Text)}").Prepend(name));
}
