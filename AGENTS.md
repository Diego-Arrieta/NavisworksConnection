# AGENTS.md — NavisBridge

Dynamo package + Navisworks 2026 add-in that exposes the Navisworks .NET API to Dynamo over a
local named pipe (see `README.md`).

## Stack and structure

- `src/NavisBridge.Contract` — netstandard2.0, zero dependencies: envelopes, DTOs, operation ids,
  error codes, `FrameIO` (4-byte little-endian length + UTF-8 JSON).
- `src/NavisBridge.Client.Core` — netstandard2.0, Newtonsoft.Json: `BridgeClient`, session
  discovery (`%AppData%\NavisBridge\sessions\*.json`).
- `src/NavisBridge.Client` — netstandard2.0 ZeroTouch nodes. One assembly loads in Dynamo 2.x
  (net48), 3.x (net8) and 4.x (net10): no DynamoCore/DynamoServices reference, categories come
  from `NavisBridge_DynamoCustomization.xml`, descriptions from XML docs.
- `src/NavisBridge.Plugin` — net48 x64 Navisworks add-in (API v23 = Navisworks 2026). References
  Navisworks DLLs from `$(NavisworksDir)` with `Private=false`; never commit or copy them.
- `tests/NavisBridge.Tests` — net10.0 xUnit.

## Conventions

- All code, identifiers, XML documentation, tests and commits in **English**.
- `#nullable enable`, `TreatWarningsAsErrors`, `CultureInfo.InvariantCulture`, zero warnings.
- Never hold Navisworks API objects across requests; DTOs only cross the pipe. Items travel as
  index paths (`Document.Models.CreateIndexPath` / `ResolveIndexPath`).
- Every operation runs on the Navisworks UI thread (`OperationRouter` → `UiDispatcher`).
- Usability is tested: new nodes must pass `UsabilityTests` (XML docs with `<returns name>`,
  `<Entity>.<Operation>` names, write nodes have a List/Get counterpart, no `object` parameters).
- Writes are upserts by name; errors are `BridgeOperationException` with an `ErrorCodes` value and
  an actionable message.

## Boundaries

- Never add Autodesk binaries, `NavisBridge.local.props` or `artifacts/` to git.
- The client assembly must stay free of Dynamo/Navisworks references.
- Do not change wire contract values (`Operations.*`, `ErrorCodes.*`); add new ones instead.

## Verification

- `dotnet build NavisBridge.CI.slnf -c Release` — 0 errors, 0 warnings.
- `dotnet test NavisBridge.CI.slnf -c Release` — all tests pass.
- `dotnet build src\NavisBridge.Plugin\NavisBridge.Plugin.csproj -c Release` — needs Navisworks 2026.
- Smoke test: Navisworks 2026 with a model + `-ExecuteAddInPlugin "NavisBridge.Plugin.NAVB"`,
  then run the client against the live session.
