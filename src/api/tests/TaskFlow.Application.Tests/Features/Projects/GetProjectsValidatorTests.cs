using FluentValidation.TestHelper;
using TaskFlow.Application.Features.Projects.Queries.GetProjects;

namespace TaskFlow.Application.Tests.Features.Projects;

public sealed class GetProjectsValidatorTests
{
    private readonly GetProjectsValidator _validator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_PageBelowOne_HasPageError(int page) =>
        _validator.TestValidate(new GetProjectsQuery(Page: page)).ShouldHaveValidationErrorFor(q => q.Page);

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_PageSizeOutOfRange_HasPageSizeError(int pageSize) =>
        _validator.TestValidate(new GetProjectsQuery(PageSize: pageSize)).ShouldHaveValidationErrorFor(q => q.PageSize);

    [Theory]
    [InlineData(1, 1)]
    [InlineData(5, 100)]
    public void Validate_InRange_HasNoErrors(int page, int pageSize) =>
        _validator.TestValidate(new GetProjectsQuery(page, pageSize)).ShouldNotHaveAnyValidationErrors();
}
