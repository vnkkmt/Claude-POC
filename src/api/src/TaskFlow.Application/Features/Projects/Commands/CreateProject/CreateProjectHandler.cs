using MediatR;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Commands.CreateProject;

public sealed class CreateProjectHandler(IApplicationDbContext db)
    : IRequestHandler<CreateProjectCommand, Result<ProjectDto>>
{
    public Task<Result<ProjectDto>> Handle(CreateProjectCommand command, CancellationToken cancellationToken) =>
        throw new NotImplementedException(db.GetType().Name);
}
