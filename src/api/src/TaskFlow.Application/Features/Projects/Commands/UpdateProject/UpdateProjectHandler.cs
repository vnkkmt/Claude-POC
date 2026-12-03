using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Exceptions;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Commands.UpdateProject;

public sealed class UpdateProjectHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateProjectCommand, Result<ProjectDto>>
{
    public async Task<Result<ProjectDto>> Handle(UpdateProjectCommand command, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == command.Id, cancellationToken);
        if (project is null)
            return ProjectErrors.NotFound(command.Id);

        if (project.IsArchived)
            return ProjectErrors.Archived(command.Id);

        var name = command.Name.Trim();
        if (await db.Projects.AnyAsync(p => p.Name == name && p.Id != command.Id, cancellationToken))
            return ProjectErrors.DuplicateName(name);

        project.Update(name, command.Description);

        try
        {
            await db.SaveChangesAsync(cancellationToken); // interceptor bumps UpdatedAt
        }
        catch (UniqueConstraintViolationException)
        {
            return ProjectErrors.DuplicateName(name);
        }

        return project.ToDto();
    }
}
