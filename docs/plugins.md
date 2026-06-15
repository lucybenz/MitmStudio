# MitmStudio Plugins

MitmStudio plugins are folders under:

```text
%APPDATA%\MitmStudio\plugins
```

The app creates several built-in plugins on first run:

- `request-trace-header`: adds an `x-mitmstudio-trace` request header.
- `cors-dev-relaxer`: adds permissive CORS response headers for local development.
- `tracking-host-blocker`: drops requests to common analytics/tracking hosts.
- `body-marker`: injects a small debug marker into textual HTML responses.

Each plugin folder contains a `plugin.json` manifest:

```json
{
  "id": "example-header",
  "name": "Example Header Plugin",
  "enabled": true,
  "requestHook": ".\\request.ps1",
  "responseHook": ".\\response.ps1"
}
```

Hooks are PowerShell commands. MitmStudio sends flow JSON on stdin. The hook returns JSON on stdout.
Each execution is recorded in the Hook Logs window with stage, source, duration, result, URL, and a short error message when the hook fails or times out.

## Request Hook Output

```json
{
  "drop": false,
  "method": "POST",
  "url": "https://example.com/api",
  "requestHeaders": "x-demo: 1",
  "requestBody": "new body"
}
```

## Response Hook Output

```json
{
  "statusCode": 200,
  "statusText": "OK",
  "responseHeaders": "x-demo: 1",
  "responseBody": "new response body"
}
```

Relative hook paths such as `.\\request.ps1` are resolved against the plugin folder.

Hooks have a 10-second timeout. A hook can return no output to indicate "no change".
