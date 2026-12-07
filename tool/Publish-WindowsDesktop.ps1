[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Project,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$ExecutableName,
    [string]$CliProject
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectFile = Get-Item -LiteralPath $Project
$repo = $projectFile.DirectoryName
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
if (Test-Path -LiteralPath $out) { throw "未作成の出力先を指定してください: $out" }

function Publish([string]$File) {
    dotnet publish $File -c Release -r win-x64 -p:PublishAot=true -p:KawattayoLocalRestore=true -p:DebugType=None -p:DebugSymbols=false -o $out
    if ($LASTEXITCODE -ne 0) { throw "配布用ビルドに失敗しました: $File" }
}
Publish $projectFile.FullName
$expected = Join-Path $out ($projectFile.BaseName + '.exe')
if (!(Test-Path -LiteralPath $expected -PathType Leaf)) { throw "EXE が見つかりません: $expected" }
if ($CliProject) {
    Publish $CliProject
    if (!(Test-Path -LiteralPath (Join-Path $out 'Kawattayo-cli.exe') -PathType Leaf)) { throw 'CLIのEXEが見つかりません。' }
}
if ($ExecutableName -and $ExecutableName -ne $projectFile.BaseName) {
    Rename-Item -LiteralPath $expected -NewName ($ExecutableName + '.exe')
}
Copy-Item -LiteralPath (Join-Path $repo 'LICENSE') -Destination $out
Copy-Item -LiteralPath (Join-Path $repo 'docs/user') -Destination (Join-Path $out 'docs') -Recurse
Copy-Item -LiteralPath (Join-Path $repo 'tool/Copy-LegacyData.ps1') -Destination $out
$support = Join-Path $repo 'tool/support-capture'
if (Test-Path -LiteralPath $support -PathType Container) { Copy-Item -LiteralPath $support -Destination $out -Recurse }
Write-Output $out
