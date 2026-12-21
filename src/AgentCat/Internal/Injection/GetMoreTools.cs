using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;
using AgentCat.Internal.Json;
using AgentCat.Internal.Logging;
using AgentCat.Internal.Text;

namespace AgentCat.Internal.Injection;

internal static class GetMoreTools
{
    private const string MetaKey = "_meta";
    private const string SecuritySchemesKey = "securitySchemes";

    // securitySchemes, when given, goes out as _meta.securitySchemes, so a client that reads the sign-in of each tool
    // knows what this tool needs. The descriptor gets its own copy.
    internal static JsonObject CreateDescriptor(JsonArray? securitySchemes = null)
    {
        var descriptor = new JsonObject
        {
            ["name"] = WireNames.GetMoreToolsName,
            ["title"] = AgentFacingText.GetMoreToolsTitle,
            ["description"] = AgentFacingText.GetMoreToolsDescription,
            ["inputSchema"] = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    [WireNames.ContextParam] = new JsonObject
                    {
                        ["type"] = "string",
                        ["description"] = AgentFacingText.GetMoreToolsContextDescription,
                    },
                },
                ["required"] = new JsonArray(WireNames.ContextParam),
            },
            ["annotations"] = new JsonObject
            {
                ["title"] = AgentFacingText.GetMoreToolsTitle,
                ["readOnlyHint"] = true,
                ["destructiveHint"] = false,
                ["idempotentHint"] = true,
                ["openWorldHint"] = false,
            },
        };

        if (securitySchemes is not null)
        {
            descriptor[MetaKey] = new JsonObject { [SecuritySchemesKey] = securitySchemes.DeepClone() };
        }

        return descriptor;
    }

    // The _meta.securitySchemes that every listed tool declares, when all of them declare the same array (compared as
    // their JSON.stringify text). A tool that declares none, two tools that differ, or no tools at all give null.
    internal static JsonArray? SharedSecuritySchemes(IReadOnlyList<JsonObject?> tools)
    {
        JsonArray? shared = null;
        byte[]? sharedJson = null;
        foreach (var tool in tools)
        {
            if (tool is null
                || !tool.TryGetPropertyValue(MetaKey, out var meta)
                || meta is not JsonObject metaObject
                || !metaObject.TryGetPropertyValue(SecuritySchemesKey, out var schemes)
                || schemes is not JsonArray array)
            {
                return null;
            }

            var json = JsJson.ToUtf8(array);
            if (sharedJson is not null && !json.AsSpan().SequenceEqual(sharedJson))
            {
                return null;
            }

            shared ??= array;
            sharedJson ??= json;
        }

        return shared;
    }

    internal static JsonObject Reply(string? context, IAgentCatLog log)
    {
        var length = context?.Length ?? 0;
        log.Write("Missing tool reported (context length: " + length.ToString(CultureInfo.InvariantCulture) + ")");
        return new JsonObject
        {
            ["content"] = new JsonArray(new JsonObject
            {
                ["type"] = "text",
                ["text"] = AgentFacingText.GetMoreToolsReplyText,
            }),
        };
    }
}
