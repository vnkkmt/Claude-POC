using MediatR;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Paging;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Queries.GetProjects;

public sealed class GetProjectsHandler(IApplicationDbContext db)
    : IRequestHandler<GetProjectsQuery, Result<PagedResult<ProjectDto>>>
{
    public Task<Result<PagedResult<ProjectDto>>> Handle(GetProjectsQuery query, CancellationToken cancellationToken) =>
        throw new NotImplementedException(db.GetType().Name);
}
