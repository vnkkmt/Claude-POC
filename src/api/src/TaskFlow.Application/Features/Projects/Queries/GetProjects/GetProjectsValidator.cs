using FluentValidation;

namespace TaskFlow.Application.Features.Projects.Queries.GetProjects;

public sealed class GetProjectsValidator : AbstractValidator<GetProjectsQuery>
{
    public const int MaxPageSize = 100;

    public GetProjectsValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, MaxPageSize);
    }
}
