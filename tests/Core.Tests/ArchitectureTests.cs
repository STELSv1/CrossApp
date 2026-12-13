using System.Reflection;

namespace Core.Tests;

// «Вартовий» архітектури: доменний шар не залежить від EF Core, ASP.NET Core чи Blazor.
public class ArchitectureTests
{
    [Fact]
    public void Core_DoesNotReference_EfCoreAspNetCoreOrBlazor()
    {
        AssemblyName[] references = typeof(Domain.Order).Assembly.GetReferencedAssemblies();
        string[] forbidden = ["Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Microsoft.Extensions.Hosting"];

        string[] offenders = references
            .Select(r => r.Name ?? string.Empty)
            .Where(name => forbidden.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToArray();

        Assert.Empty(offenders);
    }
}
