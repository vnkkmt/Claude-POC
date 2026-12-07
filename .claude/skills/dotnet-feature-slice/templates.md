# dotnet-feature-slice: templates

The running example is the **Projects** feature: `Project` entity, `CreateProject` command, `GetProjects` query. Rename these for your feature:

| Placeholder | Example | Meaning |
|---|---|---|
| `<Area>` | `Projects` | Feature area (plural, matches the frontend folder) |
| `<Entity>` | `Project` | Domain entity |
| `<UseCase>` | `CreateProject` | Command/query name without suffix |
| `<Dto>` | `ProjectDto` | Response record |

Paths are relative to `src/api/`. `Directory.Build.props` sets `TreatWarningsAsErrors`, `Nullable` and `ImplicitUsings`, so obsolete-API warnings break the build. Fix them; don't suppress them.

---

## Bootstrap (first slice only)

Create these only if missing.

### Packages

```bash
# Application: dispatch + validation + EF abstractions for IApplicationDbContext
dotnet add src/TaskFlow.Application package MediatR
dotnet add src/TaskFlow.Application package FluentValidation.DependencyInjectionExtensions
dotnet add src/TaskFlow.Application package Microsoft.EntityFrameworkCore
# Infrastructure: SQL Server provider
dotnet add src/TaskFlow.Infrastructure package Microsoft.EntityFrameworkCore.SqlServer
# Api: design-time services for `dotnet ef`
dotnet add src/TaskFlow.Api package Microsoft.EntityFrameworkCore.Design
# Unit tests: assertions + relational in-memory DB; needs Infrastructure for TaskFlowDbContext
dotnet add tests/TaskFlow.Application.Tests package FluentAssertions
dotnet add tests/TaskFlow.Application.Tests package Microsoft.EntityFrameworkCore.Sqlite
dotnet add tests/TaskFlow.Application.Tests reference src/TaskFlow.Infrastructure
# Integration tests: in-memory host + real SQL Server in Docker
dotnet add tests/TaskFlow.Api.IntegrationTests package Microsoft.AspNetCore.Mvc.Testing
dotnet add tests/TaskFlow.Api.IntegrationTests package Testcontainers.MsSql
dotnet add tests/TaskFlow.Api.IntegrationTests package FluentAssertions
```

> Licensing: MediatR 12.5+/13 and FluentAssertions 8+ are commercially licensed (free for some uses). Raise this with the user before adding them. Pinning `MediatR` < 12.5 / `FluentAssertions` 7.x is the free option.
> Install the EF CLI once if needed: `dotnet tool install --global dotnet-ef`.

### `src/TaskFlow.Application/Common/Results/Error.cs`

```csharp
namespace TaskFlow.Application.Common.Results;

public enum ErrorType { Validation, NotFound, Conflict, Failure }

public sealed record Error(
    string Code,
    string Description,
    ErrorType Type,
    IReadOnlyDictionary<string, string[]>? ValidationErrors = null)
{
    public static Error NotFound(string code, string description) => new(code, description, ErrorType.NotFound);
    public static Error Conflict(string code, string description) => new(code, description, ErrorType.Conflict);
    public static Error Failure(string code, string description) => new(code, description, ErrorType.Failure);

    public static Error Validation(IReadOnlyDictionary<string, string[]> errors) =>
        new("Validation", "One or more validation errors occurred.", ErrorType.Validation, errors);
}
```

### `src/TaskFlow.Application/Common/Results/Result.cs`

```csharp
namespace TaskFlow.Application.Common.Results;

/// <summary>Lets ValidationBehavior build a failure for any Result type without reflection.</summary>
public interface IResultFailure<TSelf> where TSelf : IResultFailure<TSelf>
{
    static abstract TSelf Failure(Error error);
}

/// <summary>Result with no value (commands like Delete).</summary>
public sealed class Result : IResultFailure<Result>
{
    private Result(Error? error) => Error = error;

    public Error? Error { get; }
    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);
    public static Result Failure(Error error) => new(error);

    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<T> : IResultFailure<Result<T>>
{
    private readonly T? _value;

    private Result(T value) => _value = value;
    private Result(Error error) => Error = error;

    public Error? Error { get; }
    public bool IsSuccess => Error is null;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot read Value of a failed result.");

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(Error error) => new(error);

    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure(error);
}
```

