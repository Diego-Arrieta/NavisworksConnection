# Generates samples/F1_Connect_And_Info.dyn (hand-written Dynamo 3.x JSON graph).
# Usage: powershell -NoProfile -File samples\make-f1-graph.ps1
$ErrorActionPreference = 'Stop'

function New-Guid32 { return [guid]::NewGuid().ToString('N') }

function New-Node($concreteType, $nodeType, $signature, $inputs, $outputs, $replication, $description, $extra = @{}) {
    $node = [ordered]@{
        ConcreteType     = $concreteType
        NodeType         = $nodeType
        FunctionSignature = $signature
        Id               = New-Guid32
        Inputs           = @($inputs)
        Outputs          = @($outputs)
        Replication      = $replication
        Description      = $description
    }
    foreach ($k in $extra.Keys) { $node[$k] = $extra[$k] }
    return $node
}

function New-Port($name, $description, $usingDefault = $false) {
    return [ordered]@{
        Id                 = New-Guid32
        Name               = $name
        Description        = $description
        UsingDefaultValue = $usingDefault
        Level              = 2
        UseLevels          = $false
        KeepListStructure  = $false
    }
}

function New-Watch {
    $input = New-Port '' 'Node to show output from'
    return [ordered]@{
        ConcreteType = 'CoreNodeModels.Watch, CoreNodeModels'
        WatchWidth   = 320.0
        WatchHeight  = 200.0
        Id           = New-Guid32
        NodeType     = 'ExtensionNode'
        Inputs       = @($input)
        Outputs      = @()
        Replication  = 'Disabled'
        Description  = 'Visualizes a node''s output'
    }
}

$nodes = @()
$connectors = @()
$views = @()

function Add-FunctionNode($signature, $inputSpecs, $outputSpecs, $description, $x, $y, $name) {
    $inputs = @()
    foreach ($spec in $inputSpecs) { $inputs += New-Port $spec[0] $spec[1] $spec[2] }
    $outputs = @()
    foreach ($spec in $outputSpecs) { $outputs += New-Port $spec[0] $spec[1] $false }
    $node = New-Node 'Dynamo.Graph.Nodes.ZeroTouch.DSFunction, DynamoCore' 'FunctionNode' $signature $inputs $outputs 'Auto' $description
    $script:nodes += $node
    $script:views += [ordered]@{ ShowGeometry = $false; Name = $name; Id = $node.Id; IsSetAsInput = $false; IsSetAsOutput = $false; Excluded = $false; X = $x; Y = $y }
    return $node
}

function Connect($fromPort, $toPort) {
    $script:connectors += [ordered]@{ Start = $fromPort.Id; End = $toPort.Id; Id = New-Guid32 }
}

$session = Add-FunctionNode 'NavisworksConnection.Client.Session.Session.Connect@string' @(, @('titleFilter', 'string', $true)) @(, @('session', 'NavisSession')) 'Connects to the running Navisworks session.' -400 0 'Session.Connect'
$info = Add-FunctionNode 'NavisworksConnection.Client.Document.Document.Info@NavisworksConnection.Client.NavisSession' @(, @('session', 'NavisSession', $false)) @(, @('info', 'Dictionary')) 'Reads information about the active document.' -100 -60 'Document.Info'
$selection = Add-FunctionNode 'NavisworksConnection.Client.Selection.Selection.Current@NavisworksConnection.Client.NavisSession' @(, @('session', 'NavisSession', $false)) @(, @('items', 'ModelItemRef[]')) 'Items currently selected in Navisworks.' -100 80 'Selection.Current'
$sets = Add-FunctionNode 'NavisworksConnection.Client.SelectionSets.SelectionSets.List@NavisworksConnection.Client.NavisSession' @(, @('session', 'NavisSession', $false)) @(, @('sets', 'SelectionSetInfo[]')) 'Lists the selection sets of the document.' -100 220 'SelectionSets.List'

Connect $session.Outputs[0] $info.Inputs[0]
Connect $session.Outputs[0] $selection.Inputs[0]
Connect $session.Outputs[0] $sets.Inputs[0]

$watchInfo = New-Watch
$watchSelection = New-Watch
$watchSets = New-Watch
$nodes += $watchInfo; $nodes += $watchSelection; $nodes += $watchSets
$views += [ordered]@{ ShowGeometry = $false; Name = 'Watch'; Id = $watchInfo.Id; IsSetAsInput = $false; IsSetAsOutput = $false; Excluded = $false; X = 220; Y = -60 }
$views += [ordered]@{ ShowGeometry = $false; Name = 'Watch'; Id = $watchSelection.Id; IsSetAsInput = $false; IsSetAsOutput = $false; Excluded = $false; X = 220; Y = 80 }
$views += [ordered]@{ ShowGeometry = $false; Name = 'Watch'; Id = $watchSets.Id; IsSetAsInput = $false; IsSetAsOutput = $false; Excluded = $false; X = 220; Y = 220 }
Connect $info.Outputs[0] $watchInfo.Inputs[0]
Connect $selection.Outputs[0] $watchSelection.Inputs[0]
Connect $sets.Outputs[0] $watchSets.Inputs[0]

$graph = [ordered]@{
    Uuid           = [guid]::NewGuid().ToString()
    IsCustomNode   = $false
    Description    = 'F1 smoke test: connects to Navisworks, reads document info, selection and selection sets.'
    Name           = 'F1_Connect_And_Info'
    ElementResolver = [ordered]@{ ResolutionMap = [ordered]@{} }
    Inputs         = @()
    Outputs        = @()
    Nodes          = $nodes
    Connectors     = $connectors
    Dependencies   = @()
    Bindings       = @()
    View           = [ordered]@{
        Dynamo = [ordered]@{ ScaleFactor = 1.0; HasRunWithoutCrash = $true; IsVisibleInDynamoLibrary = $true; Version = '3.7.0.11575'; RunType = 'Automatic'; RunPeriod = '1000' }
        Camera = [ordered]@{ Name = 'Background Preview'; EyeX = 0.0; EyeY = 0.0; EyeZ = 0.0; LookX = 0.0; LookY = 0.0; LookZ = 0.0; UpX = 0.0; UpY = 0.0; UpZ = 1.0 }
        NodeViews = $views
        Annotations = @()
        X = 0.0; Y = 0.0; Zoom = 1.0
    }
}

$out = Join-Path $PSScriptRoot 'F1_Connect_And_Info.dyn'
[System.IO.File]::WriteAllText($out, ($graph | ConvertTo-Json -Depth 12), (New-Object System.Text.UTF8Encoding($false)))
"written: $out"
