using FluentValidation.TestHelper;
using TaskFlow.Application.Features.Projects.Commands.UpdateProject;

namespace TaskFlow.Application.Tests.Features.Projects;

public sealed class UpdateProjectValidatorTests
{
    private readonly UpdateProjectValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_EmptyName_HasNameError(string? name) =>
        _validator.TestValidate(new UpdateProjectCommand(Guid.NewGuid(), name!, null)).ShouldHaveValidationErrorFor(c => c.Name);

    [Fact]
    public void Validate_NameOver100Chars_HasNameError() =>
        _validator.TestValidate(new UpdateProjectCommand(Guid.NewGuid(), new string('x', 101), null)).ShouldHaveValidationErrorFor(c => c.Name);

    [Fact]
    public void Validate_DescriptionOver2000Chars_HasDescriptionError() =>
        _validator.TestValidate(new UpdateProjectCommand(Guid.NewGuid(), "Website", new string('x', 2001))).ShouldHaveValidationErrorFor(c => c.Description);

    [Fact]
    public void Validate_ValidCommand_HasNoErrors() =>
        _validator.TestValidate(new UpdateProjectCommand(Guid.NewGuid(), "Website", null)).ShouldNotHaveAnyValidationErrors();
}
