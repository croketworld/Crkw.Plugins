<h1 align="center">Crkw.Plugins</h1>

<p align="center"><b><a href="#es">Español</a> · <a href="#en">English</a></b></p>

---

<a id="es"></a>

## Español

Crkw.Plugins es una biblioteca de .NET para añadir plugins a una aplicación: buscarlos en un catálogo, descargarlos, activarlos y cargarlos sin reiniciar.

> **Primera versión.** Compila y pasan sus 3 pruebas. No está publicada en nuget.org.

[Funciones](#es-funciones) · [Requisitos e instalación](#es-instalacion) · [Uso](#es-uso) · [Compilar y probar](#es-pruebas) · [Estado y límites](#es-estado) · [Créditos y licencia](#es-licencia)

<a id="es-funciones"></a>

### Funciones

- **Catálogo:** lee una lista de plugins en JSON. Si no hay una para tu versión, usa la más reciente.
- **Descarga:** comprueba el archivo cuando el catálogo incluye su huella SHA-256.
- **Plugins instalados:** los guarda en una carpeta y recuerda cuáles están activos.
- **Carga de DLL:** abre plugins de .NET y puede descargarlos de la memoria.
- **Interfaces de C#:** genera el código de una interfaz a partir de la descripción de una API.

Distingue cinco tipos: DLL de .NET, skills, servidores MCP, API HTTP y canales web.

<a id="es-instalacion"></a>

### Requisitos e instalación

Necesitas el [SDK de .NET 11](https://dotnet.microsoft.com/download). Añade el proyecto a tu solución:

```bash
git clone https://github.com/croketworld/Crkw.Plugins.git
dotnet add TuApp.csproj reference Crkw.Plugins/src/Crkw.Plugins/Crkw.Plugins.csproj
```

<a id="es-uso"></a>

### Uso

Consultar el catálogo y descargar un plugin:

```csharp
using Crkw.Plugins.Catalog;
using Crkw.Plugins.Storage;

using var http = new HttpClient();
var catalog = new PluginIndexClient(http);
var plugins = await catalog.ListPluginsAsync("CroketAI", "1.0.0");
var file = await catalog.DownloadPluginArtifactAsync(plugins[0], "descargas");

var store = new LocalPluginStore("plugins");
var installed = store.ImportLocalFile(file);
store.SetEnabled(installed.Manifest.Id, false);
```

Si no indicas otra dirección, usa el catálogo de [CroketAI-Plugins](https://github.com/croketworld/CroketAI-Plugins).

Un plugin en DLL debe implementar `ICrkwPlugin`. Se carga con `HotReloadDllPluginLoader`:

```csharp
using Crkw.Plugins.Loading;

using var loader = new HotReloadDllPluginLoader();
var loaded = loader.LoadFromDll("plugins/MiPlugin.dll");
```

Una DLL se ejecuta con los mismos permisos que tu aplicación. Carga solo plugins de confianza.

<a id="es-pruebas"></a>

### Compilar y probar

```bash
dotnet test Crkw.Plugins.slnx
```

<a id="es-estado"></a>

### Estado y límites

- La biblioteca guarda y describe skills, servidores MCP y API, pero no los ejecuta: eso le toca a tu aplicación.
- Si el catálogo no incluye la huella SHA-256, la descarga no se comprueba.
- Los plugins no se ejecutan aislados.

<a id="es-licencia"></a>

### Créditos y licencia

Creado por [CroketWorld](https://croket.tech). El repositorio no incluye una licencia. Puedes leer el código, pero no hay permiso escrito para reutilizarlo; si te interesa, pregunta antes.

---

<a id="en"></a>

## English

Crkw.Plugins is a .NET library for adding plugins to an app: finding them in a catalogue, downloading them, enabling them and loading them without restarting.

> **First version.** It builds and its 3 tests pass. It is not published on nuget.org.

[Features](#en-features) · [Requirements and installation](#en-installation) · [Usage](#en-usage) · [Building and testing](#en-testing) · [Status and limitations](#en-status) · [Credits and licence](#en-licence)

<a id="en-features"></a>

### Features

- **Catalogue:** it reads a list of plugins in JSON. If there is none for your version, it uses the latest one.
- **Download:** it checks the file when the catalogue includes its SHA-256 hash.
- **Installed plugins:** it keeps them in a folder and remembers which ones are enabled.
- **DLL loading:** it opens .NET plugins and can unload them from memory.
- **C# interfaces:** it generates the code of an interface from an API's description.

It handles five types: .NET DLLs, skills, MCP servers, HTTP APIs and web channels.

<a id="en-installation"></a>

### Requirements and installation

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download). Add the project to your solution:

```bash
git clone https://github.com/croketworld/Crkw.Plugins.git
dotnet add YourApp.csproj reference Crkw.Plugins/src/Crkw.Plugins/Crkw.Plugins.csproj
```

<a id="en-usage"></a>

### Usage

Reading the catalogue and downloading a plugin:

```csharp
using Crkw.Plugins.Catalog;
using Crkw.Plugins.Storage;

using var http = new HttpClient();
var catalog = new PluginIndexClient(http);
var plugins = await catalog.ListPluginsAsync("CroketAI", "1.0.0");
var file = await catalog.DownloadPluginArtifactAsync(plugins[0], "downloads");

var store = new LocalPluginStore("plugins");
var installed = store.ImportLocalFile(file);
store.SetEnabled(installed.Manifest.Id, false);
```

Unless you give another address, it uses the [CroketAI-Plugins](https://github.com/croketworld/CroketAI-Plugins) catalogue.

A DLL plugin must implement `ICrkwPlugin`. Load it with `HotReloadDllPluginLoader`:

```csharp
using Crkw.Plugins.Loading;

using var loader = new HotReloadDllPluginLoader();
var loaded = loader.LoadFromDll("plugins/MyPlugin.dll");
```

A DLL runs with the same permissions as your app. Only load plugins you trust.

<a id="en-testing"></a>

### Building and testing

```bash
dotnet test Crkw.Plugins.slnx
```

<a id="en-status"></a>

### Status and limitations

- The library stores and describes skills, MCP servers and APIs, but it does not run them: that is up to your app.
- If the catalogue does not include the SHA-256 hash, the download is not checked.
- Plugins do not run in isolation.

<a id="en-licence"></a>

### Credits and licence

Created by [CroketWorld](https://croket.tech). The repository does not include a licence. You can read the code, but there is no written permission to reuse it; if you are interested, ask first.
