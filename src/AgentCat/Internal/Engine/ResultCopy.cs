using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace AgentCat.Internal.Engine;

// AgentCat adds nothing to a tool result: the client gets the customer's result as it is.
internal static class ResultCopy
{
    private static readonly JsonTypeInfo ResultInfo = McpJsonUtilities.DefaultOptions.GetTypeInfo(typeof(CallToolResult));

    // MCP 2.x writes resultType on the object that the filters return, after they return, while the event still reads
    // that object on the pipeline, so every result there goes out as a copy. MCP 1.x writes nothing to it.
    private static readonly bool CopiesEveryResult = typeof(McpServer).Assembly.GetName().Version?.Major != 1;

    internal static CallToolResult ForWire(CallToolResult original)
    {
        if (!CopiesEveryResult)
        {
            return original;
        }

        var copy = (CallToolResult)JsonSerializer.Deserialize(JsonSerializer.SerializeToUtf8Bytes(original, ResultInfo), ResultInfo)!;
        if (original.Content is null)
        {
            copy.Content = null!;
        }

        return copy;
    }
}
