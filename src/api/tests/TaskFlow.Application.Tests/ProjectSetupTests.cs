namespace TaskFlow.Application.Tests;

public class ProjectSetupTests
{
    [Fact]
    public void ApplicationAssembly_ReferencedTaskFlowAssemblies_IsOnlyDomain()
    {
        // Force the Domain reference to be emitted so the check below is meaningful.
        _ = typeof(TaskFlow.Domain.AssemblyReference);

        var taskFlowReferences = typeof(AssemblyReference).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => name.StartsWith("TaskFlow.", StringComparison.Ordinal));

        Assert.All(taskFlowReferences, name => Assert.Equal("TaskFlow.Domain", name));
    }
}
