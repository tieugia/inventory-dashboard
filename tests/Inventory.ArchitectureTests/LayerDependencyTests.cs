using System.Reflection;
using Inventory.Api.Endpoints;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Infrastructure.Database;
using NetArchTest.Rules;

namespace Inventory.ArchitectureTests;

public class LayerDependencyTests
{
    private static readonly Assembly SharedKernelAssembly = typeof(Entity).Assembly;
    private static readonly Assembly DomainAssembly = typeof(Vehicle).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(ICommand<>).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(InventoryDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(IEndpoint).Assembly;

    private const string DomainNamespace = "Inventory.Domain";
    private const string ApplicationNamespace = "Inventory.Application";
    private const string InfrastructureNamespace = "Inventory.Infrastructure";
    private const string ApiNamespace = "Inventory.Api";

    [Fact]
    public void SharedKernel_should_not_depend_on_other_layers_or_Microsoft_packages()
    {
        var result = Types.InAssembly(SharedKernelAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(DomainNamespace, ApplicationNamespace, InfrastructureNamespace, ApiNamespace, "Microsoft")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    [Fact]
    public void Domain_should_not_depend_on_outer_layers_or_Microsoft_packages()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(ApplicationNamespace, InfrastructureNamespace, ApiNamespace, "Microsoft")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    [Fact]
    public void Application_should_not_depend_on_Infrastructure_Api_or_storage_and_web_frameworks()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(InfrastructureNamespace, ApiNamespace, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "MongoDB")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    [Fact]
    public void Infrastructure_should_not_depend_on_Api()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .ShouldNot()
            .HaveDependencyOn(ApiNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    [Fact]
    public void Api_should_not_depend_on_EntityFrameworkCore()
    {
        var result = Types.InAssembly(ApiAssembly)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    private static string FormatFailures(TestResult result) =>
        result.FailingTypeNames is { Count: > 0 }
            ? $"Failing types: {string.Join(", ", result.FailingTypeNames)}"
            : string.Empty;
}
