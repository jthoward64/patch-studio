// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Core.Logging;

/// <summary>Passes each step of opening a project on, logging how long the one before it took.</summary>
internal sealed class OpenStageLog(IProgress<OpenStage>? inner, ILogger log) : IProgress<OpenStage>
{
    private readonly Since _started = Since.Now();
    private (OpenStage Stage, Since Since)? _current;

    public void Report(OpenStage value)
    {
        Finish();
        _current = (value, Since.Now());
        inner?.Report(value);
    }

    /// <summary>Logs the last step and the whole open.</summary>
    public void Done()
    {
        Finish();
        log.Opened(_started);
    }

    private void Finish()
    {
        if (_current is { } current)
        {
            log.StageTook(current.Stage, current.Since);
        }
    }
}
