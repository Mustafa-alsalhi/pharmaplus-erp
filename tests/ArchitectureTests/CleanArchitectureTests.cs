using System.Reflection;

namespace PharmaPlus.ArchitectureTests;

public sealed class CleanArchitectureTests
{
    private static readonly Assembly DomainAssembly = typeof(PharmaPlus.Domain.Common.BaseEntity).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(PharmaPlus.Application.DependencyInjection).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(PharmaPlus.Infrastructure.DependencyInjection).Assembly;

    [Fact]
    public void Domain_Should_Not_Depend_On_Outer_Layers()
    {
        var referenced = DomainAssembly.GetReferencedAssemblies().Select(a => a.Name).ToHashSet();

        Assert.DoesNotContain("PharmaPlus.Application", referenced);
        Assert.DoesNotContain("PharmaPlus.Infrastructure", referenced);
        Assert.DoesNotContain("PharmaPlus.API", referenced);
    }

    [Fact]
    public void Application_Should_Not_Depend_On_Infrastructure_Or_API()
    {
        var referenced = ApplicationAssembly.GetReferencedAssemblies().Select(a => a.Name).ToHashSet();

        Assert.DoesNotContain("PharmaPlus.Infrastructure", referenced);
        Assert.DoesNotContain("PharmaPlus.API", referenced);
    }

    [Fact]
    public void Infrastructure_Should_Not_Depend_On_API()
    {
        var referenced = InfrastructureAssembly.GetReferencedAssemblies().Select(a => a.Name).ToHashSet();

        Assert.DoesNotContain("PharmaPlus.API", referenced);
    }
}