### `src/TaskFlow.Application/Common/Paging/PagedResult.cs`

```csharp
using Microsoft.EntityFrameworkCore;

namespace TaskFlow.Application.Common.Paging;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public static class PagingExtensions
{
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, int page, int pageSize, CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new PagedResult<T>(items, page, pageSize, total);
    }
}
```

### `src/TaskFlow.Application/Common/Behaviors/ValidationBehavior.cs`

```csharp
using FluentValidation;
using MediatR;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Common.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : IResultFailure<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var errors = results
            .SelectMany(r => r.Errors)
            .GroupBy(f => f.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).Distinct().ToArray());

        return errors.Count == 0
            ? await next()
            : TResponse.Failure(Error.Validation(errors));
    }
}
```

### `src/TaskFlow.Application/Common/Abstractions/IApplicationDbContext.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Common.Abstractions;

public interface IApplicationDbContext
{
    DbSet<Project> Projects { get; }
    // DbSet<TaskItem> Tasks { get; }   // add one per entity

    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class; // for RowVersion
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

### `src/TaskFlow.Application/DependencyInjection.cs`

```csharp
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Application.Common.Behaviors;

namespace TaskFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(AssemblyReference).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        return services;
    }
}
```

### `src/TaskFlow.Domain/Common/AuditableEntity.cs`

```csharp
namespace TaskFlow.Domain.Common;

public abstract class AuditableEntity
{
    public Guid Id { get; protected init; } = Guid.CreateVersion7();

    // Set by AuditableEntityInterceptor. Never assign these in handlers.
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
}
```

### `src/TaskFlow.Infrastructure/Persistence/TaskFlowDbContext.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence;

public sealed class TaskFlowDbContext(DbContextOptions<TaskFlowDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Project> Projects => Set<Project>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AssemblyReference).Assembly);
}
```

### `src/TaskFlow.Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TaskFlow.Domain.Common;

namespace TaskFlow.Infrastructure.Persistence.Interceptors;

public sealed class AuditableEntityInterceptor(TimeProvider clock) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context)
        {
            var now = clock.GetUtcNow();
            foreach (var entry in context.ChangeTracker.Entries<AuditableEntity>())
            {
                if (entry.State == EntityState.Added)
                    entry.Property(e => e.CreatedAt).CurrentValue = now;
                if (entry.State is EntityState.Added or EntityState.Modified)
                    entry.Property(e => e.UpdatedAt).CurrentValue = now;
            }
        }
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
```

`ActivityLog` entries are written the same way, by a separate interceptor, once that entity exists.

### `src/TaskFlow.Infrastructure/DependencyInjection.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Infrastructure.Persistence;
using TaskFlow.Infrastructure.Persistence.Interceptors;

namespace TaskFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuditableEntityInterceptor>();

        services.AddDbContext<TaskFlowDbContext>((sp, options) => options
            .UseSqlServer(configuration.GetConnectionString("Default"))
            .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<TaskFlowDbContext>());
        return services;
    }
}
```

(`Microsoft.Extensions.Configuration.Abstractions` comes in transitively through EF Core SqlServer. If it doesn't resolve, add a `FrameworkReference` to `Microsoft.AspNetCore.App` instead of another package.)

### `src/TaskFlow.Api/Common/ResultExtensions.cs`

```csharp
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Api.Common;

public static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult>? onSuccess = null) =>
        result.IsSuccess
            ? (onSuccess ?? (v => Results.Ok(v)))(result.Value)
            : result.Error!.ToProblem();

    public static IResult ToHttpResult(this Result result) =>
        result.IsSuccess ? Results.NoContent() : result.Error!.ToProblem();

    private static IResult ToProblem(this Error error) => error.Type switch
    {
        ErrorType.Validation => Results.ValidationProblem(
            error.ValidationErrors!.ToDictionary(), title: error.Description),
        ErrorType.NotFound => Results.Problem(error.Description, statusCode: StatusCodes.Status404NotFound, title: error.Code),
        ErrorType.Conflict => Results.Problem(error.Description, statusCode: StatusCodes.Status409Conflict, title: error.Code),
        _ => Results.Problem(error.Description, statusCode: StatusCodes.Status500InternalServerError, title: error.Code),
    };
}
```

### `src/TaskFlow.Api/Program.cs` (additions)

```csharp
using TaskFlow.Api.Endpoints;
using TaskFlow.Application;
using TaskFlow.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();            // RFC 7807 for every error response
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();                       // unhandled exceptions → 500 ProblemDetails
app.UseStatusCodePages();
// ... existing OpenApi / HTTPS / health ...

