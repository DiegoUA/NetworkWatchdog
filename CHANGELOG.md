# Changelog

All notable changes to NetworkWatchdog are documented here. The project continues the PowerShell toolkit LightingWatchdog (v1.0.0 to v2.7.4, documented in <https://github.com/DiegoUA/LightingWatchdog> ). Versions 1.0.0 to 1.9.0 of this application were developed and released inside that repository, where they were numbered 3.0.0 to 3.9.0 (those releases and tags were removed from that repository on 2026-11-02); in the repository split they were renumbered (3.x.y became 1.x.y) so that both projects have independent version histories. Releases from 1.9.1 on are published here.

---

## [Unreleased]

> Work towards **1.10.0**. The version now reads 1.10.0 in all build outputs (see the first entry).

### Changed

- **Single version source (build)**: the application version is now set in one place, `<Version>` in the new root file `Directory.Build.props`. The `Version`, `AssemblyVersion` and `FileVersion` lines were removed from both csproj files and are derived from it. The installer reads its version from the published tray exe. `BuildMarker` is built at run time from the service's own version (format unchanged: `NetworkWatchdog-v1.10.0`). `packaging/store/Build-StorePackage.ps1` reads the version from `Directory.Build.props`. To release: change that one line, commit, tag `v<Version>`.
- **Release workflow guard (CI)**: `release.yml` now stops before building when the pushed tag (`vX.Y.Z`) differs from `<Version>` in `Directory.Build.props`. Pre-release tags are not supported yet.
- **Evidence privacy (H26)**: the default memory-dump type is now **Standard** (handle table, thread information and referenced memory) for automatic and manual captures (`Evidence.DumpMode` in `appsettings.json` and `WatchdogConfig.cs`); a Standard dump still holds part of the process's memory. Before a manual capture the dashboard asks for the dump type: Standard (default), Full (vendor requests; may contain passwords and personal data) or None. Browsers and password managers (chrome, msedge, firefox, brave, opera, vivaldi, KeePass, KeePassXC, 1Password, Bitwarden, LastPass, Dashlane, Enpass, NordPass, RoboForm) are never dumped, in any mode, for automatic and manual captures: the rest of the case is still created and the manifest says `Dump: withheld (privacy-sensitive process)`. More names can be added with `Evidence.ExtraDumpDenyNames`. The command line in `00_Manifest.json` is redacted (values after password, pwd, token, secret, key, apikey, auth and `user:pass@` in URLs become `[redacted]`). `CaptureEvidenceCommand` has an optional `DumpMode` (an older dashboard keeps working). The limited local fallback bundle follows the same dump choice and deny list. The "Sensitive Data Warning" dialog text was updated.

---

## [1.9.4] - 2026-12-06

> Hotfix **1.9.4**: critical-process and shared-host protection in the main restart loop, PID-reuse verification for manual evidence capture, IPC input validation, and privacy/Store documentation alignment. The version fields in both csproj files and `AppVersion` in the installer script are set to 1.9.4.

### Fixed

- **Critical-process and shared-host protection in the main loop (service)**: `NeverTerminateNames` was previously checked only for related processes. One shared check (`TryGetTerminationRefusalReason`) now protects every termination/restart path (main breach loop, `RestartLeakingServiceAsync`, and `DiscoverRelatedProcesses`): kernel/system PIDs (`<= 4`), the service's own PID and process name, critical Windows processes, `svchost` as a related process, and any host process carrying more than one service (or whose service count cannot be verified for `svchost`) are refused and logged with the reason.
- **PID-reuse verification for manual `CAPTURE_EVIDENCE` (service & tray)**: `CaptureEvidenceCommand` now carries an optional `ExpectedStartTimeUtc` from the tray dashboard, and `HandleCaptureEvidenceCommandAsync` verifies the process start time (and tracked `_pidStartTimes` / pre-capture re-verification) before capturing, aborting with a logged warning if the PID was reused.
- **IPC input validation (service)**: `UPDATE_CONFIG:` now catches invalid JSON and rejects out-of-range thresholds (`< 200` or `> 10000`) or invalid/path-like whitelist entries with `ERR:`, and enforces `MaxWhitelistEntries` (10,000); `EXPORT_EVIDENCE:` now rejects relative paths, `..` traversal segments, device/UNC paths, and existing destination files (`FileMode.CreateNew` instead of overwriting); unknown Control pipe commands return `ERR:Unknown command.`.
- **Named-pipe remote-client Deny & name-squatting protection (service)**: `BuildPipeSecurity` now places an explicit `Deny` ACE for `NT AUTHORITY\NETWORK` (`NetworkSid`) first on both pipes ahead of the existing `Allow` rules, and `TryCreateFirstPipeInstance` opens the initial server instance of each pipe with `PipeOptions.FirstPipeInstance` (failing closed and logging an error if the pipe name is already held).

### Changed

- **Privacy policy and Store notes**: updated `PRIVACY.md` to disclose LocalSystem privileges, elevated actions (service restart, process termination, memory dumps, ETW), administrator-only control actions, what the read-only Telemetry pipe exposes, and `%ProgramData%\NetworkWatchdogService` retention after uninstall; aligned `packaging/store/LISTING_en-US.md`, `CERTIFICATION_NOTES.md`, and `STORE_SUBMISSION.md` with 1.9.4.
- `BuildMarker` reads `NetworkWatchdog-v1.9.4`.

---

## [1.9.3] - 2026-11-19

> Hotfix **1.9.3**: the threshold number box on the Settings & Whitelist tab. The version fields in both csproj files are set to 1.9.3.

### Fixed

- **Threshold number box and slider fought each other (tray)**: typing a value in the number box next to the threshold slider changed it by itself (typing 1000 gave 1133, the slider jumped left and right, and only a few values such as 595, 1133, 1636 and 2031 stayed; holding an arrow ran up to about 700 and dropped back to 595). The two controls updated each other, only releasing the slider sent a value to the service, and every telemetry refresh (every 2 seconds) overwrote both controls with the service's value. The number box is now the source of truth: the slider follows the box, the slider updates the box only when the user moves it, and neither control re-fires the other (re-entrancy guard). Any whole number from 200 to 10000 can be entered.
- **Save wrote the wrongly displayed value (tray)**: *Save Configuration* only asked the service to save the value it already held, which could be the wrong one (before Save `runtime-overrides.json` held 200, after Save it held 1133). Save now sends exactly the number shown in the box together with the save command.

### Changed

- **Threshold changes apply live and are kept**: an edit in the number box (typing, arrows) or on the slider (mouse or keyboard) is sent to the service about half a second after the last change, together with a save, so the value survives a service restart and an update. Before, only releasing the slider with the mouse applied a value, and it was kept only after *Save Configuration*.
- **The dashboard no longer overwrites a value being edited**: the telemetry refresh adopts the service's threshold only while the number box has no focus and no edit is waiting to be sent.
- `BuildMarker` reads `NetworkWatchdog-v1.9.3`.

---

## [1.9.2] - 2026-11-13

> Hotfix **1.9.2**: the whitelist now protects Windows services. The version fields in both csproj files are set to 1.9.2.

### Fixed

- **Whitelist ignored Windows services (service)**: a whitelist entry that is a Windows service name, for example `DoSvc`, never matched, because the detection loop compared the whitelist only with the process name and a service such as DoSvc runs inside a shared `svchost.exe`. The service name was resolved only later, inside the restart pipeline, which is why the logs and the Historical Archive showed `DoSvc` while the whitelist check had already passed. Result: a whitelisted `DoSvc` was restarted every time its cooldown ended. The service now also checks the names of all Windows services hosted by a process that exceeds its threshold, and does nothing if any of them is whitelisted (a shared host is protected as a whole). Entries that match the process name (`chrome`, `brave`, `Discord` and so on) behaved correctly before and are unchanged.

### Changed

- **Log entry for skipped hosts**: when a breaching process is skipped because it hosts a whitelisted service, the service logs one Information line (at most every 10 minutes per process and service): PID, process, connection count, threshold and the whitelisted service name.
- `BuildMarker` reads `NetworkWatchdog-v1.9.2`.

### Known limitations

- The dashboard still lists a service host as `svchost`; the whitelist entry for a service is typed by name (for example `DoSvc`). Showing the hosted service name in the lists and offering it for whitelisting is planned for 1.10.0.
- When a non-whitelisted service is restarted, its host process is ended with `taskkill /F /T`; if that host is shared, other services hosted in it stop with it. A protected-default list is planned.

---

## [1.9.1] - 2026-11-02

> Version **1.9.1** (first release of NetworkWatchdog as an independent project after the repository split; functionally the pre-split 1.9.0, formerly numbered 3.9.0, plus one installer fix). The version fields in both csproj files and the installer are set to 1.9.1.

### Changed

- **Repository split**: NetworkWatchdog (service, tray app, installer) now has its own repository (`DiegoUA/NetworkWatchdog`); the TrayApp auto-updater checks that repository (`RepoName`). The PowerShell toolkit stays in `DiegoUA/LightingWatchdog`. The application is released only from this repository (there is no transitional release in the old one), and the PowerShell toolkit keeps its own, independent release history.
- **Documentation**: README and CHANGELOG now cover only this application; the PowerShell lineage (v1.0.0 to v2.7.3) is documented in the LightingWatchdog repository.
- **Version numbering**: versions of the application were renumbered (former 3.x.y is now 1.x.y, so the former 3.9.0 is 1.9.0 and this release is 1.9.1) so that this project and the LightingWatchdog toolkit have independent release histories; the version fields of both projects and the installer are set accordingly.
- **No old project name left in the code**: the ETW session is now `NetworkWatchdogSession` (was `LightingWatchdogSession`), the service host `ServiceName` option matches the installed service name `NetworkWatchdogService`, and `BuildMarker` reads `NetworkWatchdog-v1.9.1`.

### Fixed

- **Installer: Start Menu shortcut**: the shortcut was created in a Start Menu folder literally named "(Default)" because the installer script defined no program group name. The Start Menu Folder page is removed and the shortcut `Network Watchdog` is now placed directly in the Start Menu. Upgrading removes the old shortcut left in the `(Default)` folder.
- **Repository**: the local publish folder `out/` is now ignored by Git.

---

## [1.9.0] - 2026-10-30

### Added

- **Pre-mitigation R&D evidence capture (service)**: On request, or automatically right before a leaking process is stopped when switched on (**off by default**, to avoid filling the disk), the service captures a complete evidence case while the leak is still in progress: target TCP/UDP socket tables (state histogram, `Bound` detection, port range), system socket baseline, process table by handles/pool, loaded modules, connection-growth timeline and rate, kernel pool and TCP counters, recent event logs (including Tcpip port-exhaustion and Service Control Manager events), network configuration, mitigation history, service configuration, a memory dump (`Full`, `Standard` or `None`), `README_FOR_RD.txt` and `SHA256SUMS.txt`. Bounded by `Evidence.CaptureTimeoutSeconds`; a failure never blocks the restart; packaging finishes in the background. New `Evidence` section in `appsettings.json` (`Enabled`, `CaptureBeforeMitigation` = `false`, `DumpMode`, `MaxCases`, `MinIntervalMinutes`, `CaptureTimeoutSeconds`).
- **One-click evidence in the dashboard**: New *Evidence Cases* tab, a *Collect Evidence (1 click)* button on the Live Processes tab and a tray-menu entry. The service captures, the finished `.zip` is saved where the user chooses. An unelevated dashboard offers to restart itself as Administrator; a limited local collector remains as a fallback for older services.
- **Evidence IPC commands**: `LIST_EVIDENCE` (telemetry pipe, metadata only), `CAPTURE_EVIDENCE` and `EXPORT_EVIDENCE` (Administrators-only control pipe). Export writes the destination while impersonating the caller (`RunAsClient`), so the caller's own permissions apply.
- **Capture switch in the dashboard and tray menu**: *Capture R&D evidence automatically before a leaking process is restarted* (Settings tab) and *Capture evidence automatically before restarts* (tray menu). Off by default; persisted in `runtime-overrides.json`.
- **Related-process discovery and restart (service)**: Running dependent services (WMI), processes locking the target executable (Restart Manager) and the configured `ProcessTree` are restarted together with the leaking process; the target and then each related service are brought back through the SCM and verified `RUNNING`.
- **Persistent mitigation archive (service)**: Each mitigation is appended to `%ProgramData%\NetworkWatchdogService\MitigationHistory.csv` (5 MB cap, one rotated `.1` backup, Administrators/SYSTEM ACL verification) and served through the read-only `GET_HISTORY` IPC command.
- **Per-process `Threshold` in telemetry** and **threshold-relative health banding**: tray icon, tooltip, manual-kill menu, Live Processes status colours and the service-side `Status` text scale with the active threshold (amber at 50 %, red at 80 %), including per-service overrides.
- **`TelemetryExporter` wired**: `HealthTrend_v2.csv` and `RestartEvents_v2.csv` under `%ProgramData%\NetworkWatchdogService\` (10 MB cap, one backup); they feed the evidence growth timeline.
- **TrayApp hardening**: Bounded IPC reads, pipe-server identity verification, native `Process.Kill`, kill-time identity re-check, whitelist input sanitization, `TrayLogger` (`%LocalAppData%\NetworkWatchdog\tray.log`) and global exception handlers.
- **Service build shown in the dashboard** (`BuildMarker`) on the Live Processes tab.
- **`scripts\Test-NativeInterop.ps1`**: verifies the native calls the service and tray rely on (pipe-server identity, Restart Manager, `MiniDumpWriteDump`, WMI dependent services) on a real machine and writes a report.
- **`Logging:EventLog:LogLevel`** in `appsettings.json` so Information-level entries are visible in Event Viewer.

### Changed

- **`SyslogNotifier` is the single syslog implementation** (shared `SyslogSeverity`, RFC 3164 space-padded day and local time, one reused socket); `Worker` delegates to it. The original `SendAlert` signature is preserved.
- **`TelemetryExporter` moved** from the install directory to `%ProgramData%\NetworkWatchdogService\` and only initializes after the folder is verified Administrators/SYSTEM-only.
- **`ProcessTree` semantics restored**: members are restarted together with the leaking process (legacy v2.x behaviour), in addition to the dynamic discovery above.
- **Diagnostic logging demoted**: the Critical-level diagnostics (several entries every 15 seconds) are now Debug/Warning/Information; the hardcoded `"LightingService"` diagnostic iterates `MonitoredServices`.
- **Repeated notices are rate-limited**: breach (60 s), cooldown (60 s) and quarantine (10 min), including their syslog packets.
- **`ExecuteSafeCommand` is bounded** (30 seconds, then the process is terminated).
- **`MonitoredServices[].MaxTcpConnections` is now optional.** When omitted, the service follows the live global threshold (the dashboard slider). Previously the value defaulted to 1000 and silently overrode the slider for every configured service; the shipped `appsettings.json` no longer pins `LightingService`. Set a number only to pin a service.
- **Evidence audit trail** is fetched from the service over IPC instead of copying the locked ProgramData file.
- **Memory-dump export asks for confirmation** because a dump can contain credentials and personal data.
- **Documentation**: handbook Trials 47-67, corrected `state.json` references (the service persists `whitelist.json` and `runtime-overrides.json`), config matrix, workflow, file tree and backlog; README and skill file actualized.

### Fixed

- **A threshold lowered at runtime never triggered restarts below the startup value**: the detection pre-filter was frozen at startup, so moving the slider down (or a saved lower override) had no effect until the count passed the old value. It is now recomputed on every pass.
- **The slider did not affect services listed in `MonitoredServices`** (their per-service limit overrode it); see the Changed section.
- **Historical Archive tab was always empty and Reload did nothing**: nothing wrote the archive, the folder is locked to Administrators/SYSTEM, and a bare `catch` hid both. The service now writes and serves it; the tab states the exact reason when history is unavailable.
- **Tray icon never turned red**: fixed 500/1000 bands made red unreachable because processes are restarted at about 1001. Bands now follow the selected threshold.
- **Tray showed grey "Connecting..." on a healthy system**: an empty process list is no longer treated as a disconnect.
- **Restart balloon alerts stopped after the first mitigation**: the tray read the oldest queue entry as "latest".
- **Tooltip crash risk**: `NotifyIcon.Text` is truncated to 127 characters.
- **Service could be left stopped after a mitigation**: when `sc stop` had already ended the process, the restart returned early; it now continues.
- **Evidence for a process was captured after it had been killed** (v1.8.0 tray-side design): capture now happens before the kill, in the service.
- **Automatic evidence bundles could not be written** (install directory): superseded by service-side capture.
- **Silent failures**: telemetry/control pipe handlers and the detection loop no longer swallow exceptions without a trace.

### Removed

- **Post-mitigation "Auto-Target Top Socket Consuming Process for Dumps"** tray option: replaced by the pre-kill capture switch above.

---

## [1.8.0] - 2026-10-06

### Added

- **R&D Diagnostic Evidence Suite**: Added a comprehensive forensic export engine that packages system port limits, CIM socket tables, active process metrics, historical restart audit logs, event logs, and memory dumps into a single `.zip` file for vendor ticket submissions.
- **Native Memory Minidumps**: Integrated `DbgHelp.dll` (`MiniDumpWriteDump`) directly into the TrayApp to capture unmanaged memory dumps (`.dmp`) of leaking processes on demand.
- **Dual Diagnostic Targeting Modes**: Users can manually select any active PID and invoke a "Save As" dialog, or check "Auto-Target Top Socket Consuming Process for Dumps" to save bundles directly to the application directory.

## [1.7.2] - 2026-10-06

### Added

- **Historical Mitigation Archive**: Split Dashboard mitigation logs into "Session Logs" (in-memory for the active TrayApp session) and "Historical Archive" (persistent cross-reboot records loaded directly from `%ProgramData%\NetworkWatchdogService\MitigationHistory.csv`).

### Fixed

- **Infinite Auto-Updater Loop**: Replaced the static hardcoded version string in `GitHubAutoUpdater` with dynamic execution assembly inspection (`Assembly.GetExecutingAssembly().GetName().Version`). Replaced brittle string alphabetical comparisons with robust `System.Version` semantic parsing to eliminate endless recursive update prompts.

## [1.7.1] - 2026-10-06

### Fixed

- **TrayApp Thread-Safety & UI Deadlocks:** Resolved critical WinForms stability bugs causing the TrayApp to crash or freeze. IPC NamedPipe queries were moved from the threshold slider's continuous `ValueChanged` event to `MouseUp` to prevent synchronous thread-blocking. `ContextMenuStrip` destruction is now safely deferred to the message pump (`Task.Delay(500)`), eliminating `ObjectDisposedException` race conditions.
- **Async Void Timer Crashes:** Wrapped the auto-updater's asynchronous timer tick in strict `try/catch` boundaries to prevent unhandled network timeouts from silently crashing the host process.
- **Startup Handle Exceptions:** Fixed a race condition where the auto-updater attempted to invoke the UI thread before window handles were fully created.
- **Auto-Updater TrayApp Respawning:** Fixed an issue where the silent Inno Setup execution (`/SILENT`) failed to relaunch the TrayApp into the user session after an OTA update. Modified the installer script `[Run]` flags to enforce `runasoriginaluser`.

## [1.7.0] - 2026-10-06

### Added

- **Native Restart Manager Integration**: Implemented Windows Restart Manager (`rstrtmgr.dll`) interop to universally detect and terminate any dependent processes holding a file lock on a mitigated executable. This guarantees clean SCM restarts without relying on hardcoded child process names.
- **Quarantine & Cooldown Lifecycle**: Introduced rolling-window Quarantine (suspends auto-restarts after 3 attempts in 60 minutes) and Cooldown (120-second short-term throttling). This prevents restart-storming and protects system stability during terminal leak scenarios.
- **Dynamic Feature Flags**: Added per-service `EnableRestart` toggles (detect-and-alert mode) and a global `MonitorAllProcesses` flag to precisely restrict Watchdog tracking scope.
- **Remote Syslog Integration**: Added automated UDP syslog forwarding (RFC 3164) for centralized network telemetry, capturing critical events like process mitigation, quarantine activation, and severe resync failures.

### Changed

- **IConfiguration & AppSettings Integration**: Fully wired `appsettings.json` into the Worker via `IOptions<WatchdogConfig>`. The service now natively obeys `WatchdogIntervalSeconds` (15s default), `GlobalMaxTcpConnections` (1000 default), and per-service threshold overrides, completely resolving previous configuration technical debt.
- **Process Whitelist Seeding**: Merged the static `ProcessWhitelist` config array seamlessly into the persistent, ACL-locked runtime whitelist on startup.
- **Working Directory Context**: Bound the executable's `CurrentDirectory` to `AppDomain.CurrentDomain.BaseDirectory` in `Program.cs` to ensure the Service Control Manager reads `appsettings.json` locally instead of targeting `System32`.

### Fixed

- **Persistent Configuration State**: Fixed a bug where clicking "Save Configuration" in the Tray App failed to persist the threshold. The service now securely saves user overrides to `runtime-overrides.json` using the same atomic-write and Administrator-only ACL lock-downs as the whitelist.

## [1.6.1] - 2026-10-03

### Added

- **Decoupled Telemetry Display Filter:** Introduced a dedicated `TelemetryDisplayThreshold = 30` filter inside the IPC packet builder. This hides idle, low-connection processes (≤ 30 sockets) from the Tray App dashboard to declutter the UI, without excluding them from the core mitigation engine. The background service continues to evaluate every active PID system-wide against the global threshold.

### Changed

- **Configuration Precedence (Technical Debt):** The application temporarily bypasses `appsettings.json` per-service limits, `MonitorAllProcesses` flags, and process tree targets. All system-wide socket tracking currently relies exclusively on the hardcoded `1000` socket limit and the `15s` polling interval, with user-driven runtime overrides persisting securely to `state.json`.

## [1.6.0] - 2026-10-02

### Added

- **Self-Contained Installer Package:** Created an Inno Setup script (`installer/NetworkWatchdogInstaller.iss`) that automatically stops legacy background processes, copies compiled binaries, registers the SCM Background Service, and configures the Tray Application to launch silently at user login.
- **GitHub Auto-Update Engine:** Natively queries the `LightingWatchdog` GitHub API every 24 hours (or on-demand), prompts the user, downloads the `.exe` installer asset to `%TEMP%`, and executes a silent overwrite update.
- **Persistent State Saving:** Introduced `state.json` and a `Save Configuration` button inside the Dashboard to permanently commit Global Threshold limits and Whitelist entries.
- **Precise Threshold Constraints:** Paired a `NumericUpDown` input box seamlessly with the `Global Max TCP/UDP Connections` slider.
- **UI Noise Filtration:** Hard-filtered any system process exhibiting fewer than `30` total sockets to declutter the "Live Processes" grid.
- **Application Icon:** Embedded a native `app.ico` into the TrayApp binary.
- **Diagnostic Build Markers:** Added a hardcoded `BuildMarker` field to the IPC `TelemetryPacket` and root startup logs to definitively verify CI/CD deployment parity.

### Changed

- **Threshold & Polling Tuning:** Lowered the default Global Threshold from `1500` to `1000` to align with strict mitigation targets. Accelerated the periodic baseline resync interval from `60s` to `15s` so rapidly climbing socket leaks are detected and mitigated up to 45 seconds faster.

### Fixed

- **Bound Socket Leak Blindness (CIM/NSI Migration):** Fixed a critical core flaw where the native `GetExtendedTcpTable` API completely ignored `bind()`-only orphaned sockets (specifically the type leaked by `LightingService`). The primary baseline synchronization engine has been rewritten to use the authoritative CIM/NSI provider (`MSFT_NetTCPConnection`), instantly exposing thousands of previously invisible leaked sockets. The legacy API is now retained solely as a fallback.
- **Silent Background Task Annihilation:** Resolved a critical stability flaw where unobserved `Task.Run` background threads (specifically the ETW parser and the periodic native table synchronizer) would encounter transient OS exceptions and permanently, silently crash. Strict `try/catch` boundaries (`SafeResyncGlobalBaseline`) now guarantee the synchronization loops survive transient errors and continue executing indefinitely.
- **IPC Telemetry & UI Thread Freezing:** Resolved severe 1-2 second application hangs inside the Tray Dashboard. The UI serialization layer was attempting to read the names of fast-dying background processes, triggering computationally expensive `ArgumentException` loops. Dead PIDs are now safely cached as `"Terminated"` and instantly bypassed.
- **Auto-Updater API Mismatch:** Corrected the OTA updater target from `NetworkWatchdog` to `LightingWatchdog` to resolve 404 Not Found API errors.
- **TrayApp Silent Crash:** Enforced `/p:PublishSingleFile=true` in the GitHub Actions deployment pipeline for the TrayApp to prevent runtime crashes caused by orphaned framework libraries.

## [1.5.3] - 2026-09-28

### Security & Hardening

- **IPC Pipeline Segregation (Best Practice):** Splintered the monolithic Named Pipe architecture into two dedicated endpoints to permanently resolve the un-elevated `[Access Denied]` connection issue without reintroducing Local Privilege Escalation (LPE) or Denial of Service (DoS) vulnerabilities.
  - `NetworkWatchdogTelemetry`: Granted `ReadWrite` to `AuthenticatedUserSid`. Strictly scoped to process `GET_TELEMETRY` requests, ignoring configuration payloads.
  - `NetworkWatchdogControl`: Granted `ReadWrite` strictly to `BuiltinAdministratorsSid` and `LocalSystem`. Handles all `UPDATE_CONFIG` and whitelisting overrides.

### Fixed

- **Tray App Graceful Elevation Prompts:** If a standard, un-elevated user attempts to modify the threshold slider or adjust the process whitelist via the Tray Dashboard, the app will safely catch the resulting `UnauthorizedAccessException` and render an explicit message box instructing the user to restart the interface as Administrator, preventing silent failures.

## [1.5.2] - 2026-09-28

### Security & Hardening

- **Binary Hijacking Defense:** Resolving utility calls via `Environment.SystemDirectory` (`SystemExe()`) guarantees that binaries like `sc.exe` and `taskkill.exe` are loaded exclusively from the Windows system folder, fully neutralizing executable planting attacks in working directories.
- **Strict SCM Service Identity Enforcement:** Restricting `sc.exe` invocations strictly to names confirmed via WMI (`scmServiceName`), combined with rejecting path delimiters, control characters, leading option flags, and quotes via `IsValidServiceName`, resolves severe service name spoofing and parameter injection vulnerabilities.
- **Bounded IPC Pipeline & Client Timeouts:** Replaced standard `ReadLineAsync` with a custom `ReadBoundedLineAsync` enforcing a strict 64 KB read limit and a 10-second per-connection deadline, preventing unbounded memory growth and resource starvation from malicious or hanging IPC clients.
- **Atomic Temp File Generation:** Replacing predictable temporary file paths with `Guid.NewGuid()` and utilizing `FileMode.CreateNew` effectively eliminates symlink-planting vectors and removes Time-of-Check to Time-of-Use (TOCTOU) gaps during whitelist persistence.
- **Explicit Mask Mapping:** Included explicit integer representations for `GENERIC_WRITE` (`0x40000000`) and `GENERIC_ALL` (`0x10000000`) in the directory ACL validator, ensuring complete bitmask coverage against unmapped ACEs during persistence integrity verification.

### Added

- **State Verification via TryStartServiceAsync:** Overhauled the service restart lifecycle. Converts `sc start` execution into an accepted-intent signal, gracefully handles `1056` (already running) states, and explicitly polls `sc query` every 2 seconds for up to 30 seconds using Regex to strictly confirm a `RUNNING` status.
- **End-to-End Service Restart Tracing:** The worker now produces detailed, multi-phase operational traces across detection, the 30-second `TIME_WAIT` post-kill pause, and the full SCM recovery execution lifecycle.
- **Explicit Failure Diagnostics:** Blind exception handlers have been stripped and replaced with high-fidelity error reporting across all execution branches (unsupported state output, non-zero return codes, timeouts, or failure to launch).

### Fixed

- **Process Stream Drain Deadlocks:** The implementation of `RunScAsync` now reads standard output and standard error concurrently while awaiting process termination. This structurally avoids standard pipe buffer exhaustion deadlocks that previously caused the worker to hang during `sc query`.

## [1.5.1] - 2026-09-28

### Added

- **Native OS Socket Synchronization:** Completely eliminated `netstat.exe` subprocess dependencies. `PeriodicResyncLoopAsync` now queries the Windows kernel directly via P/Invoke `GetExtendedTcpTable`, providing sub-millisecond, dead-lock-free socket baseline resolution to correct ETW telemetry drift.
- **WMI Service Mapping:** Integrated Windows Management Instrumentation (WMI) to automatically map process IDs directly to their registered SCM service names. WMI resolution is optimized via `RefreshServiceNameCacheIfStale` to batch queries and eliminate high-load CPU spikes.
- **LPE Target Boundary & Authenticode Validation (Anti-Malware):** Introduced `IsTrustedExecutablePath` and `IsAuthenticodeSigned`. The watchdog actively blocks path traversal (`..\`) and refuses to relaunch any non-service executable that is not cryptographically signed and housed inside `C:\Windows` or `C:\Program Files`, entirely mitigating Local Privilege Escalation (LPE) vulnerabilities.
- **Cache Pruning Engine:** Added `PruneStaleCaches` to dynamically clear dead PID metadata mappings (`_pidStartTimes`, `_processNameCache`, `_serviceNameCache`), eliminating infinite internal memory growth.
- **Atomic Persistence Engine:** IPC dynamic whitelist modifications are now asynchronously persisted to disk using a fail-safe `.tmp` swap mechanism, preventing `whitelist.json` corruption during mid-write power failures or service crashes.
- **Secure Directory ACLs:** Hardened the `%ProgramData%` persistence folder by proactively stripping inherited permissions (`SetAccessRuleProtection`) and strictly locking `FullControl` to `BuiltinAdministrators` and `LocalSystem`. This closes a vulnerability where standard users could modify the whitelist JSON to exclude malware from watchdog restarts.
- **Multi-Target TFM Compatibility:** Implemented conditional compilation (`#if NET9_0_OR_GREATER`) for Authenticode signature validation, ensuring the codebase compiles natively without obsolete warnings across both legacy .NET 8 environments and modern .NET 9+ SDKs.
- **Concurrency Guard:** Integrated `SemaphoreSlim(1, 1)` to perfectly serialize asynchronous disk I/O operations from rapid, overlapping IPC config updates.

### Fixed

- **ETW Race Conditions:** Synchronized the `HandleAfdEvent` ETW asynchronous channel and `ResyncGlobalBaseline` using a discrete `_connectionCountsLock`, eliminating memory corruption and dropped increments during simultaneous read/write cycles.
- **IPC Access Security (CVE Defense):** Stripped `AuthenticatedUserSid` from the `NamedPipeServerStreamAcl`. The IPC stream is now locked exclusively to `BuiltinAdministratorsSid`, preventing unprivileged local users from tampering with network thresholds or exhausting IPC server instances.
- **IPC Polling Deadlocks:** Refactored `StartNamedPipeServerAsync` to hand off connected pipes to `HandlePipeClientAsync` on independent tasks, guaranteeing simultaneous, non-blocking cross-process telemetry streaming.
- **PID Reuse Race Conditions:** Guarded `Process.StartTime` property retrievals within explicit `TryVerifySamePid` boundaries. The PID identity is now double-verified both before *and* directly after the 30-second mitigation window, ensuring the OS hasn't recycled the PID to an innocent application right before the `taskkill` strike.
- **TCP Table Buffer Exhaustion:** Wrapped native `GetExtendedTcpTable` pointers inside an `ERROR_INSUFFICIENT_BUFFER` loop, ensuring table queries automatically expand unmanaged memory allocations when the Windows connection table surges dramatically between byte calculations.

## [1.5.0] - 2026-09-28

### Added

- **Native OS Socket Synchronization:** Completely eliminated `netstat.exe` subprocess dependencies. `PeriodicResyncLoopAsync` now queries the Windows kernel directly via P/Invoke `GetExtendedTcpTable`, providing sub-millisecond, dead-lock-free socket baseline resolution to correct ETW telemetry drift.
- **WMI Service Mapping:** Integrated Windows Management Instrumentation (WMI) to automatically map process IDs directly to their registered SCM service names (fixing `sc.exe` start failures on shared host processes like `svchost.exe`).
- **LPE Target Boundary (Anti-Malware):** Introduced `IsTrustedExecutablePath` to secure the standalone executable auto-restart feature. If a leaking non-service executable originates from an unprivileged, user-writable directory (e.g., `AppData`), the Watchdog will kill the process to stop the leak but refuse to relaunch it, completely neutralizing Local Privilege Escalation (LPE) attacks.
- **Log Bounding Limit:** Migrated the recent restart history tracker from a limitless `ConcurrentBag` to a capped `ConcurrentQueue`, automatically dequeuing events older than 50 iterations to prevent long-term memory leaks.
- **Cascade Restart Guards:** Added an atomic `_activeRestarts` dictionary to prevent the watchdog from executing duplicate mitigation loops against the same PID during the 30-second socket flush cooldown.

### Fixed

- **ETW High-Throughput Contention:** Decoupled the `HandleAfdEvent` kernel callback loop using an unbounded `System.Threading.Channels` queue. State aggregation is now safely deferred to the `ProcessEtwChannelAsync` background reader to prevent ETW buffer drops during network spikes.
- **IPC Access Security (CVE Defense):** Stripped `AuthenticatedUserSid` from the `NamedPipeServerStreamAcl`. The IPC stream is now locked exclusively to `BuiltinAdministratorsSid`, preventing unprivileged local users from tampering with network thresholds or exhausting IPC server instances.
- **Unmanaged Handle Leaks:** Wrapped all internal `Process.GetProcessById` diagnostics inside explicit `using` blocks to prevent long-term process handle exhaustion within the worker.
- **Safe Command Line Parsing:** Replaced fragile manual substring parsing of Windows command-line arguments with a native P/Invoke wrapper for `CommandLineToArgvW`. This guarantees that recovered standalone executables retain their exact launch arguments.
- **PID Reuse Race Conditions:** Guarded all `Process.StartTime` property retrievals within explicit `try/catch` boundaries. Recycled PIDs that expire between identification and evaluation phases cleanly abort to prevent `InvalidOperationException` pipeline crashes.
- **WMI Performance Lag:** Implemented `_serviceNameCache` and `_processNameCache` to store WMI and process name mappings locally, permanently bypassing CPU-heavy evaluation overhead on fast-churning processes.
- **TIME_WAIT Collision Crashes:** Extended the asynchronous mitigation delay from 15 seconds to 30 seconds. This allows the OS network stack ample time to clear `TIME_WAIT` orphaned sockets, completely eliminating `WSAEADDRINUSE` port conflict crashes when mitigated applications restart.
- **ETW Teardown Orphans:** Fixed critical ETW unhandled teardown exceptions by invoking `_etwSession.Stop()` precisely prior to trace disposal inside the background cancellation register.

## [1.4.2] - 2026-09-26

### Fixed

- **Critical Fix:** Resolved a severe unmanaged GDI memory leak in `NetworkWatchdog.TrayApp` that caused fatal `Exit Code 1` crashes after ~2 hours of continuous operation due to Win32 USER handle exhaustion.
- Transitioned TrayApp from generating `Bitmap.GetHicon()` dynamically per-tick to caching UI colors and fonts at startup.
- Implemented `user32.dll DestroyIcon` P/Invoke to enforce strict memory teardown of `HICON` pointers.
- Enforced deterministic `.Dispose()` garbage collection on `ContextMenuStrip` structures during UI repaints.

### Security & Resilience

- **Handle Hygiene:** Integrated `user32.dll GetGuiResources` P/Invoke to enforce a strict 200-handle guardrail (`GR_GDIOBJECTS` / `GR_USEROBJECTS`), logging diagnostic warnings before Windows subsystem limits are breached.
- **Named Pipe Resiliency:** Enforced strict 1,000ms and 500ms connection timeouts on all `NamedPipeClientStream` requests to prevent UI thread lockups and orphaned handles.
- **Crash Resilience:** Wired `AppDomain.CurrentDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException` to a global `LogFatalError` handler, capturing complete stack traces to `tray_crash.log` instead of failing with silent exit codes.
- **Anti-Tampering (CLI):** Replaced vulnerable string concatenation in `taskkill` invocations with `ProcessStartInfo.ArgumentList` to completely eliminate parameter injection vectors.
- **Payload Validation:** Clamped the global threshold slider rigidly between 200 and 10,000 via `Math.Clamp`, and enforced strict Regex (`^[a-zA-Z0-9_\-\.]+$`) on process whitelisting to block path traversal and shell-escape characters.

## [1.4.1] - 2026-09-24

### Added

- Embedded asynchronous `NamedPipeServerStream` (`NetworkWatchdogPipe`) directly inside `Worker.cs` to supply live telemetry snapshots and receive dashboard control commands.

### Fixed

- Resolved `CS0649` compiler warning in `NetworkWatchdog.TrayApp` by properly assigning `_csvHealthPath` inline for fallback telemetry polling.
- Removed obsolete unused restart CSV fields from the Tray Application context.
- Resolved git repository index lock contention (`main.lock`) during automated commit and release sequences in cloud-synchronized local folders.
- Fixed inter-process communication failures between the headless Windows Service (`LocalSystem`) and the desktop Tray App by introducing explicit `PipeSecurity` rules allowing `WorldSid` and `AuthenticatedUserSid` access.
- Increased Tray App pipe connection timeout to 1000 ms to ensure smooth handshakes without premature fallback drops.
- Resolved SCM service startup timeout (Error `1053` / `CLR20r3 FileNotFoundException`) by bundling Windows hosting assemblies using `<CopyLocalLockFileAssemblies>` and targeting `-r win-x64` single-file publishing.

## [1.4.0] - 2026-09-24

### Added

- Implemented an asynchronous Named Pipe IPC server (`NetworkWatchdogPipe`) in `Worker.cs` for sub-millisecond, zero-disk I/O telemetry streaming.
- Updated `NetworkWatchdog.TrayApp` to consume live telemetry directly via Named Pipes with transparent CSV file fallback.
- Added a "Settings & Whitelist" tab to `DashboardForm` featuring a real-time `GlobalMaxTcpConnections` threshold slider and dynamic process whitelisting.
- Implemented `SyslogNotifier.cs` to forward socket breach and mitigation alerts via UDP to remote syslog hosts or container instances.

## [1.3.0] - 2026-09-24

### Added

- Created an interactive Windows Forms telemetry dashboard (`DashboardForm`) accessible via tray icon double-click or the "Open Dashboard" context menu.
- Integrated a live data grid displaying monitored processes, PIDs, active connection counts, and status indicators.
- Added a "Terminate Process Tree" action button and dynamic context-menu item for manual kill actions.
- Added a dedicated "Historical Mitigations" tab parsing `RestartEvents_v2.csv` directly in the UI.

## [1.2.0] - 2026-09-24

### Added

- Implemented universal process monitoring (`MonitorAllProcesses` and `GlobalMaxTcpConnections`) in `WatchdogConfig` and `Worker.cs` to safeguard the entire system against rogue socket leaks from any executable.
- Added real-time CSV restart parsing and native Windows balloon notifications in `NetworkWatchdog.TrayApp` when socket thresholds are breached and mitigated.
- Added a toggleable "Silent Mode" option in the system tray context menu to suppress pop-up alerts on demand.

## [1.1.0] - 2026-09-23

### Added

- Introduced `NetworkWatchdog.TrayApp`, a lightweight companion system tray monitor for user sessions.
- Implemented real-time dynamic tray icon coloring (Green for normal, Orange for elevated, Red for critical socket leaks) based on telemetry CSV polling.
- Added interactive tooltips showing live process IDs, service names, and active connection counts upon hovering over the tray icon.

### Fixed

- Resolved `CS0104` compiler ambiguity error between `System.Windows.Forms.Timer` and `System.Threading.Timer` in `src/NetworkWatchdog.TrayApp/Program.cs` by fully qualifying the timer instance.
- Corrected a filename typo, renaming `etworkWatchdog.TrayApp.csproj` to `NetworkWatchdog.TrayApp.csproj`.
- Fully qualified all references to `System.Windows.Forms.Timer` in `TrayApplicationContext` to completely resolve `CS0104` ambiguity errors.

### Changed

- Synchronized full directory trees in `README.md`, to accurately reflect the new multi-project `src/` structure containing both the Worker Service and the Tray App without truncating legacy directories.
- Updated project capability descriptions to officially document the graphical system tray monitoring features.
- Moved `README.md` from the `docs/` directory to the repository root to align with standard GitHub repository practices and enable automatic landing page rendering.
- Removed the obsolete `docs/` folder.
- Optimized the `README.md` Description section by replacing the verbose bullet lists with a condensed `Feature Milestones` summary, perfectly aligning feature additions with their historical release tags (`v2.5.x` through `v3.1.x`) and significantly reducing visual clutter.

## [1.0.1] - 2026-09-21

### Added

- Implemented proactive PID filtering in the ETW `TraceEventSession` callback to discard irrelevant Windows socket events and optimize CPU footprint.
- `TelemetryExporter.cs` to natively export `HealthTrend_v2.csv` and `RestartEvents_v2.csv` snapshots directly from the C# worker, replacing the legacy PowerShell telemetry logic.
- `scripts/Install-Service.ps1` to compile, publish, and register the .NET Worker Service to the Windows Service Control Manager with automatic restart failure recovery.
- `scripts/Uninstall-Service.ps1` to safely stop and remove the Windows Service.
- Fixed a critical ETW tracking bug in `Worker.cs` where the socket counter was artificially inflated by +3 per connection due to matching multiple stages of a single socket's lifecycle (`Create`, `Bind`, `Connect`). The tracker now enforces a strict 1:1 mapping using only `AfdCreate` and `AfdClose`.
- `scripts/Setup-GitHooks.ps1` to automatically generate and install a Git `pre-commit` hook that blocks commits if the C# `.csproj` fails to compile.

### Fixed

- Fixed ETW event name string matching in `Worker.cs` to correctly intercept `AfdCreate/Open`, `AfdBindWithAddress/Open`, and `AfdConnectWithAddress/Bound` kernel events.
- Removed `[DEBUG ETW]` console logger now that Winsock event names are properly resolved.
- Fixed a critical initialization bug where running as a Windows Service caused the application to look in `C:\Windows\System32` for `appsettings.json`. The base path is now explicitly forced to the executable's directory.
- Changed ETW event targets to `AfdConnect` and `AfdAccept` to correctly track real-time socket creation.
- Reordered `Install-Service.ps1` to stop the Windows Service prior to running `dotnet publish`, resolving file lock access violations.
- Added `Directory.SetCurrentDirectory` to `Program.cs` to ensure the Service Control Manager reads `appsettings.json` from the application directory instead of `C:\Windows\System32`.
- **ETW Session Lifecycle:** Resolved a critical bug where premature disposal of the `TraceEventSession` inside a synchronous `using` block blinded the background worker.
- **Thread Starvation:** Unblocked the main health evaluation loop by wrapping ETW event processing in an asynchronous background task (`Task.Run`), ensuring the 1000-socket threshold checker reliably triggers the process recovery and socket flushing sequence.

## [1.0.0] - 2026-09-19

### Added

- Scaffolded the foundation for a C# .NET 8 Worker Service (`NetworkWatchdogService`).
- Created strongly-typed configuration models (`WatchdogConfig`, `MonitoredService`) to map JSON settings.
- Integrated `Microsoft.Extensions.Hosting.WindowsServices` for native Windows Background Service installation.
- Added `ConcurrentDictionary<int, int>` to track real-time per-PID connection metrics.
- Integrated `Microsoft.Diagnostics.Tracing.TraceEvent` for zero-overhead kernel network monitoring via `Microsoft-Windows-Winsock-AFD`.
- Implemented real-time tracking for asynchronous TCP events using dynamic event parsing for raw Winsock socket allocations.
- Implemented a one-time `netstat -ano` baseline initialization for newly discovered PIDs to track pre-existing leaked sockets.
- Added `RestartLeakingService` method to trigger a 15-second socket flush wait and aggressive process tree termination.

### Changed

- Initiated the architectural transition from PowerShell polling to a high-performance, compiled C# service.

### Fixed

- Resolved C# nullable reference (`CS8618`) and delegate mismatch (`CS0123`) compiler constraints for `TraceEventSession`.
- Fixed missing braces in `HandleAfdEvent` causing `CS1513` and `CS1022` compiler errors.

### Removed

- Deleted `NativeMethods.cs` and the legacy WMI polling subprocess to drastically reduce CPU overhead.
