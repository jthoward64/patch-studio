// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using System.Runtime.Loader;
using Mutagen.Bethesda.Synthesis;
using PatchStudio.Synthesis.Settings;

namespace PatchStudio.Synthesis;

/// <summary>A built Synthesis patcher loaded into a context of its own, which shares the host's Mutagen and Synthesis and unloads when disposed.</summary>
public sealed class PatcherAssembly : IDisposable
{
    private readonly Context _context;
    private readonly Lazy<ISettingsReader> _settings;

    private PatcherAssembly(Context context, MethodInfo runPatch)
    {
        (_context, RunPatch) = (context, runPatch);
        _settings = new(() => (ISettingsReader)Activator.CreateInstance(
            context.LoadFromAssemblyName(new AssemblyName(Reader)).GetType($"{Reader}.SettingsReader", throwOnError: true)!)!);
        var state = runPatch.GetParameters()[0].ParameterType;
        (ModSetter, ModGetter) = (state.GetGenericArguments()[0], state.GetGenericArguments()[1]);
    }

    /// <summary>The patcher's entry point: the static <c>RunPatch</c> taking an <see cref="IPatcherState{TModSetter, TModGetter}"/>.</summary>
    public MethodInfo RunPatch { get; }

    /// <summary>Reads and writes its settings.</summary>
    public ISettingsReader Settings => _settings.Value;

    /// <summary>The game's mod type the patcher writes.</summary>
    public Type ModSetter { get; }

    /// <summary>The game's mod type the patcher reads.</summary>
    public Type ModGetter { get; }

    /// <summary>Loads the patcher from its build.</summary>
    /// <param name="assembly">The built assembly's path.</param>
    /// <exception cref="InvalidOperationException">It has no <c>RunPatch</c> method taking the patcher state.</exception>
    public static PatcherAssembly Load(string assembly)
    {
        var context = new Context(Path.GetDirectoryName(assembly)!);
        try
        {
            var loaded = context.LoadFromAssemblyPath(assembly);
            var runPatch = Types(loaded).SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .FirstOrDefault(m => m.Name == "RunPatch" && m.GetParameters() is [{ ParameterType: { IsGenericType: true } state }]
                    && state.GetGenericTypeDefinition() == typeof(IPatcherState<,>))
                ?? throw new InvalidOperationException($"{Path.GetFileName(assembly)} has no RunPatch method taking the patcher state");
            return new PatcherAssembly(context, runPatch);
        }
        catch
        {
            context.Unload();
            throw;
        }
    }

    /// <summary>Gives each static <see cref="Lazy{T}"/> on the class holding <c>RunPatch</c> the settings, as Synthesis would hand them.</summary>
    /// <param name="read">Makes a settings object of a type from what the user set; the type's defaults when nothing is set.</param>
    public void Settle(Func<Type, object> read)
    {
        foreach (var field in RunPatch.DeclaringType!.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(f => f.FieldType.IsGenericType && f.FieldType.GetGenericTypeDefinition() == typeof(Lazy<>)))
        {
            var type = field.FieldType.GetGenericArguments()[0];
            var made = read(type);
            var factory = typeof(PatcherAssembly).GetMethod(nameof(Settled), BindingFlags.Static | BindingFlags.NonPublic)!.MakeGenericMethod(type);
            field.SetValue(null, factory.Invoke(null, [made]));
        }
    }

    /// <summary>The settings types the patcher reads, from its static <see cref="Lazy{T}"/> fields.</summary>
    public IReadOnlyList<Type> SettingsTypes =>
    [
        .. RunPatch.DeclaringType!.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(f => f.FieldType.IsGenericType && f.FieldType.GetGenericTypeDefinition() == typeof(Lazy<>))
            .Select(f => f.FieldType.GetGenericArguments()[0]),
    ];

    public void Dispose() => _context.Unload();

    /// <summary>Whether an assembly of the name is the host's own, which a patcher is handed rather than shipping its own copy.</summary>
    public static bool IsHost(string name) => Host.ContainsKey(name) || AssemblyLoadContext.Default.Assemblies.Any(a => a.GetName().Name == name);

    // the host's assemblies by name, with the path of each
    private static readonly Dictionary<string, string> Host = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "").Split(Path.PathSeparator)
        .Where(p => p.Length > 0).GroupBy(p => Path.GetFileNameWithoutExtension(p)).ToDictionary(g => g.Key, g => g.First());

    private const string Reader = "PatchStudio.Synthesis.Json";

    // loaded again for each patcher: Newtonsoft.Json's static caches hold every type they meet
    private static readonly HashSet<string> Copied = [Reader, "Newtonsoft.Json", "Mutagen.Bethesda.Json"];

    private static Lazy<T> Settled<T>(object value) => new(() => (T)value);

    // a type that does not load is left out, as Synthesis's own lookup does
    private static IEnumerable<Type> Types(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException partial)
        {
            return partial.Types.OfType<Type>();
        }
    }

    // the host's assemblies come from the host, so the state it hands over is of the types the patcher expects
    private sealed class Context(string folder) : AssemblyLoadContext(isCollectible: true)
    {
        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (assemblyName.Name is { } name && Copied.Contains(name))
            {
                return LoadFromAssemblyPath(Host[name]);
            }
            if (assemblyName.Name is { } shared && IsHost(shared))
            {
                return null;
            }
            var own = Path.Combine(folder, assemblyName.Name + ".dll");
            return File.Exists(own) ? LoadFromAssemblyPath(own) : null;
        }
    }
}
