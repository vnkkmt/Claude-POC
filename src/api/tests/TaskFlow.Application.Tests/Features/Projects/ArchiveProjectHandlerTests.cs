using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Results;
using TaskFlow.Application.Features.Projects.Commands.ArchiveProject;
using TaskFlow.Application.Tests.Common;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Tests.Features.Projects;

public sealed class ArchiveProjectHandlerTests : IDisposable
{
    private readonly TestDbContextFactory _factory = new();

    [Fact]
    public async Task Handle_ActiveProject_MarksArchived()
    {
        await using var db = _factory.Create();
        var project = Project.Create("Website", null);
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        var handler = new ArchiveProjectHandler(db);

        var result = await handler.Handle(new ArchiveProjectCommand(project.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await using var verify = _factory.Create();
        (await verify.Projects.SingleAsync(p => p.Id == project.Id)).IsArchived.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_AlreadyArchived_Succeeds()
    {
        await using var db = _factory.Create();
        var project = Project.Create("Website", null);
        project.Archive();
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        var handler = new ArchiveProjectHandler(db);

        var result = await handler.Handle(new ArchiveProjectCommand(project.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_UnknownId_ReturnsNotFound()
    {
        await using var db = _factory.Create();
        var handler = new ArchiveProjectHandler(db);

        var result = await handler.Handle(new ArchiveProjectCommand(Guid.NewGuid()), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    public void Dispose() => _factory.Dispose();
}
