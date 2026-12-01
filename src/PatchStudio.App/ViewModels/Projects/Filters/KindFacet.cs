// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A facet read again only once what it turns on changes.</summary>
internal sealed class KindFacet : IFacet
{
    private readonly SharedRead<Facet> _read;

    /// <param name="read">Reads it, handed the facet for the tests of its values.</param>
    /// <param name="turnsOn">The part of a scope the answer turns on.</param>
    /// <param name="costly">Whether reading it takes long enough to be left until its values are wanted.</param>
    public KindFacet(Func<IFacet, FilterScope, Task<Facet>> read, Func<FilterScope, object> turnsOn, bool costly = false) =>
        (_read, Costly) = (new((s, _) => read(this, s), turnsOn), costly);

    public bool Costly { get; }

    public bool Ready(FilterScope scope) => _read.Ready(scope);

    public Task<Facet> Read(FilterScope scope) => _read.Read(scope);
}
