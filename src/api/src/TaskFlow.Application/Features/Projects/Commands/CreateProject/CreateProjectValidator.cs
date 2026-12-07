using FluentValidation;

namespace TaskFlow.Application.Features.Projects.Commands.CreateProject;

public sealed class CreateProjectValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectValidator()
    {
        RuleFor(c => c.Name).ValidProjectName();
        RuleFor(c => c.Description).ValidProjectDescription();
    }
}