app.MapProjectEndpoints();                       // one line per feature area

app.Run();

public partial class Program;
```

Connection string `ConnectionStrings:Default` comes from user-secrets
(`dotnet user-secrets set "ConnectionStrings:Default" "<conn>" --project src/TaskFlow.Api`)
or the `ConnectionStrings__Default` environment variable. **Never put it in `appsettings*.json`
or any committed file.** The SA password for the docker-compose SQL Server is in the git-ignored `.env`.
Don't read or print `.env`.

---

## 1. Entity: `src/TaskFlow.Domain/Entities/Project.cs`

```csharp
using TaskFlow.Domain.Common;

namespace TaskFlow.Domain.Entities;

public sealed class Project : AuditableEntity
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 2000;

    private Project() { } // EF

    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public bool IsArchived { get; private set; }

    public static Project Create(string name, string? description) =>
        new() { Name = name.Trim(), Description = description?.Trim() };

    public void Rename(string name) => Name = name.Trim();
    public void Archive() => IsArchived = true;
}
```

Concurrency-tracked entity (`TaskItem` only):

```csharp
public byte[] RowVersion { get; private set; } = [];
```

## 2. EF configuration: `src/TaskFlow.Infrastructure/Persistence/Configurations/ProjectConfiguration.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(Project.DescriptionMaxLength);

        builder.HasIndex(p => p.Name).IsUnique();
    }
}
```

`TaskItem` concurrency + relationship:

```csharp
builder.Property(t => t.RowVersion).IsRowVersion();
builder.HasOne<Project>().WithMany().HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Cascade);
```

## 3. Migration

```bash
dotnet ef migrations add AddProjects -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api
dotnet ef migrations script --idempotent -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api
# wrong? fix the model, then:
dotnet ef migrations remove -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api
```

---

## 4. Tests first

### Shared: `tests/TaskFlow.Application.Tests/Common/TestDbContextFactory.cs`

```csharp
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Infrastructure.Persistence;

namespace TaskFlow.Application.Tests.Common;

/// <summary>SQLite in-memory: relational semantics (unique indexes, FKs) without Docker.</summary>
public sealed class TestDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestDbContextFactory() => _connection.Open();

    public TaskFlowDbContext Create()
    {
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>().UseSqlite(_connection).Options;
        var db = new TaskFlowDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public void Dispose() => _connection.Dispose();
}
```

> SQLite doesn't generate `rowversion`, so put **concurrency (409) tests in the integration tests** against real SQL Server.

### Handler test: `tests/TaskFlow.Application.Tests/Features/Projects/CreateProjectHandlerTests.cs`

```csharp
using FluentAssertions;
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
        db.Projects.Should().ContainSingle(p => p.Id == result.Value.Id);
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
    }

    public void Dispose() => _factory.Dispose();
}
```

### Validator test: `tests/TaskFlow.Application.Tests/Features/Projects/CreateProjectValidatorTests.cs`

```csharp
using FluentValidation.TestHelper;
using TaskFlow.Application.Features.Projects.Commands.CreateProject;

namespace TaskFlow.Application.Tests.Features.Projects;

public sealed class CreateProjectValidatorTests
{
    private readonly CreateProjectValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_EmptyName_HasNameError(string name) =>
        _validator.TestValidate(new CreateProjectCommand(name, null))
            .ShouldHaveValidationErrorFor(c => c.Name);

    [Fact]
    public void Validate_NameTooLong_HasNameError() =>
        _validator.TestValidate(new CreateProjectCommand(new string('x', 101), null))
            .ShouldHaveValidationErrorFor(c => c.Name);

    [Fact]
    public void Validate_ValidCommand_HasNoErrors() =>
        _validator.TestValidate(new CreateProjectCommand("Website", null))
            .ShouldNotHaveAnyValidationErrors();
}
```

### Integration fixture: `tests/TaskFlow.Api.IntegrationTests/Infrastructure/TaskFlowApiFactory.cs`

```csharp
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace TaskFlow.Api.IntegrationTests.Infrastructure;

