using System.Reflection;
using QuickBite.Domain.Common;

namespace QuickBite.UnitTests.Architecture;

/// <summary>Guards the design: references point towards Domain, never away from it.</summary>
public class DependencyRuleTests
{
    private static readonly string[] Forbidden =
        ["Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql", "QuickBite.Infrastructure", "QuickBite.Api"];

    [Fact]
    public void Domain_ReferencesOnlyTheFramework()
    {
        var references = ReferencesOf(typeof(DomainException).Assembly);

        Assert.All(references, name => Assert.StartsWith("System", name));
    }

    [Fact]
    public void Application_DoesNotKnowAboutTheDatabaseOrTheWeb()
    {
        var references = ReferencesOf(Assembly.Load("QuickBite.Application"));

        Assert.DoesNotContain(references, name => Forbidden.Any(name.StartsWith));
    }

    private static List<string> ReferencesOf(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();
}
