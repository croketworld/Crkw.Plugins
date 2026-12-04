using System.Text.Json.Serialization;

namespace Crkw.Plugins.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PluginKind
{
    DotNetDll = 0,
    Skill = 1,
    McpServer = 2,
    HttpApi = 3,
    WebChannel = 4
}

public sealed record PluginApiEndpoint(
    string Name,
    string HttpMethod,
    string Path,
    string Description,
    string? RequestBodySchema = null,
    string? ResponseSchema = null);

public sealed record PluginManifest(
    string Id,
    string Name,
    string Version,
    PluginKind Kind,
    string Description,
    string Author = "CroketWorld",
    string? EntryPoint = null,
    string? BaseUrl = null,
    string? McpTransport = null,
    List<string>? McpArguments = null,
    List<string>? ChatCommands = null,
    List<PluginApiEndpoint>? Endpoints = null,
    string? Sha256 = null);

public sealed record PluginIndexEntry(
    string Id,
    string Name,
    string Version,
    PluginKind Kind,
    string Description,
    string DownloadUrl,
    string? ManifestUrl = null,
    string? Sha256 = null,
    string Author = "CroketWorld",
    List<string>? ChatCommands = null);

public sealed record PluginCatalogIndex(
    string AppName,
    string AppVersion,
    DateTimeOffset UpdatedAtUtc,
    List<PluginIndexEntry> Plugins);

public sealed record InstalledPluginRecord(
    PluginManifest Manifest,
    string LocalPath,
    bool IsEnabled,
    DateTimeOffset InstalledAtUtc);

public sealed record PluginExecutionContext(
    string Command,
    string Arguments,
    string? WorkingDirectory = null,
    IReadOnlyDictionary<string, string>? Parameters = null);

public sealed record PluginExecutionResult(
    bool Succeeded,
    string Output,
    string? ErrorMessage = null);

public interface ICrkwPlugin
{
    string Id { get; }
    string Name { get; }
    string Version { get; }
    string Description { get; }
    IReadOnlyList<string> ChatCommands { get; }
    Task<PluginExecutionResult> ExecuteAsync(PluginExecutionContext context, CancellationToken cancellationToken = default);
}
