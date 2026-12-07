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

    /// <summary>Archived projects are read-only; callers check <see cref="IsArchived"/> first.</summary>
    public void Update(string name, string? description)
    {
        if (IsArchived)
            throw new InvalidOperationException("An archived project cannot be changed.");

        Name = name.Trim();
        Description = description?.Trim();
    }

    /// <summary>Idempotent: archiving an archived project changes nothing.</summary>
    public void Archive() => IsArchived = true;
}
