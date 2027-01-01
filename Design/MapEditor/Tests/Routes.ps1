# Run with PowerShell 7 from any directory. Compiles only the portable core in memory.
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../..").Path
Add-Type -Path (Resolve-Path "$root/Assets/Scripts/Rooms/MoonForge*.cs").Path
$m=[MoonForge.Routes]::Create()
function Assert-Rejected([scriptblock]$operation) {
    try { & $operation } catch { if($_.Exception.GetBaseException() -is [IO.InvalidDataException]) {return}; throw }
    throw 'Invalid data accepted'
}
$c=[MoonForge.Recipe]::new()
$r=$m.Generate($c)
$json=$m.Export($r)
foreach($file in (Get-ChildItem "$root/Design/MapEditor/Routes" -Filter '*.json')){
    $null=$m.Import([IO.File]::ReadAllText($file.FullName))
}
$legacy=$json.Replace('"版本":1','"版本":0').Replace('"算法版本":1','"算法版本":0')
if($m.Export($m.Import($legacy)) -cne $json){throw 'Migration'}
Assert-Rejected { $m.Import($json.Replace('"起点"','"事件"')) }
Assert-Rejected { $m.Import($json.Replace('"算法版本":1','"算法版本":7')) }
$m.Enable('网格地牢',$false)
Assert-Rejected { $m.Import($json) }
$c.模式='冒险路线'
$null=$m.Generate($c)
$m.Enable('网格地牢',$true)
if($m.Export($m.Import($json)) -cne $json){throw 'Restore'}
$m.Register('A',1,$null,$false,[string[]]@('B'))
Assert-Rejected { $m.Require('A') }
$m.Register('B',1,$null,$false,[string[]]@('A'))
Assert-Rejected { $m.Require('B') }
if($m.Dependents('坐标').Count -ne 2){throw 'Dependencies'}
$m.Enable('坐标',$false)
Assert-Rejected { $m.Generate($c) }
$m.Enable('坐标',$true)
$null=$m.Generate($c)
$bad=$m.Generate($c)
$bad.房间[1].出口=@(1)
Assert-Rejected { [MoonForge.RouteCheck]::Validate($bad.房间,$false) }
$c.分支率=101
Assert-Rejected { $m.Generate($c) }
$lines=foreach($mode in $m.Modes){
    $c.模式=$mode
    foreach($seed in 0..999){
        $c.种子=$seed
        $c.分支率=$seed%101
        $c.房间数=8+$seed%29
        $r=$m.Generate($c)
        if($r.Signature() -cne $m.Generate($c).Signature()){throw "Seed $seed"}
        $r.Signature()
    }
}
$folder=[IO.Directory]::CreateDirectory("$root/.cache/MoonForge")
[IO.File]::WriteAllLines("$folder/routes.txt",[string[]]$lines)
"MOONFORGE CORE OK routes=$($lines.Count) missing cycle disable restore migrate invalid replay"
