# Test an existing marker only. Creating it requires an explicit in-game bump 0.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Controller,
    [Parameter(Mandatory)][ValidateRange(1,1000)][int]$StartRevision,
    [Parameter(Mandatory)][ValidateRange(1,50)][int]$Updates
)
$ErrorActionPreference = 'Stop'
$session = & $Controller -Action Status -ReadyTimeoutSeconds 5 | ConvertFrom-Json
if (!$session.ready -or !$session.game.isPaused) { throw 'Expected a managed, paused test world.' }
$log = $session.log
if (!(Select-String -LiteralPath $log -SimpleMatch 'Game was initialized' -Quiet)) { throw 'Still loading.' }

function Invoke-ProbeStep([string]$mod, [string]$action, [int]$revision) {
    $cmd = "ah_cloud_$mod $action"
    $before = (Get-Item -LiteralPath $log).Length
    $argsJson = @{command=$cmd} | ConvertTo-Json -Compress
    $null = & $Controller -Action Command -CommandType GameConsoleCmd -CommandArgsJson $argsJson
    $deadline = [DateTime]::UtcNow.AddSeconds(6)
    do {
        Start-Sleep -Milliseconds 120
        $stream = [IO.File]::Open($log,'Open','Read','ReadWrite')
        try {
            $stream.Position = $before
            $reader = [IO.StreamReader]::new($stream)
            $line = ($reader.ReadToEnd() -split '\r?\n' | Where-Object { $_.Contains("[AH.CloudPoC] ah_cloud_$mod ") } | Select-Object -First 1)
        } finally { $stream.Dispose() }
    } until ($line -or [DateTime]::UtcNow -gt $deadline)
    $bdt = [int][Math]::Ceiling($revision/2)
    $afd = $revision - $bdt
    if (!$line -or !$line.Contains("file=ah-coi-preferences-poc-v1.json exists=True rev=$revision BDT=$bdt AFD=$afd apiFiles=1->1 bytes=")) {
        throw "Unexpected result for $cmd. Inspect the log before continuing. $line"
    }
    $line
}

Invoke-ProbeStep afd show $StartRevision
for ($i=$StartRevision; $i -lt ($StartRevision + $Updates); $i++) {
    $mod = if ($i % 2) { 'afd' } else { 'bdt' }
    Invoke-ProbeStep $mod "bump $i" ($i + 1)
}
Invoke-ProbeStep bdt show ($StartRevision + $Updates)
Invoke-ProbeStep afd show ($StartRevision + $Updates)
