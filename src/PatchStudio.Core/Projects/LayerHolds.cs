// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Holds the content of some layers' files, one set of layers at a time.</summary>
public sealed class LayerHolds : IDisposable
{
    private readonly Dictionary<ILayerContent, IDisposable> _held = [];
    private bool _disposed;

    /// <summary>Holds the files of the project's layers.</summary>
    public static LayerHolds Of(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);
        var holds = new LayerHolds();
        holds.Keep(project.Layers);
        return holds;
    }

    /// <summary>Holds the files of these layers and releases those of any other; nothing once disposed.</summary>
    public void Keep(IEnumerable<RulesLayer> layers)
    {
        lock (_held)
        {
            if (_disposed)
            {
                return;
            }
            var wanted = layers.SelectMany(l => l.Held).Select(h => h.Files.Content).OfType<ILayerContent>().ToHashSet();
            foreach (var content in wanted.Where(f => !_held.ContainsKey(f)))
            {
                _held[content] = content.Hold();
            }
            foreach (var content in _held.Keys.Where(f => !wanted.Contains(f)).ToList())
            {
                _held.Remove(content, out var hold);
                hold!.Dispose();
            }
        }
    }

    public void Dispose()
    {
        lock (_held)
        {
            Keep([]);
            _disposed = true;
        }
    }
}
