using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects;

public static class ProjectErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("Project.NotFound", $"Project {id} was not found.");

    public static Error DuplicateName(string name) =>
        Error.Conflict("Project.DuplicateName", $"A project named '{name}' already exists.");

    public static Error Archived(Guid id) =>
        Error.Conflict("Project.Archived", $"Project {id} is archived and cannot be changed.");
}
