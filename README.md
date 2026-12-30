# Navisworks Connection — Dynamo for Navisworks 2026

Dynamo nodes for Autodesk Navisworks Manage/Simulate 2026. A small add-in inside Navisworks
exposes the Navisworks .NET API over a local named pipe; a netstandard2.0 Dynamo package
(`Navisworks`) talks to it from Dynamo Sandbox 2.x/3.x/4.x, Dynamo for Revit and Dynamo
for Civil 3D.

In the Dynamo library the nodes are grouped under the **Navisworks** root, one folder per area:

```
Navisworks
├── Session       Session.Connect · Session.List
├── Document      Document.Info
├── Selection     Selection.Current
├── FindItems     FindItems.ByProperty
├── Properties    Properties.Get
└── SelectionSets SelectionSets.Create · SelectionSets.List
```

How the library layout is produced:

- `bin/NavisworksConnection.Client_DynamoCustomization.xml` — Dynamo resolves library customization as
  `{assembly file name}_DynamoCustomization.xml` **next to the DLL** (not in `extra/`). It maps every
  node namespace to the root category `Navisworks`; Dynamo groups nodes by category and then by class
  name, so the folders (Session, Document, …) come from the node class names.
- Shared types (`NavisSession`, `ModelItemRef`, `PropertyItem`, `SelectionSetInfo`, `SelectionSetResult`)
  live in `NavisworksConnection.Client.Model.dll`, which is **not** a node library: Dynamo only lists
  the public types of node-library assemblies, so they never appear as nodes.
- On the canvas, nodes keep the `Class.Method` title (`Document.Info`, `SelectionSets.Create`, …).

### How to find the nodes in Dynamo

- **Library panel:** scroll down to **Add-ons → Navisworks** (the Add-ons section sits at the end of the
  category list, after the built-in categories). Expand it to see the folders Session, Document,
  Selection, FindItems, Properties and SelectionSets.
- **Search box:** type a node name, for example `Session.Connect`, `Document.Info`, `FindItems`,
  `Properties.Get` or `SelectionSets.Create`. Searching the product name `Navisworks` also finds every
  node (each node description mentions Navisworks); searching a package/folder name alone does not.
- **Sample graph:** open `samples\F1_Connect_And_Info.dyn` — it already wires `Session.Connect`,
  `Document.Info`, `Selection.Current` and `SelectionSets.List`.

