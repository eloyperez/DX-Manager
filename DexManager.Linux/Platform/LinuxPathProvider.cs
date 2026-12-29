using DexManager.Platform;

namespace DexManager.Linux.Platform;

public sealed class LinuxPathProvider : IPathProvider
{
    private const string MissingAdbPath = "/usr/bin/adb";
    private const string MissingScrcpyPath = "/usr/bin/scrcpy";

    private readonly bool _preferBundledTools;

    public LinuxPathProvider()
        : this(null)
    {
    }

    internal LinuxPathProvider(bool? preferBundledTools)
    {
        _preferBundledTools = preferBundledTools ?? File.Exists(
            Path.Combine(BaseDirectory, "PORTABLE_PACKAGE.txt"));
    }

    internal bool IsPortablePackage => _preferBundledTools;

    public string BaseDirectory => AppDomain.CurrentDomain.BaseDirectory;

    public string DefaultSettingsFilePath =>
        Path.Combine(BaseDirectory, "config", "settings.json");

    public string DefaultScreenshotFolder
    {
        get
        {
            // .NET resolves XDG_PICTURES_DIR, including localized folder names.
            var pictures = Environment.GetFolderPath(
                Environment.SpecialFolder.MyPictures,
                Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrWhiteSpace(pictures))
                pictures = Path.Combine(HomeDirectory, "Pictures");
            return Path.Combine(pictures, "DXManager");
        }
    }

    public string DefaultLogDirectory =>
        Path.Combine(BaseDirectory, "logs");

    public string DefaultProxyExecutablePath =>
        Path.Combine(BaseDirectory, "tools", "adb-proxy", "DXMAdbProxy");

    public string ResolveDefaultAdbPath() =>
        FirstExisting(GetCandidateAdbPaths()) ?? MissingAdbPath;

    public string ResolveDefaultScrcpyPath() =>
        FirstExisting(GetCandidateScrcpyPaths()) ?? MissingScrcpyPath;

    public string ResolveWin7AdbPath() => ResolveDefaultAdbPath();

    public string[] GetCandidateAdbPaths()
    {
        var installed = new List<string>();
        AddInPath(installed, "adb");
        AddSdkAdb(installed, Environment.GetEnvironmentVariable("ANDROID_HOME"));
        AddSdkAdb(installed, Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT"));
        AddSdkAdb(installed, Path.Combine(HomeDirectory, "Android", "Sdk"));
        installed.Add("/usr/local/bin/adb");
        installed.Add("/usr/bin/adb");

        return Order(
            Path.Combine(BaseDirectory, "tools", "scrcpy", "adb"),
            installed);
    }

    public string[] GetCandidateScrcpyPaths()
    {
        var installed = new List<string>();
        AddInPath(installed, "scrcpy");
        installed.Add("/usr/local/bin/scrcpy");
        installed.Add("/usr/bin/scrcpy");

        return Order(
            Path.Combine(BaseDirectory, "tools", "scrcpy", "scrcpy"),
            installed);
    }

    private static string HomeDirectory =>
        Environment.GetFolderPath(
            Environment.SpecialFolder.UserProfile,
            Environment.SpecialFolderOption.DoNotVerify);

    private string[] Order(string bundled, List<string> installed)
    {
        installed.Insert(_preferBundledTools ? 0 : installed.Count, bundled);
        return installed.Distinct(StringComparer.Ordinal).ToArray();
    }

    private static string FirstExisting(IEnumerable<string> candidates) =>
        candidates.FirstOrDefault(File.Exists);

    private static void AddSdkAdb(ICollection<string> paths, string sdkRoot)
    {
        if (!string.IsNullOrWhiteSpace(sdkRoot))
            paths.Add(Path.Combine(sdkRoot, "platform-tools", "adb"));
    }

    private static void AddInPath(ICollection<string> paths, string binaryName)
    {
        var pathValue = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var directory in pathValue.Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.GetFullPath(Path.Combine(directory, binaryName));
            if (!File.Exists(candidate)) continue;
            paths.Add(candidate);
            return;
        }
    }
}
