using System.Net;
using System.Security.Cryptography;
using System.Text;
using Crkw.Plugins.Catalog;
using Crkw.Plugins.CodeGen;
using Crkw.Plugins.Contracts;
using Crkw.Plugins.Storage;
using Xunit;

namespace Crkw.Plugins.Tests;

public sealed class PluginEcosystemTests
{
    [Fact]
    public async Task PluginIndexClient_ShouldFallbackToLatest_AndVerifySha256OnDownload()
    {
        var manifestBytes = Encoding.UTF8.GetBytes("""{"id":"croket-git-review","name":"Revisor Git","version":"1.0.0","kind":"Skill","description":"Revisa diffs"}""");
        var sha256 = Convert.ToHexString(SHA256.HashData(manifestBytes));

        var latestIndexJson = $$"""
            {
              "appName": "CroketAI",
              "appVersion": "latest",
              "updatedAtUtc": "2026-12-04T06:00:00Z",
              "plugins": [
                {
                  "id": "croket-git-review",
                  "name": "Revisor Git",
                  "version": "1.0.0",
                  "kind": "Skill",
                  "description": "Revisa diffs",
                  "downloadUrl": "https://raw.githubusercontent.com/croketworld/CroketAI-Plugins/main/manifests/croket-git-review.plugin.json",
                  "sha256": "{{sha256}}"
                }
              ]
            }
            """;

        using var handler = new StubHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("CroketAI-9.9.9-plugins.json", StringComparison.OrdinalIgnoreCase))
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            if (path.EndsWith("CroketAI-latest-plugins.json", StringComparison.OrdinalIgnoreCase))
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(latestIndexJson, Encoding.UTF8, "application/json") };
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(manifestBytes) };
        });

        using var http = new HttpClient(handler);
        var client = new PluginIndexClient(http);

        var list = await client.ListPluginsAsync("CroketAI", "9.9.9");
        Assert.Single(list);
        Assert.Equal("croket-git-review", list[0].Id);

        var tempDir = Path.Combine(Path.GetTempPath(), $"crkw_plugins_{Guid.NewGuid():N}");
        try
        {
            var downloaded = await client.DownloadPluginArtifactAsync(list[0], tempDir);
            Assert.True(File.Exists(downloaded));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void LocalPluginStore_ShouldImportJsonManifest_AndPersistEnableDisableState()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"crkw_store_{Guid.NewGuid():N}");
        var srcFile = Path.Combine(Path.GetTempPath(), $"sample_{Guid.NewGuid():N}.plugin.json");
        try
        {
            File.WriteAllText(srcFile, """
                {
                  "id": "mcp-github",
                  "name": "MCP GitHub",
                  "version": "1.0.0",
                  "kind": "McpServer",
                  "description": "Servidor MCP para GitHub",
                  "mcpTransport": "Stdio"
                }
                """);

            var store = new LocalPluginStore(tempDir);
            var imported = store.ImportLocalFile(srcFile);
            Assert.Equal("mcp-github", imported.Manifest.Id);
            Assert.Equal(PluginKind.McpServer, imported.Manifest.Kind);
            Assert.True(imported.IsEnabled);

            store.SetEnabled("mcp-github", false);
            Assert.False(store.IsEnabled("mcp-github"));

            var listed = store.ListInstalled();
            Assert.Single(listed);
            Assert.False(listed[0].IsEnabled);
        }
        finally
        {
            if (File.Exists(srcFile))
            {
                File.Delete(srcFile);
            }

            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void ApiWebContractGenerator_ShouldGenerateTypedInterfaceForHttpApiAndWebChannel()
    {
        var manifest = new PluginManifest(
            "croket-weather-api",
            "Weather API",
            "1.0.0",
            PluginKind.HttpApi,
            "Consulta meteorológica",
            BaseUrl: "https://api.weather.example/v1",
            Endpoints:
            [
                new PluginApiEndpoint("get-forecast", "GET", "/forecast", "Obtiene la previsión"),
                new PluginApiEndpoint("submit-alert", "POST", "/alerts", "Envía una alerta")
            ]);

        var code = ApiWebContractGenerator.GenerateCSharpContract(manifest);
        Assert.Contains("public interface ICroketWeatherApiContract", code, StringComparison.Ordinal);
        Assert.Contains("Task<string> GetForecastAsync(CancellationToken cancellationToken = default);", code, StringComparison.Ordinal);
        Assert.Contains("Task<string> SubmitAlertAsync(string? jsonPayload = null, CancellationToken cancellationToken = default);", code, StringComparison.Ordinal);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}
