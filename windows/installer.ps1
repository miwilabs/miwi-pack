# Modified for Prism 0.3.0. Original under Apache-2.0. Changes under PolyForm-Noncommercial-1.0.0.
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot\..\out"
try{
$wi=New-Object -ComObject WindowsInstaller.Installer
$dest="$pwd\MIWI-Pack-Prism-0.3.0-x64.msi"
$db=$wi.OpenDatabase($dest,3)
function Invoke-MsiSql([string]$sql) {
  $view=$db.OpenView($sql)
  try{$view.Execute()}finally{$view.Close()}
}
function New-MsiTable([string]$name,[string]$fields,[string]$key){
 $sql=($fields.Split(',')|ForEach-Object {$column,$kind=$_ -split ':',2; ('~'+$column+'~ '+$kind)}) -join ', '
 Invoke-MsiSql (("CREATE TABLE ~$name~ ($sql PRIMARY KEY ~$key~)").Replace('~',[char]96))
}
function Add-MsiRow([string]$name,[array]$items){
 $v=$db.OpenView(("SELECT * FROM ~$name~").Replace('~',[char]96))
 $v.Execute()
 $rec=$wi.CreateRecord($items.Count)
 for($i=0;$i -lt $items.Count;$i++){
  if($items[$i] -is [int] -or $items[$i] -is [long]){$rec.IntegerData($i+1)=[int]$items[$i]}elseif($null -ne $items[$i]){$rec.StringData($i+1)=[string]$items[$i]}
 }
 try{$v.Modify(1,$rec)}catch{throw "$name $items $_"}finally{$v.Close()}
}
$summary=$db.SummaryInformation(20)
$summary.Property(2)='Installation Database'
$summary.Property(3)='MIWI Pack Prism'
$summary.Property(4)='LABS by MIWI'
$summary.Property(7)='x64;1033'
$summary.Property(9)=[guid]::NewGuid().ToString('B').ToUpper()
$summary.Property(14)=500
$summary.Property(15)=10
$summary.Persist()
New-MsiTable Property 'Property:CHAR(72) NOT NULL,Value:CHAR(0) NOT NULL' Property
$props=@{ProductName='MIWI Pack Prism';Manufacturer='LABS by MIWI';ProductVersion='0.3.0';ProductLanguage='1033';ProductCode='{73F0C019-A67F-480B-A5BB-81B1428238C0}';UpgradeCode='{3D1F4832-F79D-471A-AD86-29EB56E35D12}';ARPNOMODIFY='1';ARPNOREPAIR='1'}
foreach($k in $props.Keys){Add-MsiRow Property @($k,$props[$k])}
New-MsiTable Upgrade 'UpgradeCode:CHAR(38) NOT NULL,VersionMin:CHAR(20),VersionMax:CHAR(20),Language:CHAR(255),Attributes:LONG NOT NULL,Remove:CHAR(255),ActionProperty:CHAR(72) NOT NULL' 'UpgradeCode~, ~VersionMin~, ~VersionMax~, ~Language~, ~Attributes'
Add-MsiRow Upgrade @($props.UpgradeCode,'0.2.0','0.3.0',$null,256,$null,'OLDPACK')
Add-MsiRow Property @('SecureCustomProperties','OLDPACK')
New-MsiTable Directory 'Directory:CHAR(72) NOT NULL,Directory_Parent:CHAR(72),DefaultDir:CHAR(255) NOT NULL' Directory
Add-MsiRow Directory @('TARGETDIR',$null,'SourceDir')
Add-MsiRow Directory @('LocalAppDataFolder','TARGETDIR','.')
Add-MsiRow Directory @('APP','LocalAppDataFolder','MIWIPACK|MIWI Pack Prism')
Add-MsiRow Directory @('ProgramMenuFolder','TARGETDIR','.')
New-MsiTable Shortcut 'Shortcut:CHAR(72) NOT NULL,Directory_:CHAR(72) NOT NULL,Name:CHAR(128) NOT NULL,Component_:CHAR(72) NOT NULL,Target:CHAR(72) NOT NULL,Arguments:CHAR(255),Description:CHAR(255),Hotkey:SHORT,Icon_:CHAR(72),IconIndex:SHORT,ShowCmd:SHORT,WkDir:CHAR(72)' Shortcut
Add-MsiRow Shortcut @('Launch','ProgramMenuFolder','MIWIPACK|MIWI Pack Prism','Main','[#AppFile]',$null,'MIWI Pack Prism',$null,$null,$null,1,'APP')
New-MsiTable Feature 'Feature:CHAR(38) NOT NULL,Feature_Parent:CHAR(38),Title:CHAR(64),Description:CHAR(255),Display:SHORT,Level:SHORT NOT NULL,Directory_:CHAR(72),Attributes:SHORT NOT NULL' Feature
Add-MsiRow Feature @('Pack',$null,'MIWI Pack Prism',$null,1,1,'APP',0)
New-MsiTable Component 'Component:CHAR(72) NOT NULL,ComponentId:CHAR(38),Directory_:CHAR(72) NOT NULL,Attributes:SHORT NOT NULL,Condition:CHAR(255),KeyPath:CHAR(72)' Component
Add-MsiRow Component @('Main','{5E9CC25C-645B-4C56-A2ED-A038B735899E}','APP',260,$null,'Settings')
New-MsiTable FeatureComponents 'Feature_:CHAR(38) NOT NULL,Component_:CHAR(72) NOT NULL' 'Feature_~, ~Component_'
Add-MsiRow FeatureComponents @('Pack','Main')
New-MsiTable Registry 'Registry:CHAR(72) NOT NULL,Root:SHORT NOT NULL,Key:CHAR(255) NOT NULL,Name:CHAR(255),Value:CHAR(0),Component_:CHAR(72) NOT NULL' Registry
Add-MsiRow Registry @('Settings',1,'Software\MIWI\Pack','InstallDir','[APP]','Main')
foreach($action in 'compress','protect','restore'){
 $label=@{compress='Compress with MIWI Pack Prism';protect='Compress with password (MIWI Pack Prism)';restore='Restore with MIWI Pack Prism'}[$action]
 $path="Software\Classes\*\shell\MIWIPack.$action"
 Add-MsiRow Registry @($action,1,$path,$null,$label,'Main')
 Add-MsiRow Registry @(($action+'Icon'),1,$path,'Icon','[#AppFile]','Main')
 Add-MsiRow Registry @(($action+'Command'),1,($path+'\command'),$null,('"[#AppFile]" '+$action+' "%1"'),'Main')
}
New-MsiTable File 'File:CHAR(72) NOT NULL,Component_:CHAR(72) NOT NULL,FileName:CHAR(255) NOT NULL,FileSize:LONG NOT NULL,Version:CHAR(72),Language:CHAR(20),Attributes:SHORT,Sequence:SHORT NOT NULL' File
New-MsiTable Media 'DiskId:SHORT NOT NULL,LastSequence:SHORT NOT NULL,DiskPrompt:CHAR(64),Cabinet:CHAR(255),VolumeLabel:CHAR(32),Source:CHAR(72)' DiskId
$ddf=@('.OPTION EXPLICIT','.Set CabinetNameTemplate=pack.cab','.Set DiskDirectory1=.','.Set CompressionType=MSZIP','.Set Cabinet=ON','.Set Compress=ON')
$files=[ordered]@{AppFile='MiwiPack.exe';EncodeFile='Pulse.exe';DecodeFile='Restore.exe';OldLicense='APACHE.txt';InfoFile='TERMS.txt';LicenseFile='LICENSE.txt'}
Copy-Item ..\LICENSE LICENSE.txt
Copy-Item ..\LICENSE-Apache-2.0 APACHE.txt
Copy-Item ..\LICENSING.md TERMS.txt
$index=0
foreach($k in $files.Keys){
 $f=$files[$k];$index++
 Add-MsiRow File @($k,'Main',$f,(Get-Item $f).Length,$null,$null,512,$index)
 $ddf+="$f $k"
}
Add-MsiRow Media @(1,$index,$null,'#pack.cab',$null,$null)
$ddf|Set-Content pack.ddf -Encoding ascii
& "$env:windir\System32\makecab.exe" /f pack.ddf |Out-Null
if($LASTEXITCODE){throw 'Cabinet packaging failed'}
$v=$db.OpenView('SELECT * FROM _Streams')
$v.Execute()
$rec=$wi.CreateRecord(2)
$rec.StringData(1)='pack.cab'
$rec.SetStream(2,"$pwd\pack.cab")
$v.Modify(1,$rec)
$v.Close()
New-MsiTable InstallExecuteSequence 'Action:CHAR(72) NOT NULL,Condition:CHAR(255),Sequence:SHORT' Action
$seq=0
foreach($action in 'FindRelatedProducts','CostInitialize','FileCost','CostFinalize','InstallValidate','InstallInitialize','RemoveExistingProducts','ProcessComponents','UnpublishFeatures','RemoveRegistryValues','RemoveShortcuts','RemoveFiles','InstallFiles','CreateShortcuts','WriteRegistryValues','RegisterUser','RegisterProduct','PublishFeatures','PublishProduct','InstallFinalize'){
 $seq+=100
 Add-MsiRow InstallExecuteSequence @($action,$null,$seq)
}
$db.Commit()
Write-Host "Created $dest"
}finally{Pop-Location}


