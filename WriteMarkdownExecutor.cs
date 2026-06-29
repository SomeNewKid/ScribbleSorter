using Microsoft.Agents.AI.Workflows;

namespace ScribbleSorter;

public sealed class WriteMarkdownExecutor
    : Executor<ScribbleAnalysis, ProcessedScribble>
{
    public WriteMarkdownExecutor()
        : base("write-markdown")
    {
    }

    public override async ValueTask<ProcessedScribble> HandleAsync(
        ScribbleAnalysis analysis,
        IWorkflowContext context,
        CancellationToken cancellationToken)
    {
        if (analysis.Kind != ScribbleKind.Other)
        {
            throw new InvalidOperationException("WriteMarkdownExecutor can only process non-drawing scribbles.");
        }

        string outputDirectory = Path.Combine(Environment.CurrentDirectory, "processed");
        Directory.CreateDirectory(outputDirectory);

        string outputPath = Path.Combine(
            outputDirectory,
            $"scribble-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.md");

        await File.WriteAllTextAsync(outputPath, analysis.Content, cancellationToken);

        return new ProcessedScribble(ScribbleKind.Other, outputPath);
    }
}
