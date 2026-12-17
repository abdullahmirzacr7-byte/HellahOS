# Hellah OS

A Windows tweak control center: a WPF/.NET 8 desktop app for applying and rolling back
system tweaks (registry), managing services, cleanup, repair tools, and backup/restore points.

## Download

**Latest release:** https://github.com/abdullahmirzacr7-byte/HellahOS/releases/latest

Download `HellahOS.App.exe` — a single self-contained file (~163 MB), no .NET install required.

Requirements: Windows 10/11 x64. The app requests administrator rights (UAC) because it
changes system settings.

## Using it

1. Run the executable and accept the UAC prompt.
2. Create/keep a restore point before applying advanced changes (the app offers one automatically
   before `Advanced` tweaks in a session).
3. Apply or roll back tweaks from the **Tweaks** page; services, cleanup, repair and backups have
   their own pages.

## Updates

The app checks GitHub Releases on startup. When a newer version is available it asks for
confirmation, downloads it, verifies the SHA-256, replaces the executable and restarts itself.

## Disclaimer

This tool changes Windows settings. Use it at your own risk; review what each tweak does and
keep a restore point. Do not disable Defender, firewall, or core services.