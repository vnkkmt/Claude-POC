using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Commands.ArchiveProject;

public sealed class ArchiveProjectHandler(IApplicationDbContext db)
    : IRequestHandler<ArchiveProjectCommand, Result>
{
    public async Task<Result> Handle(ArchiveProjectCommand command, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == command.Id, cancellationToken);
        if (project is null)
            return ProjectErrors.NotFound(command.Id);

        if (project.IsArchived)
            return Result.Success(); // idempotent: nothing to save

        project.Archive();
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
