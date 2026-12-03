using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Paging;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Queries.GetProjects;

public sealed class GetProjectsHandler(IApplicationDbContext db)
    : IRequestHandler<GetProjectsQuery, Result<PagedResult<ProjectDto>>>
{
    public async Task<Result<PagedResult<ProjectDto>>> Handle(GetProjectsQuery query, CancellationToken cancellationToken) =>
        await db.Projects
            .AsNoTracking()
            .Where(p => query.IncludeArchived || !p.IsArchived)
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id) // stable paging
            .Select(ProjectMappings.ToDtoExpression)
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
}
