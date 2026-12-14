// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Tests.Projects;

/// <summary>A patcher whose one Trait, <c>gated:tag</c>, tags a record's name; once armed, a change applying it waits until the test lets it through.</summary>
internal sealed class GatedTraitPatcher : IPatcher, IPatcherSession, ITrait, IDisposable
{
    public const string Trait = "gated:tag";

    // a change never let through fails rather than holding the test for good
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    private readonly ManualResetEventSlim _gate = new();
    private volatile bool _armed;

    public PatcherManifest Manifest { get; } = new("gated", "Gated", new Version(1, 0), HostContract.Version);

    public TraitInfo Info { get; } = new("tag", "Tag");

    public IReadOnlyList<ITrait> Traits => [this];

    public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.Opened(this);

    public bool AppliesTo(IRecordContext record) => true;

    public IEnumerable<Edit> Expand(IRecordContext record)
    {
        if (_armed && !_gate.Wait(Limit))
        {
            throw new TimeoutException("the change was never let through");
        }
        return [new Edit(record.FormKey, new AddNameTag(NameTagPosition.Suffix, "[T]"))];
    }

    /// <summary>Makes every later expansion wait until <see cref="Release"/>.</summary>
    public void Arm() => _armed = true;

    /// <summary>Lets every expansion through.</summary>
    public void Release() => _gate.Set();

    public void Dispose() => _gate.Dispose();
}
