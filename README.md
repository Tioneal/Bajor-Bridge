# Bajor Bridge

A personal Windows 11 desktop shell companion. The Phase 30 source includes the LCARS Command Center, voice commands, system telemetry, game detection, RGB modes, the Holodeck, navigation and away missions.

## Build

Use 64-bit PowerShell on Windows 11 with the .NET Framework 4.x compiler and Windows metadata installed. Run .\Build-Direct.ps1 from this directory. It produces DirectStart.exe. The build does not install or start the program.

## Running safely

This is a source archive for a customized PC. It is not a universal installer. Review the code and paths before running it. The live app handles the Windows key and Start button, uses the microphone when enabled, manages animated wallpapers, and may launch apps, change lighting and invoke Windows power controls. Some features assume drives C, D and E. Use a separate Windows test account.

The working installation uses %LOCALAPPDATA%\DesktopPersonalization\Bridge\BajorStart.exe. Desktop artwork belongs in the parent folder. The matching private recovery archive includes the installed fonts, icon files, system sounds, theme preferences and artwork. External applications, drivers, speech models and Windows settings must be provisioned separately.

## Components

- DirectStart.cs and Bridge.cs handle startup and the launcher.
- Center.cs and Mission.cs manage the control panel and operating profiles.
- Voice.cs and Intelligence.cs handle Windows speech and optional local AI.
- Dusk.cs, Watch.cs and Holo.cs handle desktop effects.
- Navigation.cs, Chart.cs, Expedition.cs and Away.cs handle exploration.
- Tools contains standalone source for the file deck, artwork and audio generators. Run generators only in a scratch folder since they write assets.

The repository omits account details, personal logs, local settings, Windows registry exports, binaries, game artwork, model weights and third-party packages. Keep recovery snapshots private. Do not run older deployment scripts against another PC.
