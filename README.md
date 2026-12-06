# NetworkWatchdog

> **Repository note:** this repository contains **NetworkWatchdog**: the C# **NetworkWatchdogService** Windows service, the **NetworkWatchdog.TrayApp** dashboard and the installer. It continues the PowerShell toolkit [LightingWatchdog](https://github.com/DiegoUA/LightingWatchdog), from which it was split; before the split the application was developed there and numbered 3.0.0 to 3.9.0, which is 1.0.0 to 1.9.0 here (see the changelog). This repository has its own, independent version numbering, continuing with 1.9.1.

Advanced Windows network diagnostic and self-healing watchdog for socket leaks, runaway connection storms, and kernel memory pressure.

---

## ⚠️ Troubleshooting "Windows Protected Your PC"

Because this tool interacts with native system services and ETW telemetry, Microsoft Defender SmartScreen may flag the `.exe` as an "Unknown Publisher" upon your first download.

To permanently allow the installer to run:

1. Right-click `NetworkWatchdog_Installer.exe` and select **Properties**.
2. At the bottom of the **General** tab, check the box that says **Unblock**.
3. Click **Apply** and **OK**.
4. You can now run the installer normally.

---

## 📂 Project Structure

    NetworkWatchdog/
    ├── .github/
    │   └── workflows/
    │       └── release.yml
    ├── installer/
    │   └── NetworkWatchdogInstaller.iss
    ├── packaging/
    │   └── store/
    │       ├── icons/
    │       ├── AppxManifest.template.xml
    │       ├── Build-StorePackage.ps1
    │       ├── CERTIFICATION_NOTES.md
    │       ├── LISTING_en-US.md
    │       └── STORE_SUBMISSION.md
    ├── scripts/
    │   ├── Install-Service.ps1
    │   ├── Setup-GitHooks.ps1
    │   ├── Test-NativeInterop.ps1
    │   └── Uninstall-Service.ps1
    ├── src/
    │   ├── NetworkWatchdogService/
    │   │   ├── Models/
    │   │   │   └── WatchdogConfig.cs
    │   │   ├── Properties/
    │   │   ├── appsettings.Development.json
    │   │   ├── appsettings.json
    │   │   ├── EvidenceCollector.cs
    │   │   ├── NetworkWatchdogService.csproj
    │   │   ├── Program.cs
    │   │   ├── SyslogNotifier.cs
    │   │   ├── TelemetryExporter.cs
    │   │   └── Worker.cs
    │   └── NetworkWatchdog.TrayApp/
    │       ├── app.ico
    │       ├── NetworkWatchdog.TrayApp.csproj
    │       └── Program.cs
    ├── .gitignore
    ├── CHANGELOG.md
    ├── Directory.Build.targets
    ├── LICENSE
    ├── PRIVACY.md
    └── README.md

## ⚙️️ Description

**NetworkWatchdogService** is a universal Windows diagnostic and watchdog system designed to detect and mitigate TCP/UDP socket leaks, runaway connection storms, and memory exhaustion across any running system process.

While originally built to tame `LightingService.exe`, it has evolved into a system-wide safety net. If any application on your PC opens too many network connections and forgets to close them, this service will automatically detect the anomaly, terminate the misbehaving app, clear the locked connections, and safely restart the application without interrupting your workflow.

**Evidence for the vendor, in one click:** With one click (or automatically before a restart, if you switch that on), the service captures a complete evidence case (socket tables, kernel counters, event logs, a memory dump and a README written for engineers) while the leak is still happening, and the dashboard saves it as a single `.zip` you can send to the product's R&D team. No other tools to download, install or configure.

---

### Feature Milestones

