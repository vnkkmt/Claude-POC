using FluentValidation.TestHelper;
using TaskFlow.Application.Features.Projects.Commands.CreateProject;

namespace TaskFlow.Application.Tests.Features.Projects;

public sealed class CreateProjectValidatorTests
{
    private readonly CreateProjectValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_EmptyName_HasNameError(string? name) =>
        _validator.TestValidate(new CreateProjectCommand(name!, null)).ShouldHaveValidationErrorFor(c => c.Name);

    [Fact]
    public void Validate_NameOver100Chars_HasNameError() =>
        _validator.TestValidate(new CreateProjectCommand(new string('x', 101), null)).ShouldHaveValidationErrorFor(c => c.Name);

    [Fact]
    public void Validate_100CharNameWithSurroundingSpaces_IsValid() =>
        _validator.TestValidate(new CreateProjectCommand($"  {new string('x', 100)}  ", null)).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Validate_DescriptionOver2000Chars_HasDescriptionError() =>
        _validator.TestValidate(new CreateProjectCommand("Website", new string('x', 2001))).ShouldHaveValidationErrorFor(c => c.Description);

    [Fact]
    public void Validate_ValidCommand_HasNoErrors() =>
        _validator.TestValidate(new CreateProjectCommand("Website", new string('x', 2000))).ShouldNotHaveAnyValidationErrors();
}
