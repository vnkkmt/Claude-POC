using MediatR;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Commands.ArchiveProject;

public sealed record ArchiveProjectCommand(Guid Id) : IRequest<Result>;
