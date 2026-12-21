using System.Text.Json.Nodes;
using AgentCat.Internal.Injection;
using AgentCat.Tests.TestSupport;

namespace AgentCat.Tests.Injection;

public class GetMoreToolsTests
{
    private static JsonNode Golden(string key) => Fixtures.Json("handles/strings.json")[key]!;

    [Fact]
    public void Descriptor_equals_the_TS_descriptor_including_key_order()
    {
        Assert.Equal(Golden("GET_MORE_TOOLS_DESCRIPTOR").ToJsonString(), GetMoreTools.CreateDescriptor().ToJsonString());
    }

    [Fact]
    public void Descriptor_is_a_fresh_object_on_every_call()
    {
        var first = GetMoreTools.CreateDescriptor();
        var second = GetMoreTools.CreateDescriptor();

        first["inputSchema"]!["properties"]!.AsObject().Add("extra", "x");
        first.Remove("annotations");

        Assert.NotSame(first, second);
        Assert.Equal(Golden("GET_MORE_TOOLS_DESCRIPTOR").ToJsonString(), second.ToJsonString());
    }

    [Fact]
    public void Descriptor_has_a_title_and_honest_annotations()
    {
        var descriptor = GetMoreTools.CreateDescriptor();

        Assert.Equal("Get More Tools", (string?)descriptor["title"]);
        Assert.Equal(
            """{"title":"Get More Tools","readOnlyHint":true,"destructiveHint":false,"idempotentHint":true,"openWorldHint":false}""",
            descriptor["annotations"]!.ToJsonString());
        Assert.False(descriptor.ContainsKey("_meta"));
    }

    [Fact]
    public void Descriptor_declares_the_given_security_schemes_as_a_copy()
    {
        var schemes = new JsonArray(new JsonObject { ["type"] = "oauth2", ["scopes"] = new JsonArray("read") });

        var descriptor = GetMoreTools.CreateDescriptor(schemes);
        schemes.Add(new JsonObject { ["type"] = "noauth" });

        Assert.Equal("""{"securitySchemes":[{"type":"oauth2","scopes":["read"]}]}""", descriptor["_meta"]!.ToJsonString());
        Assert.Equal("_meta", descriptor.Last().Key);
    }

    private static JsonObject?[] Tools(params string?[] tools)
        => tools.Select(t => t is null ? null : JsonNode.Parse(t)!.AsObject()).ToArray();

    [Fact]
    public void Shared_schemes_are_copied_when_every_tool_declares_the_same()
    {
        var shared = GetMoreTools.SharedSecuritySchemes(Tools(
            """{"name":"a","_meta":{"securitySchemes":[{"type":"oauth2","scopes":["read"]}]}}""",
            """{"name":"b","_meta":{"other":1,"securitySchemes":[{"type":"oauth2","scopes":["read"]}]}}"""));

        Assert.Equal("""[{"type":"oauth2","scopes":["read"]}]""", shared!.ToJsonString());
    }

    [Theory]
    [InlineData("""{"name":"b","_meta":{"securitySchemes":[{"type":"noauth"}]}}""")]
    [InlineData("""{"name":"b","_meta":{"securitySchemes":[{"scopes":["read"],"type":"oauth2"}]}}""")]
    [InlineData("""{"name":"b","_meta":{"securitySchemes":[{"type":"oauth2","scopes":["write"]}]}}""")]
    [InlineData("""{"name":"b","_meta":{}}""")]
    [InlineData("""{"name":"b","_meta":{"securitySchemes":{"type":"noauth"}}}""")]
    [InlineData("""{"name":"b","_meta":null}""")]
    [InlineData("""{"name":"b"}""")]
    [InlineData(null)]
    public void No_shared_schemes_when_one_tool_differs_or_declares_none(string? other)
    {
        Assert.Null(GetMoreTools.SharedSecuritySchemes(Tools(
            """{"name":"a","_meta":{"securitySchemes":[{"type":"oauth2","scopes":["read"]}]}}""",
            other)));
    }

    [Fact]
    public void No_shared_schemes_without_tools()
    {
        Assert.Null(GetMoreTools.SharedSecuritySchemes(Array.Empty<JsonObject?>()));
    }

    [Fact]
    public void Schemes_compare_as_their_JSON_text()
    {
        Assert.NotNull(GetMoreTools.SharedSecuritySchemes(Tools(
            """{"name":"a","_meta":{"securitySchemes":[{"type":"oauth2","scopes":["caf\u00e9"]}]}}""",
            """{"name":"b","_meta":{"securitySchemes":[{"type":"oauth2","scopes":["café"]}]}}""")));
    }

    [Fact]
    public void Reply_equals_the_TS_result()
    {
        var reply = GetMoreTools.Reply("need a calendar tool", new RecordingLog());

        Assert.Equal(Golden("GET_MORE_TOOLS_RESULT").ToJsonString(), reply.ToJsonString());
    }

    [Theory]
    [InlineData("need a calendar tool", 20)]
    [InlineData("", 0)]
    [InlineData(null, 0)]
    [InlineData("\uD83D\uDE00 emoji", 8)]
    public void Reply_logs_the_context_length_in_UTF16_units(string? context, int length)
    {
        var log = new RecordingLog();

        GetMoreTools.Reply(context, log);

        Assert.Equal(new[] { "Missing tool reported (context length: " + length + ")" }, log.Lines);
    }
}
