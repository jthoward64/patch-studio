// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace PatchStudio.Patchers.Scourge;

/// <summary>YAML whose mappings may repeat a key, as yaml-cpp allows: every entry is kept in order, and a look-up finds the first
/// (node_data.cpp insert_map_pair and get). YamlDotNet refuses a repeated key, so each repeat is given a name no file can hold.</summary>
internal sealed class RepeatedKeys(IParser parser) : IParser
{
    // the keys met in each open mapping, null for a sequence; and whether a mapping's key comes next
    private readonly Stack<(HashSet<string>? Keys, bool KeyNext)> _open = new();

    public ParsingEvent? Current { get; private set; }

    public bool MoveNext()
    {
        var moved = parser.MoveNext();
        Current = moved && parser.Current is { } next ? Read(next) : null;
        return moved;
    }

    private ParsingEvent Read(ParsingEvent next)
    {
        switch (next)
        {
            case Scalar scalar:
                return Node() is { } keys && !keys.Add(scalar.Value) ? Renamed(scalar, keys) : scalar;
            case AnchorAlias:
                Node();
                break;
            case MappingStart:
                Node();
                _open.Push((new HashSet<string>(StringComparer.Ordinal), true));
                break;
            case SequenceStart:
                Node();
                _open.Push((null, false));
                break;
            case MappingEnd or SequenceEnd:
                _open.Pop();
                break;
            default:
                break;
        }
        return next;
    }

    // a node starts; the keys of the mapping it is a key of
    private HashSet<string>? Node()
    {
        if (!_open.TryPeek(out var parent) || parent.Keys is null)
        {
            return null;
        }
        _open.Pop();
        _open.Push(parent with { KeyNext = !parent.KeyNext });
        return parent.KeyNext ? parent.Keys : null;
    }

    private static Scalar Renamed(Scalar scalar, HashSet<string> keys)
    {
        var name = $"{scalar.Value}\0{keys.Count}";
        keys.Add(name);
        return new Scalar(scalar.Anchor, scalar.Tag, name, scalar.Style, scalar.IsPlainImplicit, scalar.IsQuotedImplicit, scalar.Start, scalar.End, scalar.IsKey);
    }
}
