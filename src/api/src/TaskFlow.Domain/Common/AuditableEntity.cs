namespace TaskFlow.Domain.Common;

public abstract class AuditableEntity
{
    public Guid Id { get; protected init; } = Guid.CreateVersion7();

    // Set by AuditableEntityInterceptor. Never assign these in handlers.
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
}
