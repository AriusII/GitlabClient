namespace GitLab.Client.Models;

/// <summary>
///     Work item status shape embedded in board list responses (<c>APIEntitiesWorkItemsStatus</c>).
/// </summary>
public sealed record GitLabWorkItemStatus
{
    public long? Id { get; init; }

    public string? Name { get; init; }

    public string? Category { get; init; }

    public string? Color { get; init; }

    public string? IconName { get; init; }

    public int? Position { get; init; }

    public string? Description { get; init; }
}
