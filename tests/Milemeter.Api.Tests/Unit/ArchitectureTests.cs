using System.Reflection;
using Milemeter.Domain.Entities;

namespace Milemeter.Api.Tests.Unit;

public class ArchitectureTests
{
    [Fact]
    public void Domain_references_no_project_or_framework_libraries()
    {
        AssertNoReferenceTo(
            typeof(User).Assembly,
            "Milemeter.",
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore");
    }

    [Fact]
    public void Application_does_not_reference_ef_aspnet_or_infrastructure()
    {
        AssertNoReferenceTo(
            typeof(Milemeter.Application.DependencyInjection).Assembly,
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "Milemeter.Infrastructure",
            "Milemeter.Api",
            "MailKit");
    }

    [Fact]
    public void Infrastructure_does_not_reference_api()
    {
        AssertNoReferenceTo(
            typeof(Milemeter.Infrastructure.DependencyInjection).Assembly,
            "Milemeter.Api");
    }

    private static void AssertNoReferenceTo(Assembly assembly, params string[] forbiddenPrefixes)
    {
        var names = assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();
        foreach (var prefix in forbiddenPrefixes)
            Assert.DoesNotContain(names, n => n.StartsWith(prefix, StringComparison.Ordinal));
    }
}
