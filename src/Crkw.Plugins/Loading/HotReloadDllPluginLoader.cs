using System.Reflection;
using System.Runtime.Loader;
using Crkw.Plugins.Contracts;

namespace Crkw.Plugins.Loading;

/// <summary>
/// Cargador aislado y descargable en caliente (CollectibleAssemblyLoadContext) para plugins .NET DLL.
/// Carga desde MemoryStream para no bloquear el archivo físico en disco.
/// </summary>
public sealed class HotReloadDllPluginLoader : IDisposable
{
    private readonly List<LoadedDllHandle> _handles = [];

    public IReadOnlyList<ICrkwPlugin> LoadedPlugins => _handles.SelectMany(h => h.Instances).ToList();

    public IReadOnlyList<ICrkwPlugin> LoadFromDll(string dllPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dllPath);
        if (!File.Exists(dllPath))
        {
            throw new FileNotFoundException("No se encontró el ensamblado DLL del plugin.", dllPath);
        }

        var bytes = File.ReadAllBytes(dllPath);
        var context = new CollectiblePluginContext(dllPath);
        Assembly assembly;

        using var ms = new MemoryStream(bytes);
        try
        {
            assembly = context.LoadFromStream(ms);
        }
        catch
        {
            context.Unload();
            throw;
        }

        var instances = InstantiatePlugins(assembly);
        _handles.Add(new LoadedDllHandle(dllPath, context, instances));
        return instances;
    }

    public void UnloadAll()
    {
        foreach (var handle in _handles)
        {
            handle.Context.Unload();
        }

        _handles.Clear();
    }

    public void Dispose() => UnloadAll();

    private static List<ICrkwPlugin> InstantiatePlugins(Assembly assembly)
    {
        var list = new List<ICrkwPlugin>();
        var pluginType = typeof(ICrkwPlugin);

        foreach (var type in assembly.GetExportedTypes())
        {
            if (type.IsAbstract || type.IsInterface || !pluginType.IsAssignableFrom(type))
            {
                continue;
            }

            object? instance = null;
            try
            {
                instance = Activator.CreateInstance(type);
            }
            catch
            {
                instance = null;
            }

            if (instance is ICrkwPlugin plugin)
            {
                list.Add(plugin);
            }
        }

        return list;
    }

    private sealed record LoadedDllHandle(string Path, CollectiblePluginContext Context, List<ICrkwPlugin> Instances);

    private sealed class CollectiblePluginContext(string pluginPath)
        : AssemblyLoadContext(Path.GetFileNameWithoutExtension(pluginPath), isCollectible: true)
    {
        private readonly AssemblyDependencyResolver _resolver = new(pluginPath);

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (string.Equals(assemblyName.Name, "Crkw.Plugins", StringComparison.OrdinalIgnoreCase))
            {
                return null; // Usar el contrato compartido del host
            }

            var resolved = _resolver.ResolveAssemblyToPath(assemblyName);
            return resolved is not null ? LoadFromAssemblyPath(resolved) : null;
        }
    }
}
