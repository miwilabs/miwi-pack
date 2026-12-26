$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /out:out\Tests.exe /reference:out\MiwiPack.exe windows\Test.cs
if($LASTEXITCODE){throw 'Test compile failed'}
& .\out\Tests.exe
if($LASTEXITCODE){throw 'Test failed'}