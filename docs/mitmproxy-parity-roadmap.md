# MitmStudio MITMProxy Parity Roadmap

## Milestone 1: Desktop Capture MVP

Status: implemented prototype.

- Explicit local proxy on `127.0.0.1:{port}`.
- Manual HTTPS MITM toggle.
- Manual root CA trust action.
- Request list with method, status, host, URL, timing.
- Request/response header viewer.
- Request/response body preview with truncation.

## Milestone 2: Capture Usability

- Filter bar: method, host, status, text search.
- Pause/resume capture without stopping proxy.
- Preserve capture order and selection while new sessions arrive.
- Save/load capture sessions.
- HAR export.
- Copy URL, copy cURL, copy headers.
- Binary body detection and hex preview.
- Better compressed body handling.

Status: partially implemented.

- Implemented text/method/status filters.
- Implemented pause/resume capture.
- Implemented HAR export.
- Implemented copy URL and copy cURL.
- Implemented native `.mitmstudio` capture save/load.
- Implemented copy request/response headers.
- Implemented body export and JSON formatting.
- Still needed: binary/hex preview, stronger body classification, exact body preservation alongside transformed previews.

## Milestone 3: MITMProxy Core Features

- Request replay.
- Editable replay.
- Intercept/breakpoint mode.
- Modify request before upstream.
- Modify response before client.
- WebSocket capture.
- HTTP/2 visibility where supported.
- Upstream proxy configuration.
- Ignore hosts / SSL passthrough rules.

Status: partially implemented.

- Implemented basic direct request replay.
- Implemented editable replay.
- Implemented request composer.
- Implemented SSL passthrough host rules.
- Implemented request breakpoint release/drop flow.
- Implemented intercepted request headers/body editing before forward.
- Implemented response breakpoints with editable status, headers, and body.
- Implemented binary body hex preview.
- Implemented host statistics.
- Implemented app settings persistence.
- Implemented upstream proxy forwarding.
- Implemented Windows system proxy enable/restore controls.
- Implemented automatic rewrite rules for headers, status, and textual body replacement.
- Implemented URL text replacement and local text-file response mapping rewrite actions.
- Implemented session pinning and notes.
- Implemented unified filter expressions for search, breakpoints, and rewrite matching.
- Implemented visible-session CSV export.
- Implemented read-only WebSocket message capture.
- Implemented replay history grouping.
- Implemented external response hook command as a first scriptability layer.
- Implemented external request hook command.
- Implemented plugin folder and manifest support for request/response hooks.
- Implemented hook/plugin execution logging for stage, source, duration, result, URL, and errors.
- Implemented global search result window.
- Still needed: WebSocket interception/modification, richer plugin SDK APIs, plugin packaging, and safer hook sandboxing.

## Milestone 4: Scripting

- Addon API inspired by mitmproxy:
  - `request(flow)`
  - `response(flow)`
  - `websocket_message(flow)`
  - `error(flow)`
- C# plugin interface first.
- Optional JavaScript or Python scripting host later.
- Script sandboxing and permission prompts.

## Milestone 5: Performance Work

- Streaming capture store instead of keeping all bodies in memory.
- Backpressure for large downloads.
- Zero-copy body pass-through where inspection is disabled.
- Native parsers for hot paths only after profiling.
- SQLite or columnar local capture index.
- Benchmarks against mitmproxy on:
  - request throughput
  - latency overhead
  - memory with large response bodies
  - startup time

## Current Architecture

- `MitmStudio.App`: WPF desktop shell.
- `ProxyCaptureService`: lifecycle and proxy event bridge.
- `CapturedSession`: UI-facing session model.
- `Titanium.Web.Proxy`: current low-level HTTP/HTTPS proxy engine.

## Rewrite Rule Examples

- Request URL replacement: target `Request`, action `ReplaceUrlText`, name `https://api.example.com/v1`, value `https://staging.example.com/v1`.
- Local response mapping: target `Response`, action `MapLocalFile`, match `host:api.example.com`, name `application/json`, value `examples/local-map-response.json`.

## Rewrite Strategy

The first version intentionally avoids writing TLS and HTTP proxy internals from scratch. That lets us validate the product workflow first. Once the UI, data model, and feature priorities are clear, replace hot paths gradually:

1. Keep WPF/C# product shell.
2. Replace capture storage and filtering.
3. Replace body processing.
4. Only then evaluate a custom C/C# proxy core.
