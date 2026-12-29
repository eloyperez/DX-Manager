using DexManager.Mac.Platform;
using DexManager.Terminal;

namespace DexManager.Mac;

internal static class Program
{
    private static Task<int> Main(string[] args)
    {
        var paths = new MacPathProvider();
        return TerminalApp.RunAsync(args, new TerminalPlatform
        {
            Name = "macOS",
            ExecutableName = "DXManager.Mac",
            ProjectName = "DexManager.Mac",
            Paths = paths,
            Services = new MacPlatformService(),
            IsPortablePackage = paths.IsPortablePackage
        });
    }
}