**Status: F1 (spike) complete and verified against Navisworks Manage 2026.3.** See
[Roadmap](#roadmap) for the remaining phases.

## Quick install (v0.1.1 release ZIPs)

Download the artifacts from the [Releases](https://github.com/Diego-Arrieta/NavisworksConnection/releases) page:

1. **Dynamo package — `NavisworksConnection-v0.1.1.zip`**
   Unzip it so that the `Navisworks` folder sits directly inside your Dynamo `packages`
   folder (`%AppData%\Dynamo\Dynamo Core\<version>\packages`, `...\Dynamo Revit\<version>\packages`,
   or `%AppData%\Autodesk\C3D <year>\Dynamo\<version>\packages`), or use Dynamo →
   **Packages → Install from file…**.
2. **Navisworks add-in — `NavisworksConnection-Addin-v0.1.1.msi` (recommended) or `NavisworksConnection-Addin-v0.1.1.zip`**
   - **MSI:** double-click it. It is a per-user install (no administrator rights) and installs the
     bundle into `%AppData%\Autodesk\ApplicationPlugins\NavisworksConnection.bundle`. Uninstall from
     Windows Settings → Apps (**Navisworks Connection Add-in**).
   - **ZIP:** unzip `NavisworksConnection.bundle` into `%AppData%\Autodesk\ApplicationPlugins\`
     (per-user) or `C:\ProgramData\Autodesk\ApplicationPlugins\` (all users).
3. Open Navisworks 2026 with a model — the connection starts automatically with Navisworks (the
   **Navisworks Connection** button in the Add-ins ribbon and its dock pane remain as diagnostics).
4. Open Dynamo (3.x or 2.x), connect `Session.Connect` to the other Navisworks nodes and run.

> **Windows Tip:** if Windows flags a downloaded ZIP/MSI as coming from the internet, right-click
> it → **Properties → Unblock** before extracting/running.

Release artifacts (Dynamo package ZIP, add-in ZIP and per-user MSI) are produced by
`scripts\Package-Release.ps1`, which builds, stages and packages everything into `artifacts\`
(the MSI is built with the WiX tool pinned in `dotnet-tools.json`; the script runs
`dotnet tool restore` automatically).

```
Dynamo host (net48 / net8 / net10)          Navisworks 2026 (net48)
┌────────────────────────────────────┐      ┌──────────────────────────────────┐
│ Navisworks package                 │ JSON │ Navisworks Connection add-in     │
│  NavisworksConnection.Client.dll   │◀────▶│  pipe server + UI dispatcher     │
│  NavisworksConnection.Client.Core  │ pipe │  NavisworksConnection.Plugin.dll │
│  NavisworksConnection.Contract     │      │  → Autodesk.Navisworks.Api       │
└────────────────────────────────────┘      └──────────────────────────────────┘
```

## Repository layout

| Path | What it is |
|---|---|
| `src/NavisworksConnection.Contract` | netstandard2.0: wire protocol, DTOs, operation ids, framing (no dependencies) |
| `src/NavisworksConnection.Client.Core` | netstandard2.0: pipe transport, session discovery, typed calls |
| `src/NavisworksConnection.Client.Model` | netstandard2.0: shared types used by the nodes (NavisSession, ModelItemRef, PropertyItem, SelectionSetInfo/Result); not a node library |
| `src/NavisworksConnection.Client` | netstandard2.0: ZeroTouch Dynamo nodes (one assembly for Dynamo 2.x, 3.x and 4.x; only node classes) |
| `src/NavisworksConnection.Plugin` | net48: Navisworks add-in (pipe server, UI-thread dispatcher, operations, dock pane) |
| `tests/NavisworksConnection.Tests` | xUnit: framing, client against a fake pipe server, node usability architecture tests |
| `package/pkg.json` | Dynamo package manifest |
| `installer/NavisworksConnection.Addin.wxs` | WiX source of the per-user add-in MSI |
| `dotnet-tools.json` | pins the `wix` tool used to build the MSI |
| `artifacts/NavisworksConnection` | staged package (generated by the build, git-ignored) |

## Requirements

- Autodesk Navisworks **Manage or Simulate 2026** (API v23) for the plugin.
- .NET SDK 10 or later.
- Visual Studio 2022+ optional (F5 debugging of the plugin).

## Developer setup (each developer uses their own Navisworks installation)

No Autodesk binaries are committed to this repository. The plugin project resolves the
Navisworks DLLs from a local installation through the MSBuild property `NavisworksDir`
(default `C:\Program Files\Autodesk\Navisworks Manage 2026\`). Override it in any of these ways:

1. Environment variable `NavisworksDir`.
2. A `NavisworksConnection.local.props` file at the repository root (git-ignored):

   ```xml
   <Project>
     <PropertyGroup>
       <NavisworksDir>D:\Apps\Autodesk\Navisworks Manage 2026\</NavisworksDir>
     </PropertyGroup>
   </Project>
   ```

   Start from `NavisworksConnection.local.props.example`.
3. Command line: `dotnet build src\NavisworksConnection.Plugin -p:NavisworksDir="D:\...\Navisworks Manage 2026\"`.

If the folder does not contain `Autodesk.Navisworks.Api.dll`, the build stops with an
actionable error.

### Build and test

```powershell
# Everything that does not need Navisworks (also what CI builds):
dotnet build NavisworksConnection.CI.slnf -c Release
dotnet test  NavisworksConnection.CI.slnf -c Release

# The plugin (needs a local Navisworks 2026 installation):
dotnet build src\NavisworksConnection.Plugin\NavisworksConnection.Plugin.csproj -c Release
```

### Install the plugin locally

Option A — per-user bundle (no administrator rights):

```powershell
$bin = "$env:APPDATA\Autodesk\ApplicationPlugins\NavisworksConnection.bundle\Contents\2026"
New-Item -ItemType Directory -Force -Path $bin | Out-Null
Copy-Item src\NavisworksConnection.Plugin\bin\Release\net48\NavisworksConnection.Plugin.dll $bin -Force
Copy-Item src\NavisworksConnection.Plugin\bin\Release\net48\NavisworksConnection.Contract.dll $bin -Force
# PackageContents.xml as shown in docs/package-contents.xml
```

Option B — machine `Plugins` folder (needs write access to Program Files):

```powershell
dotnet build src\NavisworksConnection.Plugin -c Release -p:DeployToNavisworks=true
# copies to <NavisworksDir>Plugins\NavisworksConnection\
```

### Start the connection in Navisworks

The connection **starts automatically when Navisworks opens**: the add-in contains an
`EventWatcherPlugin` (the plugin type Navisworks loads eagerly at startup) that starts the pipe
server and publishes `%AppData%\NavisworksConnection\sessions\{pid}.json` (pipe name +
per-session token). Just open Navisworks 2026 with your model and run the Dynamo graph.

Fallbacks / diagnostics:

- click **Navisworks Connection** in the Add-ins ribbon, or open the **Navisworks Connection**
  dock pane (shows `Connection: running`, the pipe name and the operations served), or
- launch with the command line switch:
  `Roamer.exe -OpenFile "model.nwd" -ExecuteAddInPlugin "NavisworksConnection.Plugin.NWCN"`.

If `Session.Connect` reports "No Navisworks session found", Navisworks is closed or was opened
before the add-in was installed: restart Navisworks (or click the ribbon button).

### Install the Dynamo package

The build stages the package in `artifacts\NavisworksConnection` (`pkg.json`, `bin\`, `extra\`).
For local testing copy that folder to `%AppData%\Dynamo\Dynamo Core\<version>\packages\`
(or `...\Dynamo Revit\<version>\packages\`) and restart Dynamo; for distribution use
`Packages → Install from file…` or publish it to the Package Manager.

### Dynamo Sandbox (compatible version: 3.7.0)

Dynamo Sandbox 3.7.0 is the same engine as Dynamo for Revit/Civil 3D 2026. Download it from
GitHub Releases and extract the zip (it includes `DynamoSandbox.exe` and the headless
`DynamoCLI.exe`):

```text
https://github.com/DynamoDS/Dynamo/releases/download/v3.7.0/DynamoCoreRuntime3.7.0.zip
```

Dynamo Sandbox reads packages from `%AppData%\Dynamo\Dynamo Core\3.7\packages\` (the same folder
used by this repository's local install). Run the F1 sample graph headless while Navisworks is
open with the connection started:

```powershell
# Navisworks side (in another shell or started from the GUI):
#   Roamer.exe -OpenFile "model.nwd" -ExecuteAddInPlugin "NavisworksConnection.Plugin.NWCN"
DynamoCLI.exe -o samples\F1_Connect_And_Info.dyn -v verbose.xml
```

The verbose XML contains the evaluated outputs (`Session.Connect` → session, `Document.Info` →
dictionary, `Selection.Current` → items, `SelectionSets.List` → sets). `samples\make-f1-graph.ps1`
regenerates the `.dyn` file.

## F1 nodes (Dynamo library: `Navisworks` → folder)

| Folder | Node | What it does |
|---|---|---|
| Session | `Session.Connect(titleFilter = "")` | Connects to the running Navisworks session (optional filter when several are open). |
| Session | `Session.List()` | Lists the sessions with the connection active (`pid: document`). |
| Document | `Document.Info(session)` | Title, file name, units, model count, model names and document stamp. |
| Selection | `Selection.Current(session)` | Items currently selected in Navisworks. |
| FindItems | `FindItems.ByProperty(session, category, property, value, ignoreCase = true)` | Find Items equivalent. Uses the names shown in the Properties panel; internal names are accepted as fallback. |
| Properties | `Properties.Get(session, item)` | All properties of an item as `Category.Property = Value` entries (with internal names). |
| SelectionSets | `SelectionSets.Create(session, name, items)` | Creates a selection set, or replaces an existing set with the same name (upsert). |
| SelectionSets | `SelectionSets.List(session)` | Lists the selection sets, search sets and folders of the document. |

`ModelItemRef` and `PropertyItem` have readable `ToString()` values for Watch nodes.

## Verified against Navisworks Manage 2026.3 (sample `gatehouse_pub.nwd`)

- Session discovery, handshake and `Document.Info` (units `Millimeters`, 1 model).
- `Selection.Current` with an item selected in the viewport.
- `FindItems.ByProperty` by display name (`Elemento.Tipo = PolyFace Mesh`: 718 items) and by
  internal name (`LcOaNode.LcOaSceneBaseClassUserName`: 718 items); unknown category returns 0.
- `Properties.Get`: 32 properties with internal names.
- `SelectionSets.Create` twice: `Created` then `Updated` (no duplicates); `SelectionSets.List`
  shows the set.
- **Dynamo 3.7.0.11575 (DynamoCoreRuntime 3.7.0, `DynamoCLI.exe`)**: package `Navisworks 0.1.1`
  loaded from `packages\Navisworks` (library root `Navisworks` with folders Session, Document,
  Selection, FindItems, Properties, SelectionSets), and `samples\F1_Connect_And_Info.dyn` evaluated
  against the live Navisworks session: `Session.Connect` → `Navisworks: gatehouse_pub.nwd`,
  `Document.Info` → dictionary with `Units: Millimeters`, `ModelCount: 1`, `Selection.Current` →
  selected item, `SelectionSets.List` → `glass [Selection Set]`.

## Tests and CI

`dotnet test NavisworksConnection.CI.slnf` runs framing tests, client tests against an in-process fake
pipe server, and usability architecture tests (every exported node must have XML documentation,
follow the `<Entity>.<Operation>` grammar, have a read counterpart for writes, avoid untyped
`object` parameters, return a value and declare optional defaults). CI runs the same solution
filter; the plugin is built locally because it needs a Navisworks installation.

## Roadmap

F1 (this milestone) is the vertical slice. Next phases (see the plan): F2 read core (full tree,
complete search builder, tessellation via ComApi), F3 write core (sets editing, appearance,
viewpoints, clash), F4 TimeLiner/QTO/export, F5 installer, samples, Package Manager release.

## License

MIT
