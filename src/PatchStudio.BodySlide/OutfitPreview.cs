// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core;
using PatchStudio.Core.Modlists;
using PatchStudio.Tools;

namespace PatchStudio.BodySlide;

/// <summary>Builds outfits to look at, as they would be built into the mod, in a helper kept running between them.</summary>
/// <param name="cache">Where they are built.</param>
/// <param name="helper">As <see cref="OutfitRun"/> takes it.</param>
public sealed class OutfitPreview(Func<string> cache, string? helper = null) : IDisposable
{
    // one is built at a time
    private readonly Lock _turn = new();
    // over the two below
    private readonly Lock _state = new();
    private PreviewHelper? _running;
    private bool _disposed;

    /// <param name="data">The modlist's data.</param>
    /// <param name="build">The outfit.</param>
    /// <returns>Its meshes, by path relative to the data folder.</returns>
    /// <exception cref="ProblemException">It cannot be built.</exception>
    /// <exception cref="OperationCanceledException">It was stopped.</exception>
    public IReadOnlyDictionary<string, byte[]> Build(GameData data, OutfitBuild build)
    {
        ArgumentNullException.ThrowIfNull(build);
        var shown = build with { Morphs = false, Above = new HashSet<string>() };
        var outfit = BuildRequests.Of(data, shown) ?? throw new ProblemException($"{build.Outfit.Id.File} is gone");
        lock (_turn)
        {
            var folder = Directory.CreateDirectory(Path.Combine(cache(), "previews", Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                var reason = Ask(BuildRequests.Of(data, folder, [outfit]));
                return reason is null
                    ? shown.Files.ToDictionary(f => f, f => File.ReadAllBytes(Path.Combine(folder, f)), StringComparer.OrdinalIgnoreCase)
                    : throw new ProblemException(reason.Length > 0 ? reason : "BodySlide's code stopped on it");
            }
            catch (ToolFailedException stopped)
            {
                throw new ProblemException(stopped.Message, stopped);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>Ends the helper, and what it is building; the next outfit starts another.</summary>
    public void Stop()
    {
        lock (_state)
        {
            _running?.Dispose();
            _running = null;
        }
    }

    public void Dispose()
    {
        lock (_state)
        {
            _disposed = true;
        }
        Stop();
    }

    private string? Ask(Helper.BuildRequest request)
    {
        while (true)
        {
            var (asked, isNew) = Running();
            if (asked.Ask(request, out var reason))
            {
                return reason;
            }
            lock (_state)
            {
                if (!ReferenceEquals(_running, asked))
                {
                    throw new OperationCanceledException();
                }
                _running = null;
            }
            asked.Dispose();
            // one that ran before may have ended for a reason that is not this outfit's
            if (isNew)
            {
                return reason;
            }
        }
    }

    private (PreviewHelper Helper, bool IsNew) Running()
    {
        lock (_state)
        {
            return _disposed ? throw new OperationCanceledException() : _running is { } running ? (running, false) : (_running = new(BuildRequests.Helper(helper, [], AppContext.BaseDirectory)), true);
        }
    }
}
