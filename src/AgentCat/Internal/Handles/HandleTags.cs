using System;
using System.Collections.Generic;
using AgentCat.Internal.Text;

namespace AgentCat.Internal.Handles;

internal static class HandleTags
{
    private const int MaxTagLength = 200;

    internal static Dictionary<string, string> Build(HandleResolution resolution, string? protocolVersion)
    {
        var tags = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [WireNames.TagSessionSource] = resolution.SessionSource.ToWire(),
        };

        if (resolution.SessionSource is SessionSource.Supplied or SessionSource.Omitted)
        {
            tags[WireNames.TagSessionVersion] = WireNames.SessionVersion;
        }

        if (resolution.SessionKey is { } sessionKey)
        {
            // The value the agent sent, before hashing.
            tags[WireNames.TagSessionKey] = Clamp(sessionKey);
        }

        if (resolution.AgentId is { Length: > 0 } agentId)
        {
            tags[WireNames.TagAgentId] = Clamp(agentId);
            tags[WireNames.TagAgentSource] = WireNames.AgentSourceSupplied;
        }

        if (protocolVersion is { Length: > 0 })
        {
            tags[WireNames.TagProtocolVersion] = protocolVersion;
        }

        return tags;
    }

    // SDK tags skip tag validation, redaction and truncation, so each value is clamped here: line breaks become spaces,
    // then the value is cut to 200 UTF-16 units.
    private static string Clamp(string value)
    {
        var tag = value.Replace('\r', ' ').Replace('\n', ' ');
        return tag.Length > MaxTagLength ? tag.Substring(0, MaxTagLength) : tag;
    }
}
