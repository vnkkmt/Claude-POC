using System.Reflection;

namespace TaskFlow.Domain.Tests;

public class ProjectSetupTests
{
    [Fact]
    public void DomainAssembly_ReferencedAssemblies_HasNoTaskFlowDependencies()
    {
        var references = typeof(AssemblyReference).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name);

        Assert.DoesNotContain(references, name => name!.StartsWith("TaskFlow.", StringComparison.Ordinal));
    }
}
