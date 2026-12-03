namespace TaskFlow.Application.Features.Projects;

public sealed record ProjectDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsArchived,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
