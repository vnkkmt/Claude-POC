using MediatR;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Queries.GetProjectById;

public sealed class GetProjectByIdHandler(IApplicationDbContext db)
    : IRequestHandler<GetProjectByIdQuery, Result<ProjectDto>>
{
    public Task<Result<ProjectDto>> Handle(GetProjectByIdQuery query, CancellationToken cancellationToken) =>
        throw new NotImplementedException(db.GetType().Name);
}
