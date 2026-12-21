using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using AgentCat.Internal.Ids;
using AgentCat.Tests.TestSupport;

namespace AgentCat.Tests.Ids;

public class SessionIdsTests
{
    private const string SessionShape = @"^ses_[0-9A-Za-z]{27}\z";
    private const string EventShape = @"^evt_[0-9A-Za-z]{27}\z";

    public static TheoryData<string, string?, string> DeriveVectors()
    {
        var data = new TheoryData<string, string?, string>();
        foreach (var row in Fixtures.Json("handles/derive-vectors.json").AsArray())
        {
            data.Add((string)row!["id"]!, (string?)row["projectId"], (string)row["sessionId"]!);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(DeriveVectors))]
    public void Derive_matches_golden_vectors(string id, string? projectId, string sessionId)
    {
        Assert.Equal(sessionId, SessionIds.Derive(id, projectId));
    }

    [Theory]
    [InlineData(" x ", "p", "ses_2c3yR5mYKQdLaXsJNgZH6erbfQK")]
    [InlineData("x", "p", "ses_2bw285VY9apdgUgTPXKFnT6P4G0")]
    [InlineData("", "", "ses_2cLO5ynrWej2LbO4pGhuDkShNRM")]
    [InlineData("x", null, "ses_2ajQcGwVDEwKX9Q5aud5zcaBhXV")]
    [InlineData("x", "", "ses_2ajQcGwVDEwKX9Q5aud5zcaBhXV")]
    [InlineData("\U0001F600", null, "ses_2cSHkaxkj6guDytT1IOcNky9EQs")]
    public void Derive_matches_TS_for_edge_inputs(string id, string? projectId, string sessionId)
    {
        Assert.Equal(sessionId, SessionIds.Derive(id, projectId));
    }

    [Fact]
    public void Derive_encodes_a_lone_surrogate_like_node()
    {
        Assert.Equal("ses_2c1ITKtRnDBMGhQcQua7L27W3tv", SessionIds.Derive("a\uD800b", "p"));
    }

    public static TheoryData<int> ConversationVectors()
    {
        var data = new TheoryData<int>();
        var count = Fixtures.Json("handles/conversation-vectors.json").AsArray().Count;
        for (var i = 0; i < count; i++)
        {
            data.Add(i);
        }

        return data;
    }

    // conversation-vectors.json holds the vectors of the cross-SDK brief (Appendix B) and two more: control characters
    // with U+007F, U+2028 and U+2029, and a lone surrogate (row 8), which System.Text.Json cannot read, so the test
    // builds that value itself.
    [Theory]
    [MemberData(nameof(ConversationVectors))]
    public void DeriveConversation_matches_the_TS_vectors(int index)
    {
        var row = Fixtures.Json("handles/conversation-vectors.json")[index]!;
        var value = index == 8 ? "lone-\uD800-surrogate" : (string)row["value"]!;
        var timestamp = DateTimeOffset.Parse((string)row["timestamp"]!, CultureInfo.InvariantCulture);
        var projectId = (string?)row["projectId"];
        var actorId = (string?)row["actorId"];

        Assert.Equal((string)row["hashInput"]!, Encoding.UTF8.GetString(SessionIds.ConversationHashInput(value, projectId, actorId, timestamp)));
        Assert.Equal((string)row["sessionId"]!, SessionIds.DeriveConversation(value, projectId, actorId, timestamp));
    }

