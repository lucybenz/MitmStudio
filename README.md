# MitmStudio

MitmStudio is a Windows desktop HTTP/HTTPS interception proxy prototype written in C#/.NET 8.

The first milestone focuses on the core workflow of a PC capture tool:

- Start and stop a local explicit proxy.
- Capture HTTP and HTTPS requests when a client is configured to use the proxy.
- Show request/response list, headers, body previews, status code, host, URL, and duration.
- Provide a manual root CA trust action for HTTPS MITM.
- Pause/resume capture while still passing traffic through the proxy.
- Filter captured sessions by text, method, and status class.
- Export captured sessions to HAR.
- Save and load native `.mitmstudio` capture project files.
- Copy URL or generated cURL for a selected request.
- Copy request/response headers.
- Save selected request/response body to disk.
- Pretty-print JSON request/response bodies.
- Replay a selected request directly from the desktop client.

## Run

```powershell
dotnet run --project MitmStudio.App
```

Default proxy endpoint:

```text
127.0.0.1:8888
```

Configure your browser or target application manually to use that proxy. The app does not change system proxy settings automatically.

## Current Features

- HTTP/HTTPS explicit proxy capture.
- Request table with protocol, method, status, timing, size, host, and URL.
- Detail tabs for overview, request headers, request body, response headers, and response body.
- Capture pause mode.
- Text/method/status filters.
- HAR export.
- Native capture project save/load.
- Basic request replay.
- Editable request replay.
- Request composer for sending handcrafted HTTP requests.
- SSL passthrough host rules for domains that should not be decrypted.
- Request breakpoints with forward/drop controls.
- Edit intercepted request headers/body before forwarding.
- Response breakpoints with editable status, headers, and body.
- Binary body preview with hex output for non-text payloads.
- Host statistics for request count, error count, total bytes, and average duration.
- Local app settings persistence under `%APPDATA%\MitmStudio\settings.json`.
- Upstream HTTP/HTTPS proxy forwarding.
- One-click Windows system proxy enable/restore.
- Automatic rewrite rules for request/response headers, response status, and text body replacement.
- Rewrite rules can replace URL text and map responses to local text files for frontend/API debugging.
- Session pinning, notes, and pinned-only filtering.
- Unified filter expressions across search, breakpoints, and rewrite rules.
- Visible-session CSV export.
- Read-only WebSocket message capture with direction, opcode, length, and preview.
- Replay history grouped by original request.
- External response hook command that receives flow JSON on stdin and may return response edits as JSON.
- External request hook command that can edit method, URL, request headers/body, or drop traffic.
- Plugin folder support with `plugin.json` manifests for request/response hooks.
- Built-in practical plugins for request tracing, CORS development, tracking-host blocking, and HTML body marking.
- Hook/plugin execution log window with source, stage, duration, result, URL, and short error message.
- Global search window for URL, notes, headers, and body content.
- Copy URL and cURL command.
- Copy request/response headers.
- Response/request body export.
- JSON body formatting.

## Safety

Only use this tool on traffic you own or are authorized to inspect. HTTPS interception requires trusting a local root certificate; do that only on development machines you control.

## Known Limitations

- The app keeps captured previews in memory; large downloads should be filtered or avoided until persistent storage lands.
- Replay is basic and does not yet preserve every browser/runtime behavior.
- SSL passthrough rules support exact hosts and wildcard suffixes such as `*.example.com`.
- Breakpoint rules match host or URL text. Empty rules intercept all requests when breakpoints are enabled.
- Online breakpoint editing currently supports headers/body. Use Edit Replay or Composer when you need to change method or URL.
- Response breakpoints can edit status, headers, and textual body previews. Binary previews are protected from accidental write-back.
- Rewrite rules match host, URL, method, or status text depending on target. Body replacement applies only to textual previews.
- `MapLocalFile` reads a local text file into the response body; binary local file mapping is not implemented yet.
- Filter expressions support tokens such as `host:api.example.com`, `method:POST`, `status:500`, `body:error`, `note:todo`, `pinned`, `replay`, and `https`.
- Filter expressions support `!` negation, `|` OR groups, and `re:` regex. Example: `host:api method:POST | status:500 !pinned`.
- External response hooks run as PowerShell commands with a 10-second timeout. See `examples/response-hook-example.ps1`.
- External request hooks run as PowerShell commands with a 10-second timeout. See `examples/request-hook-example.ps1`.
- Plugins live under `%APPDATA%\MitmStudio\plugins`; see `docs/plugins.md` and `examples/plugins/example-header`.
- Hook logs keep the latest 1000 executions in memory and intentionally do not store full body content.
- WebSocket capture is currently read-only and best-effort; fragmented/binary frames may show truncated previews.
- Use `System Off` to restore Windows proxy settings after testing with `System On`.
- Pretty JSON mutates the in-memory body preview; save the project first if you need the exact original body text.
- WebSocket and full HTTP/2 inspection are not implemented yet.
- System proxy configuration is intentionally manual in this version.

## Roadmap

- Breakpoints and editable request/response flows.
- WebSocket capture.
- Scriptable addons inspired by mitmproxy.
- High-performance native capture core and persistent capture store.
