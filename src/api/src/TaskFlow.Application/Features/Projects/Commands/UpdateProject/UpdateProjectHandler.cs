using MediatR;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Commands.UpdateProject;

public sealed class UpdateProjectHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateProjectCommand, Result<ProjectDto>>
{
    public Task<Result<ProjectDto>> Handle(UpdateProjectCommand command, CancellationToken cancellationToken) =>
        throw new NotImplementedException(db.GetType().Name);
}
