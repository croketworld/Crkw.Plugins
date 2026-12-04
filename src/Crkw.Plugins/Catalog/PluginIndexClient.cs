using System.Security.Cryptography;
using System.Text.Json;
using Crkw.Plugins.Contracts;

namespace Crkw.Plugins.Catalog;

/// <summary>
/// Cliente del catálogo remoto de plugins de CroketWorld.
/// Consulta indexes/{appName}-{appVersion}-plugins.json con fallback automático a indexes/{appName}-latest-plugins.json.
/// </summary>
public sealed class PluginIndexClient(HttpClient httpClient, string repositoryRawBaseUrl = PluginIndexClient.DefaultCroketAiPluginsRawBaseUrl)
{
    public const string DefaultCroketAiPluginsRawBaseUrl = "https://raw.githubusercontent.com/croketworld/CroketAI-Plugins/main";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string _baseUrl = repositoryRawBaseUrl.TrimEnd('/');

    public Uri BuildVersionedIndexUri(string appName, string appVersion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);
        ArgumentException.ThrowIfNullOrWhiteSpace(appVersion);
        return new Uri($"{_baseUrl}/indexes/{appName}-{appVersion}-plugins.json", UriKind.Absolute);
    }

    public Uri BuildLatestIndexUri(string appName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);
        return new Uri($"{_baseUrl}/indexes/{appName}-latest-plugins.json", UriKind.Absolute);
    }

    public async Task<PluginCatalogIndex?> FetchIndexAsync(
        string appName,
        string appVersion,
        CancellationToken cancellationToken = default)
    {
        var versionedUri = BuildVersionedIndexUri(appName, appVersion);
        var versioned = await TryFetchIndexFromUriAsync(versionedUri, cancellationToken);
        if (versioned is not null)
        {
            return versioned;
        }

        var latestUri = BuildLatestIndexUri(appName);
        return await TryFetchIndexFromUriAsync(latestUri, cancellationToken);
    }

    public async Task<IReadOnlyList<PluginIndexEntry>> ListPluginsAsync(
        string appName,
        string appVersion,
        PluginKind? kindFilter = null,
        CancellationToken cancellationToken = default)
    {
        var index = await FetchIndexAsync(appName, appVersion, cancellationToken);
        if (index is null)
        {
            return [];
        }

        return kindFilter.HasValue
            ? index.Plugins.Where(p => p.Kind == kindFilter.Value).ToList()
            : index.Plugins;
    }

    public async Task<PluginIndexEntry?> GetPluginEntryAsync(
        string appName,
        string appVersion,
        string pluginId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginId);
        var all = await ListPluginsAsync(appName, appVersion, null, cancellationToken);
        return all.FirstOrDefault(p => string.Equals(p.Id, pluginId, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<string> DownloadPluginArtifactAsync(
        PluginIndexEntry entry,
        string destinationDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationDirectory);

        Directory.CreateDirectory(destinationDirectory);

        byte[] payload;
        try
        {
            payload = await httpClient.GetByteArrayAsync(entry.DownloadUrl, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"No se pudo descargar el plugin '{entry.Id}' desde {entry.DownloadUrl}.", ex);
        }

        if (!string.IsNullOrWhiteSpace(entry.Sha256))
        {
            var actualHash = Convert.ToHexString(SHA256.HashData(payload));
            if (!string.Equals(actualHash, entry.Sha256.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"El hash SHA-256 del plugin '{entry.Id}' no coincide con el declarado en el índice.");
            }
        }

        var extension = ResolveFileExtension(entry);
        var targetFile = Path.Combine(destinationDirectory, $"{entry.Id}{extension}");
        await File.WriteAllBytesAsync(targetFile, payload, cancellationToken);
        return targetFile;
    }

    private async Task<PluginCatalogIndex?> TryFetchIndexFromUriAsync(Uri uri, CancellationToken cancellationToken)
    {
        HttpResponseMessage? response = null;
        try
        {
            response = await httpClient.GetAsync(uri, cancellationToken);
        }
        catch
        {
            return null;
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            string json;
            try
            {
                json = await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<PluginCatalogIndex>(json, JsonOptions);
            }
            catch
            {
                return null;
            }
        }
    }

    private static string ResolveFileExtension(PluginIndexEntry entry)
    {
        if (entry.Kind == PluginKind.DotNetDll || entry.DownloadUrl.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            return ".dll";
        }

        if (entry.Kind == PluginKind.Skill && entry.DownloadUrl.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
        {
            return ".skill.md";
        }

        return ".plugin.json";
    }
}
