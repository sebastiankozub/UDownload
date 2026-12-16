using System.Text.Json;
using System.Text.Json.Nodes;

namespace ReelNest.Api.Tests.Architecture;

public class TmpDumpOpenApi
{
    // Throwaway helper of the files-by-video night slice, to refresh Fixtures/openapi.json; delete it (the night guard refuses test deletions).
    [Fact]
    public async Task Dump()
    {
        if (Environment.GetEnvironmentVariable("DUMP_TO") is null)
            return;

        await using var app = new TestApp();
        using var client = app.CreateClient();
        var document = JsonNode.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"))!;
        foreach (var path in document["paths"]!.AsObject())
            foreach (var operation in path.Value!.AsObject())
                operation.Value!.AsObject().Remove("tags");
        var paths = document["paths"]!.AsObject().OrderBy(path => path.Key, StringComparer.Ordinal).ToList();
        document["paths"] = new JsonObject(paths.Select(path => KeyValuePair.Create(path.Key, path.Value?.DeepClone())));
        File.WriteAllText(Environment.GetEnvironmentVariable("DUMP_TO")!, document.ToJsonString(new JsonSerializerOptions { WriteIndented = true }).ReplaceLineEndings("\n") + "\n");
    }
}
