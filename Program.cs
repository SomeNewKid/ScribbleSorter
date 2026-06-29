using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Agents.AI.Workflows;

namespace ScribbleSorter;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.WriteLine("Usage: scribblesorter -- napkin-1.png");
            return 1;
        }

        string imageFileName = args[0];

        // Build absolute path starting from current working directory, then "napkins/", then the file name
        string cwd = Environment.CurrentDirectory;
        string absolutePath = Path.GetFullPath(Path.Combine(cwd, "napkins", imageFileName));

        if (!File.Exists(absolutePath))
        {
            Console.Error.WriteLine($"Error: file not found: {absolutePath}");
            return 1;
        }

        NapkinInput input = new(imageFileName, absolutePath);

        var analyze = new AnalyzeScribbleExecutor();
        var generateImage = new GenerateImageExecutor();
        var generateFile = new WriteMarkdownExecutor();

        WorkflowBuilder builder = new WorkflowBuilder(analyze)
            .WithName("scribble-sorter")
            .WithOutputFrom(generateImage, generateFile);

        builder.AddEdge<ScribbleAnalysis>(
            analyze,
            generateImage,
            analysis => analysis != null && analysis.Kind == ScribbleKind.Drawing);

        builder.AddEdge<ScribbleAnalysis>(
            analyze,
            generateFile,
            analysis => analysis != null && analysis.Kind == ScribbleKind.Other);

        Workflow workflow = builder.Build();

        Run run = await InProcessExecution.Default.RunAsync(
            workflow,
            input,
            sessionId: null,
            cancellationToken: CancellationToken.None);

        ProcessedScribble? processed = run.NewEvents
            .OfType<WorkflowOutputEvent>()
            .Select(e => e.As<ProcessedScribble>())
            .LastOrDefault();

        if (processed is null)
        {
            Console.Error.WriteLine("The workflow completed without processing a file.");
            return 1;
        }

        Console.WriteLine($"Kind: {processed.Kind}");
        Console.WriteLine($"Output Path: {processed.OutputPath}");

        return 0;
    }
}
