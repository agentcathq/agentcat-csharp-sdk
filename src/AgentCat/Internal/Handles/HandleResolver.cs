using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using AgentCat.Internal.Ids;
using AgentCat.Internal.Json;
using AgentCat.Internal.Text;

namespace AgentCat.Internal.Handles;

internal static class HandleResolver
{
    internal static HandleResolution Resolve(
        IReadOnlyDictionary<string, JsonElement>? arguments,
        bool hookMode,
        bool agentTracking,
        bool sessionParamIsOurs)
    {
        SessionSource source;
        string? sessionKey = null;
        if (hookMode)
        {
            // Provisional: the pipeline sets the session ID and the final source once the hook settles.
            source = SessionSource.Hook;
        }
        else if (!sessionParamIsOurs)
        {
            // The tool declares its own session_id: nothing in the arguments is AgentCat's to read.
            source = SessionSource.Foreign;
        }
        else
        {
            // Any value is a conversation value: it is hashed, never adopted, so no shape is required of it. The
            // start sentinel of the earlier handshake, like an absent or empty value, leaves the session to the backend.
            var supplied = ExtractConversationValue(arguments);
            if (supplied is not null && !IsStartSentinel(supplied))
            {
                sessionKey = supplied;
                source = SessionSource.Supplied;
            }
            else
            {
                source = SessionSource.Omitted;
            }
        }

        var agentId = agentTracking ? ExtractHandle(arguments, WireNames.AgentIdParam) : null;
        return new HandleResolution(source, sessionKey, hookMode, agentId);
    }

    // A non-empty hook value derives the session ID. After a null, empty, failed or late hook the event has no
    // session ID and the backend assigns the session.
    internal static (string SessionId, SessionSource Source) FromHookValue(string? value, string? projectId)
    {
        var trimmed = value is null ? string.Empty : JsSemantics.Trim(value);
        return trimmed.Length > 0
            ? (SessionIds.Derive(trimmed, projectId), SessionSource.Hook)
            : (string.Empty, SessionSource.Omitted);
    }

    // The schema asks for a string, but agents often send a Unix timestamp as a number, so a finite number counts too,
    // in the decimal form JavaScript's String() gives it.
    internal static string? ExtractConversationValue(IReadOnlyDictionary<string, JsonElement>? arguments)
    {
        if (arguments is not null
            && arguments.TryGetValue(WireNames.SessionIdParam, out var value)
            && value.ValueKind == JsonValueKind.Number)
        {
            return double.TryParse(value.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                && !double.IsNaN(number)
                && !double.IsInfinity(number)
                    ? JsJson.NumberText(number)
                    : null;
        }

        return ExtractHandle(arguments, WireNames.SessionIdParam);
    }

    internal static string? ExtractHandle(IReadOnlyDictionary<string, JsonElement>? arguments, string name)
    {
        if (arguments is null
            || !arguments.TryGetValue(name, out var value)
            || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var trimmed = JsSemantics.Trim(JsJson.ReadString(value));
        return trimmed.Length > 0 ? trimmed : null;
    }

    private static bool IsStartSentinel(string value)
        => string.Equals(value.ToLowerInvariant(), AgentFacingText.SessionStartSentinel, StringComparison.Ordinal);
}
