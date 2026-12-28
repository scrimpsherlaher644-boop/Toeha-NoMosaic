<#
  一键编译脚本（Toeha Mosaic Off / BepInEx 5 / Unity Mono）

  用法：
    .\build.ps1 -GameDir "D:\Games\Toeha 1.2.1\Game"

  依赖：
    - Windows 自带的 .NET Framework 4.x csc.exe
    - 已安装 BepInEx 5 x64 的游戏目录
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$GameDir,

    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$source = Join-Path $PSScriptRoot "src\Plugin.cs"
if (-not (Test-Path -LiteralPath $source)) { throw "找不到源码：$source" }

$core = Join-Path $GameDir "BepInEx\core"
$managed = Join-Path $GameDir "toeha_Data\Managed"
if (-not (Test-Path -LiteralPath (Join-Path $core "BepInEx.dll"))) {
    throw "目标目录里没有 BepInEx 5：$GameDir`n请先把 BepInEx 5 x64 解压到游戏根目录并启动一次。"
}
if (-not (Test-Path -LiteralPath (Join-Path $managed "UnityEngine.CoreModule.dll"))) {
    throw "找不到 Unity 程序集目录：$managed"
}

$cscCandidates = @(
    (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
    (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
)
$csc = $cscCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) { throw "找不到 .NET Framework 4.x 的 csc.exe。" }

$outDir = Join-Path $PSScriptRoot "src\bin\$Configuration"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$outDll = Join-Path $outDir "ToehaMosaicOff.dll"
$rsp = Join-Path $outDir "compile.rsp"

$refs = New-Object System.Collections.Generic.List[string]
# BepInEx 5 核心与 Harmony
$refs.Add((Join-Path $core "BepInEx.dll"))
$refs.Add((Join-Path $core "0Harmony.dll"))
# Unity 2022.3 Mono 的全部托管程序集（与游戏运行时一致，避免版本错配）
Get-ChildItem -LiteralPath $managed -Filter "*.dll" -File | ForEach-Object {
    $refs.Add($_.FullName)
}

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add("/nologo")
$lines.Add("/target:library")
$lines.Add("/optimize+")
$lines.Add("/debug-")
$lines.Add("/out:`"$outDll`"")
foreach ($r in $refs) {
    $lines.Add("/reference:`"$r`"")
}
$lines.Add("`"$source`"")

# UTF-8 with BOM，safely handle non-ASCII paths in the response file
[System.IO.File]::WriteAllLines($rsp, $lines, (New-Object System.Text.UTF8Encoding($true)))

Write-Host "编译中（GameDir=$GameDir）…" -ForegroundColor Cyan
# /noconfig 只能放在命令行上，不能写进 rsp，否则会加载系统自带 System.* 造成重复引用
& $csc /noconfig /nostdlib+ "@$rsp"
if ($LASTEXITCODE -ne 0) { throw "编译失败，退出码 $LASTEXITCODE" }
if (-not (Test-Path -LiteralPath $outDll)) { throw "没有找到产物：$outDll" }

$plugins = Join-Path $GameDir "BepInEx\plugins"
New-Item -ItemType Directory -Force -Path $plugins | Out-Null
Copy-Item -LiteralPath $outDll -Destination (Join-Path $plugins "ToehaMosaicOff.dll") -Force

Write-Host "完成：$outDll" -ForegroundColor Green
Write-Host "已复制到 $plugins" -ForegroundColor Green
Write-Host "启动游戏后检查 BepInEx\LogOutput.log，应出现：已挂钩 HeroineClothingController.SetActiveMosaic" -ForegroundColor Yellow