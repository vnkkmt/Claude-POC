using MediatR;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Commands.ArchiveProject;

public sealed class ArchiveProjectHandler(IApplicationDbContext db)
    : IRequestHandler<ArchiveProjectCommand, Result>
{
    public Task<Result> Handle(ArchiveProjectCommand command, CancellationToken cancellationToken) =>
        throw new NotImplementedException(db.GetType().Name);
}
