using System.Text;
using System.Text.Json;
using AgentCat.Internal.Handles;
using AgentCat.Internal.Ids;

namespace AgentCat.Tests.Handles;

public class HandleResolverTests
{
    private const string Agent = "opus-4.80-1m|claude-code|k3n9x";

    private static Dictionary<string, JsonElement> Args(string json) => Args(Encoding.UTF8.GetBytes(json));

    private static Dictionary<string, JsonElement> Args(byte[] utf8Json)
    {
        using var document = JsonDocument.Parse(utf8Json);
        var args = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            args[property.Name] = property.Value.Clone();
        }

        return args;
    }

    private static Dictionary<string, JsonElement> SessionArg(string value)
        => Args("{\"session_id\":" + JsonSerializer.Serialize(value) + "}");

    private static HandleResolution Prompted(IReadOnlyDictionary<string, JsonElement>? args, bool agentTracking = false)
        => HandleResolver.Resolve(args, hookMode: false, agentTracking, sessionParamIsOurs: true);

    [Fact]
    public void ExtractHandle_returns_trimmed_non_empty_strings_only()
    {
        Assert.Equal("ses_x", HandleResolver.ExtractHandle(Args("{\"session_id\":\" ses_x \"}"), "session_id"));
        Assert.Null(HandleResolver.ExtractHandle(Args("{\"session_id\":\"\"}"), "session_id"));
        Assert.Null(HandleResolver.ExtractHandle(Args("{\"session_id\":\"   \"}"), "session_id"));
        Assert.Null(HandleResolver.ExtractHandle(Args("{\"session_id\":42}"), "session_id"));
        Assert.Null(HandleResolver.ExtractHandle(null, "session_id"));
        Assert.Null(HandleResolver.ExtractHandle(null, "agent_id"));
        Assert.Null(HandleResolver.ExtractHandle(Args("{}"), "session_id"));
    }

    [Fact]
    public void ExtractHandle_returns_any_non_empty_string()
    {
        Assert.Equal(
            "my-own-correlation-id",
            HandleResolver.ExtractHandle(Args("{\"session_id\":\"my-own-correlation-id\"}"), "session_id"));
    }

    [Theory]
    [InlineData("{\"session_id\":null}")]
    [InlineData("{\"session_id\":true}")]
    [InlineData("{\"session_id\":{}}")]
    [InlineData("{\"session_id\":[\"x\"]}")]
    [InlineData("{\"session_id\":\"\\u00A0\\uFEFF\\u3000\"}")]
    public void ExtractHandle_ignores_non_strings_and_JS_whitespace(string json)
    {
        Assert.Null(HandleResolver.ExtractHandle(Args(json), "session_id"));
    }

    [Fact]
    public void ExtractHandle_ignores_a_default_element()
    {
        var args = new Dictionary<string, JsonElement>(StringComparer.Ordinal) { ["session_id"] = default };

        Assert.Null(HandleResolver.ExtractHandle(args, "session_id"));
    }

    [Fact]
    public void ExtractHandle_is_case_sensitive_on_the_name()
    {
        Assert.Null(HandleResolver.ExtractHandle(Args("{\"Session_Id\":\"x\"}"), "session_id"));
    }

    [Fact]
    public void ExtractHandle_keeps_a_lone_surrogate_like_JSON_parse()
    {
        Assert.Equal("a\uD800b", HandleResolver.ExtractHandle(Args("{\"agent_id\":\" a\\ud800b \"}"), "agent_id"));
        Assert.Equal("\uDC00", HandleResolver.ExtractHandle(Args("{\"agent_id\":\"\\udc00\"}"), "agent_id"));
        Assert.Equal(
            "x\n\"\\/\b\f\r\t\uD83D\uDE00\u00E9y\uD800",
            HandleResolver.ExtractHandle(Args("{\"agent_id\":\"x\\n\\\"\\\\\\/\\b\\f\\r\\t\\ud83d\\ude00\u00E9y\\ud800\"}"), "agent_id"));
        Assert.Equal("ab\n\uD800", HandleResolver.ExtractHandle(Args("{\"agent_id\":\"\\u0020a\\u0062\\n\\ud800\"}"), "agent_id"));
        Assert.Equal("a b\uDBFF", HandleResolver.ExtractHandle(Args("{\"agent_id\":\"\\t a\\u0020b\\udbff\\u3000\"}"), "agent_id"));
    }

    [Fact]
    public void ExtractHandle_replaces_invalid_UTF8_like_a_JS_decoder()
    {
        var json = Encoding.UTF8.GetBytes("{\"agent_id\":\"a?b\\u0041\"}");
        json[Array.IndexOf(json, (byte)'?')] = 0xFF;

        Assert.Equal("a\uFFFDbA", HandleResolver.ExtractHandle(Args(json), "agent_id"));
    }

    [Fact]
    public void Omitted_session_and_agent_when_nothing_supplied_agent_tracking_on()
    {
        var res = Prompted(Args("{}"), agentTracking: true);

        Assert.False(res.HookMode);
        Assert.Equal(SessionSource.Omitted, res.SessionSource);
        Assert.Null(res.SessionKey);
        Assert.Null(res.AgentId);
    }

    [Fact]
    public void A_supplied_value_is_the_session_key_trimmed()
    {
        var res = Prompted(
            Args("{\"session_id\":\"  fix-login-bug \",\"agent_id\":\" opus-4.80-1m|claude-code|k3n9x \"}"),
            agentTracking: true);

        Assert.Equal(SessionSource.Supplied, res.SessionSource);
        Assert.Equal("fix-login-bug", res.SessionKey);
        Assert.Equal(Agent, res.AgentId);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("nope")]
    [InlineData("ses_2cOHEO0LYGADMzRvWTXXVbbgxgm")]
    [InlineData("restart")]
    [InlineData("start now")]
    [InlineData("starts")]
    [InlineData("\u017Ftart")]
    [InlineData("\u0085start")]
    [InlineData("\u200Bstart")]
    [InlineData("\uFF53tart")]
    public void Any_non_empty_value_is_supplied_whatever_its_shape(string value)
    {
        var res = Prompted(SessionArg(value));

        Assert.Equal(SessionSource.Supplied, res.SessionSource);
        Assert.Equal(value, res.SessionKey);
    }

    [Theory]
    [InlineData("start")]
    [InlineData("START")]
    [InlineData("Start")]
    [InlineData("sTaRt")]
    [InlineData("  start  ")]
    [InlineData(" START\t")]
    [InlineData("  Start\n")]
    [InlineData("\u00A0start\uFEFF")]
    [InlineData("\u2028sTART\u3000\u2029")]
    [InlineData("\u000Bstart\u000C")]
    public void The_start_sentinel_counts_as_absent(string value)
    {
        var res = Prompted(SessionArg(value));

        Assert.Equal(SessionSource.Omitted, res.SessionSource);
        Assert.Null(res.SessionKey);
    }

    [Theory]
    [InlineData("{\"session_id\":{}}")]
    [InlineData("{\"session_id\":{\"id\":\"x-conversation\"}}")]
    [InlineData("{\"session_id\":null}")]
    [InlineData("{\"session_id\":true}")]
    [InlineData("{\"session_id\":false}")]
    [InlineData("{\"session_id\":[\"x-conversation\"]}")]
    [InlineData("{\"session_id\":\"\"}")]
    [InlineData("{\"session_id\":\" \\t\\n \"}")]
    [InlineData("{\"session_id\":\"\\u00A0\\uFEFF\\u3000\"}")]
    [InlineData("{\"session_id\":1e400}")]
    [InlineData("{\"Session_ID\":\"x-conversation\"}")]
    public void Unusable_values_are_omitted(string json)
    {
        var res = Prompted(Args(json));

        Assert.Equal(SessionSource.Omitted, res.SessionSource);
        Assert.Null(res.SessionKey);
    }

    [Theory]
    [InlineData("1766361600", "1766361600")]
    [InlineData("0", "0")]
    [InlineData("-0", "0")]
    [InlineData("-12", "-12")]
    [InlineData("1.5", "1.5")]
    [InlineData("1.0", "1")]
    [InlineData("1e3", "1000")]
    [InlineData("1766361600123", "1766361600123")]
    [InlineData("0.000001", "0.000001")]
    [InlineData("1e-7", "1e-7")]
    [InlineData("1e21", "1e+21")]
    [InlineData("12345678901234567890", "12345678901234567000")]
    public void A_finite_number_counts_in_its_JavaScript_string_form(string number, string expected)
    {
        var res = Prompted(Args("{\"session_id\":" + number + "}"));

        Assert.Equal(SessionSource.Supplied, res.SessionSource);
        Assert.Equal(expected, res.SessionKey);
    }

    [Fact]
    public void ExtractConversationValue_reads_strings_and_numbers()
    {
        Assert.Equal("abc", HandleResolver.ExtractConversationValue(Args("{\"session_id\":\" abc \"}")));
        Assert.Equal("42", HandleResolver.ExtractConversationValue(Args("{\"session_id\":42}")));
        Assert.Null(HandleResolver.ExtractConversationValue(Args("{\"session_id\":true}")));
        Assert.Null(HandleResolver.ExtractConversationValue(null));
    }

    [Fact]
    public void EnableAgentTracking_false_resolves_no_agent_id_at_all()
    {
        var res = Prompted(Args("{\"agent_id\":\"agt_ignored\"}"), agentTracking: false);

        Assert.Null(res.AgentId);
    }

    [Fact]
    public void Agent_tracking_is_off_by_default_omitted_option_resolves_no_agent_id()
    {
        var res = Prompted(Args("{\"agent_id\":\"agt_ignored\"}"));

        Assert.Equal(SessionSource.Omitted, res.SessionSource);
        Assert.Null(res.AgentId);
    }

    [Fact]
    public void Foreign_param_is_never_read()
    {
        var withValue = HandleResolver.Resolve(SessionArg("customer-value"), false, false, sessionParamIsOurs: false);
        var withoutValue = HandleResolver.Resolve(Args("{}"), false, false, sessionParamIsOurs: false);
        var withStart = HandleResolver.Resolve(SessionArg("start"), false, false, sessionParamIsOurs: false);

        Assert.Equal(SessionSource.Foreign, withValue.SessionSource);
        Assert.Null(withValue.SessionKey);
        Assert.Equal(SessionSource.Foreign, withoutValue.SessionSource);
        Assert.Null(withoutValue.SessionKey);
        Assert.Equal(SessionSource.Foreign, withStart.SessionSource);
        Assert.Null(withStart.SessionKey);
    }

    [Fact]
    public void Hook_mode_wins_over_foreign_arguments_are_never_read()
    {
        var res = HandleResolver.Resolve(SessionArg("customer-value"), hookMode: true, false, sessionParamIsOurs: false);

        Assert.True(res.HookMode);
        Assert.Equal(SessionSource.Hook, res.SessionSource);
        Assert.Null(res.SessionKey);
    }

    [Fact]
    public void Null_arguments_are_omitted()
    {
        var res = HandleResolver.Resolve(null, false, agentTracking: true, true);

        Assert.Equal(SessionSource.Omitted, res.SessionSource);
        Assert.Null(res.SessionKey);
        Assert.Null(res.AgentId);
    }

    [Fact]
    public void A_supplied_value_is_JS_trimmed()
    {
        var res = Prompted(SessionArg("\u3000fix-login-bug\n\uFEFF"));

        Assert.Equal("fix-login-bug", res.SessionKey);
    }

    [Fact]
    public void A_supplied_value_keeps_a_non_JS_whitespace_unit()
    {
        var res = Prompted(SessionArg("fix-login-bug\u0085"));

        Assert.Equal("fix-login-bug\u0085", res.SessionKey);
    }

    [Fact]
    public void A_supplied_value_keeps_a_lone_surrogate_and_does_not_throw()
    {
        var res = Prompted(Args("{\"session_id\":\"conversation\\ud800\"}"));

        Assert.Equal(SessionSource.Supplied, res.SessionSource);
        Assert.Equal("conversation\uD800", res.SessionKey);
    }

    [Theory]
    [InlineData("{\"agent_id\":42}")]
    [InlineData("{\"agent_id\":null}")]
    [InlineData("{\"agent_id\":{\"id\":\"a\"}}")]
    [InlineData("{\"agent_id\":\"\"}")]
    [InlineData("{\"agent_id\":\" \\u00A0 \"}")]
    public void Agent_tracking_ignores_unusable_agent_ids(string json)
    {
        var res = Prompted(Args(json), agentTracking: true);

        Assert.Null(res.AgentId);
    }

    [Fact]
    public void Agent_id_resolves_on_foreign_and_omitted_calls_too()
    {
        var foreign = HandleResolver.Resolve(
            Args("{\"session_id\":\"customer-value\",\"agent_id\":\"" + Agent + "\"}"), false, true, false);
        var omitted = Prompted(Args("{\"agent_id\":\"" + Agent + "\"}"), agentTracking: true);

        Assert.Equal(SessionSource.Foreign, foreign.SessionSource);
        Assert.Equal(Agent, foreign.AgentId);
        Assert.Equal(SessionSource.Omitted, omitted.SessionSource);
        Assert.Equal(Agent, omitted.AgentId);
    }

    [Fact]
    public void Hook_mode_ignores_the_agent_supplied_session_id()
    {
        var odd = HandleResolver.Resolve(SessionArg("ses_agent_sent"), hookMode: true, false, true);
        var start = HandleResolver.Resolve(SessionArg("start"), hookMode: true, false, true);

        Assert.Equal(SessionSource.Hook, odd.SessionSource);
        Assert.Null(odd.SessionKey);
        Assert.Equal(SessionSource.Hook, start.SessionSource);
        Assert.Null(start.SessionKey);
    }

    [Fact]
    public void Hook_mode_supplied_agent_id_resolves_omitted_stays_unresolved()
    {
        var supplied = HandleResolver.Resolve(Args("{\"agent_id\":\"" + Agent + "\"}"), true, agentTracking: true, true);
        var omitted = HandleResolver.Resolve(Args("{}"), true, agentTracking: true, true);

        Assert.Equal(Agent, supplied.AgentId);
        Assert.Null(omitted.AgentId);
    }

    [Fact]
    public void Derives_deterministically_from_the_hook_value_and_project()
    {
        var a = HandleResolver.FromHookValue("customer-42", "proj_1");
        var b = HandleResolver.FromHookValue("customer-42", "proj_1");

        Assert.Equal(SessionSource.Hook, a.Source);
        Assert.Equal(a.SessionId, b.SessionId);
        Assert.Equal(SessionIds.Derive("customer-42", "proj_1"), a.SessionId);
    }

    [Fact]
    public void Hook_mode_derivation_is_unchanged()
    {
        Assert.Equal("ses_2c919YHjbR7vTermr7VDVlJRtAM", HandleResolver.FromHookValue("customer-session-42", "proj_abc").SessionId);
    }

    [Fact]
    public void Different_project_yields_a_different_derived_id()
    {
        Assert.NotEqual(
            HandleResolver.FromHookValue("customer-abc", "proj_1").SessionId,
            HandleResolver.FromHookValue("customer-abc", "proj_2").SessionId);
        Assert.NotEqual(
            HandleResolver.FromHookValue("customer-abc", null).SessionId,
            HandleResolver.FromHookValue("customer-abc", "proj_1").SessionId);
    }

    [Fact]
    public void Trims_the_value_before_deriving()
    {
        Assert.Equal(SessionIds.Derive("corr-1", "proj_1"), HandleResolver.FromHookValue("  corr-1  ", "proj_1").SessionId);
        Assert.Equal(SessionIds.Derive("corr-1", "proj_1"), HandleResolver.FromHookValue("\u3000corr-1\uFEFF", "proj_1").SessionId);
        Assert.Equal(SessionIds.Derive("\u0085corr-1", "proj_1"), HandleResolver.FromHookValue("\u0085corr-1", "proj_1").SessionId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n\u00A0\u2028")]
    public void An_empty_hook_value_gives_no_session_id_and_source_omitted(string? value)
    {
        var result = HandleResolver.FromHookValue(value, "proj_1");

        Assert.Equal(SessionSource.Omitted, result.Source);
        Assert.Equal(string.Empty, result.SessionId);
    }

    [Fact]
    public void Derives_without_a_project_when_the_project_is_missing_or_empty()
    {
        Assert.Equal("ses_2cZY3tvyI25O2AmL2CGVo2B1IIj", HandleResolver.FromHookValue("customer-abc", null).SessionId);
        Assert.Equal("ses_2cZY3tvyI25O2AmL2CGVo2B1IIj", HandleResolver.FromHookValue("customer-abc", string.Empty).SessionId);
        Assert.Equal("ses_2cOHEO0LYGADMzRvWTXXVbbgxgm", HandleResolver.FromHookValue("customer-abc", "proj_1").SessionId);
    }

    [Fact]
    public void Session_sources_have_their_TS_wire_names()
    {
        Assert.Equal("hook", SessionSource.Hook.ToWire());
        Assert.Equal("supplied", SessionSource.Supplied.ToWire());
        Assert.Equal("omitted", SessionSource.Omitted.ToWire());
        Assert.Equal("foreign", SessionSource.Foreign.ToWire());
    }
}
