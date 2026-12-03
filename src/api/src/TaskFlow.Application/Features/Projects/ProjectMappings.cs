using System.Linq.Expressions;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Features.Projects;

internal static class ProjectMappings
{
    /// <summary>For queries: translated to SQL by EF, so no entity is materialized.</summary>
    public static readonly Expression<Func<Project, ProjectDto>> ToDtoExpression =
        p => new ProjectDto(p.Id, p.Name, p.Description, p.IsArchived, p.CreatedAt, p.UpdatedAt);

    private static readonly Func<Project, ProjectDto> ToDtoFunc = ToDtoExpression.Compile();

    /// <summary>For commands: maps an entity already in memory.</summary>
    public static ProjectDto ToDto(this Project project) => ToDtoFunc(project);
}
