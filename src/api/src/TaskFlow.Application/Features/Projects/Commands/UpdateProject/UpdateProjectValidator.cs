using FluentValidation;

namespace TaskFlow.Application.Features.Projects.Commands.UpdateProject;

public sealed class UpdateProjectValidator : AbstractValidator<UpdateProjectCommand>
{
    public UpdateProjectValidator()
    {
        RuleFor(c => c.Name).ValidProjectName();
        RuleFor(c => c.Description).ValidProjectDescription();
    }
}
