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

The initial app provides a desktop shell and a basic latency monitor for a host entered by the user. Ping results to a test host are estimates and are not guaranteed to match in-game latency. A game server may block ICMP echo requests, so a failed ping does not necessarily mean the game server is unavailable.

## Safety and transparency

FreedomNET does not disable Windows security features, hide processes, bypass UAC, or silently change system-wide network settings. Any future privileged operation must be explicit, documented, and reversible.

## License

MIT. See [LICENSE](LICENSE).
