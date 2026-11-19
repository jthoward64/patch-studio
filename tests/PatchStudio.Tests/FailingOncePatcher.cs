// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;

namespace PatchStudio.Tests;

/// <summary>A patcher whose importers are listed as it opens, cannot be the next time they are asked for, and are one importer after.</summary>
internal sealed class FailingOncePatcher : IPatcher, IPatcherSession, IImporter
{
    public const string Failure = "the importers could not be listed";

    /// <summary>How often the importers were asked for.</summary>
    public int Asked { get; private set; }

    public PatcherManifest Manifest { get; } = new("failing-once", "Failing Once", new Version(1, 0), HostContract.Version);

    public IReadOnlyList<IImporter> Importers => ++Asked == 2 ? throw new InvalidOperationException(Failure) : [this];

    public ImporterInfo Info { get; } = new("Late Importer");

    public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.Opened(this);

    public ImportedEdits Import() => new([], []);
}
