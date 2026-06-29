using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Agents.AI.Workflows;

namespace ScribbleSorter;

public sealed class AnalyzeScribbleExecutor : 
    Executor<NapkinInput, ScribbleAnalysis>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public AnalyzeScribbleExecutor(): base("analyze-scribble")
    {
    }

    public override async ValueTask<ScribbleAnalysis> HandleAsync(
        NapkinInput input,
        IWorkflowContext context,
        CancellationToken cancellationToken)
    {
        string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ??
            throw new InvalidOperationException("OPENAI_API_KEY is not set.");

        string model = "gpt-5.5";
        string imageBase64 = Convert.ToBase64String(await File.ReadAllBytesAsync(input.ImagePath, cancellationToken));

        using HttpClient http = new();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var request = new
        {
            model,
            input = new object[]
            {
                new
                {
                    role = "user",
                    content = new object[]
                    {
                        new
                        {
                            type = "input_text",
                            text = """
                                Analyze this napkin scribble.

                                Classify it as exactly one of:
                                - Drawing: a visual drawing or doodle
                                - Other: anything else, including a checklist, notes, text, or unclear content

                                If it is a Drawing:
                                - Set content to a concise natural-language description of the real-world scene or subject depicted.
                                - Do not mention that it is a doodle, sketch, line drawing, scribble, napkin, paper, ink, marker, or hand-drawn image.
                                - Do not describe the drawing style or medium.
                                - Write the content as a prompt suitable for generating a photorealistic image.
                                - Example: use "A cat smelling a flower", not "A line drawing on a napkin of a cat smelling a flower."

                                If it is Other:
                                - Set content to Markdown that best represents what appears on the napkin.
                                - Preserve checklist items, notes, headings, and visible text as Markdown.
                                - For Other content, it is okay to mention uncertainty or the physical napkin if relevant.

                                Return only the structured response.
                                """
                        },
                        new
                        {
                            type = "input_image",
                            image_url = $"data:image/png;base64,{imageBase64}"
                        }
                    }
                }
            },
            text = new
            {
                format = new
                {
                    type = "json_schema",
                    name = "scribble_analysis",
                    strict = true,
                    schema = new
                    {
                        type = "object",
                        additionalProperties = false,
                        required = new[] { "kind", "content" },
                        properties = new
                        {
                            kind = new
                            {
                                type = "string",
                                @enum = new[] { "Drawing", "Other" }
                            },
                            content = new
                            {
                                type = "string"
                            }
                        }
                    }
                }
            }
        };

        using HttpResponseMessage response = await http.PostAsync(
            "https://api.openai.com/v1/responses",
            new StringContent(JsonSerializer.Serialize(request, JsonOptions), Encoding.UTF8, "application/json"),
            cancellationToken);

        string responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        response.EnsureSuccessStatusCode();

        string structuredJson = ExtractOutputText(responseJson);

        return JsonSerializer.Deserialize<ScribbleAnalysis>(structuredJson, JsonOptions) ??
            throw new InvalidOperationException("Failed to deserialize the structured response.");
    }

    private static string ExtractOutputText(string responseJson)
    {
        using JsonDocument document = JsonDocument.Parse(responseJson);

        foreach (JsonElement output in document.RootElement.GetProperty("output").EnumerateArray())
        {
            if (!output.TryGetProperty("content", out JsonElement content))
            {
                continue;
            }

            foreach (JsonElement item in content.EnumerateArray())
            {
                if (item.TryGetProperty("type", out JsonElement type)
                    && type.GetString() == "output_text"
                    && item.TryGetProperty("text", out JsonElement text))
                {
                    return text.GetString()
                        ?? throw new InvalidOperationException("OpenAI output text was null.");
                }
            }
        }

        throw new InvalidOperationException("Could not find output_text in the OpenAI response.");
    }
}
