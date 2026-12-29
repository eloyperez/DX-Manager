using DexManager.Linux.Platform;
using DexManager.Terminal;

namespace DexManager.Linux;

internal static class Program
{
    private static Task<int> Main(string[] args)
    {
        var paths = new LinuxPathProvider();
        return TerminalApp.RunAsync(args, new TerminalPlatform
        {
            Name = "Linux",
            ExecutableName = "DXManager.Linux",
            ProjectName = "DexManager.Linux",
            Paths = paths,
            Services = new LinuxPlatformService(),
            IsPortablePackage = paths.IsPortablePackage
        });
    }
}
