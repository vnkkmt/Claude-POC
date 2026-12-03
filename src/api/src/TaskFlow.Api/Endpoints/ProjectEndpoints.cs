using MediatR;
using TaskFlow.Api.Common;
using TaskFlow.Application.Common.Paging;
using TaskFlow.Application.Features.Projects;
using TaskFlow.Application.Features.Projects.Commands.ArchiveProject;
using TaskFlow.Application.Features.Projects.Commands.CreateProject;
using TaskFlow.Application.Features.Projects.Commands.UpdateProject;
using TaskFlow.Application.Features.Projects.Queries.GetProjectById;
using TaskFlow.Application.Features.Projects.Queries.GetProjects;

namespace TaskFlow.Api.Endpoints;

public sealed record CreateProjectRequest(string Name, string? Description);

public sealed record UpdateProjectRequest(string Name, string? Description);

public static class ProjectEndpoints
{
    public static IEndpointRouteBuilder MapProjectEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/projects").WithTags("Projects");

        group.MapGet("/", GetProjects)
            .WithName("GetProjects")
            .Produces<PagedResult<ProjectDto>>()
            .ProducesValidationProblem();

        group.MapGet("/{id:guid}", GetProjectById)
            .WithName("GetProjectById")
            .Produces<ProjectDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateProject)
            .WithName("CreateProject")
            .Produces<ProjectDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", UpdateProject)
            .WithName("UpdateProject")
            .Produces<ProjectDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/archive", ArchiveProject)
            .WithName("ArchiveProject")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> GetProjects(
        [AsParameters] GetProjectsQuery query, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(query, cancellationToken)).ToHttpResult();

    private static async Task<IResult> GetProjectById(
        Guid id, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetProjectByIdQuery(id), cancellationToken)).ToHttpResult();

    private static async Task<IResult> CreateProject(
        CreateProjectRequest request, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new CreateProjectCommand(request.Name, request.Description), cancellationToken))
            .ToHttpResult(dto => Results.Created($"/api/projects/{dto.Id}", dto));

    private static async Task<IResult> UpdateProject(
        Guid id, UpdateProjectRequest request, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new UpdateProjectCommand(id, request.Name, request.Description), cancellationToken))
            .ToHttpResult();

    private static async Task<IResult> ArchiveProject(
        Guid id, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new ArchiveProjectCommand(id), cancellationToken)).ToHttpResult();
}
