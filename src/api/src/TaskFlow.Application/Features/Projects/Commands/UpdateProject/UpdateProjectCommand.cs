using MediatR;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Commands.UpdateProject;

public sealed record UpdateProjectCommand(Guid Id, string Name, string? Description) : IRequest<Result<ProjectDto>>;
