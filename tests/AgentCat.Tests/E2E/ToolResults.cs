using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;

namespace AgentCat.Tests.E2E;

// Reads of tool results, as the TS e2e helpers do them.
internal static class ToolResults
{
    internal static IReadOnlyList<string> Texts(CallToolResult result)
        => result.Content.OfType<TextContentBlock>().Select(b => b.Text).ToArray();

    // The tool's own text: the last text block.
    internal static string ToolText(CallToolResult result)
    {
        var texts = Texts(result);
        return texts.Count > 0 ? texts[texts.Count - 1] : throw new InvalidOperationException("The result has no text block.");
    }

    // A conversation value shaped like a ses_ ID, which AgentCat hashes like any other value (TS sid()).
    internal static string Sid(string label)
        => string.Concat("ses_", (new string(label.Where(char.IsAsciiLetterOrDigit).ToArray()) + new string('0', 27)).AsSpan(0, 27));

    internal static JsonObject InputSchema(Tool tool) => JsonNode.Parse(tool.InputSchema.GetRawText())!.AsObject();

    internal static JsonObject? OutputSchema(Tool tool)
        => tool.OutputSchema is { } schema ? JsonNode.Parse(schema.GetRawText())!.AsObject() : null;

    // The names in a schema's "required" array; empty when the schema has none.
    internal static IReadOnlyList<string?> Required(JsonObject schema)
        => schema["required"] is JsonArray required ? required.Select(n => (string?)n).ToArray() : Array.Empty<string?>();

    // The result as the client received it, read as JSON (the member types differ between MCP versions).
    internal static JsonObject Json(CallToolResult result)
        => JsonNode.Parse(JsonSerializer.Serialize(result, McpJsonUtilities.DefaultOptions.GetTypeInfo(typeof(CallToolResult))))!.AsObject();

    internal static JsonObject? StructuredContent(CallToolResult result) => Json(result)["structuredContent"] as JsonObject;
}