public sealed class TaskFlowApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sql =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
    // If this MsSqlBuilder version has no image constructor, use `new MsSqlBuilder().WithImage(...)`.
    // Use whichever form gives no obsolete warning (warnings are errors here).

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Default", _sql.GetConnectionString());

    public async Task InitializeAsync()
    {
        await _sql.StartAsync();
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<TaskFlowDbContext>().Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _sql.DisposeAsync();
        await base.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<TaskFlowApiFactory>
{
    public const string Name = "Api";
}
```

Testcontainers needs **Docker Desktop running**. If integration tests fail with a Docker
connection error, ask the user to start Docker rather than skipping the tests.

The whole collection shares one container. Keep tests independent by using unique data per test (e.g. `$"Project {Guid.NewGuid():N}"`), not by relying on an empty DB.

### Integration test: `tests/TaskFlow.Api.IntegrationTests/Projects/ProjectsEndpointsTests.cs`

```csharp
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.IntegrationTests.Infrastructure;
using TaskFlow.Application.Features.Projects;

namespace TaskFlow.Api.IntegrationTests.Projects;

[Collection(ApiCollection.Name)]
public sealed class ProjectsEndpointsTests(TaskFlowApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task CreateProject_ValidRequest_Returns201WithDto()
    {
        var name = $"Project {Guid.NewGuid():N}";

        var response = await _client.PostAsJsonAsync("/api/projects", new { name, description = "d" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await response.Content.ReadFromJsonAsync<ProjectDto>();
        dto!.Name.Should().Be(name);
        response.Headers.Location!.ToString().Should().EndWith($"/api/projects/{dto.Id}");
    }

    [Fact]
    public async Task CreateProject_EmptyName_Returns400ProblemDetails()
    {
        var response = await _client.PostAsJsonAsync("/api/projects", new { name = "" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem!.Errors.Should().ContainKey("Name");
    }

    [Fact]
    public async Task CreateProject_DuplicateName_Returns409()
    {
        var body = new { name = $"Project {Guid.NewGuid():N}" };
        await _client.PostAsJsonAsync("/api/projects", body);

        var response = await _client.PostAsJsonAsync("/api/projects", body);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetProjects_FirstPage_ReturnsPagedResult()
    {
        await _client.PostAsJsonAsync("/api/projects", new { name = $"Project {Guid.NewGuid():N}" });

        var response = await _client.GetAsync("/api/projects?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<PagedResult<ProjectDto>>();
        page!.Items.Should().NotBeEmpty();
    }
}
```

(Add `using TaskFlow.Application.Common.Paging;` for `PagedResult<T>`.)

409 concurrency test shape (TaskItem):

```csharp
[Fact]
public async Task UpdateTask_StaleRowVersion_Returns409()
{
    var task = await CreateTaskAsync();                         // helper: POST, read dto incl. RowVersion
    await _client.PutAsJsonAsync($"/api/tasks/{task.Id}", task with { Title = "first" });

    var response = await _client.PutAsJsonAsync($"/api/tasks/{task.Id}", task with { Title = "second" });

    response.StatusCode.Should().Be(HttpStatusCode.Conflict);
}
```

---

## 5. Command + handler: `src/TaskFlow.Application/Features/Projects/Commands/CreateProject/`

### Shared DTO: `src/TaskFlow.Application/Features/Projects/ProjectDto.cs`

```csharp
namespace TaskFlow.Application.Features.Projects;

public sealed record ProjectDto(Guid Id, string Name, string? Description, bool IsArchived, DateTimeOffset CreatedAt);
```

### `CreateProjectCommand.cs`

```csharp
using MediatR;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Commands.CreateProject;

public sealed record CreateProjectCommand(string Name, string? Description) : IRequest<Result<ProjectDto>>;
```

### `CreateProjectHandler.cs`

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Results;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Features.Projects.Commands.CreateProject;

public sealed class CreateProjectHandler(IApplicationDbContext db)
    : IRequestHandler<CreateProjectCommand, Result<ProjectDto>>
{
    public async Task<Result<ProjectDto>> Handle(CreateProjectCommand command, CancellationToken cancellationToken)
    {
        var name = command.Name.Trim();

        // Business rule needing the DB: handler. Shape rules: validator.
        if (await db.Projects.AnyAsync(p => p.Name == name, cancellationToken))
            return Error.Conflict("Project.DuplicateName", $"A project named '{name}' already exists.");

        var project = Project.Create(name, command.Description);
        db.Projects.Add(project);
        await db.SaveChangesAsync(cancellationToken);   // interceptor sets CreatedAt/UpdatedAt

        return new ProjectDto(project.Id, project.Name, project.Description, project.IsArchived, project.CreatedAt);
    }
}
```

### Query + handler: `src/TaskFlow.Application/Features/Projects/Queries/GetProjects/`

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Abstractions;
using TaskFlow.Application.Common.Paging;
using TaskFlow.Application.Common.Results;

namespace TaskFlow.Application.Features.Projects.Queries.GetProjects;

public sealed record GetProjectsQuery(int Page = 1, int PageSize = 20, bool IncludeArchived = false)
    : IRequest<Result<PagedResult<ProjectDto>>>;

public sealed class GetProjectsHandler(IApplicationDbContext db)
    : IRequestHandler<GetProjectsQuery, Result<PagedResult<ProjectDto>>>
{
    public async Task<Result<PagedResult<ProjectDto>>> Handle(GetProjectsQuery query, CancellationToken cancellationToken) =>
        await db.Projects
            .AsNoTracking()
            .Where(p => query.IncludeArchived || !p.IsArchived)
            .OrderBy(p => p.Name)
            .Select(p => new ProjectDto(p.Id, p.Name, p.Description, p.IsArchived, p.CreatedAt)) // project in SQL
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
}
```

(Put the query, handler and validator in separate files named after the type. They're combined here for brevity.)

### Concurrency (TaskItem update): handler body

```csharp
var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == command.Id, cancellationToken);
if (task is null)
    return Error.NotFound("Task.NotFound", $"Task {command.Id} was not found.");

db.Entry(task).Property(t => t.RowVersion).OriginalValue = command.RowVersion; // client's version
task.Rename(command.Title);

try
{
    await db.SaveChangesAsync(cancellationToken);
}
catch (DbUpdateConcurrencyException)
{
    return Error.Conflict("Task.Concurrency", "The task was modified by someone else. Reload and try again.");
}

return new TaskDto(/* ... */ task.RowVersion);
```

---

## 6. Validator: `CreateProjectValidator.cs`

```csharp
using FluentValidation;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Features.Projects.Commands.CreateProject;

public sealed class CreateProjectValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectValidator()
    {
        RuleFor(c => c.Name)
            .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Name is required.")
            .MaximumLength(Project.NameMaxLength);

        RuleFor(c => c.Description).MaximumLength(Project.DescriptionMaxLength);
    }
}
```

Paging query validator:

```csharp
public sealed class GetProjectsValidator : AbstractValidator<GetProjectsQuery>
{
    public GetProjectsValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
    }
}
```

---

## 7. Endpoint: `src/TaskFlow.Api/Endpoints/ProjectEndpoints.cs`

```csharp
using MediatR;
using TaskFlow.Api.Common;
using TaskFlow.Application.Common.Paging;
using TaskFlow.Application.Features.Projects;
using TaskFlow.Application.Features.Projects.Commands.CreateProject;
using TaskFlow.Application.Features.Projects.Queries.GetProjects;

namespace TaskFlow.Api.Endpoints;

public static class ProjectEndpoints
{
    public static IEndpointRouteBuilder MapProjectEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/projects").WithTags("Projects");

        group.MapGet("/", GetProjects)
            .WithName("GetProjects")
            .Produces<PagedResult<ProjectDto>>()
            .ProducesValidationProblem();

        group.MapPost("/", CreateProject)
            .WithName("CreateProject")
            .Produces<ProjectDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> GetProjects(
        [AsParameters] GetProjectsQuery query, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(query, cancellationToken)).ToHttpResult();

    private static async Task<IResult> CreateProject(
        CreateProjectCommand command, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(command, cancellationToken))
            .ToHttpResult(dto => Results.Created($"/api/projects/{dto.Id}", dto));
}
```

Status code conventions: GET → 200, POST → 201 + Location, PUT/PATCH → 200 with the updated DTO (so the client gets the new `RowVersion`), DELETE → 204 (`Result` without a value). Errors → 400/404/409 ProblemDetails through `ToHttpResult`.

Then register it in `Program.cs`: `app.MapProjectEndpoints();`, then `dotnet build`, `dotnet test`, and `cd src/web && npm run gen:api`.
