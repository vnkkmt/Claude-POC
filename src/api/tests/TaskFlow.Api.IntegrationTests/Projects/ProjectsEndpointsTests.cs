using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.IntegrationTests.Infrastructure;
using TaskFlow.Application.Common.Paging;
using TaskFlow.Application.Features.Projects;

namespace TaskFlow.Api.IntegrationTests.Projects;

[Collection(ApiCollection.Name)]
public sealed class ProjectsEndpointsTests(TaskFlowApiFactory factory)
{
    private const string Route = "/api/projects";
    private readonly HttpClient _client = factory.CreateClient();

    private static string UniqueName(string prefix = "Project") => $"{prefix} {Guid.NewGuid():N}";

    private async Task<ProjectDto> CreateAsync(string? name = null, string? description = null)
    {
        var response = await _client.PostAsJsonAsync(Route, new { name = name ?? UniqueName(), description });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProjectDto>())!;
    }

    // ---- Create ----

    [Fact]
    public async Task CreateProject_ValidRequest_Returns201WithLocationAndDto()
    {
        var name = UniqueName();

        var response = await _client.PostAsJsonAsync(Route, new { name = $"  {name} ", description = " Relaunch " });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await response.Content.ReadFromJsonAsync<ProjectDto>();
        dto!.Name.Should().Be(name);
        dto.Description.Should().Be("Relaunch");
        dto.IsArchived.Should().BeFalse();
        dto.UpdatedAt.Should().Be(dto.CreatedAt);
        response.Headers.Location!.ToString().Should().EndWith($"{Route}/{dto.Id}");
    }

    [Fact]
    public async Task CreateProject_EmptyName_Returns400ValidationProblem()
    {
        var response = await _client.PostAsJsonAsync(Route, new { name = "   " });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem!.Errors.Should().ContainKey("Name");
    }

    [Fact]
    public async Task CreateProject_TooLongFields_Returns400WithBothErrors()
    {
        var response = await _client.PostAsJsonAsync(Route, new { name = new string('x', 101), description = new string('x', 2001) });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem!.Errors.Should().ContainKeys("Name", "Description");
    }

    [Fact]
    public async Task CreateProject_DuplicateName_Returns409()
    {
        var existing = await CreateAsync();

        var response = await _client.PostAsJsonAsync(Route, new { name = existing.Name });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Status.Should().Be(409);
    }

    [Fact]
    public async Task CreateProject_DuplicateNameDifferentCase_Returns409()
    {
        var existing = await CreateAsync();

        var response = await _client.PostAsJsonAsync(Route, new { name = existing.Name.ToUpperInvariant() });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CreateProject_DuplicateNameOfArchivedProject_Returns409()
    {
        var existing = await CreateAsync();
        await _client.PostAsync($"{Route}/{existing.Id}/archive", null);

        var response = await _client.PostAsJsonAsync(Route, new { name = existing.Name });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CreateProject_ConcurrentDuplicateNames_ReturnsOneCreatedAndOneConflict()
    {
        // The race doesn't happen on every run; several pairs make the index-violation path likely.
        // Whichever check catches the duplicate, each pair must be exactly one 201 and one 409, never a 500.
        for (var i = 0; i < 10; i++)
        {
            var body = new { name = UniqueName("Race") };

            var responses = await Task.WhenAll(
                _client.PostAsJsonAsync(Route, body),
                _client.PostAsJsonAsync(Route, body));

            responses.Select(r => r.StatusCode).Should().BeEquivalentTo(
                [HttpStatusCode.Created, HttpStatusCode.Conflict]);
        }
    }

    // ---- List ----

    [Fact]
    public async Task GetProjects_FirstPage_ReturnsPagedResultSortedByName()
    {
        await CreateAsync();
        await CreateAsync();

        var response = await _client.GetAsync($"{Route}?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<PagedResult<ProjectDto>>();
        page!.Page.Should().Be(1);
        page.PageSize.Should().Be(10);
        page.TotalCount.Should().BeGreaterThanOrEqualTo(2);
        page.Items.Should().NotBeEmpty().And.HaveCountLessThanOrEqualTo(10);
        page.Items.Select(p => p.Name).Should().BeInAscendingOrder(StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetProjects_IncludeArchived_TogglesArchivedProjects()
    {
        var prefix = $"Arch {Guid.NewGuid():N}";
        var archived = await CreateAsync($"{prefix} a");
        await _client.PostAsync($"{Route}/{archived.Id}/archive", null);

        var without = await GetAllAsync(includeArchived: false);
        var with = await GetAllAsync(includeArchived: true);

        without.Should().NotContain(p => p.Id == archived.Id);
        with.Should().Contain(p => p.Id == archived.Id && p.IsArchived);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task GetProjects_InvalidPaging_Returns400ValidationProblem(string queryString)
    {
        var response = await _client.GetAsync($"{Route}?{queryString}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Should().NotBeEmpty();
    }

    // ---- Get by id ----

    [Fact]
    public async Task GetProjectById_Existing_Returns200WithDto()
    {
        var created = await CreateAsync(description: "d");

        var response = await _client.GetAsync($"{Route}/{created.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<ProjectDto>()).Should().BeEquivalentTo(created);
    }

    [Fact]
    public async Task GetProjectById_Unknown_Returns404ProblemDetails()
    {
        var response = await _client.GetAsync($"{Route}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Status.Should().Be(404);
    }

    // ---- Update ----

    [Fact]
    public async Task UpdateProject_ValidRequest_Returns200WithUpdatedDto()
    {
        var created = await CreateAsync();
        var newName = UniqueName("Renamed");

        var response = await _client.PutAsJsonAsync($"{Route}/{created.Id}", new { name = newName, description = "new" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<ProjectDto>();
        dto!.Name.Should().Be(newName);
        dto.Description.Should().Be("new");
        dto.CreatedAt.Should().Be(created.CreatedAt);
        dto.UpdatedAt.Should().BeOnOrAfter(created.UpdatedAt);
    }

    [Fact]
    public async Task UpdateProject_EmptyName_Returns400ValidationProblem()
    {
        var created = await CreateAsync();

        var response = await _client.PutAsJsonAsync($"{Route}/{created.Id}", new { name = "" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Should().ContainKey("Name");
    }

    [Fact]
    public async Task UpdateProject_NameUsedByAnother_Returns409()
    {
        var first = await CreateAsync();
        var second = await CreateAsync();

        var response = await _client.PutAsJsonAsync($"{Route}/{second.Id}", new { name = first.Name });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task UpdateProject_Unknown_Returns404()
    {
        var response = await _client.PutAsJsonAsync($"{Route}/{Guid.NewGuid()}", new { name = UniqueName() });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateProject_ArchivedProject_Returns409()
    {
        var created = await CreateAsync();
        await _client.PostAsync($"{Route}/{created.Id}/archive", null);

        var response = await _client.PutAsJsonAsync($"{Route}/{created.Id}", new { name = UniqueName() });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    // ---- Archive ----

    [Fact]
    public async Task ArchiveProject_Existing_Returns204AndMarksArchived()
    {
        var created = await CreateAsync();

        var response = await _client.PostAsync($"{Route}/{created.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _client.GetFromJsonAsync<ProjectDto>($"{Route}/{created.Id}"))!.IsArchived.Should().BeTrue();
    }

    [Fact]
    public async Task ArchiveProject_AlreadyArchived_Returns204()
    {
        var created = await CreateAsync();
        await _client.PostAsync($"{Route}/{created.Id}/archive", null);

        var response = await _client.PostAsync($"{Route}/{created.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ArchiveProject_Unknown_Returns404()
    {
        var response = await _client.PostAsync($"{Route}/{Guid.NewGuid()}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<List<ProjectDto>> GetAllAsync(bool includeArchived)
    {
        var all = new List<ProjectDto>();
        for (var page = 1; ; page++)
        {
            var result = await _client.GetFromJsonAsync<PagedResult<ProjectDto>>(
                $"{Route}?page={page}&pageSize=100&includeArchived={includeArchived}");
            all.AddRange(result!.Items);
            if (page >= result.TotalPages) return all;
        }
    }
}
