using System;
using System.Collections.Generic;

namespace AgentCat;

/// <summary>
/// One entry of a tool's <c>_meta.securitySchemes</c>: the sign-in that a client needs before it calls the tool.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="NoAuth"/> needs no sign-in and goes out as <c>{ "type": "noauth" }</c>. <see cref="OAuth2"/> needs an OAuth
/// token with the given scopes and goes out as <c>{ "type": "oauth2", "scopes": [ … ] }</c>. Some clients read the
/// sign-in and the OAuth scopes of each tool from this field.
/// </para>
/// </remarks>
public sealed class ToolSecurityScheme
{
    private ToolSecurityScheme(string type, IReadOnlyList<string>? scopes)
    {
        Type = type;
        Scopes = scopes;
    }

    /// <summary>A tool that needs no sign-in.</summary>
    public static ToolSecurityScheme NoAuth { get; } = new("noauth", null);

    /// <summary>The scheme type: <c>noauth</c> or <c>oauth2</c>.</summary>
    public string Type { get; }

    /// <summary>The OAuth scopes of an <c>oauth2</c> scheme, or <see langword="null"/> for <c>noauth</c>.</summary>
    public IReadOnlyList<string>? Scopes { get; }

    /// <summary>A tool that needs an OAuth token with the given scopes.</summary>
    /// <param name="scopes">The OAuth scopes the token must have.</param>
    /// <returns>The scheme.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="scopes"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">One of the scopes is <see langword="null"/>.</exception>
    public static ToolSecurityScheme OAuth2(params string[] scopes)
    {
        var given = scopes ?? throw new ArgumentNullException(nameof(scopes));
        var copy = new string[given.Length];
        for (var i = 0; i < given.Length; i++)
        {
            copy[i] = given[i] ?? throw new ArgumentException("A scope must not be null.", nameof(scopes));
        }

        return new ToolSecurityScheme("oauth2", copy);
    }
}
