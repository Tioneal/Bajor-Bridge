$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fw='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
& "$fw\csc.exe" /nologo /r:System.Runtime.dll /r:System.Runtime.WindowsRuntime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:C:\Windows\System32\WinMetadata\Windows.Foundation.winmd /r:C:\Windows\System32\WinMetadata\Windows.Devices.winmd /target:winexe /win32manifest:Dusk.manifest /main:DirectStart /out:DirectStart.exe /win32icon:Bridge.ico "/lib:$fw\WPF" /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll DirectStart.cs FleetMenu.cs Center.cs Mission.cs Holo.cs Navigation.cs Chart.cs Away.cs Expedition.cs Bridge.cs StartBadge.cs Live.cs LcarsRail.cs Goodnight.cs SleepWake.cs SessionCues.cs UsbCues.cs BluetoothCues.cs Engineering.cs Schematic.cs Ambience.cs RedAlert.cs Background.cs AlertSounds.cs Monitor.cs Voice.cs Intelligence.cs Lights.cs AlienLight.cs Dusk.cs GameDeck.cs Watch.cs Captain.cs /platform:x64 /r:System.Speech.dll /r:C:\Windows\System32\WinMetadata\Windows.Networking.winmd
if($LASTEXITCODE){throw 'Build failed'}






























