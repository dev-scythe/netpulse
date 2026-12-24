# NetPulse

A minimalist Windows network-speed meter that lives in the Windows 11 taskbar. Click the meter to open the live dashboard with separate download/upload graphs and optional peak-speed logging.

## Features

- **Compact taskbar speed meter:** choose Combined (one total-speed number with directional arrows) or Dual (separate download/upload rates). The default is Combined.
- **System theme:** the taskbar meter automatically follows the Windows light/dark system theme.
- **Branding:** rotated NetPulse pulse mark is used as the dashboard and executable icon.
- **Live graph:** separate download and upload traces with a rolling 60-second history.
- **Optional peak log:** records the highest download and upload rates and the local date/time when each was reached. Logging is off by default.
- **Local settings:** preferences and peak records are stored in `%LOCALAPPDATA%\NetPulse\settings.json`.
- **Optional sign-in launch:** can be enabled from the dashboard; it writes a per-user Run entry and does not require administrator rights.
- **Windows 11 taskbar placement:** uses the WPF integration from [Deskband11Lib](https://github.com/airtaxi/Deskband11Lib) to host the widget inside the taskbar. The layout follows the taskbar edge and keeps space clear of the notification area.

## Requirements

- Windows 11, build **26100 or newer**.
- .NET 10 SDK.
- Internet access during the first restore/build so NuGet can download `Deskband11Lib.Wpf`.

This project targets Windows 11 and is not intended for Windows 10.

## Build locally

From the repository root:

```powershell
dotnet restore .\NetPulse.csproj
dotnet run --project .\NetPulse.csproj
```

To create a self-contained x64 release build:

```powershell
dotnet publish .\NetPulse.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o .\artifacts\NetPulse-win-x64
```

Run `NetPulse.exe` from the publish folder. Right-click the taskbar meter for **Open NetPulse** or **Exit**.

## Build with GitHub Actions

Push this folder to a GitHub repository. The workflow in `.github/workflows/build.yml` builds a self-contained Windows x64 executable and uploads `NetPulse-win-x64.zip` as a workflow artifact. You can also start it manually from the **Actions** tab.

## How the speed is measured

NetPulse reads the byte counters exposed by Windows for active, non-loopback, non-tunnel network interfaces. The displayed rate is the difference between consecutive samples (sampled every 1 second), divided by elapsed time. It is **actual interface traffic**, not a speed-test result and not an estimate of your ISP plan speed.

Active adapter objects are refreshed every 15 seconds rather than re-enumerated on every sample. The automatic mode aggregates eligible active adapters. Virtual adapters and VPN/bridged setups can affect the aggregate, depending on which counters Windows exposes.

## Taskbar integration note

Windows 11 does not expose the legacy Windows 10 toolbar/deskband feature as a supported built-in API. NetPulse instead uses the community-maintained **Deskband11Lib** project, which hosts a WPF window in the taskbar using Win32 window parenting and UI Automation layout measurements. This enables a real taskbar-resident widget, but it relies on Windows shell behavior that Microsoft does not document as a public third-party widget API. A future Windows taskbar update could require an updated Deskband11Lib package.

Deskband11Lib is an external MIT-licensed dependency. See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Notes

- Peak download and upload values are tracked independently, so the two records may have different timestamps.
- The rolling graph is kept in memory and is not written to disk (60 samples at a 1-second interval).
- Peak updates are persisted in batches to avoid frequent disk writes during a run of new records.
- The app remains WPF-based; performance figures depend on Windows, display scaling, drivers and other running applications. Measure RAM/CPU on the target PC after publishing.
- Disabling peak logging stops new peaks from being recorded; it does not erase earlier records. Use **Reset peaks** to clear them.
