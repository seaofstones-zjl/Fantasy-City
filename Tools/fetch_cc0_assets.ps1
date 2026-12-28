<#
.SYNOPSIS
    CC0 开源资产（03_art_style_and_model_catalog.md 规范）目录初始化、中转区巡检与魔数校验脚本。
#>
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$dirs = @(
    'Assets\Downloads',
    'Assets\Models\ZombieKit',
    'Assets\Models\City',
    'Assets\Models\Interior',
    'Assets\Models\Survival',
    'Assets\Models\Weapons',
    'Assets\Models\Defense',
    'Assets\Animations\UAL1',
    'Assets\Animations\UAL2',
    'Assets\Audio\Impact',
    'Assets\Audio\UI'
)
foreach ($d in $dirs) {
    $full = Join-Path $projectRoot $d
    if (-not (Test-Path $full)) { New-Item -ItemType Directory -Path $full -Force | Out-Null }
}

$dlRoot = Join-Path $projectRoot 'Assets\Downloads'
$zips = Get-ChildItem $dlRoot -Filter *.zip -ErrorAction SilentlyContinue
Write-Host "=== Assets/Downloads 待解包压缩包: $($zips.Count) 个 ===" -ForegroundColor Cyan
foreach ($z in $zips) { Write-Host "  - $($z.Name) ($([math]::Round($z.Length/1MB, 2)) MB)" }

function Test-GlbMagicHeader([string]$FilePath) {
    if (-not (Test-Path $FilePath)) { return $false }
    if ((Get-Item $FilePath).Length -lt 12) { return $false }
    $b = [System.IO.File]::ReadAllBytes($FilePath)
    return ($b[0] -eq 0x67 -and $b[1] -eq 0x6C -and $b[2] -eq 0x54 -and $b[3] -eq 0x46)
}

$manifest = Get-Content (Join-Path $projectRoot 'Data\assets.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# Assets/Models/LICENSES.md — Quaternius & Kenney CC0 资产校验状态')
$lines.Add('')
$lines.Add("最后巡检时间: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')")
$lines.Add('')
$lines.Add('| 资产 ID | 目标路径 | 状态 | 授权 |')
$lines.Add('| :--- | :--- | :--- | :--- |')

foreach ($a in $manifest.assets) {
    $disk = Join-Path $projectRoot (($a.glb_path -replace '^res://', '') -replace '/', '\')
    $st = if (Test-Path $disk) {
        if (Test-GlbMagicHeader $disk) { "VALID ($([math]::Round((Get-Item $disk).Length/1KB,1)) KB)" } else { 'INVALID_HEADER' }
    } else { 'MISSING (运行时使用风格化低模兜底)' }
    $lines.Add("| ``$($a.id)`` | ``$($a.glb_path)`` | $st | CC0 1.0 |")
}

Set-Content -Path (Join-Path $projectRoot 'Assets\Models\LICENSES.md') -Value ($lines -join "`r`n") -Encoding UTF8
Write-Host "已生成 Assets/Models/LICENSES.md，目录初始化完成。" -ForegroundColor Green
