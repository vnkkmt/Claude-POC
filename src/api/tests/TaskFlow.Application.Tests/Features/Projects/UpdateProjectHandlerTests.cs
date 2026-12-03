using FluentAssertions;
using TaskFlow.Application.Common.Results;
using TaskFlow.Application.Features.Projects.Commands.UpdateProject;
using TaskFlow.Application.Tests.Common;
using TaskFlow.Domain.Entities;
using TaskFlow.Infrastructure.Persistence;

namespace TaskFlow.Application.Tests.Features.Projects;

public sealed class UpdateProjectHandlerTests : IDisposable
{
    private readonly TestDbContextFactory _factory = new();

    private static async Task<Project> SeedAsync(TaskFlowDbContext db, string name, bool archived = false)
    {
        var project = Project.Create(name, null);
        if (archived) project.Archive();
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        return project;
    }

    [Fact]
    public async Task Handle_ValidCommand_UpdatesAndReturnsDto()
    {
        await using var db = _factory.Create();
        var project = await SeedAsync(db, "Website");
        var handler = new UpdateProjectHandler(db);

        var result = await handler.Handle(new UpdateProjectCommand(project.Id, " Website v2 ", " New "), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Website v2");
        result.Value.Description.Should().Be("New");
        result.Value.UpdatedAt.Should().BeOnOrAfter(result.Value.CreatedAt);
    }

    [Fact]
    public async Task Handle_SameNameAsItself_Succeeds()
    {
        await using var db = _factory.Create();
        var project = await SeedAsync(db, "Website");
        var handler = new UpdateProjectHandler(db);

        var result = await handler.Handle(new UpdateProjectCommand(project.Id, "Website", "Only description"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_UnknownId_ReturnsNotFound()
    {
        await using var db = _factory.Create();
        var handler = new UpdateProjectHandler(db);

        var result = await handler.Handle(new UpdateProjectCommand(Guid.NewGuid(), "Website", null), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_NameUsedByAnotherProject_ReturnsConflict()
    {
        await using var db = _factory.Create();
        await SeedAsync(db, "Website");
        var other = await SeedAsync(db, "Mobile");
        var handler = new UpdateProjectHandler(db);

        var result = await handler.Handle(new UpdateProjectCommand(other.Id, "Website", null), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Project.DuplicateName");
    }

    [Fact]
    public async Task Handle_ArchivedProject_ReturnsConflict()
    {
        await using var db = _factory.Create();
        var project = await SeedAsync(db, "Website", archived: true);
        var handler = new UpdateProjectHandler(db);

        var result = await handler.Handle(new UpdateProjectCommand(project.Id, "Renamed", null), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Project.Archived");
    }

    public void Dispose() => _factory.Dispose();
}
