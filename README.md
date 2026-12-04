# Crkw.Plugins

Librería **.NET 11 (C# 14)** de **CroketWorld** empaquetada como NuGet (`Crkw.Plugins`) para descubrir, descargar, importar, cargar en caliente y gestionar:

- **Plugins `.NET` (`.dll`)** vía `CollectibleAssemblyLoadContext` (sin bloquear el archivo en disco).
- **Skills** (`.skill.md` / `.plugin.json`).
- **Servidores MCP** (`McpServer`).
- **APIs HTTP y Canales Web** (`HttpApi`, `WebChannel`) con autogeneración de interfaces de contrato C# (`ApiWebContractGenerator`).

## Índices Versionados

`PluginIndexClient` resuelve automáticamente:
1. `indexes/{AppName}-{AppVersion}-plugins.json`
2. *Fallback* automático a `indexes/{AppName}-latest-plugins.json`

## Publicación NuGet

- **Local (`Release`):** copia automática de `.nupkg` y `.snupkg` en `D:\Dev\Packages\nuget\Crkw`.
- **GitHub Packages (privado):** workflow automático en `.github/workflows/publish-nuget.yml`.
