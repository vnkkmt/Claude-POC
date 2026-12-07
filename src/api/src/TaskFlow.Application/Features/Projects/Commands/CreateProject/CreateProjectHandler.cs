using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Exceptions;
using TaskFlow.Application.Common.Results;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Features.Projects.Commands.CreateProject;

public sealed class CreateProjectHandler(IApplicationDbContext db)
    : IRequestHandler<CreateProjectCommand, Result<ProjectDto>>
{
    public async Task<Result<ProjectDto>> Handle(CreateProjectCommand command, CancellationToken cancellationToken)
    {
        var name = command.Name.Trim();

        // Includes archived projects: their names stay reserved.
        if (await db.Projects.AnyAsync(p => p.Name == name, cancellationToken))
            return ProjectErrors.DuplicateName(name);

        var project = Project.Create(name, command.Description);
        db.Projects.Add(project);

        try
        {
            await db.SaveChangesAsync(cancellationToken); // interceptor sets CreatedAt/UpdatedAt
        }
        catch (UniqueConstraintViolationException)
        {
            // A concurrent request took the name between the check above and the insert.
            return ProjectErrors.DuplicateName(name);
        }

        return project.ToDto();
    }
}
