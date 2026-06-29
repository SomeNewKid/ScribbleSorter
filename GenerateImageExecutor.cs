using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Agents.AI.Workflows;

namespace ScribbleSorter;

public sealed class GenerateImageExecutor
    : Executor<ScribbleAnalysis, ProcessedScribble>
{
    public GenerateImageExecutor()
        : base("generate-image")
    {
    }

    public override async ValueTask<ProcessedScribble> HandleAsync(
        ScribbleAnalysis analysis,
        IWorkflowContext context,
        CancellationToken cancellationToken)
    {
        if (analysis.Kind != ScribbleKind.Drawing)
        {
            throw new InvalidOperationException("GenerateImageExecutor can only process drawings.");
        }

        string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ??
            throw new InvalidOperationException("OPENAI_API_KEY is not set.");

        string outputDirectory = Path.Combine(Environment.CurrentDirectory, "processed");
        Directory.CreateDirectory(outputDirectory);

        string outputPath = Path.Combine(
            outputDirectory,
            $"drawing-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.png");

        using HttpClient http = new();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var request = new
        {
            model = "gpt-image-1",
            prompt = $"""
            Create a photo-realistic image based on this napkin drawing description.

            {analysis.Content}
            """,
            size = "1024x1024"
        };

        using HttpResponseMessage response = await http.PostAsync(
            "https://api.openai.com/v1/images/generations",
            new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"),
            cancellationToken);

        string responseJson = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Image generation failed with status {(int)response.StatusCode}: {responseJson}");
        }

        byte[] imageBytes = await ExtractImageBytesAsync(http, responseJson, cancellationToken);
        await File.WriteAllBytesAsync(outputPath, imageBytes, cancellationToken);

        return new ProcessedScribble(ScribbleKind.Drawing, outputPath);
    }

    private static async Task<byte[]> ExtractImageBytesAsync(
        HttpClient http,
        string responseJson,
        CancellationToken cancellationToken)
    {
        using JsonDocument document = JsonDocument.Parse(responseJson);
        JsonElement firstImage = document.RootElement.GetProperty("data")[0];

        if (firstImage.TryGetProperty("b64_json", out JsonElement base64Json))
        {
            string base64 = base64Json.GetString() ??
                throw new InvalidOperationException("Image response contained a null b64_json value.");

            return Convert.FromBase64String(base64);
        }

        if (firstImage.TryGetProperty("url", out JsonElement urlJson))
        {
            string url = urlJson.GetString() ??
                throw new InvalidOperationException("Image response contained a null URL value.");

            return await http.GetByteArrayAsync(url, cancellationToken);
        }

        throw new InvalidOperationException("Image response did not contain b64_json or url data.");
    }
}
