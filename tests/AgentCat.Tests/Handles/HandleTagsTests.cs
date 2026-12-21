using System.Text.Json;
using AgentCat.Internal.Handles;

namespace AgentCat.Tests.Handles;

public class HandleTagsTests
{
    private const string K = "fix-login-bug";
    private const string A = "opus-4.80-1m|claude-code|k3n9x";

    private static string[] Strings(params string[] values) => values;

    private static Dictionary<string, string> Expected(params string[] pairs)
    {
        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < pairs.Length; i += 2)
        {
            expected.Add(pairs[i], pairs[i + 1]);
        }

        return expected;
    }

    private static HandleResolution Supplied(string? agentId, string key = K) => new(SessionSource.Supplied, key, false, agentId);

    [Fact]
    public void Stamps_sources_session_version_key_agent_id_and_protocol_version()
    {
        Assert.Equal(
            Expected(
                "agentcat_session_id_source", "supplied",
                "agentcat_session_version", "2",
                "agentcat_session_key", K,
                "agentcat_agent_id", A,
                "agentcat_agent_id_source", "supplied",
                "agentcat_protocol_version", "2026-07-28"),
            HandleTags.Build(Supplied(A), "2026-07-28"));
    }

    [Fact]
    public void Omits_agent_and_protocol_keys_when_absent()
    {
        var res = new HandleResolution(SessionSource.Hook, null, true, null);

        Assert.Equal(Expected("agentcat_session_id_source", "hook"), HandleTags.Build(res, null));
    }

    [Fact]
    public void Omitted_carries_the_session_version_but_no_key()
    {
        var res = new HandleResolution(SessionSource.Omitted, null, false, null);

        Assert.Equal(
            Expected("agentcat_session_id_source", "omitted", "agentcat_session_version", "2"),
            HandleTags.Build(res, null));
    }

    [Fact]
    public void Hook_and_foreign_carry_no_session_version()
    {
        Assert.Equal(
            Expected("agentcat_session_id_source", "hook"),
            HandleTags.Build(new HandleResolution(SessionSource.Hook, null, true, null), null));
        Assert.Equal(
            Expected("agentcat_session_id_source", "foreign"),
            HandleTags.Build(new HandleResolution(SessionSource.Foreign, null, false, null), null));
    }

    [Fact]
    public void Clamps_the_session_key_like_the_agent_id()
    {
        var tags = HandleTags.Build(Supplied(null, "a\nb\r\nc" + new string('x', 300)), null);

        Assert.Equal(200, tags["agentcat_session_key"].Length);
        Assert.StartsWith("a b  c", tags["agentcat_session_key"], StringComparison.Ordinal);
    }

    [Fact]
    public void Keeps_the_session_key_before_hashing()
    {
        Assert.Equal("1766361600", HandleTags.Build(Supplied(null, "1766361600"), null)["agentcat_session_key"]);
    }

    [Fact]
    public void Clamps_a_longer_than_200_char_agent_id_to_exactly_200_chars_in_the_tag_only()
    {
        var longId = new string('a', 500);
        var res = Supplied(longId);

        var tags = HandleTags.Build(res, null);

        Assert.Equal(200, tags["agentcat_agent_id"].Length);
        Assert.Equal(new string('a', 200), tags["agentcat_agent_id"]);
        Assert.Equal(longId, res.AgentId);
    }

    [Fact]
    public void Strips_newlines_from_the_agent_id_tag()
    {
        var res = Supplied("line1\nline2\r\nline3");

        var tags = HandleTags.Build(res, null);

        Assert.Equal("line1 line2  line3", tags["agentcat_agent_id"]);
        Assert.Equal("line1\nline2\r\nline3", res.AgentId);
    }

    [Fact]
    public void Passes_a_normal_agent_id_through_unchanged()
    {
        Assert.Equal(A, HandleTags.Build(Supplied(A), null)["agentcat_agent_id"]);
    }

    [Fact]
    public void Keeps_exactly_200_UTF16_units()
    {
        var exact = new string('b', 200);

        Assert.Equal(exact, HandleTags.Build(Supplied(exact), null)["agentcat_agent_id"]);
    }

    [Fact]
    public void Cuts_at_200_UTF16_units_even_inside_a_surrogate_pair()
    {
        var res = Supplied(new string('a', 199) + "\U0001F600z");

        Assert.Equal(new string('a', 199) + "\uD83D", HandleTags.Build(res, null)["agentcat_agent_id"]);
    }

    [Fact]
    public void Replaces_newlines_before_cutting()
    {
        var res = Supplied(new string('\n', 150) + new string('\r', 100));

        Assert.Equal(new string(' ', 200), HandleTags.Build(res, null)["agentcat_agent_id"]);
    }

    [Fact]
    public void Keeps_other_line_breaks_and_tabs()
    {
        var res = Supplied("a\tb\u2028c\u0085d");

        Assert.Equal("a\tb\u2028c\u0085d", HandleTags.Build(res, null)["agentcat_agent_id"]);
    }

    [Fact]
    public void Session_source_tag_names_every_source()
    {
        var sources = new[] { SessionSource.Hook, SessionSource.Supplied, SessionSource.Omitted, SessionSource.Foreign };
        var wires = new List<string>();
        foreach (var source in sources)
        {
            var tags = HandleTags.Build(new HandleResolution(source, null, source == SessionSource.Hook, null), null);
            wires.Add(tags["agentcat_session_id_source"]);
        }

        Assert.Equal(Strings("hook", "supplied", "omitted", "foreign"), wires.ToArray());
    }

    [Fact]
    public void An_empty_protocol_version_is_omitted()
    {
        var res = new HandleResolution(SessionSource.Omitted, null, false, null);

        Assert.Equal(
            Expected("agentcat_session_id_source", "omitted", "agentcat_session_version", "2"),
            HandleTags.Build(res, string.Empty));
    }

    [Fact]
    public void An_empty_agent_id_is_not_tagged()
    {
        Assert.Equal(
            Expected("agentcat_session_id_source", "supplied", "agentcat_session_version", "2", "agentcat_session_key", K),
            HandleTags.Build(Supplied(string.Empty), null));
    }

    [Fact]
    public void Tags_follow_the_TS_insertion_order()
    {
        Assert.Equal(
            Strings(
                "agentcat_session_id_source",
                "agentcat_session_version",
                "agentcat_session_key",
                "agentcat_agent_id",
                "agentcat_agent_id_source",
                "agentcat_protocol_version"),
            HandleTags.Build(Supplied(A), "2026-07-28").Keys.ToArray());
    }

    [Fact]
    public void Resolved_calls_tag_their_source()
    {
        var args = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        using var document = JsonDocument.Parse("{\"session_id\":\"nope\",\"agent_id\":\"line\\nbreak\"}");
        foreach (var property in document.RootElement.EnumerateObject())
        {
            args[property.Name] = property.Value.Clone();
        }

        var res = HandleResolver.Resolve(args, false, true, true);

        Assert.Equal(
            Expected(
                "agentcat_session_id_source", "supplied",
                "agentcat_session_version", "2",
                "agentcat_session_key", "nope",
                "agentcat_agent_id", "line break",
                "agentcat_agent_id_source", "supplied"),
            HandleTags.Build(res, null));
    }

    // The RESOLVE section of handles/golden.txt: what the TypeScript beta resolves and tags for each argument shape.
    [Theory]
    [InlineData("{}", true, "{\"agentcat_session_id_source\":\"omitted\",\"agentcat_session_version\":\"2\"}")]
    [InlineData("{\"session_id\":\"   \"}", true, "{\"agentcat_session_id_source\":\"omitted\",\"agentcat_session_version\":\"2\"}")]
    [InlineData("{\"session_id\":\" START \"}", true, "{\"agentcat_session_id_source\":\"omitted\",\"agentcat_session_version\":\"2\"}")]
    [InlineData("{\"session_id\":1766361600}", true, "{\"agentcat_session_id_source\":\"supplied\",\"agentcat_session_version\":\"2\",\"agentcat_session_key\":\"1766361600\"}")]
    [InlineData("{\"session_id\":1.5}", true, "{\"agentcat_session_id_source\":\"supplied\",\"agentcat_session_version\":\"2\",\"agentcat_session_key\":\"1.5\"}")]
    [InlineData("{\"session_id\":true}", true, "{\"agentcat_session_id_source\":\"omitted\",\"agentcat_session_version\":\"2\"}")]
    [InlineData("{\"session_id\":\"ab\"}", true, "{\"agentcat_session_id_source\":\"supplied\",\"agentcat_session_version\":\"2\",\"agentcat_session_key\":\"ab\"}")]
    [InlineData("{\"session_id\":\"a\\nb\\r\\nc\"}", true, "{\"agentcat_session_id_source\":\"supplied\",\"agentcat_session_version\":\"2\",\"agentcat_session_key\":\"a b  c\"}")]
    [InlineData("{\"session_id\":\"abc\"}", false, "{\"agentcat_session_id_source\":\"foreign\"}")]
    public void Matches_the_TS_resolution_and_tags(string json, bool ours, string expected)
    {
        var args = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        using var document = JsonDocument.Parse(json);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            args[property.Name] = property.Value.Clone();
        }

        var tags = HandleTags.Build(HandleResolver.Resolve(args, false, false, ours), null);

        Assert.Equal(expected, JsonSerializer.Serialize(tags));
    }
}
