using AgentCat.Internal.Ids;
using AgentCat.Internal.Text;
using ModelContextProtocol.Protocol;

namespace AgentCat.Tests.E2E;

// AgentCat log lines that the end-to-end tests assert on.
internal static class ExpectedLog
{
    // The start of the line a server writes after the AgentCat API accepted an event: then the event ID and " |".
    internal const string SentPrefix = "Successfully sent event ";
    internal const string SetupStartedPrefix = "AgentCat setup started | project " + E2EToolkit.ProjectId + " |";
    internal const string SetupCompletePrefix = "AgentCat setup complete | project " + E2EToolkit.ProjectId + " |";
    internal const string Rebuilt = "Rebuilt injection registries on demand (tools/call before tools/list on this instance)";
}

internal static class E2EAssert
{
    // The shape of a session ID that AgentCat derives.
    internal const string SessionIdPattern = "^ses_[0-9A-Za-z]{27}$";

    // Asserts a well-formed session ID and returns it.
    internal static string SessionId(string? value)
    {
        Assert.NotNull(value);
        Assert.Matches(SessionIdPattern, value);
        return value;
    }

    // The event of a call that sent this conversation value: its session ID is the hash of the value, the project, the
    // identified actor and the UTC date of the event, and its tags name the source, the version and the raw value.
    internal static void Derived(WireEvent e, string value)
    {
        Assert.NotNull(e.Timestamp);
        Assert.Equal(SessionIds.DeriveConversation(value, e.ProjectId, e.IdentifyActorGivenId, e.Timestamp.Value), SessionId(e.SessionId));
        Assert.Equal("supplied", e.Tag(WireNames.TagSessionSource));
        Assert.Equal(WireNames.SessionVersion, e.Tag(WireNames.TagSessionVersion));
        Assert.Equal(value, e.Tag(WireNames.TagSessionKey));
    }

    // The event of a call without a usable session_id: no session ID, so the backend assigns the session.
    internal static void Omitted(WireEvent e)
    {
        Assert.Null(e.SessionId);
        Assert.Equal("omitted", e.Tag(WireNames.TagSessionSource));
        Assert.Equal(WireNames.SessionVersion, e.Tag(WireNames.TagSessionVersion));
        Assert.Null(e.Tag(WireNames.TagSessionKey));
    }

    // AgentCat adds nothing to a result: no session text block and no mcp_session field.
    internal static void Untouched(CallToolResult result)
    {
        Assert.DoesNotContain(ToolResults.Texts(result), t => t.StartsWith("[session_id", StringComparison.Ordinal));
        Assert.False(ToolResults.StructuredContent(result)?.ContainsKey("mcp_session") ?? false);
    }

    // A call that did not end in isError; the failure message carries the result's text blocks.
    internal static void Succeeded(CallToolResult result)
        => Assert.True(result.IsError is not true, "The call returned isError: " + string.Join(" | ", ToolResults.Texts(result)));
}
