using System;
using System.Buffers.Binary;
using System.Globalization;
using AgentCat.Internal.Json;
using AgentCat.Internal.Text;

namespace AgentCat.Internal.Ids;

internal static class SessionIds
{
    private const long Epoch2024Milliseconds = 1_704_067_200_000;
    private const long OffsetModulus = 31_536_000_000;
    private const string SessionIdPrefix = WireNames.SessionPrefix + "_";
    private const string EventIdPrefix = WireNames.EventPrefix + "_";
    private const string ConversationTag = "conversation";

    internal static string NewEventId(DateTimeOffset now) => EventIdPrefix + Ksuid.NewRandom(now).ToString();

    // Hook mode: the same customer identifier and project always give the same session ID.
    internal static string Derive(string id, string? projectId)
        => FromHash(Crypto.Sha256Utf8(string.IsNullOrEmpty(projectId) ? id : id + ":" + projectId));

    // The conversation value an agent sent as session_id, with the project, the actor's given ID (when identify
    // resolved one) and the UTC date of the call. The hash input is the JSON.stringify text of the array
    // ["conversation", value, projectId, actorId, "YYYY-MM-DD"], so no part can imitate another. The same inputs always
    // give the same ID, across requests, processes and restarts. Accepted limits: a conversation that crosses UTC
    // midnight becomes two sessions, and anonymous callers that send the same value on the same day share one.
    internal static string DeriveConversation(string value, string? projectId, string? actorId, DateTimeOffset timestamp)
        => FromHash(Crypto.Sha256(ConversationHashInput(value, projectId, actorId, timestamp)));

    internal static byte[] ConversationHashInput(string value, string? projectId, string? actorId, DateTimeOffset timestamp)
        => JsJson.StringArrayToUtf8(
            ConversationTag,
            value,
            projectId ?? string.Empty,
            actorId ?? string.Empty,
            timestamp.UtcDateTime.ToString("yyyy'-'MM'-'dd", CultureInfo.InvariantCulture));

    // A fixed epoch plus a hash-derived offset of at most a year keeps the timestamp deterministic.
    private static string FromHash(byte[] hash)
    {
        var offset = BinaryPrimitives.ReadUInt32BigEndian(hash) % OffsetModulus;
        var ksuid = Ksuid.FromParts(Epoch2024Milliseconds + offset, hash.AsSpan(4, Ksuid.PayloadLength));
        return SessionIdPrefix + ksuid.ToString();
    }
}
