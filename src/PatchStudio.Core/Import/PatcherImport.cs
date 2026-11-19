// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Import;

public static class PatcherImport
{
    /// <summary>Runs a patcher's importer: what it brings in as the project's own Edits, each a rule on its record, with what it skipped.</summary>
    public static ImportResult Run(IImporter importer) =>
        Untrusted.Try(importer.Import, out var error) is { } imported
            ? new ImportResult([.. imported.Edits.Select(e => new AddRule(e))], [.. imported.Skipped.Select(s => new PatcherText(s))])
            : throw new InvalidOperationException($"{importer.Info.Name}: {error?.Message}", error);
}
