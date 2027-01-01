# Build from a clean subset. Never switch platforms or rewrite settings in the working project.
param(
    [Parameter(Mandatory)][string]$ProjectPath,
    [Parameter(Mandatory)][string]$Editor,
    [switch]$StageOnly
)
$ErrorActionPreference='Stop'
$repo=(Resolve-Path "$PSScriptRoot/../..").Path
$stage=[IO.Path]::GetFullPath($ProjectPath)
$marker=Join-Path $stage 'DojoAndroid.stage'
if (!(Test-Path -LiteralPath $Editor -PathType Leaf)) { throw 'Unity Editor missing' }
if ((Test-Path -LiteralPath $stage) -and !(Test-Path -LiteralPath $marker) -and (Get-ChildItem -Force -LiteralPath $stage)) {
    throw 'Choose a new, empty directory for the Android build.'
}
New-Item -ItemType Directory -Path $stage -Force | Out-Null
Set-Content -LiteralPath $marker -Value 'Moonwell Android staging project'
$inputs=@(
    'Assets/Scripts/Dojo3D','Assets/Resources/Dojo3D','Assets/Resources/DojoMobile',
    'Assets/Resources/DojoRules','Assets/Settings','Assets/Scenes/MoonwellDojo3D.unity',
    'Assets/Editor/DojoAndroidBuild.cs'
)
$paths=$inputs+@($inputs|ForEach-Object { "$_.meta" })+@(
    'Assets/Scenes.meta','Assets/Editor.meta','Assets/Scripts.meta','Assets/Resources.meta',
    'Assets/Resources/Moonwell.meta','Assets/Resources/Moonwell/Audio.meta',
    'Assets/Resources/Moonwell/Audio','ProjectSettings','Packages/manifest.json','Packages/packages-lock.json'
)
$files=@(git -C $repo -c core.quotepath=false ls-files --cached --others --exclude-standard -- @paths)
if ($LASTEXITCODE -or !$files.Count) { throw 'Could not enumerate project sources' }
# Each weapon kit declares its own sound bank. Copy only referenced clips from the shared library.
$audio=@{}
foreach ($file in $files) {
    if ($file -notlike 'Assets/Resources/DojoRules/*.json') { continue }
    $config=Get-Content -LiteralPath (Join-Path $repo $file) -Raw -Encoding UTF8 | ConvertFrom-Json
    if (!$config.rig) { continue }
    foreach ($sound in $config.sounds) {
        $audio["Assets/Resources/$($sound.path)"]=$true
    }
}
foreach ($file in $files) {
    if ($file -match '/Fossil(Rim|Paint)\.(png|shader)') { continue }
    if ($file -like 'Assets/Resources/Moonwell/Audio/*') {
        $stem=$file -replace '\.meta$','' -replace '\.[^./]+$',''
        if (!$audio.ContainsKey($stem)) { continue }
    }
    $dest=Join-Path $stage $file
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest)) | Out-Null
    Copy-Item -LiteralPath (Join-Path $repo $file) -Destination $dest -Force
}
# The MCP editor integration needs additional DLLs from the full project.
# Do not import it (or the editor-only DLLs) into this standalone scene.
foreach ($packageFile in @('manifest.json','packages-lock.json')) {
    $manifestPath=Join-Path $stage "Packages/$packageFile"
    $manifest=Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($manifest.dependencies.PSObject.Properties['com.ivanmurzak.unity.mcp']) {
        $manifest.dependencies.PSObject.Properties.Remove('com.ivanmurzak.unity.mcp')
        $json=$manifest | ConvertTo-Json -Depth 64
        [IO.File]::WriteAllText($manifestPath,$json,[Text.UTF8Encoding]::new($false))
    }
}
if ($StageOnly) { return }
$log=Join-Path $stage 'DojoAndroidBuild.log'
$process=Start-Process -FilePath $Editor -ArgumentList @(
    '-batchmode','-quit','-projectPath',('"{0}"' -f $stage),'-buildTarget','Android',
    '-logFile',('"{0}"' -f $log),'-executeMethod','Moonwell.Dojo3D.Editor.DojoAndroidBuild.Run'
) -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode) { throw "Android build failed. See $log" }
Get-Item -LiteralPath (Join-Path $stage 'Build/Moonwell-Dojo3D-Android-v3.apk')
