# FreedomNET

A Windows-only network diagnostics and connection-status desktop utility.

## Planned features

- **Smart Gaming Monitor** — measure round-trip latency, jitter, and packet loss to a user-selected test host.
- **Freedom profile** — a diagnostics/profile placeholder in the first MVP. This repository does not implement DPI evasion, traffic obfuscation, or censorship-circumvention techniques.
- **Cloudflare WARP status** — planned integration with the official Cloudflare WARP client; this project will not bundle or impersonate the client.
- **System tray** — planned background UI with an explicit, visible exit and settings menu.
- **Windows background service** — reserved for operations that genuinely need service privileges; the UI will use normal Windows UAC prompts when necessary.

## Technology

- C# / .NET 8
- WPF desktop UI
- Windows 10/11

## Build

Requirements: Windows 10/11 and the .NET 8 SDK.

```powershell
dotnet build .\src\FreedomNET.App\FreedomNET.App.csproj
dotnet run --project .\src\FreedomNET.App\FreedomNET.App.csproj
```

## Current MVP scope

The current app provides a desktop shell, a basic latency monitor for a host entered by the user, editable local domain lists, optional per-user Windows startup, and a system-tray menu. Closing or minimizing the main window keeps the app running in the tray; choose Exit from the tray menu to terminate it. Ping results to a test host are estimates and are not guaranteed to match in-game latency. A game server may block ICMP echo requests, so a failed ping does not necessarily mean the game server is unavailable.

## Safety and transparency

FreedomNET does not disable Windows security features, hide processes, bypass UAC, or silently change system-wide network settings. Any future privileged operation must be explicit, documented, and reversible.

## License

MIT. See [LICENSE](LICENSE).


## Performance requirements

Low resource usage is a core product requirement. FreedomNET should remain lightweight and must not compete with games or other foreground applications.

- No continuous network polling or background diagnostics while idle.
- Network tests run only after an explicit user action and stop when the test completes.
- No unnecessary timers, resident worker loops, or repeated disk writes.
- Keep the tray process idle when no user action is required.
- Avoid continuously animated, blurred, or GPU-intensive decorative effects.
- Prefer event-driven state updates and dispose network/system resources promptly.
- Measure CPU and memory in Release builds on supported Windows versions before claiming performance targets.

Performance is a design goal, not a guarantee; actual resource use must be measured on real hardware.
