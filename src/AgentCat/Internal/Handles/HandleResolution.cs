using System;

namespace AgentCat.Internal.Handles;

internal enum SessionSource
{
    Hook,
    Supplied,
    Omitted,
    Foreign,
}

// SessionKey is the conversation value the agent sent as session_id (source Supplied only). The pipeline derives the
// session ID from it once the identify hook has settled, because the actor is part of the hash.
internal sealed record HandleResolution(SessionSource SessionSource, string? SessionKey, bool HookMode, string? AgentId);

internal static class SessionSourceExtensions
{
    internal static string ToWire(this SessionSource source) => source switch
    {
        SessionSource.Hook => "hook",
        SessionSource.Supplied => "supplied",
        SessionSource.Omitted => "omitted",
        SessionSource.Foreign => "foreign",
        _ => throw new ArgumentOutOfRangeException(nameof(source)),
    };
}
