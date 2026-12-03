using MediatR;
using TaskFlow.Application.Common.Paging;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Queries.GetProjects;

public sealed record GetProjectsQuery(int Page = 1, int PageSize = 20, bool IncludeArchived = false)
    : IRequest<Result<PagedResult<ProjectDto>>>;
