namespace GitLab.Client.Models.Requests;

/// <summary>GitLab 19.4 settings for the VS Code Extension Marketplace.</summary>
public sealed record GitLabVscodeExtensionMarketplaceSettings
{
    public bool? Enabled { get; init; }

    public string? Preset { get; init; }

    /// <summary>
    ///     Custom marketplace endpoint values. GitLab's schema intentionally leaves this object open.
    /// </summary>
    public JsonElement? CustomValues { get; init; }
}