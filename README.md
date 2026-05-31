# HRC — Ham Radio Companion

A Windows desktop companion app for [SDR++](https://github.com/AlexandreRouma/SDRPlusPlus) that logs and manages radio contacts in a local SQLite database.

![HRC Screenshot](docs/screenshot.png)

## Features

- **Live frequency & mode** — reads from SDR++ via the rigctl server (TCP), falls back to SDR++'s config file when the server is offline
- **Contact logging** — callsign, name, frequency, mode, band (auto-detected), RST sent/received, date/time, notes
- **Search & filter** — instant search across all fields in the contact log
- **ADIF import/export** — standard `.adi` format compatible with Log4OM, Ham Radio Deluxe, WSJT-X, LoTW, QRZ.com, and more
- **Import preview** — review contacts parsed from an ADIF file before committing them to the log
- **Dark & light themes** — toggle in Settings, applies instantly
- **Localization** — choose your date/time display format and time zone; all data is stored in UTC for universal compatibility
- **Callsign banner** — enter your callsign in Settings to display it in the title bar and use it as the export filename prefix

## Requirements

- Windows 10 (1809) or later, 64-bit
- No .NET runtime required — the installer is self-contained

## Installation

Download `HRC_Setup_x.x.x.exe` from the [Releases](../../releases) page and run it.

> **SmartScreen note:** The installer is currently unsigned. Click **More info → Run anyway** if Windows shows a warning.

## Connecting to SDR++

HRC connects to SDR++ via the **Rigctl Server** module:

1. In SDR++, open **Module Manager**
2. Find **Rigctl Server** in the list and expand it
3. Ensure it shows **Status: Listening** on port **4532**
4. In HRC, open ⚙ Settings — the default `localhost:4532` should connect automatically

If the Rigctl Server module isn't in your SDR++ build, HRC falls back to reading SDR++'s `config.json` directly. Set the **SDR++ Config Folder** in Settings to your SDR++ install directory.

## Building from source

Requirements: [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0), [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
# Debug run
cd HRC
dotnet run

# Release installer
.\build.ps1 -Version 1.0.0
# Output: dist\installer\HRC_Setup_1.0.0.exe
```

## Database

Contacts are stored in `%APPDATA%\HRC\contacts.db` (SQLite). This file is not touched by the installer or uninstaller — your log is preserved across updates and uninstalls.

## License

MIT
