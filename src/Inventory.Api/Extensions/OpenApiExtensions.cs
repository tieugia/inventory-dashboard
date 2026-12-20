using Inventory.Infrastructure.Authentication;
using Microsoft.OpenApi;

namespace Inventory.Api.Extensions;

internal static class OpenApiExtensions
{
    public static IServiceCollection AddApiContract(this IServiceCollection services) =>
        services.AddOpenApi(openApiOptions => openApiOptions.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "Aging Inventory API";
            document.Info.Version = "v1";
            document.Info.Description =
                "Dealership stock with read-time aging, floorplan holding cost, priority ranking with reasons, " +
                "rule-based recommendations and an audited action workflow with optimistic concurrency (ETag / If-Match). " +
                "Write endpoints need the X-User header (stand-in for OIDC).";

            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[ActorAuthenticationHandler.SchemeName] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Header,
                Name = ActorAuthenticationHandler.Header,
                Description = "Who is making the change, e.g. lan.nguyen",
            };
            document.Security =
            [
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(ActorAuthenticationHandler.SchemeName, document)] = [],
                },
            ];
            return Task.CompletedTask;
        }));
}
