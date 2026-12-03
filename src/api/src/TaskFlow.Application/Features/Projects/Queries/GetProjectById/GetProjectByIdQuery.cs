using MediatR;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Queries.GetProjectById;

public sealed record GetProjectByIdQuery(Guid Id) : IRequest<Result<ProjectDto>>;
