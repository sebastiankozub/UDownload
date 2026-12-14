using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace ReelNest.Api.Tests.Architecture;

/// <summary>
/// The API seen from outside stays as it was while classes move between modules (INFRA-2):
/// the same routes and the same OpenAPI document. A change here is a change for the frontend.
/// </summary>
public class ApiSnapshotTests
{
    [Fact]
    public void Every_route_is_the_one_saved_before_the_move()
    {
        using var app = new TestApp();
        var provider = app.Services.GetRequiredService<IActionDescriptorCollectionProvider>();

        var routes = provider.ActionDescriptors.Items
            .SelectMany(action => (action.ActionConstraints ?? [])
                .OfType<Microsoft.AspNetCore.Mvc.ActionConstraints.HttpMethodActionConstraint>()
                .SelectMany(constraint => constraint.HttpMethods)
                .DefaultIfEmpty("ANY")
                .Select(method => $"{method} {action.AttributeRouteInfo?.Template}"))
            .Order(StringComparer.Ordinal);

        Assert.Equal(Fixture.ReadAllText("routes.txt").ReplaceLineEndings("\n").TrimEnd(), string.Join("\n", routes));
    }

    [Fact]
    public async Task The_openapi_document_is_the_one_saved_before_the_move()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var document = JsonNode.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"))!;
        // Tags only group operations in Swagger UI, by controller name; they move with the controllers.
        foreach (var path in document["paths"]!.AsObject())
            foreach (var operation in path.Value!.AsObject())
                operation.Value!.AsObject().Remove("tags");
        // The order of the paths follows the controllers too; sorted, a moved action is no change.
        var paths = document["paths"]!.AsObject().OrderBy(path => path.Key, StringComparer.Ordinal).ToList();
        document["paths"] = new JsonObject(paths.Select(path => KeyValuePair.Create(path.Key, path.Value?.DeepClone())));

        var actual = document.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        Assert.Equal(Fixture.ReadAllText("openapi.json").ReplaceLineEndings("\n").TrimEnd(), actual.ReplaceLineEndings("\n"));
    }
}
