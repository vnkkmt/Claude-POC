using FluentValidation;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Features.Projects;

/// <summary>Shared name/description rules for create and update. Lengths count the trimmed value.</summary>
internal static class ProjectValidationRules
{
    public static IRuleBuilderOptions<T, string> ValidProjectName<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Name is required.")
            .Must(n => n is null || n.Trim().Length <= Project.NameMaxLength)
            .WithMessage($"Name must be {Project.NameMaxLength} characters or fewer.");

    public static IRuleBuilderOptions<T, string?> ValidProjectDescription<T>(this IRuleBuilder<T, string?> rule) =>
        rule
            .Must(d => d is null || d.Trim().Length <= Project.DescriptionMaxLength)
            .WithMessage($"Description must be {Project.DescriptionMaxLength} characters or fewer.");
}
