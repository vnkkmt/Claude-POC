using FluentAssertions;
using TaskFlow.Application.Common.Results;
using TaskFlow.Application.Features.Projects.Queries.GetProjectById;
using TaskFlow.Application.Tests.Common;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Tests.Features.Projects;

public sealed class GetProjectByIdHandlerTests : IDisposable
{
    private readonly TestDbContextFactory _factory = new();

    [Fact]
    public async Task Handle_ExistingArchivedProject_ReturnsDto()
    {
        await using var db = _factory.Create();
        var project = Project.Create("Website", "Relaunch");
        project.Archive();
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        var handler = new GetProjectByIdHandler(db);

        var result = await handler.Handle(new GetProjectByIdQuery(project.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(project.Id);
        result.Value.Name.Should().Be("Website");
        result.Value.IsArchived.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_UnknownId_ReturnsNotFound()
    {
        await using var db = _factory.Create();
        var handler = new GetProjectByIdHandler(db);

        var result = await handler.Handle(new GetProjectByIdQuery(Guid.NewGuid()), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    public void Dispose() => _factory.Dispose();
}
