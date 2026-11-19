// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>What a runtime layer works out from the records of other types, worked out again when any record's Edits change.</summary>
/// <param name="read">Works it out; the records are null until the host connects them.</param>
public sealed class RuntimeRead<T>(Func<IRuntimeRecords?, T> read)
{
    private readonly Lock _gate = new();
    private IRuntimeRecords? _records;
    private (long Version, T Value)? _read;

    /// <summary>Takes the records <see cref="IRuntimeLayer.Connect"/> hands the layer.</summary>
    public void Connect(IRuntimeRecords records) => _records = records;

    /// <summary>What was worked out for the records as they are now.</summary>
    public T Value
    {
        get
        {
            var version = _records?.Version ?? 0;
            lock (_gate)
            {
                if (_read is not { } cached || cached.Version != version)
                {
                    _read = cached = (version, read(_records));
                }
                return cached.Value;
            }
        }
    }
}
