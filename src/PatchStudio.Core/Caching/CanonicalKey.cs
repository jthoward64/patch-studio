// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace PatchStudio.Core.Caching;

/// <summary>Text naming a value of records, lists, tuples, enums and primitives whole, equal for equal values in any culture and session, for keying what is kept on disk.</summary>
/// <remarks>
/// A record is named by its type, the build of the assembly defining it, and its primary constructor's values, so a value worked
/// out by code that has since changed gets another key.
/// </remarks>
public static class CanonicalKey
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Positional = new();

    /// <exception cref="NotSupportedException">The value holds something other than those, such as a delegate.</exception>
    public static string Of(object? value)
    {
        var text = new StringBuilder();
        Append(text, value);
        return text.ToString();
    }

    private static void Append(StringBuilder text, object? value)
    {
        switch (value)
        {
            case null:
                text.Append('~');
                break;
            case string s:
                text.Append('s').Append(s.Length).Append(':').Append(s);
                break;
            case bool b:
                text.Append(b ? 'T' : 'F');
                break;
            case float f:
                text.Append('f').Append(BitConverter.SingleToInt32Bits(f).ToString("x", CultureInfo.InvariantCulture));
                break;
            case double d:
                text.Append('d').Append(BitConverter.DoubleToInt64Bits(d).ToString("x", CultureInfo.InvariantCulture));
                break;
            case Enum e:
                text.Append('e').Append(e.GetType().FullName).Append('.').Append(e.ToString("D"));
                break;
            case byte or sbyte or short or ushort or int or uint or long or ulong:
                text.Append('i').Append(((IFormattable)value).ToString(null, CultureInfo.InvariantCulture));
                break;
            case ITuple tuple:
                text.Append('(').Append(tuple.Length);
                for (var i = 0; i < tuple.Length; i++)
                {
                    text.Append(',');
                    Append(text, tuple[i]);
                }
                text.Append(')');
                break;
            case IEnumerable items:
                var list = items.Cast<object?>().ToList();
                text.Append('[').Append(list.Count);
                foreach (var item in list)
                {
                    text.Append(',');
                    Append(text, item);
                }
                text.Append(']');
                break;
            default:
                var type = value.GetType();
                text.Append('{').Append(type.FullName).Append('#').Append(type.Module.ModuleVersionId.ToString("N"));
                foreach (var property in Positional.GetOrAdd(type, Parameters))
                {
                    text.Append(',');
                    Append(text, property.GetValue(value));
                }
                text.Append('}');
                break;
        }
    }

    // a record's primary constructor: the one that is not its copy constructor, each parameter read back from its property
    private static PropertyInfo[] Parameters(Type type)
    {
        // records, class or struct, are the types the compiler writes PrintMembers for
        if (type.GetMethod("PrintMembers", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) is null)
        {
            throw new NotSupportedException($"{type} is not a record");
        }
        var constructors = type.GetConstructors().Where(c => c.GetParameters() is not [{ } only] || only.ParameterType != type).ToList();
        if (constructors is not [var primary])
        {
            throw new NotSupportedException($"{type} has no single primary constructor");
        }
        return [.. primary.GetParameters().Select(p => type.GetProperty(p.Name!) ?? throw new NotSupportedException($"{type}.{p.Name} is not a property"))];
    }
}