*The PowerShell toolkit LightingWatchdog (v1.0.0 to v2.7.4, with its own, separate numbering) is documented in the [LightingWatchdog](https://github.com/DiegoUA/LightingWatchdog) repository.*

*The numbers below are the current numbering of this repository, the same as in the Version History table. Before the repository split on 2026-11-02 these releases were numbered 3.0.x to 3.9.x (3.x.y is now 1.x.y).*

* **v1.0.x**: Native C# .NET 8 Worker Service using zero-overhead Event Tracing for Windows (ETW) for kernel-level socket tracking.
* **v1.1.x**: `NetworkWatchdog.TrayApp` graphical companion for real-time system tray monitoring (color-coded health icons and interactive tooltips).
* **v1.2.x**: Universal system-wide process monitoring (`MonitorAllProcesses`) and tray balloon alerts with a toggleable Silent Mode.
* **v1.3.x**: Interactive Live Process Inspector Dashboard Form, context-menu manual process termination, and historical mitigation log viewer.
* **v1.4.x**: Inter-Process Communication (IPC) via Named Pipes, runtime settings slider with whitelisting, UDP Syslog alert forwarding, GDI Handle hygiene guards, global unhandled exception capture, and CLI anti-tampering limits.
* **v1.5.x**: Production Readiness — Asynchronous ETW event channels, native OS TCP synchronization, Local Privilege Escalation (LPE) boundary guards, PID reuse collision prevention, `BuiltinAdministratorsSid` IPC lockdown, IPC pipe segregation, and atomic secure-ACL JSON persistence.
* **v1.6.x**: Major Lifecycle Update — Implemented Inno Setup installer for unified deployment, and embedded the `GitHubAutoUpdater` module in the Tray App for seamless OTA updates.
* **v1.7.x**: Fully wired `appsettings.json`, native Windows Restart Manager interop, Quarantine/Cooldown lifecycles, Syslog forwarding, UI/updater stabilization and persistent Historical Mitigation logging.
* **v1.8.x**: R&D Diagnostic Evidence Suite (user-initiated and automatic evidence bundles with native memory minidumps).
* **v1.9.x**: Evidence is captured by the service *before* a leaking process is killed (one-click export from the dashboard), related-process discovery and restart (dependent services, file locks, `ProcessTree`), a working Historical Archive, threshold-relative health colours, consolidated syslog/telemetry export, restart-pipeline hardening and TrayApp security hardening. Version 1.9.2 made whitelist entries match Windows service names (such as `DoSvc`) as well as process names. Version 1.9.3 fixed the threshold number box on Settings & Whitelist: any whole number from 200 to 10000 can be entered, the slider follows the box, and the value is applied live and kept across restarts. Version 1.9.4 added shared critical-process and multi-service host protection in the main restart loop, PID-reuse verification for manual evidence capture, IPC input validation, explicit `NETWORK` Deny + `FirstPipeInstance` fail-closed protection on both named pipes, and updated privacy/Store disclosures.

---

## ⚡ Core Architecture: Zero-Overhead Monitoring

`NetworkWatchdogService` (v1.x+) utilizes a hybrid state-tracking architecture:

1. **Authoritative Count:** Every 15 seconds (`WatchdogIntervalSeconds`) the service reads the socket table from the same Windows network provider that PowerShell's `Get-NetTCPConnection` uses (CIM/NSI). Unlike the older IP Helper table, it sees sockets that were reserved with `bind()` but never connected, which is exactly how many leaks look.
2. **Zero-Overhead Live Tracking:** Between those checks, Event Tracing for Windows (ETW) streams raw socket allocations in real time through high-throughput memory channels, so the count stays current without slowing down your PC.
3. **Inter-Process Streaming:** Telemetry is broadcast through a zero-disk I/O asynchronous Named Pipe server directly to the user-space tray companion.
4. **Evidence, Then Mitigation:** When a process crosses its limit the service first captures evidence (only if automatic capture is switched on; it is off by default), then stops the process together with the services and programs that depend on it, waits for Windows to release the sockets and brings everything back through the Service Control Manager (never by launching files directly).

---

## 🧩 Version History

| Version | Date | Description |
| :--- | :--- | :--- |
| **v1.0.0** | 2026‑09‑19 | **Architectural shift:** Scaffolded C# .NET 8 Worker Service for native Windows Service integration. |
| **v1.4.0** | 2026‑09‑24 | Added Named Pipe IPC streaming, runtime threshold slider with process whitelisting. |
| **v1.5.0** | 2026‑09‑28 | Base production milestone introducing asynchronous ETW channels, native OS TCP synchronization. |
| **v1.6.0** | 2026-10-02 | **Major Lifecycle & Stability Update:** Inno Setup installer, OTA auto-updater, UDP socket resolution (`ERR_NO_BUFFER_SPACE` fix), UI noise filtration, and persistent threshold saving. |
| **v1.6.1** | 2026-10-03 | **UI Decoupling:** Separated dashboard display thresholds from the system-wide mitigation engine to eliminate noise without blinding the 1000-socket global guardrail. |
| **v1.7.0** | 2026-10-06 | **Configuration Automation:** Fully wired `appsettings.json`, added native Windows Restart Manager interop for file-lock dependency termination, and introduced Quarantine/Cooldown lifecycles with Syslog forwarding. |
| **v1.7.1** | 2026-10-06 | **UI & Updater Stabilization:** Fixed auto-updater silent respawning context and resolved UI grid scrolling, WinForms thread-safety, and context menu refresh glitches. |
| **v1.7.2** | 2026-10-06 | **Updater SemVer & Log Persistence:** Fixed self-updater infinite loop via dynamic assembly version resolution and introduced persistent Historical Mitigation logging. |
| **v1.8.0** | 2026-10-06 | **R&D Diagnostic Evidence Suite:** Implemented one-click and automated evidence bundle generation (.zip) containing system port baselines, CIM socket dumps, process table telemetry, historical audit trails, event logs, and native memory minidumps via `DbgHelp.dll`. |
| **v1.9.0** | 2026-10-30 | **Evidence Before Mitigation:** one-click R&D evidence case (sockets, counters, event logs, memory dump) exported from the dashboard, optionally captured automatically (off by default) *before* a leaking process is killed. Related-process discovery/restart, working Historical Archive, threshold-relative health colours, consolidated syslog/telemetry export, restart-pipeline and TrayApp hardening. |
| **v1.9.1** | 2026-11-02 | **First release as an independent project (repository split):** the application moves to this repository with its own version numbering (former 3.x.y is now 1.x.y); the auto-updater checks `DiegoUA/NetworkWatchdog`. Functionally the pre-split 1.9.0 (formerly 3.9.0), plus the installer Start Menu fix. |
| **v1.9.2** | 2026-11-13 | **Whitelist hotfix:** whitelist entries that are Windows service names (for example `DoSvc`, hosted in a shared `svchost.exe`) now protect the process that hosts the service; before, only the process name was compared. |
| **v1.9.3** | 2026-11-19 | **Threshold hotfix:** the threshold number box on Settings & Whitelist no longer fights the slider; any whole number from 200 to 10000 can be typed, the slider follows the box, the value is applied live and kept across restarts, and Save sends exactly the value shown. |
| **v1.9.4** | 2026-12-06 | **Security & Store hotfix:** shared critical-process and multi-service host protection across all termination paths, PID-reuse verification for manual `CAPTURE_EVIDENCE`, IPC input validation, `NETWORK` Deny + `FirstPipeInstance` fail-closed protection on both named pipes, and updated `PRIVACY.md` / Store disclosures. |

*(The PowerShell toolkit LightingWatchdog (v1.0.0 to v2.7.4) has its own numbering in its repository. Versions of this application before 1.9.1 were numbered 3.0.0 to 3.9.0; for full patch details, view `CHANGELOG.md`.)*

---

## Key Features

* **Universal Monitoring:** Tracks socket leaks across all applications on the PC.
* **Zero-Overhead:** Kernel ETW tracking uses virtually 0% CPU.
* **IPC Dashboard:** Real-time system tray visualization and control panel.
* **Malware Resistant:** LPE, Binary Hijacking, & PID reuse defenses built-in.
* **Auto-Update Engine:** Checks GitHub for updates and installs them silently.
* **Headless Automation:** Runs invisibly as a Windows Service.
* **One-Click R&D Evidence:** Capture and export evidence as a single `.zip` with a README for engineers; optionally (off by default) it is captured automatically before the leaking process is killed.
* **Smart Restarts:** Dependent services and blocking processes are restarted together with the leaking one.

---

## 🚀 Usage

Download and run the provided `NetworkWatchdog_Installer.exe`. The installer will automatically register the background service and launch the Tray Dashboard.

> **Note:** The NetworkWatchdog Dashboard (Tray App) requires Administrator privileges to adjust threshold settings, modify the process whitelist, or capture/export evidence. Standard users may still launch the Tray App to view live socket telemetry and historical mitigation logs.

### Collecting evidence for a vendor (1 click)

1. Open the dashboard (double-click the tray icon). Select the leaking process on **Live Processes** (or leave nothing selected to use the process closest to its limit).
2. Press **Collect Evidence (1 click)**, confirm the privacy notice (the file contains a memory dump) and choose where to save the `.zip`. If the dashboard is not elevated it offers to restart itself as Administrator.
3. Send the single `.zip` to the vendor's R&D team. `README_FOR_RD.txt` inside explains every file.

Optionally the service can also capture evidence **automatically** right before a leaking process is restarted. This is **off by default** because evidence uses disk space (a full memory dump can be hundreds of MB). Switch it on with the tray-menu item *Capture evidence automatically before restarts* or on the *Settings & Whitelist* tab. Stored cases appear on the **Evidence Cases** tab and can be exported any time.

---

## 📊 Exports and Data Locations

The service (v1.x) keeps its data in `%ProgramData%\NetworkWatchdogService\`, a folder restricted to Administrators and SYSTEM:

* `Evidence\Case_*.zip` (+ `.json` metadata): R&D evidence cases (newest `Evidence.MaxCases` are kept).
* `MitigationHistory.csv`: every automatic restart (served to the dashboard's Historical Archive over IPC).
* `HealthTrend_v2.csv` / `RestartEvents_v2.csv`: connection-count snapshots and restarts (growth timeline source).
* `whitelist.json` and `runtime-overrides.json`: whitelist and settings saved from the dashboard.

Dashboard diagnostics are written per user to `%LocalAppData%\NetworkWatchdog\tray.log`.

The older PowerShell project (LightingWatchdog) keeps its own files; see the related-project link above.

---

## ⚙️ Configuration

`NetworkWatchdogService` utilizes `appsettings.json` for core service intervals and settings:

```json
src/NetworkWatchdogService/appsettings.json
```

It natively obeys all defined `WatchdogConfig` variables, including per-service thresholds (`MaxTcpConnections`), cooldown windows, Syslog forwarding, and global monitoring toggles (`MonitorAllProcesses`).

A whitelist entry matches either the process name (for example `chrome`) or the name of any Windows service the process hosts (for example `DoSvc`, which runs inside `svchost.exe`); a process that hosts a whitelisted service is never restarted automatically. Names are not case-sensitive.

Thresholds, the whitelist and the evidence switch can also be adjusted in real time on the **Settings & Whitelist** tab of the Tray Dashboard. The threshold number box (any whole number from 200 to 10000) and the slider stay in step; since 1.9.3 a threshold change is applied about half a second after the last edit and saved to `runtime-overrides.json` (written atomically) at the same time. Clicking "Save Configuration" sends the number shown in the box once more and saves the whitelist to `%ProgramData%\NetworkWatchdogService\whitelist.json` and the threshold and evidence switch to `runtime-overrides.json`; these are applied on top of `appsettings.json` at the next start.

The `Evidence` section controls evidence capture: `Enabled` (allows manual one-click capture), `CaptureBeforeMitigation` (automatic capture; **`false` by default**), `DumpMode` (`Full`, `Standard`, `None`), `MaxCases`, `MinIntervalMinutes` and `CaptureTimeoutSeconds`. `MonitoredServices[].MaxTcpConnections` is optional: when omitted the service follows the dashboard slider; set a number only to pin that service to its own limit. A `MonitoredServices[].ProcessTree` lists programs that are restarted together with the leaking process.

---

## 🔗 Related Project: LightingWatchdog (legacy PowerShell toolkit)

The original PowerShell watchdog and diagnostics toolkit is maintained separately at https://github.com/DiegoUA/LightingWatchdog . It is independent of this service, uses a different configuration schema, and must not be run against the same process at the same time as the service.

---

## 🧾 License

This project is licensed under the **Creative Commons Attribution–NonCommercial 4.0 International License (CC BY‑NC 4.0)**.

You may use, modify, and share this project freely for non‑commercial purposes.  
Commercial use is strictly prohibited unless explicit permission is granted by the copyright holder.
