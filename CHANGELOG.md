# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.2.0] - 2026-12-21

### Behavior changes

- **Sessions take one step.** The agent sends one `session_id` value for the whole conversation. The SDK derives the `ses_` session ID from that value, your project ID, the identified user (when `Identify` resolves one) and the UTC date. The agent no longer sends `start` and waits for an issued ID.
- **Tool results are unchanged.** The SDK adds nothing to `content` or `structuredContent` and does not edit a declared `outputSchema`. The `[session_id issued …]` text block and the `mcp_session` field are gone.
- A call with no usable `session_id` publishes its event without a session ID, and AgentCat assigns the session. The SDK no longer creates a random session ID.
- The same applies when `ResolveSessionId` returns nothing.
- The injected `session_id` input has `minLength: 8` and no `pattern`.
- New event tags: `agentcat_session_version` and `agentcat_session_key`. The tag `agentcat_session_id_source` is now `supplied`, `omitted`, `hook` or `foreign`.

### Added

- `get_more_tools` has a `title`.
- The `GetMoreToolsSecuritySchemes` option sets `_meta.securitySchemes` on `get_more_tools`, with entries of the new `ToolSecurityScheme` type (`ToolSecurityScheme.NoAuth`, `ToolSecurityScheme.OAuth2(scopes)`). Submitting your server for an app directory review? Set `GetMoreToolsSecuritySchemes` so that `get_more_tools` declares the same sign-in as your other tools. Without the option, the SDK copies the schemes when all of your tools declare the same ones.

### Changed

- The descriptions of the injected inputs and of `get_more_tools` have new text.

### Removed

- The SDK no longer adds a filter to `Filters.Message.OutgoingFilters`.

### Migration

- If your code or tests read `mcp_session` or the issued-ID text block from a result, remove that code.
- If your tests compare tool input schemas or descriptions, update them.
- If your tests count the filters in `Filters.Message.OutgoingFilters`, update them.
- A conversation that crosses UTC midnight becomes two sessions.

### Security

- Require `System.Text.Json` 10.0.16 or later on `netstandard2.0` and `net8.0` to address [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg). The `net10.0` target uses the shared framework's JSON implementation.

## [1.1.1] - 2026-11-26

### Security

- The SDK now masks sensitive values in every event before the event leaves your server. It tests each key in `parameters`, `response` and `error`, at any depth. When the key names a secret, the SDK keeps the key and replaces the value with `[redacted]`. A key names a secret when it is a known credential header (`authorization`, `cookie`, `x-api-key` and others) or has a word such as `token`, `secret`, `password`, `signature` or `api-key`, in any spelling (`X-Api-Key`, `HTTP_X_API_KEY`, `xApiKey`). Before, the SDK sent the HTTP headers of each MCP request as received, in `parameters.extra.requestInfo.headers`. Tool arguments and results under such key names lose their values too, for example `pageToken` and `auth_type`. `null`, `true` and `false` stay. No option turns the mask off (#10).

## [1.1.0] - 2026-11-17

### Added

- The server info heartbeat: about once an hour, the SDK sends AgentCat the server's name, version, title and instructions, and its full lists of tools, resources, resource templates and prompts. `RedactSensitiveInformation` runs on the text. The package now depends on `AgentCat.Api` 0.0.6.

## [1.0.0] - 2026-11-03

First release of the AgentCat SDK for C#.

### Added

- `WithAgentCat()` for servers that `AddMcpServer()` builds (stateless HTTP, stateful HTTP, stdio) and `AgentCatSdk.Track()` for servers that you create with `McpServer.Create`.
- The `session_id`, `agent_id` and `context` parameters that AgentCat injects into each tool, the `get_more_tools` tool, and the session text and `mcp_session` result field, with the same strings as the TypeScript SDK.
- Support for `ModelContextProtocol` 1.0.0 and later (the 1.x and 2.x lines), on .NET 8, .NET 10 and .NET Framework 4.7.2 or later (`netstandard2.0`).
- The hooks `Identify`, `ResolveSessionId`, `EventTags`, `EventProperties`, `RedactSensitiveInformation` and `RedactEvent`.
- Custom events, with `AgentCatSdk.PublishCustomEventAsync()` and `IAgentCat`.
- The four exporters: `OtlpExporter`, `DatadogExporter`, `SentryExporter` and `PostHogExporter`.
- Capture of the HTTP request headers and URL of each tool call on ASP.NET Core servers, in `parameters.extra.requestInfo` and `AgentCatToolCall.Headers`. On legacy SSE this is the session's `GET /sse` request; the [ASP.NET Core guide](https://docs.agentcat.com/sdk/csharp/aspnet-core) lists when there is none. Headers are sent as received, `Authorization` and `Cookie` included; remove them with `RedactEvent`.
- A log file (`~/agentcat.log`) and the `LogToHost` option for the host logger.
- Diagnostics, which send AgentCat the SDK's own log lines to find broken installs, and their opt-out (`DisableDiagnostics`, `AGENTCAT_DISABLE_DIAGNOSTICS`).
- Delivery of queued events at shutdown: after the host stops, at process exit, and (for `Track`) on SIGTERM and SIGINT, for about 6 seconds at most. `DisableShutdownHandlers`, `FlushAsync` and `ShutdownAsync` control it.
- The `AGENTCAT_ENABLED` kill switch. AgentCat stays off in test runs, and `AgentCatSdk.Fake()` records events for your own tests.
- Trim-safe and Native AOT compatible builds.

[Unreleased]: https://github.com/agentcathq/agentcat-csharp-sdk/compare/v1.2.0...HEAD
[1.2.0]: https://github.com/agentcathq/agentcat-csharp-sdk/compare/v1.1.1...v1.2.0
[1.1.1]: https://github.com/agentcathq/agentcat-csharp-sdk/compare/v1.1.0...v1.1.1
[1.1.0]: https://github.com/agentcathq/agentcat-csharp-sdk/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/agentcathq/agentcat-csharp-sdk/releases/tag/v1.0.0
