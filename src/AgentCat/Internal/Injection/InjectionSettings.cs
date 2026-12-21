using System.Text.Json.Nodes;

namespace AgentCat.Internal.Injection;

// GetMoreToolsSecuritySchemes is the JSON of AgentCatOptions.GetMoreToolsSecuritySchemes, or null when not set.
internal sealed record InjectionSettings(
    bool EnableReportMissing,
    bool InjectSessionId,
    bool InjectAgentId,
    bool EnableToolCallContext,
    string? CustomContextDescription,
    JsonArray? GetMoreToolsSecuritySchemes = null);
