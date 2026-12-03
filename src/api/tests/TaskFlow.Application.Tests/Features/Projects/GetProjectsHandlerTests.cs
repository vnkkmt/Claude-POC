using FluentAssertions;
using TaskFlow.Application.Features.Projects.Queries.GetProjects;
using TaskFlow.Application.Tests.Common;
using TaskFlow.Domain.Entities;
using TaskFlow.Infrastructure.Persistence;

namespace TaskFlow.Application.Tests.Features.Projects;

public sealed class GetProjectsHandlerTests : IDisposable
{
    private readonly TestDbContextFactory _factory = new();

    private static async Task SeedAsync(TaskFlowDbContext db)
    {
        var archived = Project.Create("Beta", null);
        archived.Archive();
        db.Projects.AddRange(Project.Create("Charlie", null), archived, Project.Create("Alpha", null), Project.Create("Delta", null));
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Handle_Default_ReturnsActiveProjectsSortedByName()
    {
        await using var db = _factory.Create();
        await SeedAsync(db);
        var handler = new GetProjectsHandler(db);

        var result = await handler.Handle(new GetProjectsQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Select(p => p.Name).Should().Equal("Alpha", "Charlie", "Delta");
        result.Value.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Handle_IncludeArchived_ReturnsArchivedToo()
    {
        await using var db = _factory.Create();
        await SeedAsync(db);
        var handler = new GetProjectsHandler(db);

        var result = await handler.Handle(new GetProjectsQuery(IncludeArchived: true), CancellationToken.None);

        result.Value.Items.Select(p => p.Name).Should().Equal("Alpha", "Beta", "Charlie", "Delta");
        result.Value.Items.Single(p => p.Name == "Beta").IsArchived.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_SecondPage_ReturnsRemainingItemsAndTotals()
    {
        await using var db = _factory.Create();
        await SeedAsync(db);
        var handler = new GetProjectsHandler(db);

        var result = await handler.Handle(new GetProjectsQuery(Page: 2, PageSize: 2), CancellationToken.None);

        result.Value.Items.Select(p => p.Name).Should().Equal("Delta");
        result.Value.Page.Should().Be(2);
        result.Value.PageSize.Should().Be(2);
        result.Value.TotalCount.Should().Be(3);
        result.Value.TotalPages.Should().Be(2);
    }

    [Fact]
    public async Task Handle_NoProjects_ReturnsEmptyPage()
    {
        await using var db = _factory.Create();
        var handler = new GetProjectsHandler(db);

        var result = await handler.Handle(new GetProjectsQuery(), CancellationToken.None);

        result.Value.Items.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
    }

    public void Dispose() => _factory.Dispose();
}