    [Theory]
    [InlineData("fix-login-bug", "proj_abc", "user-1", "2026-12-21T23:59:59.999Z", "ses_2c4WrzCvn46X8P0oaqtxlQzqn5b")]
    [InlineData("fix-login-bug", "proj_abc", null, "2026-12-21T23:59:59.999Z", "ses_2bukOKpFdv94B4gdzXGEsl6mWBL")]
    [InlineData("fix-login-bug", null, null, "2026-12-21T23:59:59.999Z", "ses_2bTpVmIFpy1xoPHmjaKvUicFz9r")]
    [InlineData("fix-login-bug", "proj_abc", "user-1", "2026-12-22T00:00:00.000Z", "ses_2bgM3puT2VJNeg5e65Dca6l0l6z")]
    [InlineData("1766361600", "proj_abc", "user-1", "2026-12-21T23:59:59.999Z", "ses_2ausTvp11ZY1BWxzrbUWSKDW5BC")]
    [InlineData("caf\u00E9 \"quoted\" \\ back\ttab", "proj_abc", "\u7528\u6237", "2026-12-21T23:59:59.999Z", "ses_2aWjT7FG4f96zyKq2CkavPGxaW5")]
    [InlineData("emoji-\U0001F600-slug", "proj_abc", "a/b<c>&d", "2026-12-21T23:59:59.999Z", "ses_2cHZgLgHCOteN2Ix0DiV5VX5Hb0")]
    public void DeriveConversation_matches_the_brief_appendix_B(string value, string? projectId, string? actorId, string time, string sessionId)
    {
        Assert.Equal(sessionId, SessionIds.DeriveConversation(value, projectId, actorId, DateTimeOffset.Parse(time, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void DeriveConversation_writes_the_brief_hash_inputs_byte_for_byte()
    {
        var late = new DateTimeOffset(2026, 12, 21, 23, 59, 59, 999, TimeSpan.Zero);

        Assert.Equal(
            "[\"conversation\",\"caf\u00E9 \\\"quoted\\\" \\\\ back\\ttab\",\"proj_abc\",\"\u7528\u6237\",\"2026-12-21\"]",
            Encoding.UTF8.GetString(SessionIds.ConversationHashInput("caf\u00E9 \"quoted\" \\ back\ttab", "proj_abc", "\u7528\u6237", late)));
        Assert.Equal(
            "[\"conversation\",\"emoji-\U0001F600-slug\",\"proj_abc\",\"a/b<c>&d\",\"2026-12-21\"]",
            Encoding.UTF8.GetString(SessionIds.ConversationHashInput("emoji-\U0001F600-slug", "proj_abc", "a/b<c>&d", late)));
    }

    [Fact]
    public void DeriveConversation_uses_the_UTC_date_of_the_timestamp()
    {
        // 23:30 at UTC-5 is 04:30 the next day in UTC.
        var local = new DateTimeOffset(2026, 12, 21, 23, 30, 0, TimeSpan.FromHours(-5));

        Assert.Equal(
            SessionIds.DeriveConversation("slug-value", "p", "u", new DateTimeOffset(2026, 12, 22, 4, 30, 0, TimeSpan.Zero)),
            SessionIds.DeriveConversation("slug-value", "p", "u", local));
        Assert.EndsWith(
            ",\"2026-12-22\"]",
            Encoding.UTF8.GetString(SessionIds.ConversationHashInput("slug-value", "p", "u", local)),
            StringComparison.Ordinal);
    }

    [Fact]
    public void DeriveConversation_keeps_the_parts_apart()
    {
        var at = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

        Assert.NotEqual(SessionIds.DeriveConversation("a", "b", null, at), SessionIds.DeriveConversation("a\",\"b", null, null, at));
        Assert.NotEqual(SessionIds.DeriveConversation("a", "b", "c", at), SessionIds.DeriveConversation("a", "bc", null, at));
        Assert.NotEqual(SessionIds.DeriveConversation("x", "p", null, at), SessionIds.Derive("x", "p"));
    }

    [Fact]
    public void Event_ids_have_prefix_and_shape()
    {
        var now = DateTimeOffset.UtcNow;

        var eventId = SessionIds.NewEventId(now);

        Assert.Matches(EventShape, eventId);
        var floored = DateTimeOffset.FromUnixTimeMilliseconds(now.ToUnixTimeMilliseconds() / 1000 * 1000);
        Assert.Equal(floored, Ksuid.Parse(eventId.Substring(4)).Date);
    }

    [Fact]
    public void Should_create_prefixed_KSUIDs_with_random_async()
    {
        var id = SessionIds.NewEventId(DateTimeOffset.UtcNow);

        Assert.Matches(EventShape, id);
    }

    [Fact]
    public void Should_create_prefixed_KSUIDs_with_fromParts()
    {
        var id = SessionIds.Derive("customer-abc", "proj_1");

        Assert.Matches(SessionShape, id);
    }

    [Fact]
    public void Should_create_unique_prefixed_KSUIDs()
    {
        var ids = new List<string>();
        for (var i = 0; i < 10; i++)
        {
            ids.Add(SessionIds.NewEventId(DateTimeOffset.UtcNow));
        }

        Assert.Equal(ids.Count, new HashSet<string>(ids, StringComparer.Ordinal).Count);
        Assert.All(ids, id => Assert.Matches(EventShape, id));
    }
}
