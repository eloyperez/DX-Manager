using System.Reflection;
using DexManager.Platform;

namespace DexManager.Terminal;

/// <summary>What the shared terminal app needs to know about its host OS.</summary>
public sealed class TerminalPlatform
{
    public required string Name { get; init; }
    public required string ExecutableName { get; init; }
    public required string ProjectName { get; init; }
    public required IPathProvider Paths { get; init; }
    public required IPlatformService Services { get; init; }

    /// <summary>True when the bundled scrcpy and ADB must win over installed ones.</summary>
    public bool IsPortablePackage { get; init; }

    public string Version { get; } =
        Assembly.GetEntryAssembly()?
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion ?? "unknown";
}
