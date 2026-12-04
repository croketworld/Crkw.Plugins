using System.Text.Json;
using Crkw.Plugins.Contracts;

namespace Crkw.Plugins.Storage;

/// <summary>
/// Almacén local de plugins (DLL, manifiestos JSON de Skills, MCP Servers, APIs HTTP y canales Web).
/// Gestiona importación desde archivo local, listado y persistencia de estado activado/desactivado.
/// </summary>
public sealed class LocalPluginStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string _pluginsDirectory;
    private readonly string _stateFilePath;

    public string PluginsDirectory => _pluginsDirectory;

    public LocalPluginStore(string pluginsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginsDirectory);
        _pluginsDirectory = pluginsDirectory;
        _stateFilePath = Path.Combine(pluginsDirectory, "plugins_state.json");
        Directory.CreateDirectory(_pluginsDirectory);
    }

    public IReadOnlyList<InstalledPluginRecord> ListInstalled()
    {
        var disabled = LoadDisabledIds();
        var results = new List<InstalledPluginRecord>();

        foreach (var file in EnumeratePluginFiles())
        {
            var manifest = TryReadManifestFromFile(file);
            if (manifest is null)
            {
                continue;
            }

            var isEnabled = !disabled.Contains(manifest.Id);
            var installedAt = new DateTimeOffset(File.GetLastWriteTimeUtc(file), TimeSpan.Zero);
            results.Add(new InstalledPluginRecord(manifest, file, isEnabled, installedAt));
        }

        return results;
    }

    public InstalledPluginRecord ImportLocalFile(string sourceFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceFilePath);
        if (!File.Exists(sourceFilePath))
        {
            throw new FileNotFoundException("El archivo de plugin no existe.", sourceFilePath);
        }

        var ext = Path.GetExtension(sourceFilePath);
        if (!IsSupportedImportExtension(ext))
        {
            throw new InvalidOperationException($"Extensión no soportada '{ext}'. Se admiten archivos .dll, .json y .md.");
        }

        var fileName = Path.GetFileName(sourceFilePath);
        var targetPath = Path.Combine(_pluginsDirectory, fileName);
        File.Copy(sourceFilePath, targetPath, overwrite: true);

        var manifest = TryReadManifestFromFile(targetPath)
            ?? throw new InvalidOperationException($"El archivo '{fileName}' no es un manifiesto JSON ni ensamblado DLL válido.");

        SetEnabled(manifest.Id, true);
        return new InstalledPluginRecord(manifest, targetPath, IsEnabled: true, DateTimeOffset.UtcNow);
    }

    public bool SetEnabled(string pluginId, bool enabled)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginId);
        var disabled = LoadDisabledIds();

        var changed = enabled ? disabled.Remove(pluginId) : disabled.Add(pluginId);
        SaveDisabledIds(disabled);
        return changed;
    }

    public bool IsEnabled(string pluginId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginId);
        return !LoadDisabledIds().Contains(pluginId);
    }

    private IEnumerable<string> EnumeratePluginFiles()
    {
        if (!Directory.Exists(_pluginsDirectory))
        {
            return [];
        }

        return Directory.EnumerateFiles(_pluginsDirectory, "*.*", SearchOption.TopDirectoryOnly)
            .Where(f =>
                !string.Equals(Path.GetFileName(f), "plugins_state.json", StringComparison.OrdinalIgnoreCase) &&
                IsSupportedImportExtension(Path.GetExtension(f)));
    }

    private static bool IsSupportedImportExtension(string extension) =>
        string.Equals(extension, ".dll", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(extension, ".json", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(extension, ".md", StringComparison.OrdinalIgnoreCase);

    private static PluginManifest? TryReadManifestFromFile(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        if (string.Equals(ext, ".dll", StringComparison.OrdinalIgnoreCase))
        {
            var id = Path.GetFileNameWithoutExtension(filePath);
            return new PluginManifest(
                id,
                id,
                "1.0.0",
                PluginKind.DotNetDll,
                $"Plugin .NET compilado ({Path.GetFileName(filePath)})",
                EntryPoint: Path.GetFileName(filePath));
        }

        if (string.Equals(ext, ".md", StringComparison.OrdinalIgnoreCase))
        {
            var id = Path.GetFileNameWithoutExtension(filePath).Replace(".skill", string.Empty, StringComparison.OrdinalIgnoreCase);
            return new PluginManifest(
                id,
                id,
                "1.0.0",
                PluginKind.Skill,
                $"Skill en formato Markdown ({Path.GetFileName(filePath)})",
                EntryPoint: Path.GetFileName(filePath),
                ChatCommands: [$"[skill:{id}]"]);
        }

        string json;
        try
        {
            json = File.ReadAllText(filePath);
        }
        catch
        {
            return null;
        }

        PluginManifest? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<PluginManifest>(json, JsonOptions);
        }
        catch
        {
            return null;
        }

        return parsed is not null && !string.IsNullOrWhiteSpace(parsed.Id) ? parsed : null;
    }

    private HashSet<string> LoadDisabledIds()
    {
        if (!File.Exists(_stateFilePath))
        {
            return new(StringComparer.OrdinalIgnoreCase);
        }

        string json;
        try
        {
            json = File.ReadAllText(_stateFilePath);
        }
        catch
        {
            return new(StringComparer.OrdinalIgnoreCase);
        }

        List<string>? list;
        try
        {
            list = JsonSerializer.Deserialize<List<string>>(json, JsonOptions);
        }
        catch
        {
            return new(StringComparer.OrdinalIgnoreCase);
        }

        return list is null
            ? new(StringComparer.OrdinalIgnoreCase)
            : new(list, StringComparer.OrdinalIgnoreCase);
    }

    private void SaveDisabledIds(HashSet<string> disabled)
    {
        var json = JsonSerializer.Serialize(disabled.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(), JsonOptions);
        File.WriteAllText(_stateFilePath, json);
    }
}
