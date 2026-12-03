using MediatR;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Commands.CreateProject;

public sealed record CreateProjectCommand(string Name, string? Description) : IRequest<Result<ProjectDto>>;
