using System.Reflection;
using FluentValidation;
using Inventory.Api.Endpoints;
using Inventory.Application.Abstractions.Messaging;
using NetArchTest.Rules;

namespace Inventory.ArchitectureTests;

public class DesignConventionTests
{
    private static readonly Assembly DomainAssembly = typeof(Vehicle).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(ICommand<>).Assembly;
    private static readonly Assembly ApiAssembly = typeof(IEndpoint).Assembly;

    [Fact]
    public void Domain_entities_should_be_sealed_have_private_parameterless_ctor_and_no_public_setters()
    {
        var sealedResult = Types.InAssembly(DomainAssembly)
            .That()
            .Inherit(typeof(Entity))
            .Should()
            .BeSealed()
            .GetResult();

        Assert.True(sealedResult.IsSuccessful, FormatFailures(sealedResult));

        var entities = Types.InAssembly(DomainAssembly)
            .That()
            .Inherit(typeof(Entity))
            .GetTypes()
            .ToList();

        Assert.NotEmpty(entities);
        Assert.All(entities, entity =>
        {
            var privateCtor = entity.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            Assert.NotNull(privateCtor);
            Assert.True(privateCtor.IsPrivate, $"{entity.Name} parameterless constructor should be private.");

            var publicSetters = entity.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(property => property.SetMethod is { IsPublic: true })
                .Select(property => property.Name)
                .ToList();
            Assert.Empty(publicSetters);
        });
    }

    [Fact]
    public void Domain_should_not_define_custom_exceptions()
    {
        var exceptions = Types.InAssembly(DomainAssembly)
            .That()
            .Inherit(typeof(Exception))
            .GetTypes();

        Assert.Empty(exceptions);
    }

    [Fact]
    public void Application_handlers_and_validators_should_be_sealed_and_named_properly()
    {
        var commandHandlers = Types.InAssembly(ApplicationAssembly)
            .That()
            .ImplementInterface(typeof(ICommandHandler<,>))
            .And()
            .AreNotNested()
            .Should()
            .BeSealed()
            .And()
            .HaveNameEndingWith("CommandHandler")
            .GetResult();
        Assert.True(commandHandlers.IsSuccessful, FormatFailures(commandHandlers));

        var queryHandlers = Types.InAssembly(ApplicationAssembly)
            .That()
            .ImplementInterface(typeof(IQueryHandler<,>))
            .And()
            .AreNotNested()
            .Should()
            .BeSealed()
            .And()
            .HaveNameEndingWith("QueryHandler")
            .GetResult();
        Assert.True(queryHandlers.IsSuccessful, FormatFailures(queryHandlers));

        var validators = Types.InAssembly(ApplicationAssembly)
            .That()
            .Inherit(typeof(AbstractValidator<>))
            .Should()
            .BeSealed()
            .And()
            .HaveNameEndingWith("Validator")
            .GetResult();
        Assert.True(validators.IsSuccessful, FormatFailures(validators));
    }

    [Fact]
    public void Endpoints_should_be_sealed_and_end_with_Endpoint()
    {
        var endpoints = Types.InAssembly(ApiAssembly)
            .That()
            .ImplementInterface(typeof(IEndpoint))
            .Should()
            .BeSealed()
            .And()
            .HaveNameEndingWith("Endpoint")
            .GetResult();

        Assert.True(endpoints.IsSuccessful, FormatFailures(endpoints));
    }

    private static string FormatFailures(TestResult result) =>
        result.FailingTypeNames is { Count: > 0 }
            ? $"Failing types: {string.Join(", ", result.FailingTypeNames)}"
            : string.Empty;
}
