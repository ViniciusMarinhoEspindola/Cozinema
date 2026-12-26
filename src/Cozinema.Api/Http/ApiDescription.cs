using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Cozinema.Api.Http;

/// <summary>OpenAPI document, the contract from which the types of the site are generated.</summary>
internal static class ApiDescription
{
    public static void AddApiDescription(this IServiceCollection services) =>
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = "Cozinema API";
                return Task.CompletedTask;
            });
            options.AddSchemaTransformer((schema, context, _) =>
            {
                if (context.JsonTypeInfo.Type == typeof(ProblemDetails))
                {
                    AddProblemExtensions(schema);
                }

                RemoveNullFromEnum(schema);
                return Task.CompletedTask;
            });
        });

    /// <summary>Errors that an endpoint can answer. Every endpoint can also answer 503.</summary>
    public static RouteHandlerBuilder ProducesProblems(this RouteHandlerBuilder endpoint, params int[] statuses)
    {
        foreach (var status in (int[])[.. statuses, StatusCodes.Status503ServiceUnavailable])
        {
            endpoint.ProducesProblem(status);
        }

        return endpoint;
    }

    // What Problems adds to each error.
    private static void AddProblemExtensions(OpenApiSchema schema)
    {
        schema.Properties ??= new Dictionary<string, IOpenApiSchema>();
        schema.Properties["code"] = new OpenApiSchema { Type = JsonSchemaType.String };
        schema.Properties["traceId"] = new OpenApiSchema { Type = JsonSchemaType.String };
        schema.Properties["errors"] = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Description = "Messages of each invalid field.",
            AdditionalProperties = new OpenApiSchema
            {
                Type = JsonSchemaType.Array,
                Items = new OpenApiSchema { Type = JsonSchemaType.String },
            },
        };
        schema.Required = new HashSet<string> { "code", "traceId" };
    }

    // A property that can be null already says so. In the enum, null would become one of its values everywhere.
    private static void RemoveNullFromEnum(OpenApiSchema schema)
    {
        if (schema.Enum is { } values)
        {
            schema.Enum = [.. values.Where(value => value is not null && !JsonNullSentinel.IsJsonNullSentinel(value))];
        }
    }
}
