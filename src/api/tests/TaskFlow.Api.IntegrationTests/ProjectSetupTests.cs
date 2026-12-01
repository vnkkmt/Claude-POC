namespace TaskFlow.Api.IntegrationTests;

public class ProjectSetupTests
{
    [Fact]
    public void ApiEntryPoint_IsPublic_ForWebApplicationFactory()
    {
        Assert.True(typeof(Program).IsPublic);
    }
}
