using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Queries.GetProjectById;

public sealed class GetProjectByIdHandler(IApplicationDbContext db)
    : IRequestHandler<GetProjectByIdQuery, Result<ProjectDto>>
{
    public async Task<Result<ProjectDto>> Handle(GetProjectByIdQuery query, CancellationToken cancellationToken)
    {
        var dto = await db.Projects
            .AsNoTracking()
            .Where(p => p.Id == query.Id)
            .Select(ProjectMappings.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

        return dto is null ? ProjectErrors.NotFound(query.Id) : dto;
    }
}
