$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force out|Out-Null
$expected='2A188E35425C9251FD79ADB4270B2CF092536F0B9F896675727E5F7CF6AFBEEE'
if((Get-FileHash tools/linklean.exe).Hash -ne $expected){throw 'Unexpected bootstrap'}
cmd /d /c 'tools\linklean.exe <tools\linklean.z0 >out\compiler.exe'
if($LASTEXITCODE -or (Get-FileHash out/compiler.exe).Hash -ne $expected){throw 'Compiler self-build mismatch'}
$common=('channel','files','engine','predict','extra','selection','run','lanes','token','context','parallel','triples','sparse','pulse'|ForEach-Object {[IO.File]::ReadAllText("$pwd\src\$_.z0")}) -join [Environment]::NewLine
foreach($name in 'Pulse','Restore'){
 $mode=[int]($name -eq 'Restore')
 $entry=[IO.File]::ReadAllText("$pwd\src\entry.z0").Replace('finish(w,n,DECODER,RUNSEED)',"pulse(w,n,$mode)").Replace('64000065','64000225')
 [IO.File]::WriteAllText("$pwd\out\$name.z0",$common+[Environment]::NewLine+$entry)
 cmd /d /c "out\compiler.exe <out\$name.z0 >out\$name.exe"
 if($LASTEXITCODE){throw "$name build error $LASTEXITCODE"}
}
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:windows\Prism.ico /platform:x64 /optimize+ /out:out\MiwiPack.exe windows\Pack.cs
if($LASTEXITCODE){throw 'Desktop build failed'}
& .\windows\installer.ps1
