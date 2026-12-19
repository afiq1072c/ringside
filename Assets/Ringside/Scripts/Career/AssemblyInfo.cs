using System.Runtime.CompilerServices;

// Career tests (headless dotnet + Unity EditMode) use a couple of internal test hooks.
[assembly: InternalsVisibleTo("Ringside.Tests")]
[assembly: InternalsVisibleTo("Ringside.Tests.EditMode")]
