# AGENTS.md — NavisworksConnection

Dynamo package + Navisworks 2026 add-in that exposes the Navisworks .NET API to Dynamo over a
local named pipe (see `README.md`).

## Stack and structure

- `src/NavisworksConnection.Contract` — netstandard2.0, zero dependencies: envelopes, DTOs, operation ids,
  error codes, `FrameIO` (4-byte little-endian length + UTF-8 JSON).
- `src/NavisworksConnection.Client.Core` — netstandard2.0, Newtonsoft.Json: `ConnectionClient`, session
  discovery (`%AppData%\NavisworksConnection\sessions\*.json`).
- `src/NavisworksConnection.Client` — netstandard2.0 ZeroTouch nodes. One assembly loads in Dynamo 2.x
  (net48), 3.x (net8) and 4.x (net10); descriptions come from XML docs. Package name is `Navisworks`;
  node classes live in area sub-namespaces `NavisworksConnection.Client.<Area>` (Session, Document,
  Selection, FindItems, Properties, SelectionSets). `NavisworksConnection.Client_DynamoCustomization.xml`
  is staged next to the DLL in `bin\` (Dynamo only reads `{assembly file name}_DynamoCustomization.xml`
  from the DLL folder) and maps every node namespace to the root category `Navisworks`; Dynamo groups
  by category and then by class name, so the folders come from the class names (do not map to dotted
  `Navisworks.<Area>` categories: the name would appear twice). Shared types (NavisSession,
  ModelItemRef, PropertyItem, SelectionSetInfo/Result) stay in the root namespace and are marked
  live in `src/NavisworksConnection.Client.Model` (assembly `NavisworksConnection.Client.Model`,
  namespace unchanged, NOT listed in pkg.json `node_libraries`): Dynamo lists every public type of a
  node-library assembly as a library entry, so the node library assembly must contain only node
  classes (guarded by `UsabilityTests.SharedTypes_LiveOutsideTheNodeLibraryAssembly`). Every node
  summary must mention "Navisworks" (searchability, guarded by `EveryNode_HasDocumentation`).
- `src/NavisworksConnection.Plugin` — net48 x64 Navisworks add-in (API v23 = Navisworks 2026). References
  Navisworks DLLs from `$(NavisworksDir)` with `Private=false`; never commit or copy them.
- `tests/NavisworksConnection.Tests` — net10.0 xUnit.
- `installer/NavisworksConnection.Addin.wxs` — WiX 4 source of the per-user add-in MSI (`wix` pinned in `dotnet-tools.json`).
- `scripts/Package-Release.ps1` — builds, stages and produces the release artifacts in `artifacts\`:
  Dynamo package ZIP, add-in bundle ZIP and add-in MSI.

## Conventions

- All code, identifiers, XML documentation, tests and commits in **English**.
- `#nullable enable`, `TreatWarningsAsErrors`, `CultureInfo.InvariantCulture`, zero warnings.
- Never hold Navisworks API objects across requests; DTOs only cross the pipe. Items travel as
  index paths (`Document.Models.CreateIndexPath` / `ResolveIndexPath`).
- Every operation runs on the Navisworks UI thread (`OperationRouter` → `UiDispatcher`).
- The bridge auto-starts with Navisworks through `ConnectionBootPlugin : EventWatcherPlugin`
  (`OnLoaded` → `ConnectionRuntime.EnsureStarted()`); do not rely on the user clicking the ribbon.
- Usability is tested: new nodes must pass `UsabilityTests` (XML docs with `<returns name>`,
  `<Entity>.<Operation>` names, write nodes have a List/Get counterpart, no `object` parameters).
- Writes are upserts by name; errors are `ConnectionOperationException` with an `ErrorCodes` value and
  an actionable message.

## Boundaries

- Never add Autodesk binaries, `NavisworksConnection.local.props` or `artifacts/` to git.
- The client assembly must stay free of Dynamo/Navisworks references.
- Do not change wire contract values (`Operations.*`, `ErrorCodes.*`); add new ones instead.

## Verification

- `dotnet build NavisworksConnection.CI.slnf -c Release` — 0 errors, 0 warnings.
- `dotnet test NavisworksConnection.CI.slnf -c Release` — all tests pass.
- `dotnet build src\NavisworksConnection.Plugin\NavisworksConnection.Plugin.csproj -c Release` — needs Navisworks 2026.
- Smoke test: Navisworks 2026 with a model + `-ExecuteAddInPlugin "NavisworksConnection.Plugin.NWCN"`,
  then run the client against the live session.
