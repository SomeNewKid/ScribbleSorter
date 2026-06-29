# Scribble Sorter

Scribble Sorter is a small .NET command-line sample for exploring workflows in
Microsoft's Agent Framework. It accepts an image of a scribble on a napkin,
classifies the scribble, and routes the result through a conditional workflow
edge.

> [!WARNING]
> This is an experimental project and should not be considered production-ready.

The project was created as a first step with Agent Framework workflows. It uses
the framework for executor orchestration and conditional routing, while calling
OpenAI APIs directly for image understanding and image generation. It does not
use Foundry agents or Azure OpenAI facades.

## What It Does

The CLI accepts one of the sample napkin images:

```powershell
dotnet run -- napkin-1.png
dotnet run -- napkin-2.png
```

The workflow then:

- sends the napkin image to an OpenAI vision-capable model
- receives a structured `ScribbleAnalysis` response
- classifies the scribble as either `Drawing` or `Other`
- routes drawings to an image-generation executor
- routes other scribbles to a Markdown-writing executor
- writes the processed output path to the console

The included examples are intentionally small:

- `napkin-1.png`: a checklist-style scribble, saved as Markdown.
- `napkin-2.png`: a drawing of a cat smelling a flower, rendered as an image.

## Requirements

- .NET 8 SDK.
- PowerShell on Windows.
- An `OPENAI_API_KEY` environment variable for OpenAI model calls.

## Setup

Restore NuGet packages from the repository root:

```powershell
dotnet restore
```

The project depends on Microsoft Agent Framework packages and calls OpenAI's
HTTP APIs directly.

## Running

Run the sorter from the repository root:

```powershell
dotnet run -- napkin-1.png
```

or:

```powershell
dotnet run -- napkin-2.png
```

Processed files are written to `processed/`. The console output reports the
kind of scribble that was processed and the output path:

```text
Kind: Other
Output Path: C:\Git\ScribbleSorter\processed\scribble-20260629-032447.md
```

or:

```text
Kind: Drawing
Output Path: C:\Git\ScribbleSorter\processed\drawing-20260629-032447.png
```

## Development Checks

Build the project with:

```powershell
dotnet build
```

There is not currently a separate automated test project.

## Project Structure

```text
AnalyzeScribbleExecutor.cs  First workflow executor; analyzes the napkin image
GenerateImageExecutor.cs    Drawing branch; generates and saves an image
WriteMarkdownExecutor.cs    Other branch; writes Markdown to processed/
Models.cs                   Workflow input, analysis, and output records
Program.cs                  CLI entry point and workflow construction
ScribbleSorter.csproj       .NET project file
ScribbleSorter.sln          Visual Studio solution

napkins/
  napkin-1.png
  napkin-2.png

processed/
  Generated Markdown and image outputs
```

## Notes

This project is a workflow learning exercise, not a general-purpose image
classification or document-processing system. The napkin domain is deliberately
small so the executor flow and conditional edges stay visible.

The first executor returns a compact structured response. For drawings, the
content is intended to describe the real-world subject of the drawing, such as
`A cat smelling a flower`, rather than describing the source medium as a napkin
doodle.

OpenAI model behavior can vary between runs, and OpenAI API calls may incur
usage costs.

## Third-Party Notices

This project has direct runtime dependencies on Microsoft Agent Framework NuGet
packages, including `Microsoft.Agents.AI`, `Microsoft.Agents.AI.OpenAI`, and
`Microsoft.Agents.AI.Workflows`. It also calls OpenAI APIs directly. See each
package's NuGet license metadata and the OpenAI terms for full license and
notice terms.

## License

GNU General Public License v3.0. See the `LICENSE` file for details.
