# MEMORY.md — NavisworksConnection

## Current state (F1 complete, 2026-12-30)

- Repo scaffolded with Contract / Client.Core / Client (netstandard2.0) / Plugin (net48) / Tests (net10).
- 8 nodes exported: Session.Connect, Session.List, Document.Info, Selection.Current,
  FindItems.ByProperty, Properties.Get, SelectionSets.Create, SelectionSets.List.
- 18 tests pass; CI solution filter `NavisworksConnection.CI.slnf` builds 0 warnings; plugin builds against
  Navisworks Manage 2026.3 (API 23.3.1460.83, Newtonsoft 13.0.3 shipped with Navisworks).
- Verified end-to-end on real Navisworks 2026.3 GUI (gatehouse_pub.nwd): see README "Verified".
- Verified in Dynamo 3.7.0.11575 (Dynamo Sandbox 3.7.0, `DynamoCLI.exe`): package loaded from
  `%AppData%\Dynamo\Dynamo Core\3.7\packages\Navisworks Connection` and `samples\F1_Connect_And_Info.dyn`
  evaluated against the live Navisworks session. Sandbox extracted at `C:\Users\User\tools\DynamoSandbox3.7`.

## Key decisions

- Client is a single netstandard2.0 assembly (covers net48/net8/net10 hosts); no DynamoCore
  reference, so no `[NodeName]` attributes — categories via DynamoCustomization.xml, docs via XML.
- JSON via Newtonsoft (already present in both Navisworks and Dynamo hosts); plugin references
  Navisworks' own Newtonsoft with Private=false.
- Model items cross the pipe as index paths (`CreateIndexPath`/`ResolveIndexPath`).
- `Document.SelectionSets.AddCopy` creates an unnamed set; name it with `EditDisplayName` on the
  last root child. Upsert = remove existing non-group set with same name, then add + name.
- FindItems tries display names first (`HasPropertyByDisplayName`), falls back to internal names
  (`HasPropertyByName`) when there are no matches; unknown names return 0, never throw.
- Navisworks 2026 UI here is Spanish: category "Item" displays as "Elemento", "Name" as "Tipo".
- Dynamo package name is `Navisworks` (folder in packages = `Navisworks`). Node classes live in area
  sub-namespaces `NavisworksConnection.Client.<Area>` (Session, Document, Selection, FindItems,
  Properties, SelectionSets). ZeroTouch FunctionSignature is therefore
  `NavisworksConnection.Client.<Area>.<Class>.<Method>@...` (e.g.
  `NavisworksConnection.Client.Document.Document.Info@NavisworksConnection.Client.NavisSession`).
- Library customization (from Dynamo source `LibraryCustomization.cs`): Dynamo reads
  `{assembly file name}_DynamoCustomization.xml` NEXT TO THE DLL (`bin\NavisworksConnection.Client_DynamoCustomization.xml`);
  a file in `extra\` or with the package name is ignored. The XML maps every node namespace to the
  single root category `Navisworks`; Dynamo 3.7 groups by category then by CLASS NAME, so the folders
  (Session, Document, …) come from the class names. Mapping to `Navisworks.<Area>` produced a
  duplicated name (SelectionSets > SelectionSets); mapping the root namespace created a second
  `NavisworksConnection > Client` tree.
- Shared types (NavisSession, ModelItemRef, PropertyItem, SelectionSetInfo/Result) live in the separate
  assembly `NavisworksConnection.Client.Model` (namespace `NavisworksConnection.Client` unchanged,
  `InternalsVisibleTo("NavisworksConnection.Client")`, not in `node_libraries`): Dynamo lists every
  public type of a node-library assembly in the library, and `[IsVisibleInDynamoLibrary(false)]` on a
  class did NOT hide those entries in Dynamo 3.7 (tried with DynamoServices 2.19.5 compile-only; removed).
  Keeping the node library assembly with only node classes hides them for good.
- Node search matches node names and descriptions, not the package name: every node summary mentions
  "Navisworks" (test-enforced); README has a "How to find the nodes in Dynamo" section.
- Library icons come from satellite assemblies `{Assembly}.customization.dll` next to the DLL (not used yet).
- DynamoNTS has the same latent issue: its `*_DynamoCustomization.xml` is only in `extra\`.

## Pitfalls

- `-ExecuteAddInPlugin "NavisworksConnection.Plugin.NWCN"` works on the Roamer command line (plugin id =
  `<PluginName>.<DeveloperId>`); the dock pane is created by the add-in and auto-starts the connection.
- Auto-start: `EventWatcherPlugin` is the only Navisworks plugin type loaded eagerly at application
  start (same mechanism as pyNavis BootPlugin). `ConnectionBootPlugin` (`NavisworksConnection.Boot.NWCN`)
  calls `ConnectionRuntime.EnsureStarted()` in `OnLoaded()` and `Shutdown()` in `OnUnloading()`.
  Verified: Roamer launched with only `-OpenFile` publishes `sessions\{pid}.json` and DynamoCLI
  evaluates the graph against it. AddInPlugin/dock pane stay as manual fallbacks.
- Bundle manifests: UTF-8 **without BOM** (`%AppData%\Autodesk\ApplicationPlugins\NavisworksConnection.bundle`,
  `Contents\2026\...`, `SeriesMin/Max="Nw23"`).
- `UiDispatcher` must capture the UI dispatcher from the UI thread (AddInPlugin.Execute /
  DockPanePlugin.CreateControlPane). Automated (`NavisworksApplication`) mode has no pumping
  dispatcher, so use the GUI + command line switch for smoke tests.
- Shell-launched Roamer.exe dies when the launching shell command ends: keep launch + checks in
  one script, or use a persistent session.
- `ConnectionRuntime.EnsureStarted` must tolerate a null/not-ready `Application.ActiveDocument`.
- MSI: WiX 4.0.5 (v7 requires the OSMF EULA), pinned in `dotnet-tools.json`; per-user package installs into
  `AppDataFolder\Autodesk\ApplicationPlugins\NavisworksConnection.bundle`. Must declare explicitly
  `ALLUSERS=2` + `MSIINSTALLPERUSER=1` (Scope="perUser" alone left the Property table without them),
  `Language="1033"` (default gave ProductLanguage 0) and `AllowSameVersionUpgrades="yes"`.
  Wizard UI: `WixUI_Minimal` from `WixToolset.UI.wixext/4.0.5` (`wix extension add`, build with
  `-ext WixToolset.UI.wixext`); WixUI_Minimal already defines ARPNOMODIFY (do not redeclare).
  ProductCode is generated per build: uninstall old test MSIs by ProductCode before comparing entries.
  Verified: msiexec /i (exit 0), one Apps entry, uninstall removes bundle, reinstall + live Dynamo run OK.
