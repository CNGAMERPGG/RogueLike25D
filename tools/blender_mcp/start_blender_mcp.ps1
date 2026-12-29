param(
    [switch]$Background,
    [int]$Port = 9876
)

$ErrorActionPreference = "Stop"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$blender = "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
$script = Join-Path $root "tools\blender_mcp\start_blender_mcp.py"

if (-not (Test-Path -LiteralPath $blender)) {
    throw "Blender executable not found at $blender"
}
if (-not (Test-Path -LiteralPath $script)) {
    throw "MCP startup script not found at $script"
}

$env:BLENDER_MCP_HOST = "127.0.0.1"
$env:BLENDER_MCP_PORT = [string]$Port
$args = @()
if ($Background) {
    $args += "--background"
}
$args += @("--python", $script)
& $blender @args
