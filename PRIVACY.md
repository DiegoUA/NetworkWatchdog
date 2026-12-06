# Privacy Policy: Network Watchdog

Last updated: 2026-12-07
Publisher: Maksym Polishchuk (GitHub: DiegoUA)
Contact: https://github.com/DiegoUA/NetworkWatchdog/issues
Public web copy: https://networkwatchdog.polishchuk.in.ua/privacy/

Network Watchdog is a Windows service with a tray dashboard. It watches how many network sockets each process on your PC holds open, and can restart or end a process that leaks sockets.

## In short

- No account, no advertising, no analytics, no telemetry.
- The Microsoft Store version has no update check and makes no internet connections of its own. Updates come only through the Microsoft Store.
- Everything the app records stays on your PC, in `%ProgramData%\NetworkWatchdogService`, which only administrators and the system can open.
- The only data that can leave your PC is the optional syslog message described below, which you set up yourself.

## What the app reads

On your PC, at the interval you configure (default: every 15 seconds): process names and IDs, how many TCP/UDP sockets and handles each process holds, and the state of the services it is set to watch. It does not read the content of network traffic, your files, your browsing or your messages.

## Privileges and elevated actions

The background service (`NetworkWatchdogService`) runs as `LocalSystem` so it can monitor socket counts across all processes and perform recovery actions:
- **Elevated actions:** kernel/AFD ETW socket monitoring (`NetworkWatchdogSession`), stopping and starting Windows services (`sc.exe`), terminating leaking processes (`taskkill`), and capturing process memory dumps (`MiniDumpWriteDump`).
- **Control actions (Run as administrator required):** changing the global threshold, editing the whitelist, saving configuration, toggling automatic evidence capture, and manually collecting or exporting evidence cases over the `NetworkWatchdogControl` named pipe (restricted to Administrators and `SYSTEM`).
- **Read-only telemetry pipe (`NetworkWatchdogTelemetry`):** readable by any authenticated local user. It exposes only process names (for processes above the display threshold), PIDs, socket counts, thresholds, status labels, whitelist names, recent restart summaries, and evidence case metadata (case ID, timestamp, process name, PID, trigger, size, dump mode). It does **not** expose command lines, executable paths, IP addresses, or memory contents.

## What the app stores (locally only)

- **Logs and telemetry:** process names, IDs, socket counts, timestamps and restart events.
- **Settings:** threshold, whitelist and evidence options.
- **Evidence cases:** created when you press "Collect Evidence", or automatically before a restart if you switch that option on in Settings. A case is a ZIP that holds the connection list with remote addresses, the process and handle lists, Windows event-log excerpts, the network configuration (adapter names, IP and hardware addresses, host name), the computer name and Windows version, the command line, path and parent process of the affected process, the name of the account that owns the process, and optionally a memory dump of that process. A memory dump can contain anything the process held in memory, including personal data. Keep cases private and review them before sharing. The app keeps at most 5 cases, never uploads them and exports one only when you choose to.

## Optional syslog

Off by default. If you enter a server address and switch it on, the app sends short UDP messages (process name, process ID, socket count, alert text) to that server. You choose the destination. Neither Microsoft nor the publisher receives anything.

Update check (GitHub installer build only). If you use the standalone installer from GitHub instead of the Microsoft Store version, the tray app contacts GitHub (api.github.com) to read the latest release information 5 seconds after startup, every 24 hours, and when you click Check for Updates. The request is a standard HTTPS GET with the User-Agent NetworkWatchdog-AutoUpdater/1.0 and contains no personal, device or monitoring data; as with any web request, GitHub receives your IP address. This check cannot be switched off in version 1.9.4. Nothing is downloaded or installed unless you click Yes on the prompt.

## Sharing

The publisher does not receive, collect or share any of your data.

## Retention and deletion

Data stays until you remove it. Uninstalling the app removes the Windows service registration, but `%ProgramData%\NetworkWatchdogService` (logs, history, settings, whitelist, and evidence cases) is **not** removed automatically. To delete all stored data manually, open an administrator File Explorer or PowerShell window and delete `%ProgramData%\NetworkWatchdogService`.

## Children

The app is a system utility and is not directed at children.

## Changes

Changes to this policy are published in the Network Watchdog repository and on this page, with the date above updated.
