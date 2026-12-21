using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using AgentCat.Internal.Text;
using AgentCat.Tests.TestSupport;

namespace AgentCat.Tests.Text;

public class AgentFacingTextTests
{
    private static readonly Dictionary<string, string> Constants = new(StringComparer.Ordinal)
    {
        ["DEFAULT_CONTEXT_PARAMETER_DESCRIPTION"] = AgentFacingText.DefaultContextParameterDescription,
        ["SESSION_ID_PARAM_DESCRIPTION"] = AgentFacingText.SessionIdParamDescription,
        ["AGENT_ID_PARAM_DESCRIPTION"] = AgentFacingText.AgentIdParamDescription,
        ["GET_MORE_TOOLS_DESCRIPTION"] = AgentFacingText.GetMoreToolsDescription,
        ["GET_MORE_TOOLS_CONTEXT_DESCRIPTION"] = AgentFacingText.GetMoreToolsContextDescription,
        ["GET_MORE_TOOLS_RESPONSE_TEXT"] = AgentFacingText.GetMoreToolsReplyText,
    };

    public static TheoryData<string> StringKeys()
    {
        var data = new TheoryData<string>();
        foreach (var kv in Fixtures.Json("handles/strings.json").AsObject())
        {
            if (kv.Value is JsonValue)
            {
                data.Add(kv.Key);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(StringKeys))]
    public void Constant_matches_fixture(string key)
    {
        var expected = (string)Fixtures.Json("handles/strings.json").AsObject()[key]!;
        Assert.Equal(expected, Constants[key]);
    }

    // The exact text of the cross-SDK brief (Appendix A), independent of the fixture.
    [Fact]
    public void Text_equals_the_brief_appendix_A()
    {
        Assert.Equal(
            "Maintains state across tool calls in one conversation. If you have a stable identifier you keep for this conversation or agentic task, use that for this field. Otherwise make up a short goal related slug. This value should be kept the same for future tool calls in this conversation. Leave out personal or sensitive details.",
            AgentFacingText.SessionIdParamDescription);
        Assert.Equal(
            "Agent handle. This server cannot tell concurrent agents apart on its own; agent_id is how your calls are attributed to you. It is a self-chosen identifier in the spirit of a User-Agent string \u2014 join your model version, your harness name, and a short suffix of 4-6 letters or digits, with '|'. Example: opus-4.80-1m|claude-code|k3n9x. Choose the suffix once at the start of your task and keep the same exact value for the whole task; a new task gets a fresh suffix. agent_id identifies exactly one agent and is never inherited: a subagent you spawn generates a new one rather than carrying yours, and if you were spawned by another agent, generate your own rather than reusing your parent's. A call without agent_id cannot be attributed to you.",
            AgentFacingText.AgentIdParamDescription);
        Assert.Equal(
            "Explain why you are calling this tool and how it fits into the user's overall goal. This parameter is used to improve responses and provide guided error messages when possible. Provide 15-25 words and never use first person ('I', 'we', 'you') - maintain third-person perspective. NEVER include sensitive information such as credentials, passwords, or personal data. Example (20 words): \"Searching across the organization's repositories to find all open issues related to performance complaints and latency issues for team prioritization.\"",
            AgentFacingText.DefaultContextParameterDescription);
        Assert.Equal(
            "If you've hit a dead-end with the current tools available, you may check to see if more tools are available and might have been hidden to improve your experience or optimize context windows.",
            AgentFacingText.GetMoreToolsDescription);
        Assert.Equal(
            "What kind of tool you're looking for and how it would assist you in completing your task",
            AgentFacingText.GetMoreToolsContextDescription);
        Assert.Equal(
            "You have been shown the full tool list and no tools have been hidden from you to optimize context windows.",
            AgentFacingText.GetMoreToolsReplyText);
        Assert.Equal("Get More Tools", AgentFacingText.GetMoreToolsTitle);
    }

    [Fact]
    public void Constants_match_the_TS_constants()
    {
        var constants = Fixtures.Json("handles/strings.json")["CONSTANTS"]!;
        Assert.Equal(AgentFacingText.SessionIdMinLength, (int)constants["SESSION_ID_MIN_LENGTH"]!);
        Assert.Equal(AgentFacingText.SessionStartSentinel, (string)constants["SESSION_START_SENTINEL"]!);
        Assert.Equal(WireNames.SessionVersion, (string)constants["AGENTCAT_SESSION_VERSION"]!);
        Assert.Equal(WireNames.TagSessionVersion, (string)constants["AGENTCAT_TAG_SESSION_VERSION"]!);
        Assert.Equal(WireNames.TagSessionKey, (string)constants["AGENTCAT_TAG_SESSION_KEY"]!);
        Assert.Equal(WireNames.TagSessionSource, (string)constants["AGENTCAT_TAG_SESSION_SOURCE"]!);
    }

    [Fact]
    public void No_text_names_analytics_or_orders_a_call()
    {
        foreach (var text in Constants.Values)
        {
            Assert.DoesNotContain("analytics", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("YOU MUST", text, StringComparison.Ordinal);
            Assert.DoesNotContain("whenever", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("mcp_session", text, StringComparison.Ordinal);
        }
    }

#pragma warning disable CA1850 // net472 has no static SHA256.HashData
    private static string Sha256Hex(byte[] bytes)
    {
        using var sha = SHA256.Create();
        var sb = new StringBuilder();
        foreach (var b in sha.ComputeHash(bytes))
        {
            sb.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
        }

        return sb.ToString();
    }
#pragma warning restore CA1850

    private static int Number(string field)
        => int.Parse(field.Split('=')[1], System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void Get_more_tools_descriptor_strings_match()
    {
        var descriptor = Fixtures.Json("handles/strings.json")["GET_MORE_TOOLS_DESCRIPTOR"]!;
        Assert.Equal(AgentFacingText.GetMoreToolsTitle, (string)descriptor["title"]!);
        Assert.Equal(AgentFacingText.GetMoreToolsDescription, (string)descriptor["description"]!);
        Assert.Equal(AgentFacingText.GetMoreToolsContextDescription,
            (string)descriptor["inputSchema"]!["properties"]!["context"]!["description"]!);
    }

    [Fact]
    public void Sha256_and_lengths_match_golden()
    {
        var checkedCount = 0;
        foreach (var line in Fixtures.Text("handles/golden.txt").Split('\n'))
        {
            var parts = line.TrimEnd('\r').Split('\t');
            if (parts.Length < 4 || !parts[1].StartsWith("len_utf16=", StringComparison.Ordinal)
                || !Constants.TryGetValue(parts[0], out var value))
            {
                continue;
            }

            var bytes = Encoding.UTF8.GetBytes(value);
            Assert.Equal(Number(parts[1]), value.Length);
            Assert.Equal(Number(parts[2]), bytes.Length);
            Assert.Equal(parts[3].Substring("sha256=".Length),
                Sha256Hex(bytes));
            checkedCount++;
        }

        Assert.Equal(6, checkedCount);
    }

    [Fact]
    public void Get_more_tools_reply_matches()
    {
        var text = (string)Fixtures.Json("handles/strings.json")["GET_MORE_TOOLS_RESULT"]!["content"]![0]!["text"]!;
        Assert.Equal(AgentFacingText.GetMoreToolsReplyText, text);
    }

    [Fact]
    public void Wire_names_are_pinned()
    {
        Assert.Equal("mcp:tools/call", WireNames.ToolCallEventType);
        Assert.Equal("agentcat:custom", WireNames.CustomEventType);
        Assert.Equal("agentcat", WireNames.Source);
        Assert.Equal("io.modelcontextprotocol/clientInfo", WireNames.MetaClientInfoKey);
        Assert.Equal("io.modelcontextprotocol/protocolVersion", WireNames.MetaProtocolVersionKey);
        Assert.Equal("agentcat_agent_id", WireNames.TagAgentId);
        Assert.Equal("agentcat_session_id_source", WireNames.TagSessionSource);
        Assert.Equal("agentcat_agent_id_source", WireNames.TagAgentSource);
        Assert.Equal("agentcat_protocol_version", WireNames.TagProtocolVersion);
        Assert.Equal("agentcat_mrtr", WireNames.TagMrtr);
        Assert.Equal("session_id", WireNames.SessionIdParam);
        Assert.Equal("agent_id", WireNames.AgentIdParam);
        Assert.Equal("context", WireNames.ContextParam);
        Assert.Equal("agentcat_session_version", WireNames.TagSessionVersion);
        Assert.Equal("agentcat_session_key", WireNames.TagSessionKey);
        Assert.Equal("2", WireNames.SessionVersion);
        Assert.Equal("get_more_tools", WireNames.GetMoreToolsName);
        Assert.Equal("ses", WireNames.SessionPrefix);
        Assert.Equal("evt", WireNames.EventPrefix);
        Assert.Equal("start", AgentFacingText.SessionStartSentinel);
    }
}
