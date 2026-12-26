using System.Text.Json;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace QuickBite.Api.Configuration;

/// <summary>Documents ?sortBy= instead of ?SortBy=, like the rest of the API. Both work; this is about looks.</summary>
internal sealed class CamelCaseQueryParameters : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken ct)
    {
        foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
        {
            if (parameter is { In: ParameterLocation.Query, Name: not null })
                parameter.Name = JsonNamingPolicy.CamelCase.ConvertName(parameter.Name);
        }
        return Task.CompletedTask;
    }
}
