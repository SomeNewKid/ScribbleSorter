using System;

namespace ScribbleSorter;

public sealed record NapkinInput(
    string FileName,
    string ImagePath
);

public enum ScribbleKind
{
    Drawing,
    Other
}

public sealed record ScribbleAnalysis(
    ScribbleKind Kind,
    string Content
);

public sealed record ProcessedScribble(
    ScribbleKind Kind,
    string OutputPath
);
