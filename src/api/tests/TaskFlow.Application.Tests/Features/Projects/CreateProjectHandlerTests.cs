using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Results;
using TaskFlow.Application.Features.Projects.Commands.CreateProject;
using TaskFlow.Application.Tests.Common;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Tests.Features.Projects;

public sealed class CreateProjectHandlerTests : IDisposable
{
    private readonly TestDbContextFactory _factory = new();

    [Fact]
    public async Task Handle_ValidCommand_PersistsProjectAndReturnsDto()
    {
        await using var db = _factory.Create();
        var handler = new CreateProjectHandler(db);

        var result = await handler.Handle(new CreateProjectCommand("Website", "Relaunch"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Website");
        result.Value.Description.Should().Be("Relaunch");
        result.Value.IsArchived.Should().BeFalse();
        (await db.Projects.AnyAsync(p => p.Id == result.Value.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhitespaceAroundValues_StoresTrimmedValues()
    {
        await using var db = _factory.Create();
        var handler = new CreateProjectHandler(db);

        var result = await handler.Handle(new CreateProjectCommand("  Website  ", "  Relaunch "), CancellationToken.None);

        await using var verify = _factory.Create();
        var stored = await verify.Projects.SingleAsync(p => p.Id == result.Value.Id);
        stored.Name.Should().Be("Website");
        stored.Description.Should().Be("Relaunch");
    }

    [Fact]
    public async Task Handle_NewProject_SetsUpdatedAtEqualToCreatedAt()
    {
        await using var db = _factory.Create();
        var handler = new CreateProjectHandler(db);

        var result = await handler.Handle(new CreateProjectCommand("Website", null), CancellationToken.None);

        result.Value.CreatedAt.Should().NotBe(default);
        result.Value.UpdatedAt.Should().Be(result.Value.CreatedAt);
    }

    [Fact]
    public async Task Handle_DuplicateName_ReturnsConflict()
    {
        await using var db = _factory.Create();
        db.Projects.Add(Project.Create("Website", null));
        await db.SaveChangesAsync();
        var handler = new CreateProjectHandler(db);

        var result = await handler.Handle(new CreateProjectCommand("Website", null), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        (await db.Projects.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Handle_DuplicateNameOfArchivedProject_ReturnsConflict()
    {
        await using var db = _factory.Create();
        var archived = Project.Create("Website", null);
        archived.Archive();
        db.Projects.Add(archived);
        await db.SaveChangesAsync();
        var handler = new CreateProjectHandler(db);

        var result = await handler.Handle(new CreateProjectCommand("Website", null), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
    }

    public void Dispose() => _factory.Dispose();
}
